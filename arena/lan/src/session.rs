//! One worker per handle. Keep all sockets, crypto, game work and state serialization
//! off the Unity thread. A client which never drains events cannot grow queues forever.
use super::protocol::{Command, Fault, Opening, Result, ResultAck, INPUT_LIMIT};
use super::readiness::Stop;
use serde_json::{json, Value};
use std::ffi::CString;
use std::sync::{
    atomic::{AtomicUsize, Ordering},
    mpsc::{sync_channel, Receiver, SyncSender, TryRecvError},
    Arc, Mutex, OnceLock,
};
use std::thread::{self, JoinHandle};
use std::time::{Duration, Instant};

pub(crate) const CLIENTS: usize = 4;
const COMMANDS: usize = 16;
// One seat can legally play more than 16 actions in a row. Give a stalled
// UI the same event count as its frame queue, with the same byte limit.
const EVENTS: usize = 64;
const BACKLOG: usize = 8 * 1024 * 1024;
// Keep a real join handle until every worker has returned. Never wait for
// network I/O in lan_close or report safe-to-unload before joining the thread.
fn workers() -> std::sync::MutexGuard<'static, Vec<JoinHandle<()>>> {
    static POOL: Mutex<Vec<JoinHandle<()>>> = Mutex::new(Vec::new());
    let mut pool = POOL.lock().unwrap_or_else(|e| e.into_inner());
    for i in (0..pool.len()).rev() {
        if pool[i].is_finished() {
            let _ = pool.swap_remove(i).join();
        }
    }
    pool
}

pub fn running() -> usize {
    workers().len()
}

#[derive(Default)]
struct Shared {
    stop: Stop,
    // Odd while connected. A command racing a disconnect stays on the old link.
    epoch: AtomicUsize,
    // A single result can await delivery on a link. Keep it independent of the
    // bounded command queue, so even a full queue cannot hide a receipt.
    delivered: Mutex<Option<(usize, ResultAck)>>,
    bytes: AtomicUsize,
    ended: OnceLock<Fault>,
}

enum Event {
    Packet {
        data: CString,
        receipt: Option<(usize, ResultAck)>,
    },
    // A stalled UI must not restart a lobby or reconnection timer.
    Timed {
        message: Value,
        until: Instant,
    },
}

fn countdown(mut message: Value, deadline: Instant, now: Instant) -> CString {
    let ms = deadline.saturating_duration_since(now).as_millis() as u64;
    message["seconds"] = ms.div_ceil(1000).into();
    message["remainingMs"] = ms.into();
    CString::new(message.to_string()).expect("JSON escapes embedded NUL characters")
}

pub struct Session {
    shared: Arc<Shared>,
    commands: SyncSender<(usize, Command)>,
    events: Receiver<Event>,
    worker: thread::Thread,
    terminal: bool,
}

pub(crate) struct Worker {
    shared: Arc<Shared>,
    commands: Receiver<(usize, Command)>,
    events: SyncSender<Event>,
}

impl Session {
    /// Exact same JSON contract as lan_open. No network wait on the calling thread.
    pub fn open(input: &str) -> Option<Self> {
        if input.len() > INPUT_LIMIT {
            return None;
        }
        let request: Opening = serde_json::from_str(input).ok()?;
        Self::spawn(move |worker| super::network::run(request, worker))
    }

    pub(crate) fn spawn(job: impl FnOnce(&Worker) -> Result<()> + Send + 'static) -> Option<Self> {
        let mut pool = workers();
        if pool.len() >= CLIENTS {
            return None;
        }
        let shared = Arc::new(Shared::default());
        let (commands, rx) = sync_channel(COMMANDS);
        let (tx, events) = sync_channel(EVENTS);
        let runtime = Worker {
            shared: shared.clone(),
            commands: rx,
            events: tx,
        };
        let handle = thread::Builder::new()
            .name("meme-duel-lan".into())
            .spawn(move || {
                let result =
                    std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| job(&runtime)));
                let fault = result
                    .unwrap_or(Err(Fault::Internal))
                    .err()
                    .unwrap_or(Fault::Closed);
                runtime.shared.epoch.store(0, Ordering::Release);
                let _ = runtime.shared.ended.set(fault);
            })
            .ok()?;
        let worker = handle.thread().clone();
        pool.push(handle);
        Some(Self {
            shared,
            commands,
            events,
            worker,
            terminal: false,
        })
    }
    pub fn send(&self, input: &str) -> bool {
        let epoch = self.shared.epoch.load(Ordering::Acquire);
        if input.len() > INPUT_LIMIT || epoch & 1 == 0 {
            return false;
        }
        let Ok(cmd) = serde_json::from_str(input) else {
            return false;
        };
        if self.commands.try_send((epoch, cmd)).is_err() {
            return false;
        }
        self.shared.stop.notify();
        true
    }
    /// At most one event. A poll with no pending event allocates nothing.
    pub fn poll(&mut self) -> Option<CString> {
        if self.terminal {
            return None;
        }
        match self.events.try_recv() {
            Ok(Event::Timed { message, until }) => Some(countdown(message, until, Instant::now())),
            Ok(Event::Packet { data, receipt }) => {
                self.shared
                    .bytes
                    .fetch_sub(data.as_bytes().len(), Ordering::AcqRel);
                // A queued result may never reach the caller, or may belong to
                // a link that has since dropped. Only polling the current link
                // schedules a receipt. The worker owns all network operations.
                if let Some((epoch, ack)) = receipt {
                    if self.shared.epoch.load(Ordering::Acquire) == epoch {
                        *self
                            .shared
                            .delivered
                            .lock()
                            .unwrap_or_else(|e| e.into_inner()) = Some((epoch, ack));
                        self.shared.stop.notify();
                    }
                }
                Some(data)
            }
            Err(TryRecvError::Empty) => None,
            Err(TryRecvError::Disconnected) => {
                self.terminal = true;
                let error = self.shared.ended.get().copied().unwrap_or(Fault::Internal);
                CString::new(failure(error, true).to_string()).ok()
            }
        }
    }
}
impl Drop for Session {
    fn drop(&mut self) {
        self.shared.stop.cancel();
        self.worker.unpark();
    }
}

impl Worker {
    pub(crate) fn stop(&self) -> &Stop {
        &self.shared.stop
    }
    pub(crate) fn stopped(&self) -> bool {
        self.stop().cancelled()
    }
    pub(crate) fn until(&self, d: Duration) {
        if !self.stopped() {
            thread::park_timeout(d);
        }
    }
    pub(crate) fn pause(&self) {
        // The first link can break after the ticket but before state 0.
        let epoch = self.shared.epoch.load(Ordering::Relaxed);
        self.shared
            .epoch
            .store(epoch.wrapping_add(epoch & 1), Ordering::Release);
        while self.commands.try_recv().is_ok() {}
    }
    pub(crate) fn online(&self) {
        self.shared.epoch.fetch_or(1, Ordering::AcqRel);
    }
    pub(crate) fn command(&self) -> Option<Command> {
        while let Ok((epoch, cmd)) = self.commands.try_recv() {
            if self.shared.epoch.load(Ordering::Acquire) == epoch {
                return Some(cmd);
            }
        }
        None
    }
    pub(crate) fn emit(&self, bytes: Vec<u8>) -> Result<()> {
        self.enqueue(bytes, None)
    }
    pub(crate) fn take_ack(&self) -> Option<ResultAck> {
        let (epoch, ack) = self
            .shared
            .delivered
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .take()?;
        (epoch == self.shared.epoch.load(Ordering::Acquire)).then_some(ack)
    }
    pub(crate) fn enqueue(&self, bytes: Vec<u8>, ack: Option<ResultAck>) -> Result<()> {
        let data = CString::new(bytes).map_err(|_| Fault::Protocol)?;
        let len = data.as_bytes().len();
        let receipt = ack.map(|ack| (self.shared.epoch.load(Ordering::Acquire), ack));
        self.shared
            .bytes
            .try_update(Ordering::AcqRel, Ordering::Acquire, |n| {
                (n + len <= BACKLOG).then_some(n + len)
            })
            .map_err(|_| Fault::Busy)?;
        if self
            .events
            .try_send(Event::Packet { data, receipt })
            .is_err()
        {
            self.shared.bytes.fetch_sub(len, Ordering::AcqRel);
            return Err(Fault::Busy);
        }
        Ok(())
    }
    pub(crate) fn timed(&self, message: Value, until: Instant) -> Result<()> {
        self.events
            .try_send(Event::Timed { message, until })
            .map_err(|_| Fault::Busy)
    }
    pub(crate) fn event(&self, value: Value) -> Result<()> {
        self.emit(value.to_string().into_bytes())
    }
    pub(crate) fn sample(&self, ms: u32) {
        if self.shared.bytes.load(Ordering::Acquire) == 0 {
            let _ = self.event(json!({"kind":"ping","ms":ms}));
        }
    }
    pub(crate) fn warn(&self, error: Fault) -> Result<()> {
        self.event(failure(error, false))
    }
}

fn failure(error: Fault, fatal: bool) -> Value {
    json!({"kind":"error","error":error,"fatal":fatal})
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn lobby_timer_keeps_the_same_invite_but_not_expired_time() {
        let start = Instant::now();
        let until = start + Duration::from_secs(600);
        let packet = json!({"kind":"hosting","ip":"127.0.0.1","invite":"test"});
        for (ms, remaining) in [(1234, 598766), (540000, 60000), (599999, 1), (600001, 0)] {
            let s = countdown(packet.clone(), until, start + Duration::from_millis(ms));
            let mut result: Value = serde_json::from_slice(s.as_bytes()).unwrap();
            let fields = result.as_object_mut().unwrap();
            assert_eq!(fields.remove("remainingMs").unwrap(), remaining);
            assert_eq!(fields.remove("seconds").unwrap(), (remaining + 999) / 1000);
            assert_eq!(packet, result);
        }
    }

    #[test]
    fn queued_timer_reports_the_remaining_window_not_a_fresh_lease() {
        let start = Instant::now();
        let until = start + Duration::from_secs(45);
        for (delay, seconds, millis) in [
            (0, 45, 45000),
            (8000, 37, 37000),
            (8250, 37, 36750),
            (44999, 1, 1),
            (45000, 0, 0),
            (52000, 0, 0),
        ] {
            let data = countdown(
                json!({"kind":"reconnecting"}),
                until,
                start + Duration::from_millis(delay),
            );
            let event: Value = serde_json::from_slice(data.as_bytes()).unwrap();
            assert_eq!(
                event,
                json!({"kind":"reconnecting","seconds":seconds,"remainingMs":millis})
            );
        }
    }
}

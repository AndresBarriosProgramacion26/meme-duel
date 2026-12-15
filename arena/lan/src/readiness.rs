//! One kernel wait set per worker, shared by the listener, peer and command queue.
//! The game sends no wake-up packets and never changes the machine's timer period.
use super::protocol::{Fault, Result};
use polling::{AsRawSource, AsSource, Event, Events, Poller};
use std::net::{TcpListener, TcpStream};
use std::num::NonZeroUsize;
use std::ops::Deref;
use std::sync::{
    atomic::{AtomicBool, Ordering},
    Arc, OnceLock,
};
use std::time::Instant;

#[derive(Default)]
pub(crate) struct Signal {
    cancelled: AtomicBool,
    poller: OnceLock<Poller>,
}
pub(crate) type Stop = Arc<Signal>;
pub(crate) type Listener = Watched<TcpListener>;
pub(crate) type Stream = Watched<TcpStream>;

impl Signal {
    pub(crate) fn cancelled(&self) -> bool {
        self.cancelled.load(Ordering::Acquire)
    }
    pub(crate) fn cancel(&self) {
        self.cancelled.store(true, Ordering::Release);
        self.notify();
    }
    pub(crate) fn notify(&self) {
        if let Some(p) = self.poller.get() {
            let _ = p.notify();
        }
    }
    fn poller(&self) -> Result<&Poller> {
        if self.poller.get().is_none() {
            let _ = self.poller.set(Poller::new().map_err(|_| Fault::Internal)?);
        }
        self.poller.get().ok_or(Fault::Internal)
    }
}

pub(crate) struct Watched<T: AsSource> {
    socket: T,
    signal: Stop,
    events: Events,
    key: usize,
}

impl<T: AsSource> Watched<T> {
    pub(crate) fn new(socket: T, signal: &Stop, key: usize) -> Result<Self>
    where
        for<'a> &'a T: AsRawSource,
    {
        let poller = signal.poller()?;
        let events = Events::with_capacity(NonZeroUsize::new(4).unwrap());
        // SAFETY: the owner keeps the socket and the poller alive together. No mutable
        // reference to the socket escapes; Drop unregisters it before either can close.
        unsafe { poller.add(&socket, Event::readable(key)) }.map_err(|_| Fault::Internal)?;
        Ok(Self {
            socket,
            signal: signal.clone(),
            events,
            key,
        })
    }
    #[cfg(test)]
    pub(crate) fn signal(&self) -> &Stop {
        &self.signal
    }
    pub(crate) fn arm(&self, writing: bool) -> Result<()> {
        let interest = if writing {
            Event::writable(self.key)
        } else {
            Event::readable(self.key)
        };
        self.signal
            .poller()?
            .modify(&self.socket, interest)
            .map_err(|_| Fault::Internal)
    }
    pub(crate) fn wait(&mut self, writing: bool, end: Instant) -> Result<()> {
        self.arm(writing)?;
        if self.signal.cancelled() {
            return Err(Fault::Closed);
        }
        self.events.clear();
        self.signal
            .poller()?
            .wait_deadline(&mut self.events, end)
            .map_err(|_| Fault::Internal)?;
        Ok(())
    }
}
impl<T: AsSource> Deref for Watched<T> {
    type Target = T;
    fn deref(&self) -> &T {
        &self.socket
    }
}
impl<T: AsSource> Drop for Watched<T> {
    fn drop(&mut self) {
        if let Some(p) = self.signal.poller.get() {
            let _ = p.delete(&self.socket);
        }
    }
}

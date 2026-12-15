//! One authoritative stream of accepted moves. Only guest events cross the network.
use super::duel::{verify_guest, Duel};
use super::protocol::{allowed, Command, Fault, Result};
use super::readiness::Listener;
use super::session::Worker;
use super::wire::{self, Wire};
use std::net::SocketAddr;
use std::time::{Duration, Instant};

const PING_EVERY: Duration = Duration::from_secs(4);
const SILENT: Duration = Duration::from_secs(10);

pub(crate) fn publish(ui: &Worker, w: &mut Wire, table: &Duel, resumed: bool) -> Result<()> {
    ui.emit(table.event(0, resumed)?)?;
    w.send(wire::STATE, &table.event(1, resumed)?)
}

fn apply(ui: &Worker, w: &mut Wire, table: &mut Duel, seat: usize, cmd: Command) -> Result<()> {
    if matches!(cmd, Command::Sync {}) {
        return if seat == 0 {
            ui.emit(table.event(0, false)?)
        } else {
            w.send(wire::STATE, &table.event(1, false)?)
        };
    }
    match table.apply(seat, cmd) {
        Ok(()) => publish(ui, w, table, false),
        Err(Fault::Internal) => Err(Fault::Internal),
        Err(e) if seat == 0 => ui.warn(e),
        Err(e) => w.json(wire::REJECT, &e),
    }
}

pub(crate) fn run(ui: &Worker, w: &mut Wire, host: Option<(&Listener, &mut Duel)>) -> Result<()> {
    let result = connected(ui, w, host);
    if !matches!(result, Err(Fault::Offline | Fault::Timeout | Fault::Closed)) {
        let _ = w.send(wire::BYE, &[]);
    }
    result
}

fn connected(ui: &Worker, w: &mut Wire, mut host: Option<(&Listener, &mut Duel)>) -> Result<()> {
    let mut next_ping = Instant::now() + PING_EVERY;
    let mut waiting: Option<Instant> = None;
    let mut serial = 0u32;
    while !ui.stopped() {
        if let Some((listener, _)) = host.as_ref() {
            if let Ok((s, SocketAddr::V4(addr))) = listener.accept() {
                if allowed(*addr.ip()) {
                    Wire::full(s, ui.stop());
                }
            }
        }
        let mut idle = true;
        if w.readable()? {
            idle = false;
            let (kind, mut body) = w.read()?;
            match kind {
                wire::BYE => return Err(Fault::Closed),
                wire::PING if body.len() == 4 => w.send(wire::PONG, &body)?,
                wire::PONG if body[..] == serial.to_be_bytes() => {
                    if let Some(sent) = waiting.take() {
                        // Latency samples are optional; never drop a state for a sample.
                        ui.sample(sent.elapsed().as_millis() as u32);
                    }
                }
                wire::STATE if host.is_none() => {
                    verify_guest(&body)?;
                    ui.emit(std::mem::take(&mut *body))?;
                }
                wire::REJECT if host.is_none() => ui.warn(wire::decode(&body)?)?,
                wire::COMMAND => {
                    let (_, table) = host.as_mut().ok_or(Fault::Protocol)?;
                    apply(ui, w, table, 1, wire::decode(&body)?)?;
                }
                _ => return Err(Fault::Protocol),
            }
        }
        if let Some(cmd) = ui.command() {
            idle = false;
            // Local-only cable-pull test. A remote command can never trigger it.
            if matches!(cmd, Command::Drop {}) {
                return Err(Fault::Offline);
            }
            if let Some((_, table)) = host.as_mut() {
                apply(ui, w, table, 0, cmd)?;
            } else {
                w.json(wire::COMMAND, &cmd)?;
            }
        }
        if let Some(sent) = waiting {
            if sent.elapsed() >= SILENT {
                return Err(Fault::Timeout);
            }
        } else if Instant::now() >= next_ping {
            serial = serial.wrapping_add(1);
            waiting = Some(Instant::now());
            w.send(wire::PING, &serial.to_be_bytes())?;
            next_ping = Instant::now() + PING_EVERY;
        }
        if idle {
            if let Some((listener, _)) = host.as_ref() {
                listener.arm(false)?;
            }
            let wake = waiting.map_or(next_ping, |sent| sent + SILENT);
            match w.wait(wake) {
                Err(Fault::Closed) if ui.stopped() => break,
                result => result?,
            }
        }
    }
    Ok(())
}

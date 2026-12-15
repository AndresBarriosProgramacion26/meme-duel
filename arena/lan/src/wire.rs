//! Length-prefixed Noise records. An encrypted continuation bit joins large private
//! observations. Never act on a partial message or an unauthenticated handshake payload.
use super::protocol::{Fault, Key, Result, INPUT_LIMIT};
use super::readiness::{Stop, Stream};
use serde::{de::DeserializeOwned, Deserialize, Serialize};
use snow::{Builder, TransportState};
use std::io::{self, Read, Write};
use std::net::TcpStream;
use std::time::{Duration, Instant};
use zeroize::Zeroizing;

pub(crate) const STATE_LIMIT: usize = 4 * 1024 * 1024;
const CHUNK: usize = 60 * 1024;
const MORE: u8 = 128;
const TIMEOUT: Duration = Duration::from_secs(3);
const PATTERN: &str = "Noise_NNpsk0_25519_ChaChaPoly_BLAKE2s";
const OPEN: &[u8] = b"MDL2I";
const RESUME: &[u8] = b"MDL2R";
const FULL: &[u8] = b"MDL2F";
const BAD_KEY: &[u8] = b"MDL2K";

pub(crate) const VERSION: u8 = 1;
pub(crate) const JOIN: u8 = 2;
pub(crate) const TICKET: u8 = 3;
pub(crate) const COMMAND: u8 = 4;
pub(crate) const STATE: u8 = 5;
pub(crate) const REJECT: u8 = 6;
pub(crate) const PING: u8 = 7;
pub(crate) const PONG: u8 = 8;
pub(crate) const BYE: u8 = 9;
pub(crate) const RESULT_ACK: u8 = 10;

struct Pipe {
    stream: Stream,
}

// No blocking read_exact on a socket that Unity may cancel during shutdown.
impl Pipe {
    fn new(stream: TcpStream, stop: &Stop) -> Result<Self> {
        stream.set_nonblocking(true).map_err(|_| Fault::Offline)?;
        stream.set_nodelay(true).map_err(|_| Fault::Offline)?;
        Ok(Self {
            stream: Stream::new(stream, stop, 2)?,
        })
    }
    fn fully(
        &mut self,
        end: Instant,
        len: usize,
        writing: bool,
        mut io: impl FnMut(&mut &TcpStream, usize) -> io::Result<usize>,
    ) -> Result<()> {
        let mut at = 0;
        while at < len {
            match io(&mut &*self.stream, at) {
                Ok(0) => return Err(Fault::Offline),
                Ok(n) => at += n,
                Err(e) if e.kind() == io::ErrorKind::Interrupted => (),
                Err(e) if e.kind() == io::ErrorKind::WouldBlock => {
                    self.stream.wait(writing, end)?;
                }
                Err(_) => return Err(Fault::Offline),
            }
            if Instant::now() >= end {
                return Err(Fault::Timeout);
            }
        }
        Ok(())
    }
    fn write(&mut self, end: Instant, body: &[u8]) -> Result<()> {
        let len = u16::try_from(body.len())
            .map_err(|_| Fault::Protocol)?
            .to_be_bytes();
        self.fully(end, 2, true, |s, p| s.write(&len[p..]))?;
        self.fully(end, body.len(), true, |s, p| s.write(&body[p..]))
    }
    fn read(&mut self, end: Instant, raw: &mut [u8]) -> Result<usize> {
        let mut size = [0; 2];
        self.fully(end, 2, false, |s, p| s.read(&mut size[p..]))?;
        let n = usize::from(u16::from_be_bytes(size));
        if n == 0 || n > raw.len() {
            return Err(Fault::Protocol);
        }
        self.fully(end, n, false, |s, p| s.read(&mut raw[p..n]))?;
        Ok(n)
    }
}

pub(crate) struct Wire {
    pipe: Pipe,
    noise: TransportState,
    clear: Zeroizing<Vec<u8>>,
    raw: Vec<u8>,
    guest: bool,
}

impl Wire {
    pub(crate) fn full(stream: TcpStream, stop: &Stop) {
        if let Ok(mut p) = Pipe::new(stream, stop) {
            let _ = p.write(Instant::now() + Duration::from_millis(20), FULL);
        }
    }
    pub(crate) fn accept(stream: TcpStream, stop: &Stop, resume: bool, key: &Key) -> Result<Self> {
        let mut p = Pipe::new(stream, stop)?;
        let end = Instant::now() + TIMEOUT;
        p.write(end, if resume { RESUME } else { OPEN })?;
        Self::handshake(p, end, key, resume, false)
    }
    pub(crate) fn connect(
        stream: TcpStream,
        stop: &Stop,
        invite: Option<&Key>,
        ticket: Option<&Key>,
    ) -> Result<(Self, bool)> {
        let mut p = Pipe::new(stream, stop)?;
        let end = Instant::now() + TIMEOUT;
        let mut buf = [0; 16];
        let n = p.read(end, &mut buf)?;
        let (key, resume) = match &buf[..n] {
            OPEN => (invite.ok_or(Fault::Closed)?, false),
            RESUME => (ticket.ok_or(Fault::Full)?, true),
            FULL => return Err(Fault::Full),
            _ => return Err(Fault::Version),
        };
        Self::handshake(p, end, key, resume, true).map(|s| (s, resume))
    }
    fn handshake(
        mut pipe: Pipe,
        end: Instant,
        key: &Key,
        resume: bool,
        initiator: bool,
    ) -> Result<Self> {
        let builder = Builder::new(PATTERN.parse().map_err(|_| Fault::Internal)?)
            .prologue(if resume {
                b"Meme Duel LAN reconnect"
            } else {
                b"Meme Duel LAN join"
            })
            .and_then(|b| b.psk(0, key))
            .map_err(|_| Fault::Internal)?;
        let mut hs = if initiator {
            builder.build_initiator()
        } else {
            builder.build_responder()
        }
        .map_err(|_| Fault::Internal)?;
        let mut buf = [0; 128];
        for write in [initiator, !initiator] {
            if write {
                let n = hs
                    .write_message(&[], &mut buf)
                    .map_err(|_| Fault::Internal)?;
                pipe.write(end, &buf[..n])?;
            } else {
                let n = pipe.read(end, &mut buf)?;
                if initiator && &buf[..n] == BAD_KEY {
                    return Err(Fault::Code);
                }
                if !matches!(hs.read_message(&buf[..n], &mut [0; 128]), Ok(0)) {
                    if !initiator {
                        let _ = pipe.write(end, BAD_KEY);
                    }
                    return Err(Fault::Code);
                }
            }
        }
        let noise = hs.into_transport_mode().map_err(|_| Fault::Protocol)?;
        Ok(Self {
            pipe,
            noise,
            clear: Zeroizing::new(vec![0; CHUNK + 1]),
            raw: vec![0; CHUNK + 19],
            guest: initiator,
        })
    }
    pub(crate) fn wait(&mut self, end: Instant) -> Result<()> {
        self.pipe.stream.wait(false, end)
    }
    pub(crate) fn readable(&self) -> Result<bool> {
        match self.pipe.stream.peek(&mut [0; 1]) {
            Ok(0) => Err(Fault::Offline),
            Ok(_) => Ok(true),
            Err(e)
                if matches!(
                    e.kind(),
                    io::ErrorKind::WouldBlock | io::ErrorKind::Interrupted
                ) =>
            {
                Ok(false)
            }
            Err(_) => Err(Fault::Offline),
        }
    }
    pub(crate) fn json(&mut self, kind: u8, data: &impl Serialize) -> Result<()> {
        self.send(
            kind,
            &serde_json::to_vec(data).map_err(|_| Fault::Internal)?,
        )
    }
    pub(crate) fn expect<T: DeserializeOwned>(&mut self, kind: u8) -> Result<T> {
        let (tag, data) = self.read()?;
        if tag == REJECT {
            return Err(decode(&data)?);
        }
        if tag != kind {
            return Err(Fault::Protocol);
        }
        decode(&data)
    }
    pub(crate) fn send(&mut self, kind: u8, mut data: &[u8]) -> Result<()> {
        if data.len() > limit(kind)
            || (kind == STATE && self.guest)
            || (kind == RESULT_ACK && !self.guest)
        {
            return Err(Fault::Protocol);
        }
        let end = Instant::now() + TIMEOUT;
        loop {
            let n = data.len().min(CHUNK);
            self.clear[0] = if data.len() > n { kind | MORE } else { kind };
            self.clear[1..n + 1].copy_from_slice(&data[..n]);
            let size = self
                .noise
                .write_message(&self.clear[..n + 1], &mut self.raw[2..])
                .map_err(|_| Fault::Protocol)?;
            // One write for the header and body of the common small record.
            self.raw[..2].copy_from_slice(&(size as u16).to_be_bytes());
            self.pipe
                .fully(end, size + 2, true, |s, p| s.write(&self.raw[p..size + 2]))?;
            data = &data[n..];
            if data.is_empty() {
                return Ok(());
            }
        }
    }
    pub(crate) fn read(&mut self) -> Result<(u8, Zeroizing<Vec<u8>>)> {
        let mut data = Zeroizing::new(Vec::new());
        let mut expected = None;
        let end = Instant::now() + TIMEOUT;
        loop {
            let n = self.pipe.read(end, &mut self.raw[2..])?;
            let k = self
                .noise
                .read_message(&self.raw[2..n + 2], &mut self.clear)
                .map_err(|_| Fault::Protocol)?;
            if k == 0 {
                return Err(Fault::Protocol);
            }
            let kind = self.clear[0] & !MORE;
            let more = self.clear[0] & MORE != 0;
            if (kind == STATE && !self.guest)
                || (kind == RESULT_ACK && self.guest)
                || expected.is_some_and(|v| v != kind)
                || data.len() + k - 1 > limit(kind)
                || (more && k != CHUNK + 1)
            {
                return Err(Fault::Protocol);
            }
            data.extend_from_slice(&self.clear[1..k]);
            if !more {
                return Ok((kind, data));
            }
            expected = Some(kind);
        }
    }
}

fn limit(kind: u8) -> usize {
    if kind == STATE {
        STATE_LIMIT
    } else {
        INPUT_LIMIT
    }
}

pub(crate) fn decode<'a, T: Deserialize<'a>>(data: &'a [u8]) -> Result<T> {
    serde_json::from_slice(data).map_err(|_| Fault::Protocol)
}

#[cfg(test)]
#[path = "wire_tests.rs"]
mod tests;

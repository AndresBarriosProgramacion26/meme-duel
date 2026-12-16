//! The invitation is retired when a verified guest joins. A separate random
//! guest ticket is exchanged *in transport mode* and lives only for this room.
use super::duel::{verify_guest, Duel};
use super::play;
use super::protocol::{
    address, allowed, destination, invitation, parse_code, preset, random, Fault, Key, Opening,
    Result, Style, Version,
};
use super::readiness::Listener;
use super::session::Worker;
use super::wire::{self, Wire};
use serde::{Deserialize, Serialize};
use serde_json::json;
use std::io;
use std::net::{SocketAddr, TcpListener, TcpStream};
use std::time::{Duration, Instant};
use zeroize::Zeroizing;

const REJOIN: u64 = 45;
const LOBBY: Duration = Duration::from_secs(600);
const DIAL: Duration = Duration::from_millis(400);

#[derive(Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
struct Hello {
    version: Version,
    deck: String,
    style: Style,
}

pub(crate) fn run(request: Opening, ui: &Worker) -> Result<()> {
    match request {
        Opening::Host {
            ip,
            port,
            deck,
            first,
            skin,
            familiar,
        } => {
            let addr = address(&ip, port, true)?;
            let style = Style { skin, familiar }.check()?;
            let first = match first {
                Some(n @ 0..=1) => n,
                Some(_) => return Err(Fault::Request),
                None => random::<1>()?[0] & 1,
            };
            preset(&deck)?;
            host(ui, addr, deck, style, first)
        }
        Opening::Join {
            invite,
            ip,
            port,
            code,
            deck,
            skin,
            familiar,
        } => {
            let (addr, key) =
                destination(&Zeroizing::new(invite), &ip, port, &Zeroizing::new(code))?;
            let style = Style { skin, familiar }.check()?;
            preset(&deck)?;
            guest(ui, addr, key, deck, style)
        }
    }
}

fn reconnect(ui: &Worker) -> Result<Instant> {
    ui.pause();
    let until = Instant::now() + Duration::from_secs(REJOIN);
    ui.timed(json!({"kind":"reconnecting"}), until)?;
    Ok(until)
}

fn register(w: &mut Wire, resume: bool) -> Result<(Hello, Option<Key>)> {
    w.json(wire::VERSION, Version::local())?;
    let hello: Hello = w.expect(wire::JOIN)?;
    hello.version.check()?;
    hello.style.check()?;
    preset(&hello.deck)?;
    if resume {
        return Ok((hello, None));
    }
    let (kind, bytes) = w.read()?;
    if kind != wire::TICKET || bytes.len() != 32 {
        return Err(Fault::Protocol);
    }
    let mut key = Zeroizing::new([0; 32]);
    key.copy_from_slice(&bytes);
    Ok((hello, Some(key)))
}

fn host(ui: &Worker, addr: SocketAddr, deck: String, style: Style, first: u8) -> Result<()> {
    let listener = TcpListener::bind(addr).map_err(|_| Fault::Bind)?;
    listener.set_nonblocking(true).map_err(|_| Fault::Bind)?;
    let addr = listener.local_addr().map_err(|_| Fault::Bind)?;
    let mut listener = Listener::new(listener, ui.stop(), 1)?;
    let mut until = Instant::now() + LOBBY;
    let mut key = {
        let code = invitation()?;
        ui.timed(
            json!({"kind":"hosting","seat":0,"ip":addr.ip(),"port":addr.port(),
            "code":&*code,"invite":format!("{addr}/{}",&*code)}),
            until,
        )?;
        parse_code(&code)?
    };
    let mut duel = None;
    let mut last_warning: Option<Instant> = None;
    while !ui.stopped() {
        if Instant::now() >= until {
            return Err(Fault::Timeout);
        }
        let stream = match listener.accept() {
            Ok((s, SocketAddr::V4(a))) if allowed(*a.ip()) => s,
            Ok(_) => continue,
            Err(e)
                if matches!(
                    e.kind(),
                    io::ErrorKind::WouldBlock | io::ErrorKind::Interrupted
                ) =>
            {
                listener.wait(false, until)?;
                continue;
            }
            Err(_) => return Err(Fault::Bind),
        };
        let resuming = duel.is_some();
        let mut w = match Wire::accept(stream, ui.stop(), resuming, &key) {
            Ok(w) => w,
            Err(Fault::Internal) => return Err(Fault::Internal),
            Err(_) => continue, // Unverified attempts cannot disturb the waiting host.
        };
        let (hello, ticket) = match register(&mut w, resuming) {
            Ok(join) => join,
            Err(e) => {
                let _ = w.json(wire::REJECT, &e);
                if matches!(e, Fault::Deck | Fault::Request | Fault::Version)
                    && last_warning.is_none_or(|t| t.elapsed() >= Duration::from_secs(5))
                {
                    ui.warn(e)?;
                    last_warning = Some(Instant::now());
                }
                continue;
            }
        };
        if Instant::now() >= until {
            return Err(Fault::Timeout);
        }
        if let Some(ticket) = ticket {
            duel = Some(Duel::start(
                [deck.clone(), hello.deck],
                first,
                [style, hello.style],
            )?);
            key = ticket; // consume the invitation only after both version checks
        }
        let table = duel.as_mut().ok_or(Fault::Internal)?;
        ui.online();
        let result = play::publish(ui, &mut w, table, resuming)
            .and_then(|_| play::run(ui, &mut w, Some((&listener, table))));
        match result {
            Err(Fault::Offline | Fault::Timeout) => until = reconnect(ui)?,
            other => return other,
        }
    }
    Ok(())
}

fn greet(
    w: &mut Wire,
    deck: &str,
    style: Style,
    resume: bool,
    ticket: &Key,
    submitted: &mut bool,
) -> Result<()> {
    let version: Version = w.expect(wire::VERSION)?;
    if let Err(e) = version.check() {
        let _ = w.json(wire::REJECT, &e);
        return Err(e);
    }
    w.json(
        wire::JOIN,
        &json!({"version":Version::local(),"deck":deck,"style":style}),
    )?;
    if !resume {
        *submitted = true; // also recover a disconnect between ticket delivery and first state
        w.send(wire::TICKET, &ticket[..])?;
    }
    Ok(())
}

fn guest(ui: &Worker, addr: SocketAddr, key: Key, deck: String, style: Style) -> Result<()> {
    let mut invite = Some(key);
    let ticket = Zeroizing::new(random()?);
    let mut submitted = false;
    let mut deadline = None;
    loop {
        if ui.stopped() {
            return Ok(());
        }
        if deadline.is_some_and(|t| Instant::now() >= t) {
            return Err(Fault::Timeout);
        }
        let result = (|| {
            let mut attempts = if submitted { 1 } else { 3 };
            let stream = loop {
                if ui.stopped() {
                    return Ok(());
                }
                match TcpStream::connect_timeout(&addr, DIAL) {
                    Ok(s) => break s,
                    Err(_) if attempts > 1 => {
                        attempts -= 1;
                        ui.until(Duration::from_millis(200));
                    }
                    Err(_) => return Err(Fault::Connect),
                }
            };
            let (mut w, resume) = Wire::connect(
                stream,
                ui.stop(),
                invite.as_ref(),
                submitted.then_some(&ticket),
            )?;
            greet(&mut w, &deck, style, resume, &ticket, &mut submitted)?;
            let (kind, mut body) = w.read()?;
            if kind == wire::REJECT {
                return Err(wire::decode(&body)?);
            }
            if kind != wire::STATE {
                return Err(Fault::Protocol);
            }
            let ack = verify_guest(&body)?;
            invite = None;
            deadline = None;
            ui.online();
            ui.enqueue(std::mem::take(&mut *body), ack)?;
            play::run(ui, &mut w, None)
        })();
        match result {
            Err(Fault::Offline | Fault::Timeout | Fault::Connect | Fault::Full) if submitted => {
                if deadline.is_none() {
                    deadline = Some(reconnect(ui)?);
                }
                ui.until(Duration::from_millis(350));
            }
            Err(Fault::Offline) => return Err(Fault::Connect),
            other => return other,
        }
    }
}

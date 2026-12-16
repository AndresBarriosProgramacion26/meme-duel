//! Only the UI boundary accepts an address or invitation. They are never network commands.
use blake2::{Blake2s256, Digest};
use meme_duel_core::{catalog, RULESET};
use serde::{Deserialize, Serialize};
use std::net::{Ipv4Addr, SocketAddr, SocketAddrV4};
use std::sync::OnceLock;
use zeroize::Zeroizing;

pub(crate) type Result<T> = std::result::Result<T, Fault>;
pub(crate) type Key = Zeroizing<[u8; 32]>;
pub(crate) const INPUT_LIMIT: usize = 4096;
const ALPHABET: &[u8] = b"0123456789ABCDEFGHJKMNPQRSTVWXYZ";
const SYMBOLS: usize = 52;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub(crate) enum Fault {
    Ip,
    Port,
    Code,
    Deck,
    Bind,
    Connect,
    Full,
    Version,
    Timeout,
    Closed,
    Protocol,
    Internal,
    Busy,
    Round,
    Rev,
    Turn,
    Index,
    Over,
    Playing,
    Offline,
    Ready,
    Request,
}

#[derive(Deserialize)]
#[serde(tag = "op", rename_all = "lowercase", deny_unknown_fields)]
pub(crate) enum Opening {
    Host {
        ip: String,
        #[serde(default)]
        port: u32,
        deck: String,
        first: Option<u8>,
        #[serde(default)]
        skin: u32,
        #[serde(default)]
        familiar: u32,
    },
    Join {
        #[serde(default)]
        invite: String,
        #[serde(default)]
        ip: String,
        #[serde(default)]
        port: u32,
        #[serde(default)]
        code: String,
        #[serde(default)]
        skin: u32,
        #[serde(default)]
        familiar: u32,
        deck: String,
    },
}

#[derive(Clone, Copy, Default, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub(crate) struct Style {
    pub skin: u32,
    pub familiar: u32,
}

impl Style {
    pub fn check(self) -> Result<Self> {
        // Keep the wire IDs stable and in step with DuelStage.FieldCount and
        // DuelStage.Names respectively. Any familiar can occupy any half.
        if self.skin > 3 || self.familiar > 7 {
            return Err(Fault::Request);
        }
        Ok(self)
    }
}

#[derive(Deserialize, Serialize, Debug)]
#[serde(tag = "op", rename_all = "lowercase", deny_unknown_fields)]
pub(crate) enum Command {
    Play { round: u32, rev: u32, index: u32 },
    Surrender { round: u32, rev: u32 },
    Rematch { round: u32, deck: String },
    Sync {},
    Drop {},
}

// Generated only by the guest's event consumer. This is deliberately not a
// Command: no extra lan_send call is required, even for an immediate exit.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub(crate) struct ResultAck {
    pub(crate) round: u32,
    pub(crate) rev: u32,
    pub(crate) winner: i32,
}

#[derive(Serialize, Deserialize, PartialEq)]
#[serde(deny_unknown_fields)]
pub(crate) struct Version {
    protocol: u32,
    build: String,
    ruleset: u32,
    catalog: [u8; 32],
}

impl Version {
    pub(crate) fn local() -> &'static Self {
        static VERSION: OnceLock<Version> = OnceLock::new();
        VERSION.get_or_init(|| {
            // serde skips Catalog's internal lookups. The public card/action order matters.
            let bytes = serde_json::to_vec(catalog()).expect("catalog is JSON");
            Version {
                // v3 expands the allowed field and familiar IDs. Reject older
                // peers before exchanging styles, even with the same catalog.
                protocol: 3,
                build: env!("CARGO_PKG_VERSION").to_owned(),
                ruleset: RULESET,
                catalog: Blake2s256::digest(bytes).into(),
            }
        })
    }
    pub(crate) fn check(&self) -> Result<()> {
        (self == Self::local()).then_some(()).ok_or(Fault::Version)
    }

    // Unity renders the catalogue from a separate core DLL. Match the full
    // digest before displaying a short, public label for the two players.
    // The label includes all four compatibility fields and never any room data.
    pub(crate) fn local_label(&self, library: &[u8]) -> Option<u32> {
        let digest: [u8; 32] = Blake2s256::digest(library).into();
        if digest != self.catalog {
            return None;
        }
        let tag = Blake2s256::digest(serde_json::to_vec(self).ok()?);
        Some(u32::from_be_bytes(tag[..4].try_into().ok()?))
    }
}

pub(crate) fn random<const N: usize>() -> Result<[u8; N]> {
    let mut bytes = [0; N];
    getrandom::fill(&mut bytes).map_err(|_| Fault::Internal)?;
    Ok(bytes)
}

pub(crate) fn invitation() -> Result<Zeroizing<String>> {
    // 52 independent five-bit symbols. Separators are cosmetic.
    let mut code = Zeroizing::new(String::with_capacity(64));
    let bytes = Zeroizing::new(random::<SYMBOLS>()?);
    for (i, byte) in bytes.iter().enumerate() {
        if i != 0 && i % 4 == 0 {
            code.push('-');
        }
        code.push(ALPHABET[(byte & 31) as usize] as char);
    }
    Ok(code)
}

pub(crate) fn parse_code(code: &str) -> Result<Key> {
    let mut symbols = Zeroizing::new([0; SYMBOLS]);
    let mut count = 0;
    for c in code.bytes() {
        if c == b'-' || c.is_ascii_whitespace() {
            continue;
        }
        let c = match c.to_ascii_uppercase() {
            b'O' => b'0',
            b'I' | b'L' => b'1',
            c => c,
        };
        if count >= SYMBOLS || !ALPHABET.contains(&c) {
            return Err(Fault::Code);
        }
        symbols[count] = c;
        count += 1;
    }
    if count != SYMBOLS {
        return Err(Fault::Code);
    }
    // Hash a random invitation, never a user-selected password.
    let hash = Blake2s256::new()
        .chain_update(b"meme-duel-lan/invite/v2")
        .chain_update(&symbols[..]);
    Ok(Zeroizing::new(hash.finalize().into()))
}

pub(crate) fn allowed(ip: Ipv4Addr) -> bool {
    ip == Ipv4Addr::LOCALHOST || ip.is_private()
}

pub(crate) fn address(ip: &str, port: u32, host: bool) -> Result<SocketAddr> {
    let ip = ip.trim().parse::<Ipv4Addr>().map_err(|_| Fault::Ip)?;
    if !allowed(ip) {
        return Err(Fault::Ip);
    }
    if !(1024..=65535).contains(&port) && !(host && port == 0) {
        return Err(Fault::Port);
    }
    Ok(SocketAddrV4::new(ip, port as u16).into())
}

pub(crate) fn destination(
    invite: &str,
    ip: &str,
    port: u32,
    code: &str,
) -> Result<(SocketAddr, Key)> {
    let (ip, port, code) = if !invite.trim().is_empty() {
        if !ip.is_empty() || port != 0 || !code.is_empty() {
            return Err(Fault::Request);
        }
        let (addr, key) = invite.trim().split_once('/').ok_or(Fault::Code)?;
        let (a, p) = addr.rsplit_once(':').ok_or(Fault::Port)?;
        (a, p.trim().parse().map_err(|_| Fault::Port)?, key)
    } else {
        (ip, port, code)
    };
    Ok((address(ip, port, false)?, parse_code(code)?))
}

pub(crate) fn preset(id: &str) -> Result<()> {
    if catalog().preset(id).is_none() {
        return Err(Fault::Deck);
    }
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn compatibility_is_bidirectional_and_checks_every_field() {
        let library = serde_json::to_vec(catalog()).unwrap();
        let label = Version::local().local_label(&library).unwrap();
        let fresh = || {
            serde_json::from_str::<Version>(&serde_json::to_string(Version::local()).unwrap())
                .unwrap()
        };
        assert!(fresh().check().is_ok());
        assert_eq!(fresh().protocol, 3);
        for protocol in [1, 2] {
            let mut previous = fresh();
            previous.protocol = protocol;
            assert_eq!(previous.check(), Err(Fault::Version));
            assert_ne!(previous.local_label(&library).unwrap(), label);
        }
        for n in 0..4 {
            let mut v = fresh();
            match n {
                0 => v.protocol += 1,
                1 => v.build.push('x'),
                2 => v.ruleset += 1,
                _ => v.catalog[0] ^= 1,
            }
            assert_eq!(v.check(), Err(Fault::Version));
            if n == 3 {
                assert_eq!(v.local_label(&library), None);
            } else {
                assert_ne!(v.local_label(&library).unwrap(), label);
            }
        }
    }
    #[test]
    fn exact_command_shape() {
        for input in [
            r#"{"op":"sync","seat":1}"#,
            r#"{"op":"drop","key":"bogus"}"#,
            r#"{"op":"play","round":1,"rev":0,"index":-1}"#,
            r#"{"op":"play","round":1,"rev":0,"index":4294967296}"#,
            r#"{"op":"surrender","round":1,"rev":0,"rev":1}"#,
            r#"{"op":"rematch","round":1,"deck":"meo","skin":1}"#,
            r#"{"op":"resultAck","round":1,"rev":0,"winner":0}"#,
        ] {
            assert!(serde_json::from_str::<Command>(input).is_err());
        }
    }
    #[test]
    fn invite_is_copyable_and_private_addresses_only() {
        let code = invitation().unwrap();
        assert_eq!(code.len(), 64);
        let key = parse_code(&code).unwrap();
        let copy = format!(
            " 192.168.1.4:6311/{} \n",
            code.to_ascii_lowercase().replace('-', " ")
        );
        let (addr, parsed) = destination(&copy, "", 0, "").unwrap();
        assert_eq!(addr.port(), 6311);
        assert!(key == parsed);
        assert!(parse_code(&code[1..]).is_err());
        assert!(parse_code(&"U".repeat(SYMBOLS)).is_err());
        assert!(parse_code(&"1".repeat(SYMBOLS + 1)).is_err());
        assert!(destination(&copy, "127.0.0.1", 6311, &code).is_err());
        for ip in [
            "127.0.0.1",
            "10.0.0.4",
            "172.16.0.2",
            "172.31.255.1",
            "192.168.1.2",
        ] {
            assert!(address(ip, 0, true).is_ok());
            assert!(address(ip, 1024, false).is_ok());
        }
        for ip in [
            "0.0.0.0",
            "192.0.2.1",
            "127.0.0.2",
            "172.32.0.1",
            "172.15.0.1",
            "169.254.1.3",
            "::1",
            "localhost",
            "255.255.255.255",
        ] {
            assert_eq!(address(ip, 4000, false), Err(Fault::Ip));
        }
        for p in [0, 1, 1023, 65536] {
            assert_eq!(address("127.0.0.1", p, false), Err(Fault::Port));
        }
    }
}

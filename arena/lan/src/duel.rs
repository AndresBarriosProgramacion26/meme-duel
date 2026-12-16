//! Host-only state. The room replay and the other seat's observation never enter
//! a message. Surrender is a room result, not a made-up move in the rules engine.
use super::protocol::{preset, random, Command, Fault, Result, ResultAck, Style};
use super::wire::STATE_LIMIT;
use meme_duel_room::Room;
use serde::{Deserialize, Serialize};
use serde_json::{json, value::RawValue, Value};

#[derive(Deserialize)]
struct Snapshot {
    tape: String,
    packets: [Box<RawValue>; 2],
    over: bool,
}

fn ask(room: &mut Room, request: Value) -> Result<Snapshot> {
    let response = room.request(request.to_string().as_bytes());
    if response.starts_with("{\"error\"") {
        #[derive(Deserialize)]
        struct Failure<'a> {
            error: &'a str,
        }
        let f: Failure = serde_json::from_str(&response).map_err(|_| Fault::Internal)?;
        return Err(match f.error {
            "deck" => Fault::Deck,
            "rev" => Fault::Rev,
            "turn" => Fault::Turn,
            "index" => Fault::Index,
            "over" => Fault::Over,
            _ => Fault::Internal,
        });
    }
    let snapshot: Snapshot = serde_json::from_str(&response).map_err(|_| Fault::Internal)?;
    if snapshot
        .packets
        .iter()
        .any(|p| p.get().len() + 512 > STATE_LIMIT)
    {
        return Err(Fault::Internal);
    }
    Ok(snapshot)
}

#[derive(Serialize, Deserialize)]
#[serde(deny_unknown_fields, rename_all = "camelCase")]
struct State<'a> {
    kind: &'a str,
    seat: usize,
    round: u32,
    first: u8,
    home: &'a str,
    away: &'a str,
    home_ready: bool,
    away_ready: bool,
    resumed: bool,
    home_skin: u32,
    away_skin: u32,
    home_familiar: u32,
    away_familiar: u32,
    #[serde(borrow)]
    packet: &'a RawValue,
}

// The guest accepts exactly its own envelope, even before Unity verifies the board.
pub(crate) fn verify_guest(bytes: &[u8]) -> Result<Option<ResultAck>> {
    let event: State = serde_json::from_slice(bytes).map_err(|_| Fault::Protocol)?;
    if event.kind != "state" || event.seat != 1 || event.round == 0 || event.first > 1 {
        return Err(Fault::Protocol);
    }
    Style {
        skin: event.home_skin,
        familiar: event.home_familiar,
    }
    .check()?;
    Style {
        skin: event.away_skin,
        familiar: event.away_familiar,
    }
    .check()?;
    preset(event.home)?;
    preset(event.away)?;
    #[derive(Deserialize)]
    #[serde(deny_unknown_fields)]
    struct Packet {
        state: Board,
        hint: i32,
        source: Vec<i32>,
        via: Vec<i32>,
    }
    #[derive(Deserialize)]
    struct Board {
        actor: usize,
        rev: u32,
        winner: i32,
        actions: Vec<serde::de::IgnoredAny>,
        sides: [Cards; 2],
    }
    #[derive(Deserialize)]
    struct Cards {
        hand: Vec<i32>,
        extra: Vec<i32>,
        units: [Slot; 7],
        supports: [Slot; 5],
    }
    #[derive(Deserialize)]
    struct Slot {
        id: i32,
        hidden: bool,
        #[serde(default)]
        exposed: bool,
        #[serde(default)]
        mods: Vec<serde::de::IgnoredAny>,
        #[serde(default)]
        spent: bool,
        #[serde(default)]
        pierce: bool,
    }
    let p: Packet = serde_json::from_str(event.packet.get()).map_err(|_| Fault::Protocol)?;
    let count = p.state.actions.len();
    if p.source.len() != count
        || p.via.len() != count
        || p.state.actor > 1
        || !(-2..=1).contains(&p.state.winner)
        || (count > 0) != (p.state.actor == 1 && p.state.winner == -2)
        || (count == 0 && p.hint != -1)
        || (count != 0 && p.hint as usize >= count)
    {
        return Err(Fault::Protocol);
    }
    for (seat, side) in p.state.sides.iter().enumerate() {
        if side
            .hand
            .iter()
            .chain(&side.extra)
            .any(|&id| if seat == 1 { id < 0 } else { id != -1 })
        {
            return Err(Fault::Protocol);
        }
        for slot in &side.units {
            if !slot.hidden {
                continue;
            }
            let wrong_id = if seat == 1 {
                slot.id < 0
            } else {
                slot.id != -1
            };
            if wrong_id || !slot.mods.is_empty() || slot.spent || slot.pierce {
                return Err(Fault::Protocol);
            }
        }
        for slot in &side.supports {
            if slot.hidden
                && (if seat == 1 || slot.exposed {
                    slot.id < 0
                } else {
                    slot.id != -1
                })
            {
                return Err(Fault::Protocol);
            }
        }
    }
    Ok((p.state.winner != -2).then_some(ResultAck {
        round: event.round,
        rev: p.state.rev,
        winner: p.state.winner,
    }))
}

pub(crate) struct Duel {
    room: Room,
    current: Snapshot,
    round: u32,
    first: u8,
    rev: u32,
    decks: [String; 2],
    styles: [Style; 2],
    ready: [Option<String>; 2],
    acknowledged: bool,
}

#[cfg(test)]
#[path = "duel_tests.rs"]
mod tests;

#[cfg(test)]
#[test]
fn confirmation_requires_the_current_final_result_once() {
    let mut table = Duel::start(["meo".into(), "ai-hoi".into()], 0, [Style::default(); 2]).unwrap();
    let expected = ResultAck {
        round: 1,
        rev: 0,
        winner: 1,
    };
    assert_eq!(verify_guest(&table.event(1, false).unwrap()), Ok(None));
    assert!(!table.acknowledge(expected).unwrap());
    table
        .apply(0, Command::Surrender { round: 1, rev: 0 })
        .unwrap();
    for wrong in [
        ResultAck {
            round: 2,
            ..expected
        },
        ResultAck { rev: 1, ..expected },
        ResultAck {
            winner: 0,
            ..expected
        },
        ResultAck {
            winner: -1,
            ..expected
        },
        ResultAck {
            winner: -2,
            ..expected
        },
    ] {
        assert!(!table.acknowledge(wrong).unwrap());
    }
    for resumed in [false, true] {
        let ack = verify_guest(&table.event(1, resumed).unwrap())
            .unwrap()
            .unwrap();
        assert_eq!(ack, expected);
        assert_eq!(table.acknowledge(ack), Ok(!resumed));
    }
    for seat in [0, 1] {
        table
            .apply(
                seat,
                Command::Rematch {
                    round: 1,
                    deck: "meo".into(),
                },
            )
            .unwrap();
    }
    table
        .apply(0, Command::Surrender { round: 2, rev: 0 })
        .unwrap();
    assert!(!table.acknowledge(expected).unwrap());
    assert!(table
        .acknowledge(ResultAck {
            round: 2,
            ..expected
        })
        .unwrap());
}

#[cfg(test)]
#[test]
fn surrender_after_a_completed_chain_never_replays_its_resolution() {
    let reel: Value = serde_json::from_str(include_str!("../../data/showcase.json")).unwrap();
    let chain = reel["clips"]
        .as_array()
        .unwrap()
        .iter()
        .find(|c| c["key"] == "chain")
        .unwrap();
    let tape: meme_duel_core::Replay = serde_json::from_value(chain["tape"].clone()).unwrap();
    let decks = tape.decks.each_ref().map(|d| d.id.clone());
    let mut table = Duel::start(decks, tape.first as u8, [Style::default(); 2]).unwrap();
    let rev = tape.moves.len() as u32;
    let saved = serde_json::to_string(&tape).unwrap();
    table.rev = rev;
    table.current = ask(&mut table.room, json!({"op":"sync", "tape":saved})).unwrap();
    for packet in &table.current.packets {
        let prior: Value = serde_json::from_str(packet.get()).unwrap();
        assert_eq!(prior["state"]["resolution"].as_array().unwrap().len(), 4);
    }
    table
        .apply(0, Command::Surrender { round: 1, rev })
        .unwrap();
    assert_eq!(table.current.tape, saved);
    for seat in 0..2 {
        for resumed in [false, true] {
            let event: Value =
                serde_json::from_slice(&table.event(seat, resumed).unwrap()).unwrap();
            let state = &event["packet"]["state"];
            assert_eq!(state["rev"], rev);
            assert_eq!(state["reason"], "Đầu hàng");
            for key in ["actions", "chain", "resolution", "cues"] {
                assert_eq!(state[key], json!([]));
            }
        }
    }
}

impl Duel {
    pub(crate) fn start(decks: [String; 2], first: u8, styles: [Style; 2]) -> Result<Self> {
        Self::begin(decks, first, 1, styles)
    }
    fn begin(decks: [String; 2], first: u8, round: u32, styles: [Style; 2]) -> Result<Self> {
        let mut room = Room::default();
        let seed = u64::from_be_bytes(random()?);
        let current = ask(
            &mut room,
            json!({
                "op":"start","home":decks[0],"away":decks[1],
                "first":first,"seed":format!("{seed:016x}")
            }),
        )?;
        Ok(Self {
            room,
            current,
            round,
            first,
            rev: 0,
            decks,
            styles,
            ready: [None, None],
            acknowledged: false,
        })
    }
    pub(crate) fn acknowledge(&mut self, ack: ResultAck) -> Result<bool> {
        if self.acknowledged || !self.current.over || ack.round != self.round || ack.rev != self.rev
        {
            return Ok(false);
        }
        // A surrender keeps the revision of the last ongoing state. Compare
        // with the actual guest result, including a possible draw, once per round.
        if verify_guest(&self.event(1, false)?)? != Some(ack) {
            return Ok(false);
        }
        self.acknowledged = true;
        Ok(true)
    }
    pub(crate) fn event(&self, seat: usize, resumed: bool) -> Result<Vec<u8>> {
        serde_json::to_vec(&State {
            kind: "state",
            seat,
            round: self.round,
            first: self.first,
            home: &self.decks[0],
            away: &self.decks[1],
            home_ready: self.ready[0].is_some(),
            away_ready: self.ready[1].is_some(),
            home_skin: self.styles[0].skin,
            away_skin: self.styles[1].skin,
            home_familiar: self.styles[0].familiar,
            away_familiar: self.styles[1].familiar,
            resumed,
            packet: &self.current.packets[seat],
        })
        .map_err(|_| Fault::Internal)
    }
    fn check(&self, round: u32, rev: u32) -> Result<()> {
        if round != self.round {
            return Err(Fault::Round);
        }
        if rev != self.rev {
            return Err(Fault::Rev);
        }
        if self.current.over {
            return Err(Fault::Over);
        }
        Ok(())
    }
    fn finish(&mut self, winner: usize) -> Result<()> {
        for packet in &mut self.current.packets {
            let mut value: Value =
                serde_json::from_str(packet.get()).map_err(|_| Fault::Internal)?;
            value["state"]["winner"] = json!(winner);
            value["state"]["reason"] = json!("Đầu hàng");
            for name in ["actions", "chain", "resolution", "cues"] {
                value["state"][name] = json!([]);
            }
            value["hint"] = json!(-1);
            value["source"] = json!([]);
            value["via"] = json!([]);
            *packet = serde_json::value::to_raw_value(&value).map_err(|_| Fault::Internal)?;
        }
        self.current.over = true;
        Ok(())
    }
    pub(crate) fn apply(&mut self, seat: usize, command: Command) -> Result<()> {
        match command {
            Command::Play { round, rev, index } => {
                self.check(round, rev)?;
                self.current = ask(
                    &mut self.room,
                    json!({
                        "op":"play","tape":self.current.tape,"seat":seat,"rev":rev,"index":index
                    }),
                )?;
                self.rev += 1;
            }
            Command::Surrender { round, rev } => {
                self.check(round, rev)?;
                self.finish(1 - seat)?;
            }
            Command::Rematch { round, deck } => {
                if round != self.round {
                    return Err(Fault::Round);
                }
                if !self.current.over {
                    return Err(Fault::Playing);
                }
                if self.ready[seat].is_some() {
                    return Err(Fault::Ready);
                }
                preset(&deck)?;
                if let Some(other) = &self.ready[1 - seat] {
                    let mut decks = [deck, other.clone()];
                    if seat == 1 {
                        decks.swap(0, 1);
                    }
                    let next = self.round.checked_add(1).ok_or(Fault::Internal)?;
                    *self = Self::begin(decks, 1 - self.first, next, self.styles)?;
                } else {
                    self.ready[seat] = Some(deck);
                }
            }
            Command::Sync {} => (),
            Command::Drop {} => return Err(Fault::Request),
        }
        Ok(())
    }
}

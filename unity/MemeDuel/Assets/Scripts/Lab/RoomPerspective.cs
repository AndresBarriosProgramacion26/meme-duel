#if DUEL_ROOM_LAB
using System;
using System.IO;

namespace MemeDuel
{
    // The server sends a private observation for exactly one seat. This changes coordinates only.
    // Use the unmodified server revision and action *index* when sending a command.
    internal static class RoomPerspective
    {
        static volatile string[] aims;

        // Called once after loading the matching library. Only spell target types are needed.
        public static void Configure(Entry[] cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));
            var copy = new string[cards.Length];
            for (int i = 0; i < copy.Length; i++) copy[i] = cards[i]?.aim;
            aims = copy;
        }

        public static Packet ForTable(Packet packet, int seat)
        {
            if ((uint)seat > 1) throw new ArgumentOutOfRangeException(nameof(seat));
            var b = packet?.state ?? throw new ArgumentNullException(nameof(packet));
            if (b.sides?.Length != 2 || b.actions == null || b.cues == null || b.chain == null
                || packet.source?.Length != b.actions.Length
                || packet.via?.Length != b.actions.Length || (uint)b.actor > 1 || (uint)b.active > 1
                || (b.actions.Length != 0 && (b.Over || b.actor != seat))
                || (b.actions.Length == 0 ? packet.hint != -1 : (uint)packet.hint >= b.actions.Length))
                throw Bad();
            CheckSide(b.sides[seat], true);
            CheckSide(b.sides[1-seat], false);

            var map = new Rotation(seat == 1, aims);
            var view = new Board {
                rev = b.rev, turn = b.turn, phase = b.phase, reason = b.reason, pendulum = b.pendulum,
                active = map.Seat(b.active), actor = map.Seat(b.actor), winner = map.Seat(b.winner),
                sides = new[] { map.Player(b.sides[seat]), map.Player(b.sides[1-seat]) },
                actions = Copy(b.actions), chain = Copy(b.chain), cues = Copy(b.cues)
            };
            for (int i = 0; i < view.actions.Length; i++) view.actions[i] = map.Action(view.actions[i], packet.source[i]);
            for (int i = 0; i < view.chain.Length; i++) view.chain[i] = map.Link(view.chain[i]);
            for (int i = 0; i < view.cues.Length; i++) view.cues[i] = map.Event(view.cues[i]);
            return new Packet { state = view, hint = packet.hint, source = Copy(packet.source), via = Copy(packet.via) };
        }

        static T[] Copy<T>(T[] values) => values == null ? null : (T[])values.Clone();
        static InvalidDataException Bad() => new InvalidDataException("Gói phòng không khớp ghế hoặc phiên bản.");

        // Reject a crossed private packet. Also check the authenticated envelope's seat before calling.
        static void CheckSide(Side p, bool mine)
        {
            if (p?.units?.Length != 7 || p.supports?.Length != 5 || p.hand == null || p.extra == null)
                throw Bad();
            foreach (int id in p.hand) if (mine ? id < 0 : id != -1) throw Bad();
            foreach (int id in p.extra) if (mine ? id < 0 : id != -1) throw Bad();
            foreach (var u in p.units)
                if (u.hidden && (mine ? u.id < 0 : u.id != -1 || u.atk != 0 || u.def != 0
                    || !u.guard || u.muted || u.shield || u.used || u.frozen || u.overlay?.Length > 0)) throw Bad();
            foreach (var s in p.supports)
                if (s.hidden && (mine || s.exposed ? s.id < 0 : s.id != -1)) throw Bad();
        }

        readonly struct Rotation
        {
            readonly bool flip;
            readonly string[] targets;
            internal Rotation(bool rotate, string[] types) { flip = rotate; targets = types; }

            // Preserve all negative sentinels, including winner -2 (playing) and -1 (draw).
            internal int Seat(int n) => !flip || n < 0 ? n : 1 - n;

            // Both rows have increasing world X in DuelStage. Shared slots 5 and 6 also trade places.
            // Card art, Link arrow names and the order of the piles, hand and overlays stay intact.
            int Unit(int n)
            {
                if (!flip || n < 0) return n;
                if (n < 5) return 4 - n;
                if (n < 7) return 11 - n;
                throw Bad();
            }
            int Back(int n) => !flip || n < 0 || n == 5 ? n : n < 5 ? 4 - n : throw Bad();

            internal Side Player(Side p)
            {
                var units = new Fighter[7];
                var supports = new Support[5];
                for (int i = 0; i < units.Length; i++)
                {
                    var u = p.units[i];
                    u.overlay = Copy(u.overlay);
                    units[Unit(i)] = u;
                }
                for (int i = 0; i < supports.Length; i++)
                {
                    var s = p.supports[i];
                    s.bound = Unit(s.bound);
                    supports[Back(i)] = s;
                }
                return new Side {
                    lp = p.lp, deck = p.deck, normal = p.normal, ground = p.ground, locked = p.locked,
                    hand = Copy(p.hand), extra = Copy(p.extra), grave = Copy(p.grave),
                    @out = Copy(p.@out), high = Copy(p.high), units = units, supports = supports
                };
            }

            int Spell(int id, int n)
            {
                if (!flip || n < 0) return n;
                if (targets == null) throw new InvalidOperationException("Cần gọi RoomPerspective.Configure(db.cards).");
                if ((uint)id >= targets.Length) throw Bad();
                switch (targets[id])
                {
                    case "Friend": case "AllyCost": case "Foe": case "WeakFoe": case "Change": return Unit(n);
                    case "Trap": return Back(n); // 5 denotes the field spell, not a shared monster slot.
                    case "Discard": case "Small": case "Fallen": case "Support": return n;
                    default: throw Bad();
                }
            }

            int Destination(string verb, int id, int n)
            {
                switch (verb)
                {
                    case "attack": case "summon": case "special": case "pendulum":
                    case "fuse": case "merge": case "ritual": return Unit(n);
                    case "set": case "scale": return Back(n);
                    case "open": case "cast": return Spell(id, n);
                    default: return n; // detach.to is an overlay index.
                }
            }

            internal Move Action(Move m, int source)
            {
                if (!flip) return m;
                m.side = Seat(m.side);
                switch (m.verb)
                {
                    case "attack": case "turn": case "flip": case "detach": m.from = Unit(m.from); break;
                    case "open": case "trigger": m.from = Back(m.from); break;
                }
                m.to = Destination(m.verb, source, m.to);
                if (m.reserve && m.via >= 0) m.via = Back(m.via);
                // Bits 7 and above refer to hand cards. Never reverse those, a, b or the action list.
                ulong bits = m.material;
                m.material = bits & ~127UL;
                for (int i = 0; i < 7; i++)
                    if ((bits & (1UL << i)) != 0) m.material |= 1UL << Unit(i);
                return m;
            }

            internal ChainLink Link(ChainLink link)
            {
                link.side = Seat(link.side);
                link.target = Seat(link.target); // A seat, unlike Cue.target.
                // Chain.from is public_source, e.g. the set enabling spell for Merge or Ritual.
                link.from = link.verb == "attack" ? Unit(link.from) : Back(link.from);
                link.to = Destination(link.verb, link.id, link.to);
                return link;
            }

            internal Cue Event(Cue cue)
            {
                cue.side = Seat(cue.side);
                cue.dest = Seat(cue.dest);
                // Rust v2 cue text is seat-neutral. Never replace words or digits in card names.
                cue.slot = cue.kind == "spell" ? Spell(cue.id, cue.slot)
                    : cue.kind == "clean" ? Back(cue.slot) : Unit(cue.slot);
                cue.target = cue.kind == "spell" ? Spell(cue.id, cue.target) : Unit(cue.target);
                cue.paid = Copy(cue.paid);
                if (cue.paid != null)
                    for (int i = 0; i < cue.paid.Length; i++) cue.paid[i].slot = Unit(cue.paid[i].slot);
                return cue;
            }
        }
    }
}
#endif

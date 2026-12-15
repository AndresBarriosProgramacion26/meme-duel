#if DUEL_ROOM_LAB
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // The only durable outputs are two isolated QA captures and these aggregate counters.
        [Serializable]
        sealed class RoomSummary
        {
            public int rules, protocol = 1, rev, turns, winner, homePlays, awayPlays;
            public int projected, choices, responses, hidden, snapshots, captureRev;
            public int reconnectRev, duplicateRev, largestMessage;
            public long sentBytes, receivedBytes;
        }

        [Serializable]
        sealed class RoomNotice
        {
#pragma warning disable CS0649
            public string op, receipt;
            public int v, seat, hint;
            public bool peer;
            public Board state;
            public int[] source, via;
#pragma warning restore CS0649
        }

        // The two sockets have independent grants. The raw observation for seat 0 is never used
        // as a substitute for seat 1's private packet. Only the test compares the public zones.
        sealed class RoomTrial : IDisposable
        {
            readonly int main = Thread.CurrentThread.ManagedThreadId;
            readonly CancellationToken stop;
            readonly LocalRoom[] clients;
            readonly Packet[] raw = new Packet[2], table = new Packet[2];
            int best = -1;
            public readonly Packet[] capturePair = new Packet[2];
            public readonly RoomSummary report = new RoomSummary();
            public string step = "start";

            public RoomTrial(int port, CancellationToken token)
            {
                stop = token;
                clients = new[] { new LocalRoom(port, 1024), new LocalRoom(port, 1024) };
            }

            void OnMainThread()
            {
                Verify(Thread.CurrentThread.ManagedThreadId == main, "room main thread");
            }

            LocalRoom.Admission Grant(string json)
            {
                OnMainThread();
                return JsonUtility.FromJson<LocalRoom.Admission>(json);
            }

            async Task<RoomNotice> Notice(int seat, string op)
            {
                string json = await clients[seat].ReceiveAsync(stop, 15000);
                OnMainThread();
                foreach (string key in new[] { "ticket", "code", "tape", "seed", "decks", "packets", "moves", "seats" })
                    Verify(json.IndexOf("\"" + key + "\":", StringComparison.Ordinal) < 0, "room private field");
                var message = JsonUtility.FromJson<RoomNotice>(json);
                Verify(message != null && message.op == op, "room message");
                return message;
            }

            async Task View(int seat, string receipt, int rev, bool peer = true)
            {
                var msg = await Notice(seat, "view");
                Verify(msg.v == report.protocol && msg.seat == seat && msg.peer == peer
                    && msg.receipt == receipt && msg.state?.rev == rev, "room envelope");
                var next = new Packet { state = msg.state, hint = msg.hint, source = msg.source, via = msg.via };
                if (raw[seat]?.state.rev == rev)
                {
                    Verify(JsonUtility.ToJson(next) == JsonUtility.ToJson(raw[seat]), "room same revision");
                    report.snapshots++;
                }
                raw[seat] = next;
                var local = table[seat] = RoomPerspective.ForTable(next, seat);
                var b = local.state;
                Verify(b.actor == (msg.state.actor ^ seat) && b.active == (msg.state.active ^ seat)
                    && b.winner == (msg.state.winner < 0 ? msg.state.winner : msg.state.winner ^ seat),
                    "room perspective");
                Verify(local.hint == next.hint && local.source.SequenceEqual(next.source)
                    && local.via.SequenceEqual(next.via) && local.state.actions.Length == next.state.actions.Length,
                    "room choices");
                Verify(b.sides[0].hand.SequenceEqual(msg.state.sides[seat].hand)
                    && b.sides[1].hand.All(id => id == -1) && b.sides[1].extra.All(id => id == -1),
                    "room private hand");
                Verify(b.actor == 0 && !b.Over ? local.hint >= 0 && local.hint < b.actions.Length
                    : b.actions.Length == 0 && local.hint == -1, "room priority");
                for (int i = 0; i < b.actions.Length; i++)
                {
                    var a = b.actions[i];
                    var me = b.sides[0];
                    int id;
                    switch (Source(a))
                    {
                        case Zone.Unit: id = me.units[a.from].id; break;
                        case Zone.Back: id = me.supports[a.from].id; break;
                        case Zone.Hand: id = me.hand[a.from]; break;
                        case Zone.Extra: id = me.extra[a.from]; break;
                        case Zone.High: id = me.high[a.from]; break;
                        default: id = -2; break;
                    }
                    int via = a.via < 0 ? -2 : a.reserve ? me.supports[a.via].id : me.hand[a.via];
                    Verify(id == local.source[i] && via == local.via[i]
                        && a.verb == next.state.actions[i].verb, "room action index");
                }
                report.projected++;
                report.choices += b.actions.Length;
            }

            async Task Pair(string home, string away, int rev)
            {
                await Task.WhenAll(View(0, home, rev), View(1, away, rev));
                OnMainThread();
                var a = raw[0].state;
                var b = raw[1].state;
                Verify(a.active == b.active && a.actor == b.actor && a.turn == b.turn && a.phase == b.phase
                    && a.winner == b.winner && a.reason == b.reason && a.pendulum == b.pendulum
                    && a.chain.SequenceEqual(b.chain) && a.cues.Length == b.cues.Length, "room public state");
                for (int i = 0; i < a.cues.Length; i++)
                {
                    var cue = a.cues[i];
                    Verify(JsonUtility.ToJson(cue) == JsonUtility.ToJson(b.cues[i]), "room public cue");
                    if (cue.kind == "set" || cue.kind == "setunit" || cue.kind == "draw")
                        Verify(cue.id == -1, "room masked cue");
                }
                int score = 0;
                for (int s = 0; s < 2; s++)
                {
                    var mine = raw[s].state.sides[s];
                    var seen = raw[1-s].state.sides[s];
                    Verify(mine.lp == seen.lp && mine.deck == seen.deck && mine.ground == seen.ground
                        && mine.normal == seen.normal && mine.locked == seen.locked
                        && mine.hand.Length == seen.hand.Length && mine.extra.Length == seen.extra.Length
                        && mine.grave.SequenceEqual(seen.grave) && mine.high.SequenceEqual(seen.high)
                        && mine.@out.SequenceEqual(seen.@out), "room piles");
                    for (int i = 0; i < 7; i++)
                    {
                        var u = mine.units[i];
                        var v = seen.units[i];
                        Verify(u.hidden == v.hidden && (u.hidden ? v.id == -1
                            : JsonUtility.ToJson(u) == JsonUtility.ToJson(v)), "room unit");
                        if (u.hidden) report.hidden++;
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        var u = mine.supports[i];
                        var v = seen.supports[i];
                        Verify(u.hidden == v.hidden && u.exposed == v.exposed && u.bound == v.bound
                            && v.id == (u.hidden && !u.exposed ? -1 : u.id), "room support");
                        if (u.hidden && !u.exposed) report.hidden++;
                    }
                    int units = mine.units.Count(u => u.id >= 0);
                    score += (units > 0 ? 15 : 0) + units * 4 + mine.supports.Count(t => t.id >= 0)
                        + Math.Min(5, mine.hand.Length);
                }
                // Retain the same public instant for both private screenshots. Prefer a populated board.
                if (a.chain.Length == 0) score += 4;
                if (!a.Over && score > best && table.All(p => p.state.sides[0].hand.Length > 0))
                {
                    best = score;
                    report.captureRev = rev;
                    Array.Copy(table, capturePair, 2);
                }
            }

            public async Task Play(int rules)
            {
                report.rules = rules;
                step = "create";
                await clients[0].AdmitAsync("meo", null, Grant, stop);
                await clients[0].ConnectAsync(stop);
                var waiting = await Notice(0, "waiting");
                Verify(waiting.v == 1 && waiting.seat == 0, "room host waiting");
                step = "join";
                await clients[1].AdmitAsync("lat-keo", clients[0].Invitation, Grant, stop);
                await clients[1].ConnectAsync(stop);
                await Pair("present", "snapshot", 0);
                while (!raw[0].state.Over)
                {
                    int rev = report.rev;
                    Verify(rev < 3000, "room move limit");
                    var board = raw[0].state;
                    int actor = board.actor;
                    if (board.active != actor) report.responses++;
                    if (report.reconnectRev == 0 && rev >= 2 && (board.chain.Length > 0 || rev >= 8))
                    {
                        step = "pause";
                        await clients[actor].DisconnectAsync(stop);
                        await Notice(1-actor, "paused");
                        await clients[1-actor].SyncAsync(stop);
                        await View(1-actor, "snapshot", rev, false);
                        step = "resume";
                        await clients[actor].ConnectAsync(stop);
                        await Pair(actor == 0 ? "snapshot" : "present", actor == 1 ? "snapshot" : "present", rev);
                        report.reconnectRev = rev;
                    }
                    step = "play";
                    int index = table[actor].hint;
                    await Task.Delay(55, stop); // Stay below the default local room limit.
                    await clients[actor].PlayAsync(rev, index, stop);
                    await Pair(actor == 0 ? "accepted" : "played", actor == 1 ? "accepted" : "played", rev + 1);
                    if (actor == 0) report.homePlays++; else report.awayPlays++;
                    report.rev++;
                    if (report.duplicateRev == 0)
                    {
                        step = "duplicate";
                        await clients[actor].PlayAsync(rev, index, stop);
                        await View(actor, "duplicate", rev + 1);
                        report.duplicateRev = rev + 1;
                    }
                }
                step = "final";
                await Task.WhenAll(clients[0].SyncAsync(stop), clients[1].SyncAsync(stop));
                await Pair("snapshot", "snapshot", report.rev);
                report.turns = raw[0].state.turn;
                report.winner = raw[0].state.winner;
                Verify(report.homePlays > 0 && report.awayPlays > 0 && report.reconnectRev > 0
                    && report.duplicateRev > 0 && report.snapshots >= 6 && report.captureRev > 0,
                    "room coverage");
                step = "close";
                await Task.WhenAll(clients[0].DisconnectAsync(stop), clients[1].DisconnectAsync(stop));
                foreach (var client in clients)
                {
                    var t = client.Traffic;
                    report.sentBytes += t.httpTx + t.wsTx;
                    report.receivedBytes += t.httpRx + t.wsRx;
                    report.largestMessage = Math.Max(report.largestMessage, t.largest);
                }
            }

            public void Dispose()
            {
                foreach (var client in clients) client.Dispose();
            }
        }

        IEnumerator RoomTest()
        {
            Verify(int.TryParse(Option("-duelPort"), out int port) && port > 0 && port <= 65535, "room loopback port");
            Verify(db.version == 2 && db.cards.Length == 933, "room local rules");
            RoomPerspective.Configure(db.cards);
            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(180)))
            using (var trial = new RoomTrial(port, deadline.Token))
            {
                var task = trial.Play(db.version);
                while (!task.IsCompleted) yield return null;
                // Never pass a transport exception or JSON payload to Unity, the audit log or the screen.
                if (task.Status != TaskStatus.RanToCompletion)
                {
                    var failure = task.Exception?.GetBaseException();
                    string tag = failure?.GetType().Name ?? "cancelled";
                    if (failure?.Message?.StartsWith("QA • room ", StringComparison.Ordinal) == true)
                        tag = failure.Message;
                    throw new InvalidOperationException("Room QA " + trial.step + " rev " + trial.report.rev + " / " + tag);
                }
                for (int seat = 0; seat < 2; seat++)
                {
                    profile.familiar = seat;
                    profile.coach = false;
                    episode = -1;
                    match = new MatchFile {
                        episode = -1, mine = seat, rival = 1-seat,
                        home = seat == 0 ? "Chủ phòng" : "Khách",
                        away = seat == 0 ? "Khách" : "Chủ phòng"
                    };
                    OpenMatch(trial.capturePair[seat], false);
                    wait = toastEnd = 0;
                    transition = 1;
                    Verify(Board.rev == trial.report.captureRev && !Board.Over && !stage.Busy, "room captured table");
                    if (human)
                    {
                        Hint();
                        Verify(isHint && picked == packet.hint, "room UI hint");
                        GUIReset();
                    }
                    yield return Drawn;
                    yield return Drawn;
                    for (int s = 0; s < 2; s++)
                    {
                        var p = Board.sides[s];
                        for (int j = 0; j < 7; j++)
                        {
                            var cell = stage.Find(Zone.Unit, s, j);
                            if (j >= 5 && cell.side != s) continue;
                            Verify(cell.id == p.units[j].id && cell.concealed == p.units[j].hidden,
                                "room visible unit");
                        }
                        for (int j = 0; j < 5; j++)
                        {
                            var cell = stage.Find(Zone.Back, s, j);
                            Verify(cell.id == p.supports[j].id && cell.concealed == p.supports[j].hidden,
                                "room visible support");
                        }
                    }
                    Snap(seat == 0 ? "room-home" : "room-away");
                }
                File.WriteAllText(Path.Combine(audit, "room-summary.json"), JsonUtility.ToJson(trial.report, true));
            }
        }
    }
}
#endif

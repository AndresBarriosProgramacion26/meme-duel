#if DUEL_ROOM_LAB
using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MemeDuel
{
    // Only this test harness uses Newtonsoft. Its assembly never ships with the application.
    static class Rotated
    {
        public static void Init()
        {
            var lib = JObject.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("LOOP_LIBRARY")));
            if ((int)lib["version"] != 2 || lib["cards"].Count() != 933) throw new Exception("test library");
            RoomPerspective.Configure(lib["cards"].ToObject<Entry[]>());
        }
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidDataException(label);
        }
        public static Packet Table(Packet original, int seat)
        {
            var old = original.state;
            var raw = JsonConvert.SerializeObject(original);
            var p = RoomPerspective.ForTable(original, seat);
            var b = p.state;
            Check(raw == JsonConvert.SerializeObject(original), "mutated");
            Check(p.hint == original.hint && p.source.SequenceEqual(original.source)
                && p.via.SequenceEqual(original.via) && b.rev == old.rev, "wire metadata");
            Check(b.actor == (old.actor ^ seat) && b.active == (old.active ^ seat)
                && b.winner == (old.winner < 0 ? old.winner : old.winner ^ seat), "seats");
            Check(b.actions.Length == old.actions.Length && b.actions.Length == p.source.Length, "actions");
            Check(b.sides[0].hand.SequenceEqual(old.sides[seat].hand) && b.sides[0].hand.All(i => i >= 0)
                && b.sides[1].hand.All(i => i == -1) && b.sides[1].extra.All(i => i == -1), "visibility");
            for (int i = 0; i < b.actions.Length; i++)
            {
                var a = b.actions[i];
                var s = b.sides[0];
                int id;
                switch (a.verb)
                {
                    case "attack": case "turn": case "flip": case "detach": id = s.units[a.from].id; break;
                    case "open": case "trigger": id = s.supports[a.from].id; break;
                    case "fuse": case "merge": id = s.extra[a.from]; break;
                    case "pendulum" when a.reserve: id = s.high[a.from]; break;
                    case "end": case "encore": case "battle": case "stoppendulum": case "pass": id = -2; break;
                    default: id = s.hand[a.from]; break;
                }
                int via = a.via < 0 ? -2 : a.reserve ? s.supports[a.via].id : s.hand[a.via];
                Check(id == p.source[i] && via == p.via[i] && a.verb == old.actions[i].verb, "source mismatch");
            }
            Check(!ReferenceEquals(p, original) && !ReferenceEquals(b, old) && !ReferenceEquals(b.actions, old.actions)
                && !ReferenceEquals(p.source,original.source) && !ReferenceEquals(p.via,original.via)
                && !ReferenceEquals(b.chain, old.chain) && !ReferenceEquals(b.cues, old.cues), "alias");
            for (int s = 0; s < 2; s++)
            {
                var dest = b.sides[s];
                var source = old.sides[s ^ seat];
                Check(!ReferenceEquals(source, dest) && !ReferenceEquals(source.hand, dest.hand)
                    && !ReferenceEquals(source.grave, dest.grave) && !ReferenceEquals(source.extra, dest.extra)
                    && !ReferenceEquals(source.high, dest.high) && !ReferenceEquals(source.@out, dest.@out)
                    && !ReferenceEquals(source.units, dest.units) && !ReferenceEquals(source.supports, dest.supports), "side alias");
                for (int j = 0; j < 7; j++)
                {
                    int k = seat == 0 ? j : new[] {4,3,2,1,0,6,5}[j];
                    Check(!ReferenceEquals(source.units[j].overlay,dest.units[k].overlay), "overlay alias");
                }
            }
            for (int i = 0; i < b.cues.Length; i++)
                if (b.cues[i].paid != null) Check(!ReferenceEquals(old.cues[i].paid, b.cues[i].paid), "cost alias");
            if (old.rev == 0)
            {
                bool rejected = false;
                try { RoomPerspective.ForTable(original, 1-seat); }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected, "crossed packet");
            }
            return p;
        }
    }
    internal class Probe
    {
        public static int Main()
        {
            if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 3;
            var utf = new UTF8Encoding(false, true);
            var input = new StreamReader(Console.OpenStandardInput(), utf);
            var output = new StreamWriter(Console.OpenStandardOutput(), utf) { AutoFlush = true };
            try
            {
                Rotated.Init();
                for (string line; (line = input.ReadLine()) != null;)
                {
                    var pair = JArray.Parse(line);
                    var result = new Packet[2];
                    for (int seat = 0; seat < 2; ++seat)
                        result[seat] = Rotated.Table(pair[seat].ToObject<Packet>(), seat);
                    output.WriteLine(JsonConvert.SerializeObject(result));
                }
                return 0;
            }
            catch (Exception e)
            {
                output.WriteLine(JsonConvert.SerializeObject(new {failure = e.GetType().Name}));
                return 1;
            }
        }
    }
}
#endif

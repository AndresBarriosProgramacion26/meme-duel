using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MemeDuel
{
    // A short visual comparison between two players. Not a room credential.
    // Always hash the raw seats in host order, before the guest rotates them.
    // The independent serializer in arena/lan/examples/lan_peer.rs checks parity.
    internal static class PublicPosition
    {
        static void Text(BinaryWriter output,string value)
        {
            byte[] bytes=Encoding.UTF8.GetBytes(value??"");
            output.Write(bytes.Length);
            output.Write(bytes);
        }
        static void Pile(BinaryWriter output,int[] cards)
        {
            output.Write(cards.Length);
            foreach(int id in cards)output.Write(id);
        }
        static void WriteSide(BinaryWriter output,Side side)
        {
            output.Write(side.lp);
            output.Write(side.deck);
            output.Write(side.normal);
            output.Write(side.hand.Length);
            output.Write(side.extra.Length);
            output.Write(side.ground);
            output.Write(side.locked);
            Pile(output,side.grave);
            Pile(output,side.@out);
            Pile(output,side.high);
            output.Write(side.units.Length);
            foreach(var u in side.units){
                output.Write(u.hidden);
                if(u.hidden)continue;
                output.Write(u.id);
                output.Write(u.atk);
                output.Write(u.def);
                output.Write(u.guard);
                output.Write(u.used);
                output.Write(u.shield);
                output.Write(u.muted);
                output.Write(u.frozen);
                Pile(output,u.overlay);
            }
            output.Write(side.supports.Length);
            foreach(var s in side.supports){
                output.Write(s.hidden);
                output.Write(s.exposed);
                if(s.hidden)continue;
                output.Write(s.id);
                output.Write(s.bound);
            }
        }
        public static string Digest(LanTransport.Event frame)
        {
            var b=frame.packet.state;
            using(var data=new MemoryStream(1024))
            using(var output=new BinaryWriter(data,Encoding.UTF8,true))
            using(var sha=SHA256.Create()){
                // Explicit little-endian int32, single-byte booleans and byte-counted
                // UTF-8 keep punctuation, minus signs and number locales out of the code.
                output.Write(frame.round);
                output.Write(frame.first);
                output.Write(frame.homeSkin);
                output.Write(frame.awaySkin);
                output.Write(frame.homeFamiliar);
                output.Write(frame.awayFamiliar);
                output.Write(b.rev);
                output.Write(b.active);
                output.Write(b.actor);
                output.Write(b.turn);
                output.Write(b.winner);
                output.Write(b.pendulum);
                Text(output,b.phase);
                Text(output,b.reason);
                output.Write(b.chain.Length);
                foreach(var link in b.chain){
                    output.Write(link.side);
                    output.Write(link.id);
                    Text(output,link.verb);
                    output.Write(link.from);
                    output.Write(link.to);
                    output.Write(link.target);
                }
                foreach(var side in b.sides)WriteSide(output,side);
                output.Flush();
                byte[] digest=sha.ComputeHash(data.GetBuffer(),0,(int)data.Length);
                return BitConverter.ToString(digest).Replace("-","");
            }
        }
        public static string Short(string digest)=>digest.Substring(0,4)+" "+digest.Substring(4,4);
    }
}

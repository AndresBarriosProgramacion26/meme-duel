using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MemeDuel
{
    // This exercise runs in two real player processes. Only the harness transports
    // the one-use invitation. Traces contain hashes of public positions only.
    internal sealed partial class DuelClient
    {
        readonly List<string> lanTrace=new List<string>();
        int lanResumed,lanCommands;
        void CheckRoomFrame(LanTransport.Event e)
        {
            if(!isAudit||scenario!="lan")return;
            if(e.resumed)lanResumed++;
            var b=e.packet.state;
            var sb=new StringBuilder();
            sb.Append(e.round).Append('/').Append(b.rev).Append('/').Append(b.active)
                .Append('/').Append(b.actor).Append('/').Append(b.turn).Append('/').Append(b.phase)
                .Append('/').Append(b.winner).Append('/').Append(b.chain.Length)
                .Append('/').Append(e.homeSkin).Append('/').Append(e.awaySkin);
            foreach(var side in b.sides){
                sb.Append('|').Append(side.lp).Append('/').Append(side.deck).Append('/')
                    .Append(side.hand.Length).Append('/').Append(side.extra.Length).Append('/').Append(side.ground);
                foreach(var u in side.units){
                    if(u.hidden)sb.Append(",set");
                    else sb.Append(',').Append(u.id).Append(':').Append(u.atk).Append(':').Append(u.def);
                }
                foreach(var s in side.supports)sb.Append(',').Append(s.hidden?-1:s.id);
                sb.Append('|').Append(string.Join(",",side.grave));
                sb.Append('|').Append(string.Join(",",side.@out));
            }
            string line;
            using(var sha=SHA256.Create()){
                var bytes=sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                line=e.round+" "+b.rev+" "+BitConverter.ToString(bytes).Replace("-","");
            }
            if(lanTrace.Count==0||lanTrace[lanTrace.Count-1]!=line)lanTrace.Add(line);
        }
        IEnumerator NetworkWait(Func<bool> ready,string label,float limit=40)
        {
            float start=Time.realtimeSinceStartup;
            for(;;){
                yield return Drawn;
                if(ready())yield break;
                if((page!=Place.Home&&!recovering&&lan==null&&roomProblem!=null)||Time.realtimeSinceStartup-start>limit)
                    throw new InvalidOperationException("Room test • "+label+" • "+(roomProblem??"time limit"));
            }
        }
        static string ReadInvite(string path)
        {
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(file.Length<60||file.Length>160)throw new InvalidDataException("Unexpected test invitation size.");
                using(var text=new StreamReader(file,Encoding.UTF8))return text.ReadToEnd().Trim();
            }
        }
        IEnumerator NetworkTest()
        {
            string role=Option("-duelRole");
            bool host=role=="host",external=role=="external";
            Verify(host||external||role=="guest","room role");
            string root=role=="guest"?Path.GetDirectoryName(audit):audit;
            string note=external?Option("-duelLink"):Path.Combine(root,"room.once");
            profile.home=db.Preset(host?"meo":"ai-hoi");profile.away=db.Preset("meo");
            profile.skin=host?0:1;profile.familiar=host?1:3;
            profile.shortEffects=true;profile.reduced=true;
            // A real local game and its replay must survive hosting and joining.
            seedForTest=3419;StartGame(-1,true);EndDeal();Hint();Do(picked);Home();
            var file=Journal.PathOf("table");
            string saved=File.ReadAllText(file),live=Engine.Save();
            yield return Drawn;
            yield return Press("ĐẤU VỚI BẠN");
            Verify(page==Place.Rooms,"room entry");
            bool full=Option("-duelPicks")=="verified";
            if(full){
                yield return Press(FullArtLabel);
                yield return Press("Chọn "+(host?"Phong Ấn":"Đấu Đồ"));
                yield return Press("Xem từng lá");
                Verify(overlay==Overlay.Roster&&roster==db.PlayDeck(roomDeck),"room roster");
                Snap("lineup");yield return Press("Quay lại");
                yield return Press(StockLabel);
                Verify(roomDeck==profile.home,"stock choice survived");
                yield return Press(FullArtLabel);
                Verify(db.PlayDeck(roomDeck).id==(host?"verified-phong-an":"verified-dau-do"),"restored curated choice");
            }
            int openedWith=roomDeck;
            string sentInvite=null;
            if(host){
                enterIP=true;manualIP="127.0.0.1";
                yield return Drawn;Snap("host");
                yield return Press("Bạn");
                yield return Press("TẠO PHÒNG LAN");
                yield return NetworkWait(()=>roomInvite!=null,"listen");
                Verify(roomCode!=null&&!showCode&&roomPort>=1024,"one-time credential");
                Snap("waiting");
                sentInvite=roomInvite;
                using(var stream=new FileStream(note,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.WriteLine(roomInvite);
            }else{
                yield return Press("Vào phòng");Snap("join");
                yield return NetworkWait(()=>File.Exists(note)&&new FileInfo(note).Length>=60,"receive invite",90);
                inviteField=ReadInvite(note);
                yield return Drawn;
                yield return Press("VÀO PHÒNG");
            }
            yield return NetworkWait(()=>NetworkMatch,"seats");
            if(host&&File.Exists(note)&&ReadInvite(note)==sentInvite)File.Delete(note);
            Verify(page==Place.Arena&&roomRound==1&&roomSeat==(host?0:1),"role");
            Verify(stage.FieldSkin(0)==profile.skin&&companions[0]==profile.familiar,"my field");
            if(external)Verify(stage.FieldSkin(1)==1&&companions[1]==2,"Linux field");
            else{
                Verify(stage.FieldSkin(1)==(host?1:0)&&companions[1]==(host?3:1),"other field");
                Verify(match.first==(host?0:1),"initial order");
            }
            Verify(openedWith==roomDeck,"accepted deck choice");
            Snap("dealt");
            bool drop=false,photo=false;
            float deadline=Time.realtimeSinceStartup+210;
            while(!showResult){
                if(Time.realtimeSinceStartup>deadline||lan==null&&!Board.Over&&frames.Count==0)
                    throw new InvalidOperationException("Room stopped • "+Board.rev+" • "+roomProblem);
                Verify(Array.TrueForAll(Board.sides[1].hand,id=>id==-1)&&
                    Array.TrueForAll(Board.sides[1].extra,id=>id==-1),"private opponent hand");
                if(dealing)EndDeal();
                if(stage.Busy)stage.CancelScene();
                if(canPlay&&Time.frameCount%2==0){
                    if(!drop&&Board.rev>=(host?9:3)&&lan!=null){
                        drop=true;
                        int previous=lanResumed;
                        Verify(lan.SimulateDrop(),"disconnect");
                        yield return NetworkWait(()=>lanResumed>previous,"resume");
                    }else{
                        int move=packet.hint;
                        Verify(move>=0&&move<Board.actions.Length,"legal choice");
                        if(!photo&&Board.rev>10){photo=true;Snap("mid");}
                        Do(move);
                        Verify(orderSent&&!canPlay,"block repeated submission");
                        Do(move);
                        lanCommands++;
                    }
                }
                yield return Drawn;
            }
            Verify(Board.Over&&Board.winner>=-1,"terminal position");
            if(drop)Verify(lanResumed>=1,"recovered");
            Verify(saved==File.ReadAllText(file)&&live==Engine.Save(),"separate table");
            Snap("result");
            Debug.Log("LAN round 1 • seat "+roomSeat+" • moves "+Board.rev+" • result "+Board.winner+" • resumes "+lanResumed);
            if(!external){
                yield return Press("Sau");
                yield return Press("TÁI ĐẤU");
                yield return NetworkWait(()=>roomRound==2,"rematch");
                if(dealing)EndDeal();
                Verify(match.first==(host?1:0)&&Board.rev==0&&roomDeck==(openedWith+1)%db.PlayCount,"swap");
                Verify(stage.FieldSkin(0)==profile.skin&&stage.FieldSkin(1)==(host?1:0),"retain skin");
                Snap("again");
                if(host){
                    yield return Press("Phòng LAN");
                    yield return Press("Xin thua ván này");
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.Pause,"cancel surrender");
                    yield return Press("Xin thua ván này");
                    yield return Press("Xin thua");
                }
                yield return NetworkWait(()=>showResult,"surrender");
                Verify(Board.winner==(host?1:0)&&Board.reason=="Đầu hàng","surrender mirrors");
                Snap("surrender");
                string mark=Path.Combine(audit,"result.checked");
                File.WriteAllText(mark,"ok");
                yield return NetworkWait(()=>File.Exists(Path.Combine(host?Path.Combine(root,"guest"):root,"result.checked")),"both outcomes");
            }
            File.WriteAllLines(Path.Combine(audit,"public.trace"),lanTrace);
            Verify(live==Engine.Save()&&saved==File.ReadAllText(file),"offline state untouched");
            Home();
            Verify(!NetworkMatch&&lan==null&&page==Place.Home,"release");
            yield return NetworkWait(()=>LanTransport.lan_running()==0,"worker exit",8);
            Debug.Log("LAN PASS • public positions "+lanTrace.Count+" • commands "+lanCommands);
        }
    }
}

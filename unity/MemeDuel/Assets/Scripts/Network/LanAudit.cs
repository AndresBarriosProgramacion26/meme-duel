using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        int lanLastTurn,lanTurnChanges,lanAwayReplies;
        // In the two-player audit, briefly stop the guest from polling a
        // real transport. Its native worker stays online throughout.
        bool holdRoomInbox;
        string auditRoomClipboard;
        static void CheckTurnOwner(Board view,int owner,int actor)
        {
            Verify(view.active==owner&&view.actor==actor,"LAN turn owner and decision seat");
            Verify(OwnerLabel(view.active)==(owner==0?"LƯỢT CỦA BẠN":"LƯỢT ĐỐI THỦ"),
                "LAN turn label follows the owner, including while responding");
        }
        void CheckShortRoomTurns()
        {
            // A shuffled deck can win before turn three. Exercise both handoffs
            // on a separate projection without advancing the room or offline game.
            var raw=new Board{
                sides=roomSeat==0?Board.sides:new[]{Board.sides[1],Board.sides[0]},
                actions=Array.Empty<Move>(),chain=Array.Empty<ChainLink>(),cues=Array.Empty<Cue>()
            };
            var probe=new Packet{state=raw,hint=-1,source=Array.Empty<int>(),via=Array.Empty<int>()};
            for(int n=0;n<3;n++){
                raw.turn=n+1;
                raw.active=raw.actor=n%2;
                int expected=n%2==roomSeat?0:1;
                CheckTurnOwner(RoomPerspective.ForTable(probe,roomSeat).state,expected,expected);
            }
        }
        void CheckRoomResolution()
        {
            // A full chain is not guaranteed in a shuffled duel. Project a set Ritual
            // spell, a set counter and a hand response without touching either player.
            var raw=new Board{
                sides=roomSeat==0?Board.sides:new[]{Board.sides[1],Board.sides[0]},
                actions=Array.Empty<Move>(),chain=Array.Empty<ChainLink>(),cues=Array.Empty<Cue>(),winner=-2
            };
            var probe=new Packet{state=raw,hint=-1,source=Array.Empty<int>(),via=Array.Empty<int>()};
            Board Project()=>RoomPerspective.ForTable(probe,roomSeat).state;
            void Reject(string reason)
            {
                try{Project();}
                catch(InvalidDataException){return;}
                throw new InvalidOperationException("LAN accepted "+reason);
            }
            var ritual=new ChainLink{side=0,verb="ritual",id=db.Id("PK13"),from=1,to=4,target=0};
            var counter=new ChainLink{side=1,verb="trigger",id=db.Id("PK14"),from=4,to=-1,target=-1};
            var hand=new ChainLink{side=0,verb="hand",id=db.Id("AH-02"),from=-1,to=-1,target=-1};
            raw.chain=new[]{ritual,counter,hand};
            var pending=Project();
            Verify(pending.resolution==null,"LAN pending chain has no result");
            raw.chain=Array.Empty<ChainLink>();
            var settled=raw.resolution=new[]{
                new ResolvedLink{link=ritual,outcome="applied"},
                new ResolvedLink{link=counter,outcome="negated",cause=3},
                new ResolvedLink{link=hand,outcome="applied"}
            };
            var shown=Project().resolution;
            Verify(shown?.Length==3&&!ReferenceEquals(shown,settled)&&settled[0].link.Equals(ritual)
                &&settled[1].link.Equals(counter)&&settled[2].link.Equals(hand),"LAN immutable resolved links");
            for(int i=0;i<3;i++)
                Verify(shown[i].link.Equals(pending.chain[i])&&shown[i].outcome==settled[i].outcome
                    &&shown[i].cause==settled[i].cause,"LAN matching live and completed links");
            Verify(shown[0].link.side==roomSeat&&shown[0].link.target==roomSeat
                &&shown[0].link.from==(roomSeat==0?1:3)&&shown[0].link.to==(roomSeat==0?4:0)
                &&shown[1].link.side==1-roomSeat&&shown[1].link.from==(roomSeat==0?4:0)
                &&shown[1].cause==3&&shown[2].link.from==-1&&shown[2].link.target==-1,"LAN ritual and hidden hand response");
            settled[0]=new ResolvedLink{link=new ChainLink{side=0,id=db.Id("AH-E1"),verb="attack",from=5,to=1,target=1},
                outcome="lost",cause=3};
            var lost=Project().resolution[0];
            Verify(lost.cause==3&&lost.link.from==(roomSeat==0?5:6)&&lost.link.to==(roomSeat==0?1:3)
                &&lost.link.target==1-roomSeat,"LAN lost target keeps public coordinates and nonadjacent cause");
            // Clean can lose the target that left its own slot to respond, even
            // though the third link subsequently negates that response.
            settled[0]=new ResolvedLink{link=new ChainLink{side=0,id=db.Id("CS17"),verb="cast",from=-1,to=3,target=1},
                outcome="lost",cause=2};
            settled[1].link.id=db.Id("TN15");settled[1].link.from=3;
            settled[2].link=new ChainLink{side=0,id=db.Id("CP20"),verb="trigger",from=0,to=-1,target=-1};
            var paid=Project().resolution;
            Verify(paid[0].cause==2&&paid[1].cause==3&&paid[0].link.to==paid[1].link.from
                &&paid[0].link.to==(roomSeat==0?3:1),"LAN lost target can point to a negated response");
            settled[0].cause=1;Reject("self-referential cause");
            settled[0].cause=4;Reject("out-of-range cause");
            settled[2].link=hand;
            settled[0]=new ResolvedLink{link=new ChainLink{side=0,id=db.Id("CS12"),verb="cast",from=-1,to=-1,target=-1},
                outcome="ended"};
            Verify(Project().resolution[0].link.to==-1,"LAN concealed discard");
            settled[0].link.to=2;settled[0].link.target=0;Reject("private discard index");
            settled[0].link.to=-1;settled[0].link.target=-1;
            settled[2].link.from=1;Reject("private hand response index");
            settled[2].link=hand;settled[0].outcome="unknown";Reject("unknown outcome");
        }
        void CheckRoomFrame(LanTransport.Event e,string digest)
        {
            if(scenario!="lan")return;
            if(e.resumed)lanResumed++;
            var b=e.packet.state;
            Verify(roomRound==e.round&&Board.rev==b.rev&&roomCheck.EndsWith(PublicPosition.Short(digest),StringComparison.Ordinal),
                "room comparison refers to the displayed frame");
            Verify(stage.FieldSkin(0)==(e.seat==0?e.homeSkin:e.awaySkin)&&
                stage.FieldSkin(1)==(e.seat==0?e.awaySkin:e.homeSkin),"LAN halves follow each seat, including on reconnect");
            Verify(companions[0]==(e.seat==0?e.homeFamiliar:e.awayFamiliar)&&
                companions[1]==(e.seat==0?e.awayFamiliar:e.homeFamiliar),"LAN companions follow each seat, including on reconnect");
            ConfirmSeat(0,e.seat==0?e.homeSkin:e.awaySkin,e.seat==0?e.homeFamiliar:e.awayFamiliar);
            ConfirmSeat(1,e.seat==0?e.awaySkin:e.homeSkin,e.seat==0?e.awayFamiliar:e.homeFamiliar);
            int owner=e.first^((b.turn-1)&1);
            Verify(b.turn>=1&&Board.turn==b.turn&&b.active==owner,"LAN opening seat alternates each turn");
            CheckTurnOwner(Board,owner==e.seat?0:1,b.actor==e.seat?0:1);
            bool localDecision=!b.Over&&b.actor==e.seat;
            Verify((Board.actions.Length>0)==localDecision&&human==(localDecision&&RoomInput),
                "LAN only the decision seat receives controls");
            if(RoomSurrender(b))
                Verify((b.resolution?.Length??0)==0&&(Board.resolution?.Length??0)==0,
                    "LAN surrender cannot replay the last resolved chain");
            if(b.resolution?.Length>0){
                Verify(Board.chain.Length==0&&Board.resolution?.Length==b.resolution.Length,
                    "LAN completed chain replaces the response window");
                for(int i=0;i<b.resolution.Length;i++){
                    var raw=b.resolution[i];var shown=Board.resolution[i];
                    Verify(shown.link.id==raw.link.id&&shown.link.side==(raw.link.side^roomSeat)
                        &&shown.link.target==(raw.link.target<0?-1:raw.link.target^roomSeat)
                        &&shown.outcome==raw.outcome&&shown.cause==raw.cause,"LAN completed chain keeps activation order");
                }
            }
            if(!b.Over){
                int links=Board.chain.Length;
                Verify(Board.actor==(links==0?Board.active:1-Board.chain[links-1].side),
                    "LAN priority belongs to the other side after a chain link");
                if(links>0&&localDecision)
                    Verify(Verb("pass")>=0&&(Verb("trigger")>=0||Verb("hand")>=0),"LAN legal response and pass");
            }
            string line=FormattableString.Invariant($"{e.round} {b.rev} {digest}");
            if(lanTrace.Count==0||lanTrace[lanTrace.Count-1]!=line){
                lanTrace.Add(line);
                if(e.round!=1)return;
                if(lanLastTurn>0&&b.turn==lanLastTurn+1)lanTurnChanges++;
                lanLastTurn=b.turn;
                if(localDecision&&Board.active==1)lanAwayReplies++;
            }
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
        IEnumerator CheckRoomAddresses()
        {
            // Use fixed snapshots so this also covers multiple adapters on an offline PC.
            var previous=addresses;
            string typed=manualIP;
            var wifi=new LanAddress("192.168.1.9","Wi-Fi",0);
            var cable=new LanAddress("10.1.2.3","Ethernet",0);
            try {
                manualIP="";
                ApplyRoomAddresses(new List<LanAddress>(),false);
                Verify(enterIP&&!CanHostHere&&LobbyMessage()==NoRoomNetwork,"first launch without a network");
                manualIP=" 172.16.0.1 ";
                Verify(CanHostHere&&LobbyMessage()==null,"manual address clears offline advice");
                manualIP="";
                ApplyRoomAddresses(new List<LanAddress>{wifi},true);
                Verify(!enterIP&&CanHostHere&&Address==wifi.IP&&LobbyMessage()==null,"Wi-Fi after refresh");
                ApplyRoomAddresses(new List<LanAddress>{wifi,cable},false);
                Verify(!enterIP&&localAddress==0&&Address==wifi.IP,"default adapter");
                localAddress=1;
                ApplyRoomAddresses(new List<LanAddress>{wifi,cable},true);
                Verify(!enterIP&&Address==cable.IP&&roomProblem==null,"preserve second adapter");
                ApplyRoomAddresses(new List<LanAddress>{cable,wifi},true,keepTyped:false);
                Verify(localAddress==0&&Address==cable.IP&&roomProblem==null,"find reordered adapter on return");
                ApplyRoomAddresses(new List<LanAddress>{wifi,cable},true,keepTyped:false);
                Verify(localAddress==1&&Address==cable.IP,"do not revert to first adapter after wardrobe");
                ApplyRoomAddresses(new List<LanAddress>{wifi},true);
                Verify(!enterIP&&Address==wifi.IP&&LobbyMessage()==MissingRoomAddress,"missing adapter warning");
                yield return Drawn;
                yield return Press("Vào phòng");
                Verify(!roomHost&&LobbyMessage()==null,"host warning stays off the join tab");
                // The guest returns to the lobby after the cable was unplugged.
                ApplyRoomAddresses(new List<LanAddress>{cable,wifi},false);
                ApplyRoomAddresses(new List<LanAddress>{wifi},true,keepTyped:false);
                Verify(!roomHost&&Address==wifi.IP&&LobbyMessage()==null,"guest returns on Wi-Fi");
                roomProblem=LanAddress.Explain("connect");
                Verify(LobbyMessage()==roomProblem,"guest sees the connection error");
                yield return Press("Tạo phòng");
                Verify(roomHost&&LobbyMessage()==MissingRoomAddress,"host sees the new adapter before creating");
                manualIP="";
                ApplyRoomAddresses(new List<LanAddress>(),true);
                Verify(enterIP&&Address==""&&!CanHostHere&&LobbyMessage()==NoRoomNetwork,"no adapters");
                manualIP=" 172.16.0.1 ";
                ApplyRoomAddresses(new List<LanAddress>{wifi},true);
                Verify(enterIP&&Address=="172.16.0.1"&&LobbyMessage()==null,"manual address survives refresh");
                ApplyRoomAddresses(new List<LanAddress>{wifi},true,keepTyped:false);
                Verify(!enterIP&&Address==wifi.IP&&manualIP==""&&LobbyMessage()==MissingRoomAddress,"forget a stale typed address");
                var vm=new LanAddress("172.20.0.1","vEthernet (Default Switch)",110,true);
                Verify(LanAddress.IsVirtual(vm.Label,"")&&LanAddress.IsVirtual("LAN","VirtualBox Adapter")&&
                    !LanAddress.IsVirtual(wifi.Label,"Wireless")&&LanAddress.Compare(wifi,vm)<0,
                    "physical link first even when only virtual link has gateway");
                ApplyRoomAddresses(new List<LanAddress>{vm},false);
                yield return Drawn;
                Verify(LobbyMessage()==VirtualRoomNetwork&&CanHostHere&&controls.Exists(c=>c.label=="TẠO PHÒNG LAN"),
                    "warn without blocking virtual LAN");
                Snap("virtual-link");
                ApplyRoomAddresses(new List<LanAddress>{wifi,vm},true);
                roomProblem=LanAddress.Explain("bind");
                yield return Drawn;
                yield return Press("Trước",1);
                Verify(Address==wifi.IP&&LobbyMessage()==null,"adapter change clears old error");
                yield return Press("Sau",1);
                Verify(Address==vm.IP&&LobbyMessage()==VirtualRoomNetwork,"virtual warning follows selection");
            }finally{
                manualIP=typed;ApplyRoomAddresses(previous,false);
            }
        }
        IEnumerator CheckRoomPaste()
        {
            // Exercise the real button without reading or writing the player's clipboard.
            const string sample="127.0.0.1:41234/";
            string valid=sample+new string('A',52);
            // Only paste dummy invites. A local IP gives advice but must never
            // disable joining. No test here presses Join on a valid address.
            var previous=addresses;
            try {
                var wifi=new LanAddress("192.168.1.9","Wi-Fi",0);
                ApplyRoomAddresses(new List<LanAddress>{new LanAddress("10.1.2.3","Ethernet",0),wifi},false);
                auditRoomClipboard=valid.Replace("127.0.0.1",wifi.IP);
                yield return Press("Dán lời mời");
                Verify(InvitePointsHere()&&inviteField==auditRoomClipboard&&roomProblem==null&&
                    controls.Exists(c=>c.label=="VÀO PHÒNG"),"local invite warns without blocking");
                Verify(!InviteVisible&&invitePreview.Contains(wifi.IP)&&invitePreview.Contains("52/52")&&
                    !invitePreview.Contains("AAAA"),"preview exposes only address, port and length");
                yield return Drawn; Snap("own-invite");
                yield return Press("Hiện và sửa");
                Verify(InviteVisible&&inviteField==auditRoomClipboard,"explicit invitation edit");
                // Simulate a failure while the text editor still owns focus.
                roomProblem=LanAddress.Explain("connect");
                Verify(!InviteVisible,"fail closed before the next repaint");
                yield return Drawn;
                Verify(!editInvite&&inviteField==auditRoomClipboard&&roomProblem==LanAddress.Explain("connect")&&
                    controls.Exists(c=>c.label=="Hiện và sửa"),
                    "connection error hides the code and preserves it for correction");
                Snap("join-error");
                yield return Press("Hiện và sửa");
                auditRoomClipboard=valid.Replace("127.0.0.1","192.168.1.90");
                yield return Press("Dán lời mời");
                Verify(!InvitePointsHere()&&!InviteVisible&&inviteField==auditRoomClipboard&&
                    roomProblem==null&&controls.Exists(c=>c.label=="VÀO PHÒNG"),
                    "pasting a new host during editing hides the new code");
                yield return Press("Xóa");
                Verify(!InvitePointsHere(),"clear local address advice");
            }finally{
                auditRoomClipboard=null;ApplyRoomAddresses(previous,false);
            }
            foreach(string other in new[]{null,"  ",valid.Replace("/",""),valid.Replace(":",""),
                                          sample+new string('B',161),"https://example.invalid/private"}){
                auditRoomClipboard=" "+valid+"\r\n";
                yield return Press("Dán lời mời");
                Verify(inviteField==valid&&InvitePointsHere()&&roomProblem==null&&controls.Exists(c=>c.label=="VÀO PHÒNG"),"paste complete invitation");
                auditRoomClipboard=other;
                yield return Press("Dán lời mời");
                Verify(lan==null&&inviteField==""&&!string.IsNullOrEmpty(roomProblem)&&
                    !controls.Exists(c=>c.label=="VÀO PHÒNG"),"failed paste retires previous invitation");
            }
            string partial=sample+new string('A',51);
            auditRoomClipboard=partial;
            yield return Press("Dán lời mời");
            auditRoomClipboard=null;
            Verify(!InviteVisible&&invitePreview.Contains("51/52")&&!invitePreview.Contains("AAAA")&&
                roomProblem==LanAddress.InviteError(partial),
                "incomplete paste stays hidden");
            yield return Press("Hiện và sửa");
            yield return Press("VÀO PHÒNG");
            Verify(lan==null&&!InviteVisible&&inviteField==partial&&roomProblem.Contains("51/52"),"retain incomplete invitation");
            Verify(LanAddress.InviteError(partial+"i")==null&&LanAddress.InviteError(partial+"U")!=null,
                "invitation alphabet");
            yield return Press("Hiện và sửa");
            Verify(InviteVisible&&roomProblem==null&&inviteField==partial,"edit after a rejected join");
            inviteField+="i";
            yield return Press("Ẩn mã");
            Verify(!InviteVisible&&inviteField==partial+"i"&&invitePreview.Contains("52/52")&&
                roomProblem==null&&controls.Exists(c=>c.label=="VÀO PHÒNG"),"hide corrected code");
            yield return Press("Xóa");
            Verify(inviteField==""&&invitePreview==null&&roomProblem==null,"clear invitation");
            yield return Press("Nhập tay");
            Verify(InviteVisible,"open a blank editor");
            inviteField=partial+"U";
            yield return Press("Ẩn mã");
            Verify(!InviteVisible&&lan==null&&roomProblem.Contains("13")&&!roomProblem.Contains("AAAA")&&
                !invitePreview.Contains("AAAA")&&!invitePreview.Contains("52/52"),"manual error before connecting");
            yield return Press("Hiện và sửa");
            inviteField=partial;
            yield return HitPoint(G.R(48,41,52,50).center,"hide invite with header back");
            Verify(page==Place.Rooms&&!InviteVisible&&inviteField==partial&&roomProblem==LanAddress.InviteError(partial),
                "header back keeps incomplete text and shows the same error as Paste");
            yield return Press("Hiện và sửa");
            inviteField=valid.Replace("41234","99999");
            OnApplicationFocus(false);
            yield return Drawn;
            Verify(!InviteVisible&&roomProblem.Contains("cổng")&&!invitePreview.Contains("99999")&&
                !invitePreview.Contains("AAAA"),"focus loss hides invalid port and invitation");
            yield return Press("Hiện và sửa");
            inviteField=valid;
            yield return Press("Ẩn mã");
            Verify(roomProblem==null&&invitePreview.Contains("52/52")&&!invitePreview.Contains("AAAA"),
                "manual correction clears the old error");
            yield return Press("Xóa");
            yield return Press("Nhập tay");
            yield return Press("Ẩn mã");
            Verify(!InviteVisible&&roomProblem==null&&!controls.Exists(c=>c.label=="VÀO PHÒNG"),"empty editor stays clear");
        }
        // Exercise disposable host rooms before giving the guest a real code.
        // Only the audit clipboard is used, including when the room closes.
        IEnumerator CheckInvitationLifetime()
        {
            string prior=roomInvite;
            string previous=toast;float until=toastEnd;bool wasArena=arenaNotice;
            const string notice="Thông báo khác vẫn đang hiển thị.";
            try {
                Tell(notice,30);
                yield return Press("SAO CHÉP LỜI MỜI");
                Verify(HasInviteFeedback&&inviteCopied&&auditRoomClipboard==prior&&HasToast&&toast==notice,
                    "copy coexists with the current notice");
                Snap("copy-with-notice");
                yield return Press("Hủy chờ");
                Verify(!RoomLocked&&roomInvite==null&&!HasInviteFeedback&&copyFeedbackUntil==0&&
                    auditRoomClipboard==prior&&HasToast&&toast==notice,"cancel retires only invitation feedback");
                yield return Press("Vào phòng");
                Verify(!roomHost&&!HasInviteFeedback&&auditRoomClipboard==prior,"guest tab after cancelling");
                yield return Press("Tạo phòng");
                yield return Press("TẠO PHÒNG LAN");
                yield return NetworkWait(()=>roomInvite!=null,"reopen host");
                Verify(roomInvite!=prior&&!HasInviteFeedback&&auditRoomClipboard==prior&&HasToast&&toast==notice,
                    "new invitation cannot inherit a copy confirmation");
            }finally{toast=previous;toastEnd=until;arenaNotice=wasArena;}

            yield return Press("SAO CHÉP LỜI MỜI");
            string expired=roomInvite;
            Back();
            Verify(overlay==Overlay.LeaveRoom&&!ReadyToQuit()&&overlay==Overlay.ConfirmQuit,"quit over leave prompt");
            yield return Drawn;
            const string timeout="Đã hết thời gian chờ. Hãy tạo phòng mới hoặc xin lời mời mới.";
            RoomFailed(timeout);
            yield return Drawn;
            Verify(!RoomLocked&&overlay==Overlay.ConfirmQuit&&!HasInviteFeedback&&auditRoomClipboard==expired,
                "timeout during quit leaves the clipboard alone");
            yield return Press("Quay lại");
            Verify(page==Place.Rooms&&overlay==Overlay.None&&returnTo==Overlay.None&&!interruptQuit&&
                LobbyMessage()==timeout&&controls.Exists(c=>c.label=="TẠO PHÒNG LAN"),
                "cancel quit reveals the timeout instead of a stale leave prompt");
            Snap("timeout-after-quit");
            yield return Press("TẠO PHÒNG LAN");
            yield return NetworkWait(()=>roomInvite!=null,"reopen after timeout");
            Verify(roomInvite!=expired&&!HasInviteFeedback&&roomProblem==null&&auditRoomClipboard==expired,
                "fresh host after timeout");
            auditRoomClipboard=null;
        }
        // Hold only the Unity inbox. Simulate the recovery notification before
        // the real first state, then deliver that state during the leave prompt.
        IEnumerator CheckFirstRoomRecovery()
        {
            var link=lan;
            int deck=roomDeck;
            Verify(link!=null&&!NetworkMatch&&frames.Count==0&&controls.Exists(c=>c.label=="Hủy chờ"),
                "ordinary join can still be cancelled");
            BeginRoomRecovery(45000,45);
            yield return Drawn;
            Verify(RoomStarting&&!InviteVisible&&inviteField==""&&invitePreview==null&&
                !controls.Exists(c=>c.label=="Hủy chờ")&&controls.Exists(c=>c.label=="Rời phòng"),
                "a pending ticket cannot be discarded with one click");
            Snap("rejoin-first");
            yield return Press("Rời phòng");
            Verify(overlay==Overlay.LeaveRoom&&RoomNotice().Contains("NỐI LẠI"),"countdown stays on leave prompt");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.None&&recovering&&lan==link&&roomDeck==deck,"cancel leaving before first board");
            Back();yield return Drawn;
            Verify(overlay==Overlay.LeaveRoom&&lan==link,"Escape asks before abandoning recovery");
            Back();yield return Drawn;
            Verify(overlay==Overlay.None&&RoomStarting&&recovering&&lan==link,"second Escape continues recovery");
            yield return Press("Trước",0);
            Verify(overlay==Overlay.LeaveRoom&&lan==link,"header back also asks before leaving");
            holdRoomInbox=false;
            yield return NetworkWait(()=>frames.Count>0,"first board received under prompt");
            Verify(!recovering&&RoomStarting&&lan==link&&!NetworkMatch&&overlay==Overlay.LeaveRoom&&
                !string.IsNullOrEmpty(RoomNotice()),"first board waits for the user's decision");
            yield return Press("Quay lại");
            Verify(lan==link&&roomDeck==deck,"first board retained after returning");
        }
        // The guest leaves the menu open while the host plays. Drop the
        // connection with real outstanding frames. On resume those public cues
        // must reach the journal exactly once, before control returns.
        IEnumerator PendingRoomActions(bool host,string root)
        {
            if(dealing)EndDeal();
            if(stage.Busy)stage.CancelScene();
            string waiting=Path.Combine(root,"guest","menu.waiting");
            string sent=Path.Combine(root,"moves.sent-");
            string finished=Path.Combine(root,"guest","menu.checked");
            if(host){
                yield return NetworkWait(()=>File.Exists(waiting),"guest menu open");
                for(int i=0;i<2&&canPlay;i++){
                    int rev=Board.rev;
                    Do(packet.hint);lanCommands++;
                    Verify(orderSent&&!canPlay&&PhaseWait==ConfirmingMove,"no false turn change after sending");
                    if(i==0){
                        holdRoomInbox=true;
                        try{yield return Drawn;Snap("pending-move");}
                        finally{holdRoomInbox=false;}
                    }
                    yield return NetworkWait(()=>Board.rev==rev+1,"host move accepted");
                    if(stage.Busy)stage.CancelScene();
                }
                Verify(Board.rev>0,"at least one queued action");
                File.WriteAllText(sent+Board.rev,"ok");
                yield return NetworkWait(()=>File.Exists(finished),"reconnect journal checked");
                yield break;
            }
            yield return ConfirmCosmeticOnly(false);
            string beforeMenu=roomDigest;
            Pop(Overlay.Pause);
            yield return Drawn;Snap("position-code");
            File.WriteAllText(waiting,"ok");
            yield return NetworkWait(()=>File.Exists(sent+1)||File.Exists(sent+2),"host submitted two moves");
            int count=File.Exists(sent+2)?2:1;
            yield return NetworkWait(()=>frames.Count>=count,"receive before disconnect");
            Verify(Board.rev==0&&frames.Count==count,"menu keeps old board");
            var expected=history.ConvertAll(e=>(e.label,e.resolution));
            foreach(var e in frames){
                var position=RoomPerspective.ForTable(e.packet,roomSeat).state;
                foreach(var cue in position.cues){
                    var label=cue.text;
                    if(string.IsNullOrWhiteSpace(label))
                        label=cue.kind=="attack"?db.Name(cue.id)+" tấn công":cue.id>=0?db.Name(cue.id):null;
                    if(!string.IsNullOrEmpty(label))expected.Add((label,null));
                }
                if(position.resolution?.Length>0)
                    expected.Add((position.resolution.Length>1?"Đã giải chuỗi":"Đã xử lý 1 mắt xích",position.resolution));
            }
            Verify(lan.SimulateDrop(),"disconnect queued moves");
            yield return NetworkWait(()=>catchUpFrames==count,"resume before leaving menu");
            Verify(!RoomInput&&frames.Count==count+1&&Board.rev==0&&roomDigest==beforeMenu,"preserve outstanding snapshots");
            Snap("queued-position");
            yield return Press("TRỞ LẠI BÀN");
            yield return NetworkWait(()=>frames.Count==0&&lanResumed>0,"replay queued moves");
            Verify(Board.rev==count&&history.Count==expected.Count&&roomDigest!=beforeMenu,"keep full journal");
            Pop(Overlay.Pause);yield return Drawn;Snap("resumed-position");ClosePopup();
            for(int i=0;i<expected.Count;i++){
                var entry=history[i];var links=expected[i].resolution;
                Verify(entry.label==expected[i].label,"one copy of each public cue");
                if(links==null){
                    Verify(entry.resolution==null&&(entry.side==LinkEvent||entry.side==TieEvent||(uint)entry.side<2),"public cue owner");
                    continue;
                }
                Verify(entry.side==ChainEvent&&entry.resolution?.Length==links.Length,"one copy of each settled chain");
                for(int j=0;j<links.Length;j++)
                    Verify(entry.resolution[j].Equals(links[j]),"reconnected chain retains all public links");
            }
            Debug.Log("LAN journal • kept "+count+" actions • "+history.Count+" labels");
            if(!Board.Over){
                Pop(Overlay.Log);yield return Drawn;Snap("resumed-journal");ClosePopup();
            }
            File.WriteAllText(finished,"ok");
        }
        IEnumerator CheckRoomReturn(int skin,int companion)
        {
            int initial=roomDeck,stock=profile.home;
            bool prefer=profile.preferVerified;
            int other=stock/6*6;
            if(other==stock)other++;
            Verify(roomHost&&roomFirst==2&&LastRoomDeck(false)==stock,"first visit follows profile");
            yield return Press(StockLabel);
            yield return Press("Chọn "+db.decks[other].name);
            yield return Press("Người kia");
            yield return Press("Vào phòng");
            yield return Press("Nhập tay");
            manualIP="10.1.2.3";inviteField="127.0.0.1:41234/";
            Back();yield return Drawn;
            Verify(page==Place.Rooms&&!editInvite&&inviteField.Length>0&&roomProblem.Contains("0/52"),
                "first Escape closes the editor and keeps incomplete text");
            Back();yield return Drawn;
            Verify(page==Place.Home&&inviteField==""&&invitePreview==null&&roomProblem==null,
                "second Escape returns home and forgets the invite");
            yield return Press("Linh thú");
            if(companion>=4)yield return Press("Bộ sân");
            yield return Press(DuelStage.Names[companion]);
            yield return Press("CHỌN "+DuelStage.Names[companion].ToUpperInvariant());
            Verify(profile.familiar==companion&&profile.skin==0,"a companion leaves the selected half intact");
            yield return Press(FieldName(skin));
            Back();yield return Drawn;
            yield return Press("ĐẤU VỚI BẠN");
            Verify(!roomHost&&roomFirst==1&&roomDeck==other&&networkPage==other/6,"guest, opener and LAN deck retained");
            Verify(profile.familiar==companion&&profile.skin==skin&&manualIP==""&&inviteField=="","independent choices and fresh address after wardrobe");
            Verify(profile.home==stock&&profile.preferVerified==prefer,"offline choices untouched");
            Snap("room-appearance");
            yield return Press("Tạo phòng");
            Verify(roomFirst==1,"host still knows who starts");
            yield return Press("Ngẫu nhiên");
            yield return Press(FullArtLabel);
            Verify(roomDeck==initial,"independent full-art pick");
            yield return Press(StockLabel);
            Verify(roomDeck==other,"remember manual stock pick");
            yield return Press("Chọn "+db.decks[stock].name);
            yield return Press(FullArtLabel);
            toastEnd=0;
            int normal=db.PlayIndex("meo"),full=db.PlayIndex("verified-meo");
            Verify(db.PlayDeck(normal).name==db.PlayDeck(full).name,"ambiguous display name");
            string host=RoomDeckLabels(true,normal,full),guest=RoomDeckLabels(false,normal,full);
            Verify(host.Contains("Bạn  ·  Bộ mẫu")&&host.Contains("Đối thủ  ·  Đủ ảnh")&&
                guest.Contains("Bạn  ·  Đủ ảnh")&&guest.Contains("Đối thủ  ·  Bộ mẫu"),"deck labels follow seats");
        }
        IEnumerator CheckRematchPicker()
        {
            string labels=roomDeckLabels;
            int before=roomDeck;
            bool full=db.IsCurated(before);
            int first=full?db.decks.Length:0,last=full?db.PlayCount-1:db.decks.Length-1;
            int other=LastRoomDeck(!full);
            yield return Press("Trước");
            Verify(roomDeck==(before==first?last:before-1),"previous stays inside the group");
            yield return Press("Sau");
            Verify(roomDeck==before,"return to original deck");
            yield return Press("Sau");
            int next=before==last?first:before+1;
            Verify(roomDeck==next&&LastRoomDeck(full)==next,"next stays inside the group");
            Snap("next-in-group");
            yield return Press("Sang "+(full?StockLabel:FullArtLabel));
            Verify(roomDeck==other&&db.IsCurated(roomDeck)!=full,"explicit group change");
            Snap("switch-group");
            yield return Press("Sang "+(full?FullArtLabel:StockLabel));
            Verify(roomDeck==next&&roomDeckLabels==labels,"remember each group independently of current match");
        }
        void CheckFirstRoomHistory()
        {
            // Model the first snapshot after a lost rematch opening, without touching the wire or current board.
            var first=new Board{rev=3,winner=-2,cues=new[]{new Cue{side=1,text="Nước mới nhất"}}};
            BeginHistory(first);
            Verify(history.Count==2&&history[0].side==LinkEvent&&history[0].label.Contains("thiếu 2 nước")&&
                history[1].label=="Nước mới nhất"&&history[1].side==1,"opening gap precedes latest cue");
            first.rev=1;BeginHistory(first);
            Verify(history.Count==1&&history[0].side==1,"first decision has no gap");
            first.rev=3;first.winner=0;first.reason="Đầu hàng";first.cues=Array.Empty<Cue>();
            BeginHistory(first);
            Verify(history.Count==2&&history[0].side==LinkEvent&&history[0].label.Contains("thiếu 3 nước")&&
                history[1].label=="Xin thua ván này."&&history[1].side==1,"surrender carries no previous decision");
            BeginHistory(Board);
        }
        void CheckInterruptedOrders()
        {
            Verify(RejoinAdvice((RoomOrder.Play,1,3),1,3,false,false)==ChooseAgain,"reselect missing command");
            Verify(RejoinAdvice((RoomOrder.Play,1,3),1,4,false,false)==CheckMoves,"inspect accepted command");
            Verify(RejoinAdvice((RoomOrder.Play,1,3),1,3,true,false)==null,"surrender wins race with play");
            Verify(RejoinAdvice((RoomOrder.Surrender,1,3),1,4,false,false)==ConcedeAgain,"surrender not sent");
            Verify(RejoinAdvice((RoomOrder.Rematch,1,46),1,46,true,false)==VoteAgain,"repeat missing vote");
            Verify(RejoinAdvice((RoomOrder.Rematch,1,46),1,46,true,true)==null,"do not repeat a vote");
            Verify(RejoinAdvice((RoomOrder.Rematch,1,46),2,0,false,false)==null,"new match clears hint");
        }
        IEnumerator NetworkTest()
        {
            string role=Option("-duelRole");
            bool host=role=="host",external=role=="external";
            Verify(host||external||role=="guest","room role");
            string root=role=="guest"?Path.GetDirectoryName(audit):audit;
            string note=external?Option("-duelLink"):Path.Combine(root,"room.once");
            profile.home=db.Preset(host?"meo":"ai-hoi");profile.away=db.Preset("meo");
            // Deliberately cross the orbit and reef companions. Each player chooses both
            // from the wardrobe before joining. Keep the Linux example on its original IDs.
            int ownSkin=external?1:host?3:2,otherSkin=external?1:host?2:3;
            int ownPet=external?3:host?6:7,otherPet=external?2:host?7:6;
            bool ExpectedStyles()=>stage.FieldSkin(0)==ownSkin&&stage.FieldSkin(1)==otherSkin&&
                companions[0]==ownPet&&companions[1]==otherPet;
            profile.skin=profile.familiar=0;
            profile.shortEffects=true;profile.reduced=true;
            // A real local game and its replay must survive hosting and joining.
            seedForTest=3419;StartGame(-1,true);EndDeal();Hint();Do(picked);Home();
            var file=Journal.PathOf("table");
            string saved=File.ReadAllText(file),live=Engine.Save();
            yield return Drawn;
            yield return Press("ĐẤU VỚI BẠN");
            Verify(page==Place.Rooms,"room entry");
            Verify(LanTransport.VersionLabel?.Length==8&&roomInstallError==null,"matching local core and LAN");
            yield return CheckRoomAddresses();
            var local=addresses;
            var typed=manualIP;
            manualIP="";
            ApplyRoomAddresses(new List<LanAddress>(),false);
            yield return Drawn;Snap("no-wifi");
            // Capture the normal first visit with synthetic addresses only.
            ApplyRoomAddresses(new List<LanAddress>{
                new LanAddress("192.168.1.9","Wi-Fi",0),new LanAddress("10.1.2.3","Ethernet",0)},false);
            yield return Drawn;
            CheckInterruptedOrders();
            Verify(db.IsCurated(roomDeck)&&roomDeck==db.decks.Length+pickHome&&networkPage==0,"reviewed first network match");
            Snap("first-lobby");
            manualIP=typed;ApplyRoomAddresses(local,false);
            yield return CheckRoomReturn(ownSkin,ownPet);
            bool full=Option("-duelPicks")=="verified";
            if(!full)yield return Press(StockLabel);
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
                yield return CheckInvitationLifetime();
                Verify(roomCode!=null&&!showCode&&roomPort>=1024,"one-time credential");
                Verify(InvitationSeconds>500&&InvitationSeconds<=600,"native invitation timer");
                Snap("waiting");
                Verify(!TryCopyInvite("demo",v=>{},()=>"old")&&
                    !TryCopyInvite("demo",v=>throw new IOException(),()=>"unused")&&
                    !TryCopyInvite("demo",v=>{},()=>throw new IOException()),"copy failures");
                yield return Press("Hiện mã");
                Verify(showCode,"show code");
                Back();yield return Drawn;
                Verify(!showCode&&overlay==Overlay.None&&roomInvite!=null,"first Escape hides host code");
                Back();yield return Drawn;
                Verify(overlay==Overlay.LeaveRoom,"second Escape asks before closing the host");
                Verify(!ReadyToQuit()&&overlay==Overlay.ConfirmQuit,"quit while waiting for a guest");
                yield return Drawn;
                yield return Press("Quay lại");
                Verify(overlay==Overlay.LeaveRoom&&ActiveInvitation,"cancel quit restores a live leave prompt");
                yield return Press("Quay lại");
                Verify(!showCode&&overlay==Overlay.None&&roomInvite!=null,"returning to lobby keeps code hidden");
                yield return Press("Hiện mã");
                OnApplicationFocus(false);
                Verify(!showCode,"hide code on focus loss");
                yield return Drawn;
                yield return Press("Hiện mã");
                yield return Press("SAO CHÉP LỜI MỜI");
                Verify(!showCode&&auditRoomClipboard==roomInvite,"copy and hide");
                Verify(HasInviteFeedback&&inviteCopied&&!HasToast&&ToastTop>818&&ToastTop+53<900,
                    "copy feedback stays below the lobby and version");
                Snap("copy-confirmation");
                double original=invitationUntil;
                invitationUntil=Time.realtimeSinceStartupAsDouble+37;
                yield return Drawn;
                Verify(InvitationSeconds>0&&InvitationSeconds<=37&&controls.Exists(c=>c.label=="SAO CHÉP LỜI MỜI"),"final minute");
                Snap("last-minute");
                invitationUntil=Time.realtimeSinceStartupAsDouble-.1;
                yield return Drawn;
                Verify(InvitationSeconds==0&&!HasInviteFeedback&&auditRoomClipboard==roomInvite&&
                    !controls.Exists(c=>c.label=="SAO CHÉP LỜI MỜI"||c.label=="Hiện mã"),"expired credentials");
                Snap("expired");
                invitationUntil=original;yield return Drawn;
                yield return Press("SAO CHÉP LỜI MỜI");
                sentInvite=roomInvite;
                var link=lan;
                Back();
                Verify(overlay==Overlay.LeaveRoom&&!ReadyToQuit()&&overlay==Overlay.ConfirmQuit,"quit before guest arrives");
                yield return Drawn;
                using(var stream=new FileStream(note,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.WriteLine(roomInvite);
                yield return NetworkWait(()=>frames.Count>0,"guest arrived during quit");
                Verify(lan==link&&RoomStarting&&!NetworkMatch&&overlay==Overlay.ConfirmQuit&&
                    roomInvite==null&&!HasInviteFeedback&&copyFeedbackUntil==0&&auditRoomClipboard==sentInvite,
                    "first state retires the invitation while both prompts are open");
                auditRoomClipboard=null;
                yield return Press("Quay lại");
                Verify(overlay==Overlay.LeaveRoom&&lan==link&&RoomStarting&&!NetworkMatch&&frames.Count>0,
                    "return to the active room with the first board still queued");
                yield return Press("Quay lại");
            }else{
                yield return Press("Vào phòng");Snap("join");
                yield return CheckRoomPaste();
                yield return NetworkWait(()=>File.Exists(note)&&new FileInfo(note).Length>=60,"receive invite",90);
                inviteField=ReadInvite(note);
                yield return Drawn;
                holdRoomInbox=!external;
                try {
                    yield return Press("VÀO PHÒNG");
                    if(!external)yield return CheckFirstRoomRecovery();
                }finally{holdRoomInbox=false;}
            }
            yield return NetworkWait(()=>NetworkMatch,"seats");
            CheckRoomResolution();
            if(!host&&!external)Verify(!recovering&&!RoomInterrupted,"first state clears join retry");
            if(host&&File.Exists(note)&&ReadInvite(note)==sentInvite)File.Delete(note);
            Verify(page==Place.Arena&&roomRound==1&&roomSeat==(host?0:1),"role");
            Verify(inviteField==""&&roomCode==null&&roomInvite==null,"clear used invitation");
            Verify(ExpectedStyles(),"both fields and independently selected companions");
            if(!external)Verify(match.first==(host?0:1),"initial order");
            Verify(openedWith==roomDeck,"accepted deck choice");
            Snap("dealt");
            if(!external&&!Board.Over){
                CheckFirstRoomHistory();
                Pop(Overlay.Pause);yield return Drawn;
                yield return Press("Xem bộ của bạn");
                Verify(overlay==Overlay.Roster&&roster==db.PlayDeck(openedWith)&&members.Count>0,"local starting list for this seat");
                Snap("room-starting-list");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Pause,"return from starting list to room");
                yield return Press("TRỞ LẠI BÀN");
                OpenStatus();yield return Drawn;
                Verify(overlay==Overlay.Status&&statusUnits.Count==0&&activeRules.Count==0,"empty opening on own side");
                yield return Press("ĐỐI THỦ");
                Verify(statusSeat==1&&statusUnits.Count==0&&activeRules.Count==0,"no private information in field effects");
                yield return Press("Về bàn đấu");
                yield return PendingRoomActions(host,root);
            }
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
                        bool missing=!host&&!external;
                        int before=Board.rev;
                        if(missing){
                            // A cable pull in place of the submitted command models
                            // a transport that accepted the request but lost delivery.
                            Verify(MarkSent(lan.SimulateDrop(),RoomOrder.Play),"interrupt play");
                            sentMove=Board.actions[packet.hint];GUIReset();
                            Verify(orderSent&&!canPlay,"pending before cable pull");
                        }else Verify(lan.SimulateDrop(),"disconnect");
                        Pop(Overlay.Pause);
                        yield return NetworkWait(()=>recovering||frames.Count!=0,"connection status in menu");
                        Verify(overlay==Overlay.Pause&&!RoomInput,"disabled while interrupted");
                        if(recovering){
                            Verify(RejoinSeconds>0&&RejoinSeconds<=45,"real reconnect countdown");
                            Snap("reconnecting");
                        }
                        ClosePopup();
                        yield return NetworkWait(()=>lanResumed>previous,"resume");
                        Verify(ExpectedStyles(),"resume keeps both fields and companions");
                        if(missing){
                            Verify(Board.rev==before&&sentMove==null&&!orderSent&&interrupted.order==RoomOrder.None&&
                                history[history.Count-1].label==ChooseAgain&&history[history.Count-1].side==LinkEvent&&
                                toast==ChooseAgain,"unconfirmed move can be reselected but never replayed");
                            yield return Drawn;Snap("move-not-received");
                        }
                    }else{
                        int move=packet.hint;
                        Verify(move>=0&&move<Board.actions.Length,"legal choice");
                        if(!photo&&Board.rev>10){photo=true;Snap("mid");}
                        Do(move);
                        Verify(orderSent&&!canPlay&&PhaseWait==ConfirmingMove,"block repeated submission");
                        Do(move);
                        lanCommands++;
                    }
                }
                yield return Drawn;
            }
            Verify(Board.Over&&Board.winner>=-1,"terminal position");
            if(Board.turn<3)CheckShortRoomTurns();
            else Verify(lanTurnChanges>=2,"LAN observed at least two changes of turn");
            Debug.Log("LAN round 1 • seat "+roomSeat+" • live turn changes "+lanTurnChanges+
                " • replies on rival turn "+lanAwayReplies+(Board.turn<3?" • short game projection checked":""));
            if(host){
                yield return NetworkWait(()=>!ReceiptMissing,"guest read round one");
                Verify(roomReceipt==(roomRound,Board.rev,Board.winner),"natural result confirmed");
            }else Verify(roomReceipt.round==0,"only the host gets a result receipt");
            if(drop)Verify(lanResumed>=1,"recovered");
            Verify(saved==File.ReadAllText(file)&&live==Engine.Save(),"separate table");
            Snap("result");
            Debug.Log("LAN round 1 • seat "+roomSeat+" • moves "+Board.rev+" • result "+Board.winner+" • resumes "+lanResumed);
            if(!external){
                yield return CheckRematchPicker();
                // In the stock run the guest explicitly picks a different group.
                // In the curated run both seats stay with reviewed artwork.
                if(!full&&!host)yield return Press("Sang "+FullArtLabel);
                int nextPick=roomDeck;
                Verify(StartingList==db.PlayDeck(openedWith),"changing a vote keeps the finished round deck");
                Verify(db.IsCurated(nextPick)==(full||!host),"rematch group before voting");
                // Host votes first. The guest votes without reading that vote,
                // then receives the opponent's ready frame ahead of its own.
                string guestWaiting=Path.Combine(root,"guest","vote.waiting");
                string hostVoted=Path.Combine(root,"vote.sent");
                if(host){
                    yield return NetworkWait(()=>File.Exists(guestWaiting),"guest preparing vote");
                    yield return Press("TÁI ĐẤU");
                    yield return NetworkWait(()=>myReady,"host vote");
                    Verify(!CanPickAgain&&!controls.Exists(c=>c.label=="Sau"||c.label=="Trước"||
                        c.label=="Sang "+FullArtLabel||c.label=="Sang "+StockLabel),"lock both pickers after voting");
                    File.WriteAllText(hostVoted,"ok");
                }else{
                    holdRoomInbox=true;
                    try {
                        File.WriteAllText(guestWaiting,"ok");
                        yield return NetworkWait(()=>File.Exists(hostVoted),"opponent voted");
                        yield return Press("TÁI ĐẤU");
                        Verify(orderSent&&!CanPickAgain,"freeze the submitted deck");
                    }finally{holdRoomInbox=false;}
                    yield return NetworkWait(()=>theirReady||roomRound==2,"opponent vote arrived");
                    Verify(roomRound==1&&!myReady&&theirReady&&orderSent&&!CanPickAgain,"do not acknowledge the wrong vote");
                }
                yield return NetworkWait(()=>roomRound==2,"rematch");
                if(dealing)EndDeal();
                Verify(match.first==(host?1:0)&&Board.rev==0&&roomDeck==nextPick,"swap and use submitted deck");
                Verify(StartingList==db.PlayDeck(nextPick),"starting list follows the new round");
                Verify(!orderSent&&!ResultKnown&&!ReceiptMissing,"clear previous outcome");
                Verify(ExpectedStyles(),"rematch keeps both fields and companions");
                yield return NetworkWait(()=>!dealing&&!stage.Busy,"ready after deal");
                Snap("again");
                int hostDeck=db.PlayIndex(full?"verified-meo":"sinh-vien");
                int guestDeck=db.PlayIndex(full?"verified-phong-an":"verified-meo");
                Verify(roomDeckLabels==RoomDeckLabels(host,hostDeck,guestDeck),"rematch labels follow accepted decks");
                string guestPaused=Path.Combine(root,"guest","surrender.waiting");
                string releaseGuest=Path.Combine(root,"result.release");
                if(host){
                    yield return NetworkWait(()=>File.Exists(guestPaused),"opposing surrender menu");
                    yield return Press("Phòng LAN");
                    yield return Press("Xin thua ván này");
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.Pause,"cancel surrender");
                    yield return Press("Xin thua ván này");
                    yield return Press("Xin thua");
                    yield return NetworkWait(()=>showResult,"host surrender");
                    Verify(AwaitingReceipt&&roomResult==(2,0,1),"wait for an actual guest poll");
                    yield return Press("Rời phòng");
                    Verify(overlay==Overlay.LeaveRoom&&AwaitingReceipt,"warn before dropping an unread result");
                    Snap("unconfirmed");
                    yield return Press("Quay lại");
                    Verify(!ReadyToQuit()&&overlay==Overlay.ConfirmQuit&&AwaitingReceipt,"pending result on application exit");
                    yield return Drawn;
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.None&&NetworkMatch&&AwaitingReceipt,"return to pending result");
                    File.WriteAllText(releaseGuest,"ok");
                    yield return NetworkWait(()=>!ReceiptMissing,"receipt after surrender");
                    Verify(roomReceipt==(2,0,1),"confirmed surrender with unchanged revision");
                }else{
                    yield return Press("Phòng LAN");
                    Snap("current-decks");
                    yield return Press("Xin thua ván này");
                    holdRoomInbox=true;
                    try {
                        File.WriteAllText(guestPaused,"ok");
                        yield return NetworkWait(()=>File.Exists(releaseGuest),"host waits before exit");
                    }finally{holdRoomInbox=false;}
                    yield return NetworkWait(()=>ResultKnown,"opponent surrendered with menu open");
                    Verify(overlay==Overlay.Surrender&&!RoomInput&&!orderSent&&!Board.Over,"stale confirmation blocked");
                    Snap("updated");
                    // A result and a network outage can coexist in a stale
                    // confirmation. The countdown must remain visible too.
                    Verify(lan.SimulateDrop(),"disconnect with a pending result");
                    yield return NetworkWait(()=>recovering||catchUpFrames>0,"result reconnect pending");
                    if(recovering){
                        Verify(RoomNotice().Contains("KẾT QUẢ")&&RoomNotice().Contains("NỐI LẠI"),"both statuses");
                        Snap("reconnect-result");
                    }
                    yield return NetworkWait(()=>catchUpFrames>0,"rejoined with result");
                    yield return Press("Xem kết quả");
                }
                yield return NetworkWait(()=>showResult,"surrender");
                Verify(Board.winner==(host?1:0)&&Board.reason=="Đầu hàng","surrender mirrors");
                yield return NetworkWait(()=>frames.Count==0&&!recovering,"finish queued handshake");
                Verify(history.FindAll(line=>line.label=="Xin thua ván này.").Count==1,"exactly one surrender cue");
                Snap("surrender");
                string mark=Path.Combine(audit,"result.checked");
                File.WriteAllText(mark,"ok");
                yield return NetworkWait(()=>File.Exists(Path.Combine(host?Path.Combine(root,"guest"):root,"result.checked")),"both outcomes");
            }
            File.WriteAllLines(Path.Combine(audit,"public.trace"),lanTrace);
            Verify(live==Engine.Save()&&saved==File.ReadAllText(file),"offline state untouched");
            Home();
            Verify(!NetworkMatch&&lan==null&&page==Place.Home&&roomReceipt.round==0&&!ResultKnown,"release");
            yield return NetworkWait(()=>LanTransport.lan_running()==0,"worker exit",8);
            Debug.Log("LAN PASS • public positions "+lanTrace.Count+" • commands "+lanCommands);
        }
    }
}

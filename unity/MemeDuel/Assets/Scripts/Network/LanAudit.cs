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
        // In the two-player audit, briefly stop the guest from polling a
        // real transport. Its native worker stays online throughout.
        bool holdRoomInbox;
        string auditRoomClipboard;
        void CheckRoomFrame(LanTransport.Event e,string digest)
        {
            if(scenario!="lan")return;
            if(e.resumed)lanResumed++;
            var b=e.packet.state;
            Verify(roomRound==e.round&&Board.rev==b.rev&&roomCheck.EndsWith(PublicPosition.Short(digest),StringComparison.Ordinal),
                "room comparison refers to the displayed frame");
            string line=FormattableString.Invariant($"{e.round} {b.rev} {digest}");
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
            string beforeMenu=roomDigest;
            Pop(Overlay.Pause);
            yield return Drawn;Snap("position-code");
            File.WriteAllText(waiting,"ok");
            yield return NetworkWait(()=>File.Exists(sent+1)||File.Exists(sent+2),"host submitted two moves");
            int count=File.Exists(sent+2)?2:1;
            yield return NetworkWait(()=>frames.Count>=count,"receive before disconnect");
            Verify(Board.rev==0&&frames.Count==count,"menu keeps old board");
            var expected=new List<string>(history);
            foreach(var e in frames){
                var position=RoomPerspective.ForTable(e.packet,roomSeat).state;
                foreach(var cue in position.cues){
                    var label=cue.text;
                    if(string.IsNullOrWhiteSpace(label))
                        label=cue.kind=="attack"?db.Name(cue.id)+" tấn công":cue.id>=0?db.Name(cue.id):null;
                    if(!string.IsNullOrEmpty(label))expected.Add(label);
                }
            }
            Verify(lan.SimulateDrop(),"disconnect queued moves");
            yield return NetworkWait(()=>catchUpFrames==count,"resume before leaving menu");
            Verify(!RoomInput&&frames.Count==count+1&&Board.rev==0&&roomDigest==beforeMenu,"preserve outstanding snapshots");
            Snap("queued-position");
            yield return Press("TRỞ LẠI BÀN");
            yield return NetworkWait(()=>frames.Count==0&&lanResumed>0,"replay queued moves");
            Verify(Board.rev==count&&history.Count==expected.Count&&historyTeam.Count==history.Count&&roomDigest!=beforeMenu,"keep full journal");
            Pop(Overlay.Pause);yield return Drawn;Snap("resumed-position");ClosePopup();
            for(int i=0;i<expected.Count;i++)Verify(history[i]==expected[i],"one copy of each public cue");
            Debug.Log("LAN journal • kept "+count+" actions • "+history.Count+" labels");
            if(!Board.Over){
                Pop(Overlay.Log);yield return Drawn;Snap("resumed-journal");ClosePopup();
            }
            File.WriteAllText(finished,"ok");
        }
        IEnumerator CheckRoomReturn()
        {
            int initial=roomDeck,stock=profile.home,skin=profile.skin,pet=profile.familiar;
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
            yield return Press(skin==0?"Phố đèn lồng":"Toàn cầu");
            int companion=(pet+1)%4;
            yield return Press(DuelStage.Names[companion]);
            yield return Press("CHỌN "+DuelStage.Names[companion].ToUpperInvariant());
            Back();yield return Drawn;
            yield return Press("ĐẤU VỚI BẠN");
            Verify(!roomHost&&roomFirst==1&&roomDeck==other&&networkPage==other/6,"guest, opener and LAN deck retained");
            Verify(profile.familiar==companion&&profile.skin==1-skin&&manualIP==""&&inviteField=="","fresh address after wardrobe");
            Verify(profile.home==stock&&profile.preferVerified==prefer,"offline choices untouched");
            yield return Press("Tạo phòng");
            Verify(roomFirst==1,"host still knows who starts");
            yield return Press("Ngẫu nhiên");
            yield return Press(FullArtLabel);
            Verify(roomDeck==initial,"independent full-art pick");
            yield return Press(StockLabel);
            Verify(roomDeck==other,"remember manual stock pick");
            yield return Press("Chọn "+db.decks[stock].name);
            yield return Press(FullArtLabel);
            profile.skin=skin;profile.familiar=pet;toastEnd=0;Apply();SaveProfile();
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
            Verify(history.Count==2&&historyTeam[0]==LinkEvent&&history[0].Contains("thiếu 2 nước")&&
                history[1]=="Nước mới nhất"&&historyTeam[1]==1,"opening gap precedes latest cue");
            first.rev=1;BeginHistory(first);
            Verify(history.Count==1&&historyTeam[0]==1,"first decision has no gap");
            first.rev=3;first.winner=0;first.reason="Đầu hàng";first.cues=Array.Empty<Cue>();
            BeginHistory(first);
            Verify(history.Count==2&&historyTeam[0]==LinkEvent&&history[0].Contains("thiếu 3 nước")&&
                history[1]=="Xin thua ván này."&&historyTeam[1]==1,"surrender carries no previous decision");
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
            profile.skin=host?0:1;profile.familiar=host?1:3;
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
            yield return CheckRoomReturn();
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
            if(!host&&!external)Verify(!recovering&&!RoomInterrupted,"first state clears join retry");
            if(host&&File.Exists(note)&&ReadInvite(note)==sentInvite)File.Delete(note);
            Verify(page==Place.Arena&&roomRound==1&&roomSeat==(host?0:1),"role");
            Verify(inviteField==""&&roomCode==null&&roomInvite==null,"clear used invitation");
            Verify(stage.FieldSkin(0)==profile.skin&&companions[0]==profile.familiar,"my field");
            if(external)Verify(stage.FieldSkin(1)==1&&companions[1]==2,"Linux field");
            else{
                Verify(stage.FieldSkin(1)==(host?1:0)&&companions[1]==(host?3:1),"other field");
                Verify(match.first==(host?0:1),"initial order");
            }
            Verify(openedWith==roomDeck,"accepted deck choice");
            Snap("dealt");
            if(!external&&!Board.Over){
                CheckFirstRoomHistory();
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
                        if(missing){
                            Verify(Board.rev==before&&sentMove==null&&!orderSent&&interrupted.order==RoomOrder.None&&
                                history[history.Count-1]==ChooseAgain&&historyTeam[history.Count-1]==LinkEvent&&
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
                Verify(!orderSent&&!ResultKnown&&!ReceiptMissing,"clear previous outcome");
                Verify(stage.FieldSkin(0)==profile.skin&&stage.FieldSkin(1)==(host?1:0),"retain skin");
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
                Verify(history.FindAll(line=>line=="Xin thua ván này.").Count==1,"exactly one surrender cue");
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

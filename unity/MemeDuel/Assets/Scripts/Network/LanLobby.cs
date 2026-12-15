using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        List<LanAddress> addresses;
        string roomInvite,roomIP,roomCode,inviteField="",manualIP="";
        int roomPort,roomDeck,localAddress,networkPage;
        bool roomHost=true,showCode,enterIP;
        // Picks belong to this running client, not the offline profile or an invitation.
        string roomStockId,roomFullId;
        bool? roomFull;
        GUIStyle inviteStyle,addressStyle;
        string Address=>enterIP?manualIP.Trim():addresses.Count==0?"":addresses[localAddress].IP;
        bool CanHostHere=>LanAddress.Private(Address)||(isAudit&&scenario=="lan"&&Address=="127.0.0.1");
        const string NoRoomNetwork="Chưa thấy mạng riêng. Nối Wi-Fi hoặc cắm dây mạng rồi bấm Làm mới.";

        int LastRoomDeck(bool full)
        {
            int saved=db.PlayIndex(full?roomFullId:roomStockId);
            if(saved>=0&&db.IsCurated(saved)==full)return saved;
            return full?db.decks.Length+pickHome:profile.home;
        }
        void PickRoomDeck(int index)
        {
            roomDeck=index;
            bool full=db.IsCurated(index);
            roomFull=full;
            if(full)roomFullId=db.PlayDeck(index).id;
            else roomStockId=db.PlayDeck(index).id;
        }
        void GoRooms()
        {
            if(RoomLocked)return;
            roomDeck=LastRoomDeck(roomFull??profile.preferVerified);
            networkPage=db.IsCurated(roomDeck)?0:roomDeck/6;
            roomProblem=null;manualIP=inviteField="";
            DetectNetwork();
            Change(Place.Rooms);
        }
        void DetectNetwork(bool refresh=false)=>ApplyRoomAddresses(LanAddress.Local(),refresh);
        void ApplyRoomAddresses(List<LanAddress> current,bool refresh)
        {
            string selected=refresh&&addresses!=null?Address:"";
            bool manual=refresh&&enterIP&&selected.Length>0;
            addresses=current;
            int found=addresses.FindIndex(a=>a.IP==selected);
            localAddress=Math.Max(0,found);
            enterIP=manual||addresses.Count==0;
            roomProblem=!manual&&selected.Length>0&&found<0
                ?"Địa chỉ đã chọn không còn trong danh sách. Hãy kiểm tra mạng trước khi tạo phòng.":null;
        }
        string LobbyMessage()
        {
            if(lan==null&&roomHost&&enterIP&&!CanHostHere){
                if(addresses.Count==0&&Address.Length==0)return NoRoomNetwork;
                return "Nhập địa chỉ IPv4 riêng của máy bạn. Chỉ cần địa chỉ, bỏ phần cổng và mã mời.";
            }
            return roomProblem;
        }
        // Reuse the adapters already shown in the lobby. Two players on the
        // same computer can still join one another, even with a private IP.
        bool InvitePointsHere()
        {
            if(string.IsNullOrEmpty(inviteField))return false;
            int colon=inviteField.IndexOf(':');
            if(colon<=0||inviteField.IndexOf('/')<=colon)return false;
            int offset=0;
            while(offset<colon&&char.IsWhiteSpace(inviteField[offset]))offset++;
            while(colon>offset&&char.IsWhiteSpace(inviteField[colon-1]))colon--;
            int count=colon-offset;
            if(count==9&&string.CompareOrdinal(inviteField,offset,"127.0.0.1",0,count)==0)return true;
            foreach(var a in addresses)
                if(a.IP.Length==count&&string.CompareOrdinal(inviteField,offset,a.IP,0,count)==0)return true;
            return false;
        }
        void RoomLobby()
        {
            Header("ĐẤU VỚI BẠN");
            Right(R(868,45,344,46),"2 NGƯỜI     /     WI-FI  •  LAN",16,Mint);
            if(page!=Place.Rooms)return;
            DrawRoomDeck();
            Border(R(755,146,791,672),Panel,Thin,18);
            if(lan==null){
                if(Tab(R(783,174,358,57),"Tạo phòng",roomHost)&&!roomHost){
                    roomHost=true;roomProblem=null;inviteField="";GUI.FocusControl(null);
                }
                if(Tab(R(1155,174,360,57),"Vào phòng",!roomHost)&&roomHost){roomHost=false;roomProblem=null;}
                if(roomHost)HostSettings();else JoinSettings();
            }else WaitingRoom();
            var message=LobbyMessage();
            if(!string.IsNullOrEmpty(message)){
                Text(R(800,703,698,88),message,17,Sun,Face.Bold,TextAnchor.MiddleCenter,true,14);
            }else{
                Text(R(800,707,698,82),roomHost
                    ?"Cả hai dùng cùng bản game và cùng mạng riêng. Ván đấu bắt đầu khi người kia vào phòng."
                    :"Máy chủ giữ ván đấu đến khi rời phòng. Bản lưu đấu máy và cốt truyện của bạn vẫn được giữ.",
                    17,Pale,Face.Plain,TextAnchor.MiddleCenter,true,15);
            }
            Mid(R(52,832,1494,41),"Mỗi người chọn bộ bài, linh thú và nửa sân riêng. Bạn có thể đổi bộ khi tái đấu.",16,Pale);
        }

        void DrawRoomDeck()
        {
            bool locked=RoomLocked;
            Border(R(52,146,677,672),Panel,Thin,18);
            var plan=db.PlayPlan(roomDeck);
            var shown=db.PlayDeck(roomDeck);
            int id=CoverCard(roomDeck,shown);
            var card=R(82,178,145,145*Prints.FaceH/(float)Prints.FaceW);
            Picture(card,prints.Get(id),null,8);
            if(!locked&&Hit(card,"Đọc lá đại diện"))Inspect(id);
            Text(R(252,175,440,39),"BỘ CỦA BẠN     /     "+plan.theme.ToUpperInvariant(),15,Mint,Face.Bold);
            Text(R(252,215,445,57),shown.name,32,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,18);
            Para(R(252,281,446,89),plan.plan,17,Ivory,Face.Plain,14);
            Text(R(252,362,437,36),HeroNames[profile.familiar]+"     /     "+(profile.skin==0?"Toàn cầu":"Phố đèn lồng"),16,Pale,Face.Bold);
            ReviewCount(shown,R(252,395,248,39),false);
            if(!locked&&Button(R(508,395,190,39),"Xem từng lá",null,true,15))OpenRoster(shown);
            Box(R(84,443,614,1),Thin);
            if(locked){
                Text(R(84,474,606,48),"LỐI CHƠI",18,Sun,Face.Smash);
                Para(R(84,528,600,124),plan.backup,20,Ivory,Face.Plain,16);
                Text(R(84,681,606,87),"Bộ bài và nửa sân đã được chọn. Hủy chờ để thay đổi.",18,Pale,Face.Plain,TextAnchor.MiddleLeft,true);
                return;
            }
            bool filtered=db.IsCurated(roomDeck);
            if(Tab(R(84,456,177,47),StockLabel,!filtered)&&filtered){
                PickRoomDeck(LastRoomDeck(false));networkPage=roomDeck/6;filtered=false;
            }
            if(Tab(R(270,456,195,47),FullArtLabel,filtered)&&!filtered){
                PickRoomDeck(LastRoomDeck(true));networkPage=0;filtered=true;
            }
            int offset=filtered?db.decks.Length:0;
            int count=filtered?db.curated.Length:db.decks.Length;
            int pages=(count+5)/6;
            if(pages>1){
                networkPage=G.Page(R(498,457,201,44),networkPage,pages);
                networkPage=Scroll(R(75,516,629,280),networkPage,pages);
            }
            if(filtered){
                Right(R(474,456,222,47),"Meme đã đối chiếu",15,Mint);
                Para(R(85,717,605,65),"Muốn cả bàn có đủ ảnh, hãy rủ bạn cũng chọn một trong bốn bộ này.",17,Pale);
            }
            for(int i=0;i<6;i++){
                int n=offset+networkPage*6+i;
                if(n>=offset+count)break;
                var r=R(82+(i%2)*315,521+i/2*91,300,77);
                bool active=roomDeck==n;
                Border(r,active?C(0x11394c):Hot(r)?C(0x203b66):Card,active?Mint:Thin,9,active?2:1);
                var d=db.PlayDeck(n);
                if(filtered)prints.Artwork(R(r.x+9,r.y+9,59,59),db.Id(db.curated[n-offset].face));
                float dx=filtered?79:16;
                Text(R(r.x+dx,r.y+8,r.width-dx-9,32),d.name,18,active?Mint:Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);
                Text(R(r.x+dx,r.y+40,r.width-dx-9,26),db.PlayPlan(n).theme,14,Pale);
                if(Hit(r,"Chọn "+d.name))PickRoomDeck(n);
            }
        }
        void HostSettings()
        {
            Text(R(797,258,466,41),"Mạng trên máy của bạn",21,Ivory,Face.Bold);
            if(Button(R(1350,259,148,41),"Làm mới",null,true,15))DetectNetwork(true);
            if(enterIP){
                var typed=RoomField(R(798,316,699,67),manualIP,"LocalIP","IPv4 trên mạng nội bộ",15);
                if(typed!=manualIP){manualIP=typed;roomProblem=null;}
            }else{
                if(Arrow(R(798,321,55,55),-1,localAddress>0))localAddress--;
                if(Arrow(R(1443,321,55,55),1,localAddress+1<addresses.Count))localAddress++;
                Mid(R(864,305,567,48),Address,27,Mint,Face.Bold);
                Mid(R(864,350,567,34),addresses[localAddress].Label,16,Pale,Face.Plain,12);
            }
            if(Button(R(797,405,226,44),enterIP?"Chọn từ danh sách":"Nhập IPv4 thủ công",null,!enterIP||addresses.Count>0,15)){
                enterIP=!enterIP;roomProblem=null;
            }
            Right(R(1035,408,463,38),enterIP?"Dùng địa chỉ của chính máy này":"Chọn Wi-Fi hoặc Ethernet đang kết nối",15,Pale,Face.Plain,13);
            Text(R(798,479,620,43),"Người đi trước",19,Ivory,Face.Bold);
            for(int i=0;i<3;i++){
                if(Tab(R(798+i*236,528,228,53),i==0?"Bạn":i==1?"Người kia":"Ngẫu nhiên",roomFirst==i))roomFirst=i;
            }
            if(Button(R(798,615,700,72),"TẠO PHÒNG LAN",Mint,CanHostHere,22,true)){
                GUI.FocusControl(null);OpenRoom(true,Address,null);
            }
        }
        string RoomField(Rect r,string value,string name,string prompt,int max)
        {
            if(inviteStyle==null){
                addressStyle=new GUIStyle(TextStyle(18,Face.Plain,TextAnchor.MiddleLeft,false));
                addressStyle.normal.textColor=addressStyle.focused.textColor=Ivory;
                inviteStyle=new GUIStyle(TextStyle(14,Face.Plain,TextAnchor.MiddleLeft,false));
                inviteStyle.normal.textColor=inviteStyle.focused.textColor=Ivory;
            }
            bool focused=!Block&&GUI.GetNameOfFocusedControl()==name;
            Border(r,Ink,focused?Mint:Hot(r)?Sky:Thin,9,focused?2:1);
            var at=Inset(r,13);
            if(!Block){
                GUI.SetNextControlName(name);
                value=GUI.TextField(at,value,max,name=="JoinRoom"?inviteStyle:addressStyle);
                if(value.Length==0&&!focused)Text(at,prompt,17,Pale);
            }
            return value;
        }
        void PasteRoomInvite()
        {
            // A failed replacement must never leave a previous, still usable room selected.
            GUI.FocusControl(null);
            inviteField="";
            roomProblem="Bộ nhớ tạm chưa có lời mời đầy đủ. Hãy sao chép lại từ máy chủ.";
            string value;
            try { value=(isAudit?auditRoomClipboard:GUIUtility.systemCopyBuffer)?.Trim()??""; }
            catch(Exception){roomProblem="Không đọc được bộ nhớ tạm. Thử dán trực tiếp vào ô nhập.";return;}
            if(value.Length>160)return;
            int colon=value.IndexOf(':');
            if(colon<1||value.IndexOf('/')<=colon)return;
            // Keep a mistyped code editable, but don't display an unrelated URL from the clipboard.
            string ip=value.Substring(0,colon).Trim();
            if(!LanAddress.Private(ip)&&ip!="127.0.0.1")return;
            inviteField=value;
            roomProblem=LanAddress.InviteError(value);
        }
        void JoinSettings()
        {
            Text(R(799,264,642,45),"Lời mời từ chủ phòng",22,Ivory,Face.Bold);
            Text(R(799,316,700,40),"Dán cả dòng mà chủ phòng gửi, gồm địa chỉ, cổng và mã.",18,Pale);
            Text(R(799,363,700,37),"IPv4:cổng/mã      ·      Mã gồm 13 nhóm, mỗi nhóm 4 ký tự",17,Mint,Face.Bold);
            var entered=RoomField(R(798,417,700,70),inviteField,"JoinRoom","Dán lời mời vào đây",160);
            if(entered!=inviteField){inviteField=entered;roomProblem=null;}
            if(Button(R(798,511,224,49),"Dán lời mời"))PasteRoomInvite();
            if(Button(R(1036,511,142,49),"Xóa",null,inviteField.Length>0)){inviteField="";roomProblem=null;GUI.FocusControl(null);}
            if(InvitePointsHere())Mid(R(798,568,700,40),
                "Đây là địa chỉ máy bạn. Nếu đấu trên hai máy, hãy dán lời mời từ máy kia.",16,Sun,Face.Bold,14);
            if(Button(R(798,615,700,72),"VÀO PHÒNG",Sun,inviteField.Trim().Length>0,23,true)){
                GUI.FocusControl(null);OpenRoom(false,null,inviteField);
            }
        }
        void WaitingRoom()
        {
            bool waiting=!string.IsNullOrEmpty(roomInvite);
            string title=recovering?RejoinLabel:waiting?"ĐANG CHỜ BẠN ĐẤU":roomHost?"ĐANG TẠO PHÒNG":"ĐANG KẾT NỐI";
            Racing(800,220,19,Mint);
            Text(R(866,192,609,59),title,30,Ivory,Face.Smash);
            if(waiting){
                Text(R(800,267,680,44),roomIP+"  ·  Cổng "+roomPort,21,Sky,Face.Bold);
                Border(R(798,324,701,118),Ink,Thin,10);
                if(showCode&&roomCode!=null&&!Block){
                    int split=roomCode.IndexOf('-',27);
                    Mid(R(810,339,677,41),split>0?roomCode.Substring(0,split):roomCode,22,Ivory,Face.Bold,16);
                    if(split>0)Mid(R(810,382,677,41),roomCode.Substring(split+1),22,Ivory,Face.Bold,16);
                }else Mid(R(810,347,677,71),"Mã dùng một lần đã được ẩn",20,Pale);
                if(Button(R(798,464,460,65),"SAO CHÉP LỜI MỜI",Mint,true,20,true)){
                    GUIUtility.systemCopyBuffer=roomInvite;
                    Tell("Đã sao chép. Chỉ gửi cho người bạn muốn đấu.");
                }
                if(Button(R(1274,464,225,65),showCode?"Ẩn mã":"Hiện mã"))showCode=!showCode;
                Mid(R(802,549,691,48),"Người kia chọn Vào phòng và dán toàn bộ lời mời.",17,Pale);
            }else{
                for(int i=0;i<5;i++)Diamond(1030+58*i,385,10,Alpha(Mint,profile.reduced?.8f:.55f+.42f*Mathf.Sin(uiTime*4-i)));
                Mid(R(813,452,671,67),"Đang ghép hai nửa sân…",20,Pale);
            }
            if(Button(R(798,615,700,66),"Hủy chờ",null,true,18))StopRoom(!roomHost);
        }
    }
}

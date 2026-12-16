using UnityEngine;
using System;
using System.Collections.Generic;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        CollectionRoom libraryRoom;
        void OpenLibrary(bool edit)
        {
            returnPlace=page;
            var clock=isAudit&&scenario=="performance"?System.Diagnostics.Stopwatch.StartNew():null;
            double examplesMs=0,indexMs=0;
            if(libraryRoom==null){
                examples=new AlbumExamples(db);
                if(clock!=null)examplesMs=clock.Elapsed.TotalMilliseconds;
                libraryRoom=new CollectionRoom(db,prints,examples,ShowExample,OpenClipRoom);
                if(clock!=null)indexMs=clock.Elapsed.TotalMilliseconds-examplesMs;
            }
            libraryRoom.Open(profile.home,profile.custom,edit);
            Change(Place.Library);
            if(clock!=null)Debug.Log(FormattableString.Invariant(
                $"Library setup (ms) • examples {examplesMs:0.0} • index {indexMs:0.0} • open {clock.Elapsed.TotalMilliseconds-examplesMs-indexMs:0.0}"));
        }
        void EscapeLibrary(){if(!libraryRoom.Escape())Change(returnPlace);}
        void DrawLibrary()
        {
            libraryRoom.CurrentReaderScale=profile.readerScale;
            libraryRoom.Draw(()=>Change(returnPlace),deck=>{
                int previous=profile.home;var custom=profile.custom;
                int pos=Array.FindIndex(db.decks,d=>d.id==deck.id);
                if(pos>=0){profile.home=pos;profile.custom=null;}
                else profile.custom=deck.Copy();
                if(!SaveProfile()){profile.home=previous;profile.custom=custom;return;}
                Tell("Đã chọn bộ "+deck.name+".");
                if(returnPlace==Place.Chapters)Change(returnPlace);else GoSetup();
            },OpenFraming);
        }
        void Sheet(Rect r,string title,bool close=true,float titleWidth=0)
        {
            Border(r,C(0x0a1433),C(0x49609a),19,2);
            Racing(r.x+31,r.y+39,16,Mint);
            Text(R(r.x+87,r.y+15,titleWidth>0?Mathf.Min(titleWidth,r.width-173):r.width-173,63),title,29,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,18);
            Box(R(r.x+31,r.y+87,r.width-62,1),Thin);
            if(close&&Button(R(r.xMax-74,r.y+22,45,42),"×",null,true,23))ClosePopup();
        }
        void Popup()
        {
            Box(R(0,0,1600,900),C(0x000417,.73f));
            switch(overlay){
                case Overlay.LeaveFraming:
                    Confirm("Bỏ thay đổi ảnh?","Ảnh đang căn chưa được lưu. Bạn có thể quay lại để tiếp tục chỉnh.","Bỏ thay đổi",CloseFraming);break;
                case Overlay.ConfirmQuit:
                    Confirm("Thoát Meme Duel?",AwaitingReceipt?PendingResultWarning:QuitText(),
                        Unsaved?"Thoát và bỏ thay đổi":"Thoát game",ExitGame,AwaitingReceipt);break;
                case Overlay.Training: PracticeSheet();break;
                case Overlay.ConfirmTraining:
                    Confirm("Tập lại từ đầu?",page!=Place.Arena&&olderTraining
                        ?"Bài tập mới sẽ thay ván cũ của bộ này. Ván tự do và cốt truyện vẫn được giữ."
                        :"Ván tập của bộ này sẽ bắt đầu lại ở nước đầu tiên. Ván đấu tự do và cốt truyện vẫn được giữ.","Tập lại",()=>{if(page==Place.Arena)RestartMatch(false);else StartPractice(trainingPick);});break;
                case Overlay.ConfirmNew:
                    Confirm("Bắt đầu ván mới?","Bạn còn một ván đang chơi trong chế độ này. Ván mới sẽ thay bản lưu đó.","Chơi ván mới",()=>{if(page==Place.Arena)RestartMatch(false);else StartGame(episode,true,queuedAnswer);});break;
                case Overlay.Abandon:
                    Confirm("Rời khi chưa lưu?", "Nước vừa đi hoặc phần thưởng mới có thể mất. Bạn có thể quay lại để thử lưu lần nữa.",
                        "Rời không lưu",()=>{needsSave=false;Home();});break;
                case Overlay.EndTurn:
                    Confirm("Kết thúc lượt?","Bạn vẫn còn nước đi trên sân. Bạn muốn chuyển lượt cho đối thủ ngay?","Kết thúc lượt",()=>Do(Verb("end")));break;
                case Overlay.LeaveRoom:
                    if(AwaitingReceipt)Confirm("Đang chờ xác nhận",PendingResultWarning,"Vẫn rời phòng",Home,true);
                    else Confirm("Rời phòng LAN?","Kết nối với người kia sẽ đóng. Ván LAN không được lưu để chơi lại.","Rời phòng",Home);
                    break;
                case Overlay.Surrender:
                    SurrenderPrompt();break;
                case Overlay.Pause:
                    if(NetworkMatch){RoomMenu();break;}
                    Sheet(R(501,101,598,710),"TẠM DỪNG");
                    if(Button(R(548,219,503,62),"TIẾP TỤC",Mint,true,22,true))ClosePopup();
                    if(Button(R(548,299,503,58),"Cách chơi"))Pop(Overlay.Help);
                    if(Button(R(548,374,503,58),"Cài đặt"))Pop(Overlay.Options);
                    if(Button(R(548,449,247,58),"Nhật ký trận đấu",null,true,16))OpenLog();
                    if(Button(R(805,449,246,58),"Xem bộ của bạn",null,StartingList!=null,16))ViewStartingList();
                    if(Button(R(548,524,503,58),"Xem khu loại đối thủ"))OpenPile(1,Zone.Out);
                    if(Button(R(548,599,503,58),"Đấu lại từ đầu")&&RematchAllowed()){
                        if(Training){trainingPick=db.Preset(match.practice);Pop(Overlay.ConfirmTraining);}
                        else {queuedAnswer=match.answer;Pop(Overlay.ConfirmNew);}
                    }
                    if(needsSave&&!string.IsNullOrEmpty(saveIssue)){
                        if(Button(R(548,684,245,65),"Thử lưu lại",Sun,true,19)){if(SaveGame())Home();}
                        if(Button(R(807,684,244,65),"Rời không lưu",null,true,17))Pop(Overlay.Abandon);
                    }else if(Button(R(548,684,503,65),"LƯU VÀ VỀ SẢNH",Sun,true,20,true)){if(SaveGame())Home();}
                    break;
                case Overlay.Options: Options();break;
                case Overlay.Language: Languages();break;
                case Overlay.Help: Help();break;
                case Overlay.Inspect: Detail();break;
                case Overlay.Pile: Pile();break;
                case Overlay.Roster: Roster();break;
                case Overlay.Materials: Payments();break;
                case Overlay.Chain: ChainSheet();break;
                case Overlay.Souvenirs: Souvenirs();break;
                case Overlay.Status: FieldStatus();break;
                case Overlay.Log: LogPanel();break;
            }
            if(overlay!=Overlay.None&&(NetworkMatch||RoomStarting))RoomNoticeStrip();
        }
        void Confirm(string title,string body,string ok,Action act,bool preferBack=false)
        {
            Sheet(R(449,269,702,354),title);
            Para(R(496,389,606,117),body,22,Pale,Face.Plain,17);
            if(Button(R(493,519,249,58),"Quay lại",preferBack?Mint:(Color?)null))ClosePopup();
            if(Button(R(765,519,337,58),ok,preferBack?(Color?)null:Sun,true,19)){
                overlay=Overlay.None;returnTo=Overlay.None;act();
            }
        }
        void Options()
        {
            Sheet(R(280,52,1040,796),"CÀI ĐẶT",false);
            LanguageButton(R(925,73,288,48));
            if(overlay!=Overlay.Options)return;
            if(Button(R(1230,73,50,48),"×",null,true,23)){ClosePopup();return;}
            SettingsTab(0,"Âm thanh");
            SettingsTab(1,"Hiển thị");
            SettingsTab(2,"Trận đấu");
            Border(R(320,236,960,390),C(0x101e41),Thin,12);
            for(int i=1;i<SettingsRows;i++)Box(R(344,236+390*i/SettingsRows,912,1),Thin);
            string hint=settingsTab==0?SoundOptions():settingsTab==1?DisplayOptions():DuelOptions();
            SettingsFooter(hint);
        }
        bool Toggle(int row,string name,string no,string yes,ref bool value)
        {
            var area=SettingsRow(row,name);
            bool prior=value;
            if(SettingsChoice(area,0,2,no,!value))value=false;
            if(SettingsChoice(area,1,2,yes,value))value=true;
            return prior!=value;
        }
        void Volume(int row,string label,ref float value)
        {
            var area=SettingsRow(row,label);
            var track=R(area.x+66,area.y,area.width-230,area.height);
            var grip=R(track.x-10,track.y,track.width+20,track.height);
            int percent=Mathf.RoundToInt(value*100);
            bool less=Arrow(R(area.x,area.y,50,50),-1,percent>0);
            bool more=Arrow(R(area.xMax-50,area.y,50,50),1,percent<100);
            if(less||more)AdjustVolume(ref value,percent+(less?-5:5),true);
            if(Hit(grip,"Âm lượng",true)){
                // Pointer probes model a complete click. A real drag keeps the
                // same channel even if the pointer leaves the original row.
                volumeDrag=Probe.HasValue?-1:row;
                AdjustVolume(ref value,VolumePercent(track,Mouse.x),Probe.HasValue);
            }
            var e=Event.current;
            if(volumeDrag==row&&e.button==0&&(e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                AdjustVolume(ref value,VolumePercent(track,Mouse.x),false);
                if(e.type==EventType.MouseUp)EndVolumeDrag();
                ConsumePointer();e.Use();
            }
            bool hot=Hot(grip)||volumeDrag==row;
            Color color=profile.muted?Mute:Mint;
            float center=track.center.y,knob=track.x+track.width*value;
            Box(R(track.x,center-5,track.width,10),Steel,5);
            Box(R(track.x,center-5,track.width*value,10),color,5);
            if(hot)Box(R(knob-17,center-17,34,34),Alpha(color,.20f),17);
            Border(R(knob-10,center-10,20,20),hot?Ivory:color,Ink,10,2);
            Mid(R(area.xMax-143,area.y,85,50),Mathf.RoundToInt(value*100)+"%",20,profile.muted?Mute:Ivory,Face.Bold);
        }
        static readonly string[] lessons={"Mục tiêu","Đặt và gọi bài","Giao tranh","Đáp trả","Bộ phụ","Lối chơi khác","Phối hợp","Thao tác"};
        static readonly string[] guidance={
            "Mỗi bên có 8.000 LP và 5 lá trên tay. Bạn thắng khi LP của đối thủ về 0 hoặc khi họ phải rút mà bộ bài đã hết. Bộ Phong Ấn còn có cách thắng riêng.\n\nĐầu lượt của mình, bạn rút 1 lá. Lượt đầu tiên chưa được tấn công. Biển giữa bàn cho biết ai đang đi. Biển xanh “LƯỢT CỦA BẠN” có mũi tên chỉ xuống. Biển hồng “LƯỢT ĐỐI THỦ” có mũi tên chỉ lên.",
            "Kéo lá tới ô muốn đặt rồi thả. Chọn công, thủ, úp hoặc kích hoạt trong các lệnh hiện ra. Nhấn Esc để hủy. Bạn cũng có thể bấm lá rồi bấm lệnh để tự xếp, hoặc kéo thẳng nút lệnh tới ô muốn đặt.\n\nQuái ở hàng trước, phép và bẫy ở hàng sau. Thường bạn cần hiến tế 1 quái để gọi quái cấp 5–6 và 2 quái để gọi quái từ cấp 7 trở lên. Bẫy chưa dùng được trong lượt vừa úp.",
            "Từ lượt 2, chọn “Vào giao tranh”. Bấm quái ở thế công, chọn “Tấn công” rồi bấm quái địch. Bạn cũng có thể kéo quái đến mục tiêu. Nếu đối thủ không có quái, kéo đến linh thú của họ để đánh trực tiếp.\n\nCông ở bên trái, thủ ở bên phải. So công với công nếu cả hai ở thế công. Nếu quái địch nằm ngang, so công của bạn với thủ của nó. Sau đó có thể chọn “Sang Chính 2”.",
            "Tia chớp xanh đánh dấu lá có thể kích hoạt. Chọn lá trong danh sách bên phải hoặc bấm trực tiếp vào lá, rồi chọn lệnh. Khi được hỏi, bạn có thể chọn “Không đáp trả” để bỏ qua.\n\nKhi bạn đáp trả trong lượt đối thủ, họ vẫn giữ lượt. Bạn trả phí trước và không được hoàn phí nếu hiệu ứng bị chặn. Chuỗi được xử lý từ mắt xích cuối về đầu.",
            "Mở Bộ phụ, chọn lá sáng rồi duyệt từng nhóm nguyên liệu. Đồng bộ cần đúng một Tuner và tổng cấp khớp. Xyz thường chồng quái cùng cấp. Link vào ô chung hoặc ô có mũi tên trỏ tới.\n\nDung hợp có thể dùng quái ngửa hoặc dùng cả tay qua phép Dung hợp. Xem Điều kiện trong phần chi tiết của từng lá.",
            "Nghi lễ dùng phép, quái đích và nguyên liệu trên tay hoặc trên sân. Đặt hai thang con lắc ở hai mép hàng hỗ trợ để gọi quái có cấp nằm giữa hai thang.\n\nĐủ sáu mã Phong Ấn khác nhau trên tay và trên sân ngửa của bạn thì thắng ngay. Nếu cuối lượt có quá 6 lá, bạn chọn lá bỏ xuống mộ cho tới khi còn 6.",
            "Hai lá tính là cùng chủ đề nếu trùng chủ đề, cùng hệ hoặc có chung một nhãn nhóm. Hệ Trung lập không tự nối các lá. Khi cần khác hệ, hãy so hai hệ chính.\n\nTrong Kho bài, bấm Phóng to rồi chọn Lá phối hợp. Hãy kiểm tra thêm cấp, vị trí và điều kiện trên từng lá. Bấm vào ảnh lớn để xem mặt sau.",
            "Bấm phải vào một lá để đọc lớn. Dùng phím 1–9 chọn lá trên tay, H gợi ý, Enter xác nhận và Esc quay lại. Phím cách bỏ qua màn triệu hồi, F11 đổi toàn màn hình.\n\nTự do và cốt truyện có hai bản lưu riêng. Ở phòng LAN, máy chủ xử lý nước đi. Mất mạng thì cả hai cứ giữ phòng mở để nối lại trong 45 giây. Ván LAN không lưu khi rời phòng."
        };
        void Help()
        {
            Sheet(R(245,132,1110,637),"CÁCH CHƠI");
            for(int n=0;n<lessons.Length;n++)
                if(Tab(R(284,248+58*n,265,50),lessons[n],helpPage==n))helpPage=n;
            Text(R(601,252,674,57),lessons[helpPage],31,Mint,Face.Smash);
            Para(R(601,329,670,323),guidance[helpPage],22,Ivory,Face.Plain,16);
            if(Button(R(1036,662,267,55),helpPage<lessons.Length-1?"Tiếp theo":"Đã rõ",Sun,true,19,true)){
                if(helpPage<lessons.Length-1)helpPage++;else{helpPage=0;ClosePopup();}
            }
        }
        bool seeSource;
        int detailPiece;
        static (Rect area,int size,int min) DetailRules(bool hasRecipe,bool recipe)=>
            recipe?(R(633,633,786,105),20,16):(R(633,385,786,hasRecipe?210:338),24,18);
        void Detail()
        {
            int id=seeSource?detailPiece:inspectId;
            var card=db.cards[id];
            const float x=633,w=786;
            Sheet(R(136,46,1328,808),seeSource?"GỐC MEME":"CHI TIẾT LÁ BÀI");
            var print=R(173,151,414,667);
            if(seeSource){
                Picture(print,prints.Reference(id),null,17);
                detailPiece=db.Evidence(id).Draw(x,154,w,577,db,prints,id);
                if(Button(R(x,756,w,57),"Về chi tiết lá",Mint,true,19))seeSource=false;
                return;
            }
            prints.InspectFace(print,id,false);
            Text(R(939,68,407,42),"Kéo lá để nghiêng",17,Mint,Face.Bold,TextAnchor.MiddleRight,false,13);
            var accent=card.kind=="trap"?C(0xff96c8):card.kind=="spell"?Mint:Sun;
            string stats=card.kind=="monster"?"ATK "+card.atk+(card.style=="link"?"    LINK "+card.level:"    DEF "+card.def):
                DuelLanguage.Exact("Tốc độ")+" "+card.speed;
            Text(R(x,153,490,32),card.original.code+"    /    "+card.original.rarity+"    /    "+DuelLanguage.Exact(card.Kind),18,Mint,Face.Bold,TextAnchor.MiddleLeft,false,14,true);
            Right(R(x+493,153,w-493,32),stats,20,accent,Face.Bold,15);
            Text(R(x,186,w,75),card.Name,34,Ivory,Face.Smash,TextAnchor.MiddleLeft,true,17);
            Text(R(x,263,w,31),card.role+"    /    "+card.theme,19,accent,Face.Bold,TextAnchor.MiddleLeft,false,14);
            Text(R(x,298,w,28),card.GroupNames,17,Sky,Face.Bold,TextAnchor.MiddleLeft,false,12);
            Box(R(x,336,w,1),Thin);
            bool recipe=!string.IsNullOrWhiteSpace(card.recipe);
            Text(R(x,348,w,31),RuleTag(card),17,Mint,Face.Bold);
            var body=DetailRules(recipe,false);
            Text(body.area,DuelLanguage.Exact(card.text),body.size,Ivory,Face.Plain,TextAnchor.UpperLeft,true,body.min,true);
            if(recipe){
                Text(R(x,598,w,28),"Triệu hồi và quy tắc",17,Mint,Face.Bold);
                var condition=DetailRules(true,true);
                Text(condition.area,DuelLanguage.Exact(card.recipe),condition.size,Pale,Face.Plain,TextAnchor.UpperLeft,true,condition.min,true);
            }
            if(Button(R(x,756,330,57),"Gốc meme",null,true,18)){detailPiece=id;seeSource=true;return;}
            if(Button(R(x+346,756,w-346,57),"Quay lại",Mint,true,19))ClosePopup();
        }
        void Pile()
        {
            int side=pileSide;var p=Board.sides[side];
            var z=pileZone;
            string title=z==Zone.Extra?"Bộ phụ":z==Zone.Grave?"Mộ":"Khu loại";
            Sheet(R(75,56,1450,789),title+"    /    "+(side==0?"Bạn":"Đối thủ"));
            var visible=new List<(Zone,int,int,bool)>();
            void Add(Zone zone,int[] cards){
                for(int n=0;n<cards.Length;n++)if(cards[n]>=0){
                    bool valid=canChoose(zone,n);
                    visible.Add((zone,n,cards[n],valid));
                }
            }
            bool canChoose(Zone zone,int idx){
                if(!human||side!=0)return false;
                if(zone==Zone.Grave)return choosingTarget&&AimAt(zone,side,idx)>=0;
                foreach(var a in Board.actions)if(Matches(a,zone,idx))return true;
                return false;
            }
            if(z==Zone.Extra){Add(z,p.extra);Add(Zone.High,p.high);}
            else if(z==Zone.Grave)Add(z,p.grave);else Add(z,p.@out);
            // The shelf starts with sourced faces. Let the viewer inspect the
            // entire original list on demand. Never filter a playable choice.
            int unverified=0;
            if(isReview&&archivePick>=0&&archivePick<reel.clips.Length&&side==0&&z==Zone.Extra){
                foreach(var item in visible)if(!prints.Matched(item.Item3))unverified++;
                if(unverified>0){
                    if(Button(R(980,78,219,45),"Đã khớp  ·  "+(visible.Count-unverified),!showAllPrints?(Color?)Mint:null,true,17)){
                        showAllPrints=false;pilePage=0;
                    }
                    if(Button(R(1210,78,219,45),"Đủ bộ  ·  "+visible.Count,showAllPrints?(Color?)Mint:null,true,17)){
                        showAllPrints=true;pilePage=0;
                    }
                    if(!showAllPrints)visible.RemoveAll(item=>!prints.Matched(item.Item3));
                }
            }
            visible.Sort((a,b)=>a.Item4==b.Item4?a.Item2.CompareTo(b.Item2):b.Item4.CompareTo(a.Item4));
            int pages=Math.Max(1,(visible.Count+15)/16);
            pilePage=Scroll(R(113,157,1376,566),pilePage,pages);
            if(visible.Count==0)Mid(R(206,365,1190,84),unverified>0?"Chưa có ảnh đã khớp. Bấm Đủ bộ để đọc các lá.":"Chưa có lá công khai ở đây.",23,Pale);
            for(int n=0;n<16;n++){
                int k=16*pilePage+n;
                if(k>=visible.Count)break;
                var (zone,i,id,valid)=visible[k];
                var r=R(137+168*(n%8),167+284*(n/8),141,227);
                if(valid||Hot(r))Box(Inset(r,-5),valid?Mint:Sun,10);
                prints.DrawFace(r,id,7);
                string status=valid?(zone==Zone.Grave?"Chọn đích":"Chọn gọi"):zone==Zone.High?"Thang ngửa":"Xem lá";
                bool pending=unverified>0&&!prints.Matched(id);
                if(pending)status=prints.PrivateArt(id)?"Ảnh riêng":prints.Pending(id)?"Chờ ảnh":"Cần đối chiếu";
                Mid(R(r.x-6,r.yMax+7,r.width+12,27),status,14,pending?Sun:valid?Mint:Pale);
                if(valid&&zone!=Zone.Grave&&HoldCard(r,zone,side,i,id,true))return;
                if(Hit(r,db.Name(id))){
                    if(valid){
                        ClosePopup();
                        if(zone==Zone.Grave){
                            // A click on a marked grave target is an explicit confirmation.
                            // Resolve it after dismissing a paused drawing/phase transition.
                            int action=AimAt(zone,side,i);
                            if(stage.Busy)stage.CancelScene();
                            Do(action);
                        }
                        else Select(zone,side,i);
                    }else Inspect(id);
                    return;
                }
                if(Hit(r,null,true,1)){Inspect(id);return;}
            }
            pilePage=G.Page(R(116,760,256,47),pilePage,pages);
            string hint=unverified>0?(showAllPrints?"Chọn một lá rồi bấm Gốc meme để xem phần còn thiếu.":
                "Còn "+unverified+" lá chờ ảnh hoặc nguồn. Chọn Đủ bộ để xem cả danh sách."):
                "Chuột phải để đọc chi tiết. Viền bạc hà là lựa chọn hợp lệ.";
            Text(R(411,761,782,47),hint,16,Pale);
            if(Button(R(1248,755,227,54),"Quay lại",Mint))ClosePopup();
        }
    }
}

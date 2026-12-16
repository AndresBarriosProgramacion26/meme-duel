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
        void Sheet(Rect r,string title,bool close=true)
        {
            Border(r,C(0x0a1433),C(0x49609a),19,2);
            Racing(r.x+31,r.y+39,16,Mint);
            Text(R(r.x+87,r.y+15,r.width-173,63),title,29,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,18);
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
                    if(Button(R(548,374,503,58),"Tùy chọn"))Pop(Overlay.Options);
                    if(Button(R(548,449,503,58),"Nhật ký trận đấu"))Pop(Overlay.Log);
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
            Sheet(R(385,67,830,765),"TÙY CHỌN");
            LanguageButton(R(847,89,276,43));
            Text(R(431,176,235,49),"Âm nhạc",18,Ivory,Face.Bold);
            Text(R(431,242,235,49),"Hiệu ứng âm thanh",18,Ivory,Face.Bold);
            Volume(176,ref profile.music);Volume(242,ref profile.effects);
            bool toggled=false;
            toggled|=Toggle(308,"Âm thanh","Nghe","Tắt tiếng",ref profile.muted);
            toggled|=Toggle(374,"Triệu hồi 2D","Đầy đủ","Rút gọn",ref profile.shortEffects);
            toggled|=Toggle(440,"Chuyển động","Đầy đủ","Giảm",ref profile.reduced);
            toggled|=Toggle(506,"Gợi ý trên bàn","Tắt","Bật",ref profile.coach);
            Text(R(430,575,259,46),"Nửa sân của bạn",18,Ivory,Face.Bold);
            if(RoomLocked)Mid(R(715,575,448,47),"Đổi nửa sân trước khi mở phòng",16,Pale,Face.Plain);
            else{
                if(Tab(R(715,575,217,47),"Toàn cầu",profile.skin==0)){profile.skin=0;toggled=true;}
                if(Tab(R(946,575,217,47),"Phố đèn lồng",profile.skin==1)){profile.skin=1;toggled=true;}
            }
            Text(R(430,638,259,46),"Rung bàn",18,Ivory,Face.Bold);
            for(int i=0;i<3;i++)
                if(Tab(R(715+153*i,638,144,46),i==0?"Đầy đủ":i==1?"Nhẹ":"Tắt",profile.shake==i)){
                    profile.shake=i;toggled=true;
                }
            if(toggled){Apply();SaveProfile();}
            if(Button(R(433,702,344,47),Screen.fullScreen?"Cửa sổ  /  F11":"Toàn màn hình  /  F11",null,true,16))ToggleScreen();
            if(Button(R(795,702,367,47),"Đã xong",Mint,true,17))ClosePopup();
            Para(R(435,761,724,55),"Giảm chuyển động sẽ tắt rung bàn và rút gọn hiệu ứng. Tắt rung riêng vẫn giữ phần trình diễn 2D.",16,Pale);
        }
        bool Toggle(float y,string name,string no,string yes,ref bool value)
        {
            Text(R(432,y,270,47),name,18,Ivory,Face.Bold);
            if(Tab(R(715,y,217,47),no,!value)){value=false;return true;}
            if(Tab(R(946,y,217,47),yes,value)){value=true;return true;}
            return false;
        }
        void Volume(float y,ref float value)
        {
            var before=value;
            int amount=Mathf.RoundToInt(value*100);
            if(Arrow(R(714,y,46,46),-1,value>0)){value=Mathf.Max(0,value-.1f);Apply();}
            if(Arrow(R(1116,y,46,46),1,value<1)){value=Mathf.Min(1,value+.1f);Apply();}
            Box(R(782,y+18,231,10),Card,4);
            Box(R(782,y+18,231*value,10),Mint,4);
            if(Hit(R(782,y,231,46),"Âm lượng")){value=Mathf.Clamp01((Mouse.x-782)/231);Apply();}
            if(before!=value)profileDirty=true;
            Mid(R(1024,y,83,46),amount+"%",18,Ivory);
        }
        static readonly string[] lessons={"Mục tiêu","Đặt và gọi bài","Giao tranh","Đáp trả","Bộ phụ","Lối chơi khác","Phối hợp","Thao tác"};
        static readonly string[] guidance={
            "Mỗi bên có 8.000 LP. Đưa LP của đối thủ về 0 hoặc khiến họ hết bài khi phải rút. Bộ Phong Ấn còn có đường thắng riêng.\n\nMỗi bên bắt đầu với 5 lá rồi rút 1 đầu lượt của mình. Cả hai được bảo đảm có quái cấp thấp ở tay đầu nếu bộ cho phép. Lượt mở màn chưa được đánh.",
            "Kéo lá vào ô sáng. Lăn chuột hoặc nhấn R để đổi cách, chuột phải để hủy. Hoặc bấm lá rồi bấm ô sáng. Nút vàng dùng đích đang chọn, bạn cũng có thể kéo nút đó tới ô khác.\n\nQuái ở hàng trước, phép và bẫy đặt ở hàng sau. Quái cấp 5–6 thường cần một vật hiến tế. Từ cấp 7, thường cần hai. Không được dùng bẫy ngay trong lượt đặt.",
            "Từ lượt 2 có thể vào Giao tranh. Kéo quái thế công đến mục tiêu, hoặc bấm lần lượt hai lá. Nếu bên kia trống quái, đánh thẳng vào linh thú dưới thanh LP.\n\nSo công với công khi hai quái cùng tấn công. Với mục tiêu nằm ngang, so công với thủ. Số ở trái là công, số ở phải là thủ. Sau giao tranh, bạn có thể vào Chính 2 rồi kết thúc lượt.",
            "Khi có lá đáp trả hợp lệ, trò chơi dừng và cho bạn chọn. Dùng lá đang sáng hoặc bấm Không đáp trả. Mắt xích cuối được xử lý trước.\n\nTrả chi phí trước. Nếu lá bị chặn, chi phí vẫn mất. Một số lá cho phép đáp trả từ tay khi bạn không có quái trong lượt của đối thủ.",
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
        void Detail()
        {
            int id=seeSource?detailPiece:inspectId;
            var card=db.cards[id];
            Sheet(R(253,46,1094,808),seeSource?"GỐC MEME":"CHI TIẾT LÁ BÀI");
            if(seeSource)Picture(R(290,151,414,667),prints.Reference(id),null,17);
            else{
                prints.InspectFace(R(290,151,414,667),id,false);
                Text(R(833,70,408,41),"Kéo lá để nghiêng",16,Mint,Face.Bold,TextAnchor.MiddleRight,false,12);
            }
            float x=741;
            if(seeSource){
                detailPiece=db.Evidence(id).Draw(x,154,538,577,db,prints,id);
                if(Button(R(x,756,542,57),"Về chi tiết lá",Mint,true,19))seeSource=false;
                return;
            }
            if(Button(R(x+253,756,289,57),"Quay lại",Mint,true,19)){ClosePopup();return;}
            if(Button(R(x,756,241,57),"Gốc meme",null,true,18)){
                detailPiece=id;seeSource=true;
                return;
            }
            Text(R(x,161,540,37),card.original.code+"    /    "+card.original.rarity+"    /    "+card.Kind.ToUpperInvariant(),17,Mint,Face.Bold);
            Text(R(x,209,542,94),card.Name,31,Ivory,Face.Smash,TextAnchor.MiddleLeft,true,16);
            Text(R(x,296,540,34),card.role+"    /    "+card.theme,19,Sun,Face.Bold,TextAnchor.MiddleLeft,false,14);
            Text(R(x,333,540,30),card.GroupNames,17,Sky,Face.Bold,TextAnchor.MiddleLeft,false,12);
            Para(R(x,372,533,201),card.text,22,Ivory,Face.Plain,14);
            if(!string.IsNullOrEmpty(card.recipe)){
                Text(R(x,577,531,34),"Điều kiện",16,Mint,Face.Bold);
                Para(R(x,620,538,108),card.recipe,17,Pale,Face.Plain,12);
            }
        }
        void LogPanel()
        {
            Sheet(R(338,80,924,744),"NHẬT KÝ TRẬN ĐẤU");
            int pages=Math.Max(1,(history.Count+9)/10);
            logPage=Scroll(R(371,184,857,511),logPage,pages);
            for(int n=0;n<10;n++){
                int k=history.Count-1-logPage*10-n;
                if(k<0)break;
                float y=190+n*51;
                Box(R(376,y,852,46),n%2==0?Card:Night,5);
                int side=historyTeam[k];
                Text(R(392,y,122,47),side==LinkEvent?"LAN":side==0?"Bạn":"Đối thủ",16,side==LinkEvent?Sun:Team(side),Face.Bold);
                Text(R(505,y,697,47),history[k],17,Ivory,Face.Plain,TextAnchor.MiddleLeft,false,12);
            }
            logPage=G.Page(R(389,729,236,46),logPage,pages);
            if(Button(R(943,730,274,46),"Quay lại",Mint))ClosePopup();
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
                if(zone==Zone.Grave)return AimAt(zone,side,idx)>=0;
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

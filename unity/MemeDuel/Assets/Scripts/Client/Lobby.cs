using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool spinPet,settingsAway,freePending,storyPending;
        int petCue,deckPage,chaptersPick;
        static readonly string[] PetNotes={
            "Bình luận viên tam thể. Ngồi đâu, chỗ đó thành bàn phím.",
            "Một chiếc máy chơi game đang học cách thổi nến.",
            "Đã mua trà. Có thể bình tĩnh trước mọi biến cố.",
            "Quán quân đua ghế văn phòng. Không ai chắc cậu ấy có bằng lái."
        };
        static readonly string[] HeroNames={"Mướp Atlas","Bit Nova","Yuzu Zen","Quạc Nitro"};
        static readonly string[] CueNames={"Mừng ra bài","Cổ vũ","Tấn công","Mất LP","Hồi LP","Lật bẫy","Thắng","Thua","Chào"};
        // IMGUI adds glyphs on first measurement. Use short runs while the
        // player is reading the menu, not a whole font atlas in one frame.
        int labelBatch, labelOffset;
        const string Digits = "0123456789";
        const string Codes = "ABCDEFGHIJKLMNOPQRSTUVWXYZ" + Digits + "-";
        const string Titles = Codes + "abcdefghijklmnopqrstuvwxyz Đđàáảãạăắằẳẵặâấầẩẫậèéẻẽẹêếềểễệ" +
            "ìíỉĩịòóỏõọôốồổỗộơớờởỡợùúủũụưứừửữựỳýỷỹỵ…·/×";
        static readonly (Face face, int px, string glyphs)[] MenuLabels = {
            (Face.Bold, 16, Titles),
            (Face.Bold, 14, Titles),
            (Face.Bold, 12, Codes),
            (Face.Bold, 13, "BỘ ĐANG XEM ×" + Digits),
            (Face.Bold, 17, Titles),
            (Face.Bold, 15, Titles),
            (Face.Plain, 15, Titles),
            (Face.Plain, 17, Titles),
            (Face.Smash, 37, "KHO BÀI"),
            (Face.Smash, 20, "SỬA BỘ"),
            (Face.Smash, 19, Titles),
            (Face.Bold, 18, Titles + "LÁ"),
        };
        void PrepareLabels()
        {
            if (Event.current.type != EventType.Repaint || Time.frameCount < 6 ||
                labelBatch == MenuLabels.Length || libraryRoom != null) return;
            var label = MenuLabels[labelBatch];
            int count = Math.Min(8, label.glyphs.Length - labelOffset);
            Width(label.glyphs.Substring(labelOffset, count), label.px, label.face);
            labelOffset += count;
            if (labelOffset == label.glyphs.Length) { labelBatch++; labelOffset = 0; }
        }

        void Landing()
        {
            PrepareLabels();
            Picture(R(0,0,1600,900),Tile(profile.skin==0?"global-menu":"menu"));
            if(profile.skin!=0)Box(R(0,0,626,900),C(0x07132b,.56f));
            float x=88;
            Picture(R(x-7,55,64,64),Tile("duo"));
            Text(R(x+65,63,325,47),"MÙA 01    /    ĐẤU TRƯỜNG MEME",16,Ivory,Face.Bold);
            float dy=profile.reduced?0:Mathf.Sin(uiTime*1.31f)*3;
            var prev=GUI.matrix;
            G.Rotate(-5,new Vector2(331,259));
            Picture(R(62,129+dy,517,289),Tile("meme-duel-stack"));
            GUI.matrix=prev;
            Text(R(x,422,545,40),"RA BÀI. BẺ LÁI. BẬT CƯỜI.",25,Mint,Face.Smash);
            if(Button(R(x,471,460,51),"HƯỚNG DẪN CHƠI",Sky,true,21,true)){OpenAcademy();return;}
            if(Button(R(x,532,460,54),storyPending?"TIẾP TỤC CÂU CHUYỆN":"CHƠI CỐT TRUYỆN",Sun,true,23,true)){
                if(storyPending)LoadGame("chapter");else BeginLines(profile.unlocked,0);
            }
            if(Button(R(x,599,223,54),freePending?"TIẾP TỤC ĐẤU TỰ DO":"ĐẤU TỰ DO",Mint,true,20,true)){
                if(freePending)LoadGame("table");else GoSetup(OpenVerified);
            }
            if(Button(R(x+237,599,223,54),"ĐẤU VỚI BẠN",Sky,true,20,true))GoRooms();
            if(Button(R(x,666,223,53),"Kho bài",null,true,18))OpenLibrary(false);
            if(Button(R(x+237,666,223,53),"Linh thú",null,true,18)){wardrobeFromSetup=false;Change(Place.Mascots);}
            if(Button(R(x,735,223,53),"Danh sách tập"))Change(Place.Chapters);
            if(Button(R(x+237,735,223,53),"Xem triệu hồi"))Change(Place.Archive);
            LanguageButton(R(1057,28,253,44));
            if(Button(R(1324,28,122,44),"Tùy chọn",null,true,15))Pop(Overlay.Options);
            if(Button(R(1460,28,108,44),"Thoát",null,true,15))Pop(Overlay.ConfirmQuit);
            if(freePending){
                if(Button(R(x,818,176,41),"Chọn trận mới",null,true,15))GoSetup(OpenVerified);
            }else{
                if(Button(R(x,817,274,43),OpenVerified?StockLabel:FullArtLabel,null,true,16,true))GoSetup(!OpenVerified);
            }
            if(Button(R(x+293,817,167,43),"Tra cứu luật",null,true,16))Pop(Overlay.Help);
        }
        void GoSetup(bool fullArt=false)
        {
            curatedMatch=fullArt;
            settingsAway=false;deckPage=profile.home/10;episode=-1;Change(Place.Setup);
        }
        void DarkBackdrop()
        {
            Picture(R(0,0,1600,900),Tile(profile.skin==0?"global-board":"board"),C(0x666282));
            Box(R(0,0,1600,900),C(0x050e2a,.80f));
        }
        void Header(string caption,bool onRoom=false)
        {
            if(!onRoom)DarkBackdrop();
            if(Arrow(R(48,41,52,50),-1))Back();
            Picture(R(124,46,238,40),Tile("meme-duel"));
            Box(R(395,46,2,39),Thin);
            Text(R(428,34,799,60),caption,30,Ivory,Face.Smash);
            if(Button(R(1240,43,148,44),"Cách chơi",null,true,16))Pop(Overlay.Help);
            if(Button(R(1404,43,144,44),"Tùy chọn",null,true,16))Pop(Overlay.Options);
            Box(R(48,116,1500,2),Thin);
        }
        void StockPicks(int selected)
        {
            for(int row=0;row<10;row++){
                int n=deckPage*10+row;
                if(n>=db.decks.Length)break;
                var plan=db.plans[n];
                var here=R(49,210+row*55,644,50);
                bool sel=n==selected&&(settingsAway||profile.custom==null);
                var col=settingsAway?Rose:Mint;
                Border(here,sel?C(0x183958):Hot(here)?C(0x24365e):Panel,sel?col:Thin,8,sel?2:1);
                Mid(R(here.x+8,here.y,57,50),(n+1).ToString("00"),25,sel?col:Mute,Face.Number);
                Text(R(here.x+74,here.y,355,50),db.decks[n].name,18,sel?Ivory:Pale,Face.Bold,TextAnchor.MiddleLeft,false,14);
                if(!settingsAway&&Learned(n))Mid(R(here.x+392,here.y,86,50),"Đã tập",13,Mint);
                Right(R(here.x+483,here.y,134,50),plan.theme,15,sel?col:Pale,Face.Bold,12);
                if(Hit(here,"deck "+n)){
                    if(settingsAway)profile.away=n;
                    else{profile.home=n;profile.custom=null;}
                    selected=n;SaveProfile();
                }
            }
            int pages=(db.decks.Length+9)/10;
            deckPage=G.Page(R(49,786,228,47),deckPage,pages);
            deckPage=Scroll(R(49,210,644,550),deckPage,pages);
            if(Button(R(300,786,393,47),"Chỉnh bộ trong kho bài",null,true,17,true))OpenLibrary(true);
        }
        void SetupPanel()
        {
            Header("ĐẤU TỰ DO");
            if(Tab(R(675,41,164,49),StockLabel,!curatedMatch))curatedMatch=false;
            if(Tab(R(847,41,170,49),FullArtLabel,curatedMatch))curatedMatch=true;
            Right(R(1025,44,186,44),curatedMatch?"Meme đã đối chiếu":"Đã tập "+(profile.learned?.Length??0)+" / "+db.decks.Length+" bộ",16,Mint,Face.Bold,13);
            if(Tab(R(49,143,319,54),"Bộ của bạn",!settingsAway)){settingsAway=false;deckPage=profile.home/10;}
            if(Tab(R(377,143,316,54),"Bộ của máy",settingsAway)){settingsAway=true;deckPage=profile.away/10;}
            if(curatedMatch)FullArtPicks();
            else StockPicks(settingsAway?profile.away:profile.home);
            int home=curatedMatch?db.decks.Length+pickHome:profile.home;
            int away=curatedMatch?db.decks.Length+pickAway:profile.away;
            int selected=settingsAway?away:home;
            var own=curatedMatch?db.PlayDeck(home):profile.custom??db.PlayDeck(home);
            var d=settingsAway?db.PlayDeck(away):own;
            var selectedPlan=db.PlayPlan(selected);
            var example=CoverCard(selected,d);
            Border(R(727,143,821,391),Panel,Thin,16);
            var face=R(751,166,215,346);
            prints.DrawFace(face,example,11);
            if(Hit(face,"Chi tiết chủ lực"))Inspect(example);
            float x=1000;
            var accent=settingsAway?Rose:Mint;
            Text(R(x,173,500,29),settingsAway?"ĐỐI THỦ":"BỘ ĐANG CHỌN",15,accent,Face.Bold);
            ReviewCount(d,R(x+232,173,266,29),true);
            Text(R(x,205,512,61),d.name,38,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,18);
            Text(R(x,271,320,33),d.main.Length+" lá chính    /    "+d.extra.Length+" lá phụ",18,Pale,Face.Bold);
            if(Button(R(1341,263,154,44),"Xem từng lá",null,true,16))OpenRoster(d);
            Box(R(x,322,493,1),Thin);
            bool custom=!settingsAway&&!curatedMatch&&profile.custom!=null;
            Para(R(x,344,506,99),custom?"Bộ tự chọn. Nhấn vào ảnh để xem hiệu ứng của lá đại diện.":selectedPlan.plan,20,Ivory,Face.Bold,15);
            Para(R(x,440,506,79),custom?"Mở kho bài để tiếp tục đổi lá.":selectedPlan.backup,17,Pale,Face.Plain,14);
            Text(R(733,552,805,56),own.name+"    /    "+db.PlayDeck(away).name,27,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,15);
            Text(R(735,613,140,48),"Đi trước",17,Pale,Face.Bold);
            for(int n=0;n<3;n++)if(Tab(R(884+221*n,613,212,48),n==0?"Bạn":n==1?"Đối thủ":"Ngẫu nhiên",profile.first==n))profile.first=n;
            Text(R(735,674,140,48),"Máy",17,Pale,Face.Bold);
            if(Tab(R(884,674,212,48),"Tập sự",profile.difficulty==3))profile.difficulty=3;
            if(Tab(R(1105,674,212,48),"Chiến thuật",profile.difficulty==1))profile.difficulty=1;
            if(Tab(R(1326,674,212,48),"Cao thủ",profile.difficulty==2))profile.difficulty=2;
            if(Button(R(730,763,230,70),"Linh thú  /  "+Names[profile.familiar],null,true,16)){
                wardrobeFromSetup=true;Change(Place.Mascots);
            }
            if(curatedMatch){
                if(Button(R(972,763,263,70),"Đổi hai bên"))(pickHome,pickAway)=(pickAway,pickHome);
            }else if(Button(R(972,763,263,70),profile.custom==null?"Học cách đánh":"Chọn bộ mẫu để học",null,profile.custom==null,17))
                ShowTraining(profile.home);
            if(Button(R(1247,763,294,70),"VÀO TRẬN",Sun,true,25,true)){RememberDecks();StartGame(-1);}
        }

        void Wardrobe()
        {
            Header("LINH THÚ",true);
            int which=stage.studioIndex;
            Mid(R(211,122,1178,75),(stage.Outfit?HeroNames[which]:Names[which]).ToUpperInvariant(),48,Pet(which),Face.Smash);
            Mid(R(167,196,1266,37),stage.Outfit?"Mẫu trưng bày 3D của "+Names[which]:PetNotes[which],20,Ivory,Face.Plain,14);
            for(int i=0;i<4;i++){
                Vector2 xy=stage.Outfit?new Vector2(344+i*304,0):stage.StudioPos(i);
                Rect pick=R(xy.x-160,238,320,416);
                if(!stage.Outfit && Hit(pick,"Thử "+Names[i])){
                    stage.spin=0;stage.studioIndex=i;stage.Preview(i,"tap");spinPet=false;
                }
                if(Tab(R(xy.x-114,612,228,49),Names[i]+(i==profile.familiar?"   • Đang dùng":""),which==i)){
                    stage.spin=0;stage.studioIndex=i;stage.Preview(i,"summon");spinPet=false;
                }
            }
            if(!stage.Outfit){
            if(Arrow(R(65,705,51,51),-1))petCue=(petCue+Motions.Length-1)%Motions.Length;
            if(Button(R(126,705,241,51),CueNames[petCue],null,true,18))stage.Preview(which,Motions[petCue]);
            if(Arrow(R(377,705,51,51),1))petCue=(petCue+1)%Motions.Length;
            }else Mid(R(65,705,363,51),"TRANG PHỤC 3D",20,Pale);
            if(Button(R(451,705,178,51),spinPet?"Dừng xoay":"Xoay 360°",null,!profile.reduced))spinPet=!spinPet;
            if(Button(R(642,705,255,51),stage.Outfit?"Bốn linh thú":"Xem trang phục 3D")){
                stage.spin=0;spinPet=false;stage.ShowOutfit(!stage.Outfit);
            }
            if(Button(R(1031,700,491,62),which==profile.familiar?"ĐANG ĐỒNG HÀNH":"CHỌN "+Names[which].ToUpperInvariant(),Mint,true,22,true)){
                profile.familiar=which;stage.Preview(which,"win");Apply();SaveProfile();Tell("Đã chọn "+Names[which]+".");
            }
            Text(R(67,797,182,46),"NỬA SÂN BẠN",17,Pale,Face.Bold);
            if(Tab(R(255,793,337,49),"Toàn cầu",profile.skin==0)){profile.skin=0;Apply();SaveProfile();}
            if(Tab(R(601,793,337,49),"Phố đèn lồng",profile.skin==1)){profile.skin=1;Apply();SaveProfile();}
            if(Button(R(1031,791,491,54),"Đấu tự do",null,true,18,true))GoSetup(wardrobeFromSetup?curatedMatch:OpenVerified);
        }
        int animatedTotal=-1;
        int AnimatedTotal=>animatedTotal<0?(animatedTotal=Array.FindAll(db.cards,c=>SpotlightArt.Supports(c.original.code)).Length):animatedTotal;
        int clipPage;
        const int RecordingShelf=3;
        // IDs are stable in replays, display order groups summons, portraits and combat.
        static readonly int[] clipOrder={0,1,2,3,4,5,18, 9,10,11,15,16,17, 6,7,12,13,8,14};
        static readonly int[] clipStartAt={0,7,13,19};
        int runAt=-1;
        static readonly string[] clipTitles={
            "Dung hợp","Đồng bộ","Xyz","Nghi lễ","Link","Con lắc","Bốn mắt xích","Phản đòn từ tay","Phá Phong Ấn",
            "Cú đáp hạng nặng","Treo mình trên mép","Mèo gật gù","Đối đầu","Đánh trực tiếp","Đòn quyết định",
            "Mắt rưng rưng","Doge và Cheems","Buông tay","Hiến tế"
        };
        static readonly string[] clipCovers={
            "BR-E4","MM-E1","CE1-SV-E1","PK5","AH-E2","DD3","BR-17","LK-02","X1",
            "MM-E4","MM-E2","CE1-MM-E1","MM-03","CE1-MM-E1","LC1",
            "TG-E3","Q16","DD23","BR-02"
        };
        void ArchiveArt(float x,float y,string code,Color tint)
        {
            // The grid uses the same approved square as the album. Loading a
            // full print waits until the actual replay or a private override.
            var box=R(x+15,y+15,123,123);
            Box(box,Alpha(tint,.52f),3);
            prints.Artwork(Inset(box,2),db.Id(code));
        }

        void Archive()
        {
            Header("SÂN KHẤU TRIỆU HỒI");
            if(Button(R(957,43,266,44),stage.Selection==null?"Clip X1 của bạn":"Căn lại clip X1",Sun,true,17,true)){OpenClipRoom();return;}
            if(Tab(R(51,136,245,50),"Triệu hồi",clipPage==0))clipPage=0;
            if(Tab(R(309,136,245,50),"Tranh động 2D",clipPage==1))clipPage=1;
            if(Tab(R(567,136,304,50),"Giao tranh và đáp trả",clipPage==2))clipPage=2;
            if(Tab(R(884,136,251,50),"Ván đã chơi",clipPage==RecordingShelf)){clipPage=RecordingShelf;RefreshRecordings();}
            if(clipPage==RecordingShelf){Right(R(1150,136,384,50),"Lưu trên máy này",17,Pale);Recordings();return;}
            if(Button(R(1162,136,383,50),"Phát liên tục  ·  "+reel.clips.Length+" cảnh",Mint,true,18,true)){PlayClip(clipOrder[0],true);return;}
            int first=clipStartAt[clipPage],end=clipStartAt[clipPage+1];
            for(int k=first;k<end;k++){
                int i=clipOrder[k];
                var e=reel.clips[i];
                int j=k-first;
                float x=53+(j%3)*504, y=208+j/3*168;
                var rect=R(x,y,485,153);
                var color=i<6?StylesColor[i]:i==18?StylesColor[6]:i==6||i==12?Rose:i==7||i==13?Sky:i==8||i==14?Sun:Mint;
                bool hot=Hot(rect);
                Border(rect,hot?C(0x243769):Panel,hot?color:Thin,14,2);
                ArchiveArt(x,y,clipCovers[i],color);
                Text(R(x+154,y+13,247,38),(k+1).ToString("00"),25,color,Face.Number);
                Text(R(x+154,y+49,286,49),clipTitles[i],26,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,17);
                Text(R(x+154,y+101,311,30),e.label,16,Pale,Face.Bold,TextAnchor.MiddleLeft,false,12);
                Chevron(new Vector2(x+450,y+33),1,color);
                if(Hit(rect,clipTitles[i])){PlayClip(i);return;}
            }
            bool combat=clipPage==2;
            if(clipPage==0){
                var feature=R(557,544,989,153);
                bool active=Hot(feature);
                Border(feature,active?C(0x353050):C(0x201e3b),active?Sun:C(0x756441),14,2);
                ArchiveArt(feature.x,feature.y,"X1",Sun);
                Text(R(711,560,473,34),"X1 – X6    /    ĐỦ SÁU MẢNH",17,Sun,Face.Bold);
                Text(R(711,591,475,47),"Vũ Công Người Brazil",29,Ivory,Face.Smash);
                Text(R(711,643,505,32),profile.reduced?"Đang giảm chuyển động. Clip X1 sẽ không phát.":
                    stage.ClipUnavailable?"Clip X1 không khả dụng. Dùng sáu lá trong kho.":
                    stage.Selection==null?"Thắng ngay khi đủ sáu mảnh trên tay và ngửa trên sân.":"Đã chọn clip X1 trên máy cho lần chơi này.",
                    16,Pale,Face.Bold,TextAnchor.MiddleLeft,false,13);
                var call=R(1233,592,284,57);
                Box(call,active?Ivory:Sun,9);
                Mid(R(1238,592,238,57),"Xem Phá Phong Ấn",20,Ink,Face.Smash);
                Chevron(new Vector2(1486,620),1,Ink);
                if(Hit(feature,"Xem Phá Phong Ấn")){TrySealReplay();return;}
            }else{
                Border(R(53,545,1493,150),Panel,Thin,13);
                ArchiveArt(53,544,combat?"LK-02":"MM-E1",Mint);
                Text(R(207,562,845,48),combat?"Ai đáp trả sau sẽ xử lý trước":"Tìm thêm tranh động trong mục Triệu hồi",25,Mint,Face.Smash);
                Text(R(207,615,816,51),combat?"Tạm dừng ở từng mắt xích để xem chi phí, mục tiêu và sát thương.":
                    "Khi bạn thay ảnh, game sẽ dùng toàn bộ mặt lá đã chỉnh.",17,Pale,Face.Bold,TextAnchor.MiddleLeft,true,14);
            }
            if(combat){
                if(Button(R(1072,590,202,58),"Xem luật")){Pop(Overlay.Help);return;}
                if(Button(R(1287,590,234,58),"Đấu tự do")){GoSetup(OpenVerified);return;}
            }else if(clipPage==1){
                if(Button(R(1072,590,202,58),"Hoàng Thượng")){PlayClip(1);return;}
                if(Button(R(1287,590,234,58),"The Cat King")){PlayClip(10);return;}
            }
            Text(R(57,740,713,39),clipPage==0?"7 cách triệu hồi":clipPage==1?AnimatedTotal+" lá có tranh chuyển động riêng":"Phát lại từ nước đi thật trong ván đấu",22,Mint,Face.Smash);
            Text(R(57,789,839,45),"Dùng phím mũi tên để xem từng nước. Phím cách để tạm dừng, Esc để bỏ qua.",17,Pale);
            if(Button(R(844,761,289,60),clipPage==1?"Mở kho tranh 2D":"Xem kho bài")){
                bool animated=clipPage==1;OpenLibrary(false);
                if(animated)libraryRoom.AnimatedArt();
                return;
            }
            if(Button(R(1149,761,390,60),"Xem ván gần nhất",Sun,Journal.Has("last"),21,true))PlayClip(reel.clips.Length);
        }
    }
}

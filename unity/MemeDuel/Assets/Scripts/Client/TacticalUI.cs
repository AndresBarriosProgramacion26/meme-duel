using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        string PendulumWindow()
        {
            var supports=Board.sides[0].supports;
            int Scale(Support s)=>s.id<0||s.hidden?0:db.cards[s.id].scale;
            int l=Scale(supports[0]),r=Scale(supports[supports.Length-1]);
            int lo=Math.Min(l,r)+1,hi=Math.Max(l,r)-1;
            if(l==0||r==0||hi<lo)return "";
            return lo==hi?"Gọi cấp "+lo:"Gọi cấp "+lo+"–"+hi;
        }
        string PhaseWait=>Board.Over?"Đã phân thắng bại":
            NetworkMatch?RoomWait:"Đối thủ đang chọn…";
        void PhaseButtons()
        {
            const float x=1301,w=274;
            Color col=Team(Board.active);
            Border(R(x,370,w,85),Panel,Thin,12);
            Text(R(x+16,376,w-32,24),"LƯỢT "+Board.turn+"    /    "+(Board.active==0?"BẠN":"ĐỐI THỦ"),14,col,Face.Bold);
            Text(R(x+15,397,w-30,41),Board.chain.Length>0?"Đáp trả":Phase(Board.phase),27,Ivory,Face.Smash);
            int stageNo=Board.phase=="main"?0:Board.phase=="battle"?1:Board.phase=="encore"?2:3;
            for(int j=0;j<4;j++)Box(R(x+16+62*j,440,56,5),j<=stageNo?col:Thin,2);
            if(human){
                int go=Verb("battle"),end=Verb("end");
                if(go<0)go=Verb("encore");
                if(go<0)go=Verb("pass");
                if(go<0)go=Verb("stoppendulum");
                if(go>=0&&Button(R(x,466,w,45),VerbLabel(go),Mint,canPlay,16,true)){
                    Do(go);
                    return;
                }
                if(end>=0&&Button(R(x,go>=0?519:466,w,45),"Kết thúc lượt",go<0?Sun:(Color?)null,canPlay,16,true)){
                    AskEnd(end);return;
                }
                if(Board.phase=="discard")Mid(R(x,468,w,42),"Bỏ "+Math.Max(1,Board.sides[0].hand.Length-6)+" lá",18,Sun);
            }else{
                Box(R(x,466,w,47),Fade,8);
                Mid(R(x,466,w,47),PhaseWait,16,Ivory);
            }
            if(isHint&&!string.IsNullOrEmpty(reasonHint)){
                const float start=573;
                Border(R(x,start,w,731-start),Panel,Sun,12);
                var practiceLine=Training?Lesson():null;
                string title=practiceLine!=null?"BƯỚC "+(Board.rev+1)+" / "+practiceLine.hints.Length:
                    episode<0?"GỢI Ý":"TẬP "+(episode+1).ToString("00")+"    /    GỢI Ý";
                Text(R(1317,start+7,244,25),title,14,Sun,Face.Bold);
                Para(R(1317,start+35,242,89),reasonHint,16,Ivory,Face.Plain,12);
                Text(R(1317,697,242,27),"Enter để xác nhận",14,Mint,Face.Bold);
            }
            bool quick=canPlay&&hasChoice&&selectedId>=0&&picked>=0&&methods.Count>1&&!isHint;
            if(quick){
                Border(R(1301,580,274,155),Panel,Thin,10);
                Text(R(1317,590,238,23),"CHỌN CÁCH RA BÀI",13,Sky,Face.Bold);
                int first=moveGroup/2*2;
                for(int j=0;j<2&&first+j<methods.Count;j++){
                    int n=first+j;
                    var caption=VerbLabel(methods[n].choices[0]);
                    var spot=R(1314,622+50*j,248,41);
                    bool active=moveGroup==n;
                    Border(spot,active?C(0x163e4a):Hot(spot)?Card:Night,active?Mint:Thin,7,active?2:1);
                    Mid(Inset(spot,3),caption,15,active?Mint:Ivory,Face.Bold,12);
                    if(Hit(spot,"Đổi cách "+n)){SetMethod(n);return;}
                }
                if(methods.Count>2&&Button(R(1500,588,62,27),"Tiếp",null,true,13)){
                    SetMethod((first+2)%methods.Count);return;
                }
            }else if(canPlay&&Board.actor==0&&!isHint&&profile.coach&&Board.chain.Length==0&&Board.phase!="discard"){
                Border(R(1301,587,274,81),Fade,Thin,9);
                Text(R(1316,593,245,25),Board.phase=="battle"?"KÉO ĐỂ TẤN CÔNG":"KÉO THẢ LÁ BÀI",14,Mint,Face.Bold);
                Para(R(1316,621,243,44),Board.phase=="battle"?"Kéo quái của bạn đến mục tiêu.":"Kéo lá vào ô sáng. Lăn chuột hoặc nhấn R để đổi cách.",15,Pale,Face.Plain,12);
            }
            if(Button(R(1301,745,274,52),"Gợi ý nước đi   [H]",null,canPlay,16))Hint();
            if(Button(R(1301,811,133,46),"Bộ phụ",null,true,15))OpenPile(0,Zone.Extra);
            if(Button(R(1445,811,130,46),"Khu loại",null,true,15))OpenPile(0,Zone.Out);
            if(!quick&&Board.active==0&&Board.phase=="main"&&!(isHint&&!string.IsNullOrEmpty(reasonHint))){
                Box(R(1301,688,274,39),Fade,8);
                Mid(R(1308,691,260,33),Board.sides[0].normal>0?"Còn "+Board.sides[0].normal+" lần gọi thường":"Đã dùng lượt gọi thường",15,Ivory);
            }
        }
        void AskEnd(int n)
        {
            bool left=false;
            foreach(var a in Board.actions)if(a.verb=="summon"||a.verb=="attack"||a.verb=="fuse"||a.verb=="ritual"||a.verb=="merge"||
                a.verb=="special"||a.verb=="pendulum"){
                left=true;break;
            }
            if(left)Pop(Overlay.EndTurn);else Do(n);
        }
        void ContextTips()
        {
            if(!profile.coach && !Board.pendulum && Board.phase!="discard")return;
            bool first=Board.turn==1;
            string a,b;
            if(!human){a=NetworkMatch?PhaseWait:"Lượt của máy";b="Bạn vẫn xem được bài ngửa, khu mộ và nhật ký.";}
            else if(Board.pendulum||Verb("pendulum")>=0){
                a=PendulumWindow();if(a.Length==0)a="Gọi con lắc";
                b=Board.pendulum?"Chọn quái từ tay hoặc thang ngửa ở bộ phụ. Bấm Dừng gọi con lắc khi xong.":
                    "Hai thang đã sẵn sàng. Chọn quái trên tay hoặc thang ngửa trong bộ phụ rồi chọn Con lắc.";
            }
            else if(Board.phase=="discard"){a="Dọn tay";b="Chọn từng lá để bỏ xuống mộ. Bạn được giữ tối đa 6 lá.";}
            else if(Board.phase=="battle"){a="Chọn quái";b="Kéo quái sang mục tiêu. Khi được đánh trực tiếp, kéo tới linh thú dưới thanh LP đối thủ.";}
            else if(Verb("fuse")>=0||Verb("merge")>=0){
                a="Có thể ghép bài";b="Mở bộ phụ để xem quái đủ nguyên liệu. Chọn cách ghép và ô hạ xuống.";
            }else if(first){a="Mở màn";b="Kéo lá từ tay vào ô sáng. Bạn được đặt bẫy ngay. Từ lượt 2 mới có thể đánh.";}
            else{a=Board.phase=="encore"?"Chính 2":"Đến lượt bạn";b="Viền sáng cho biết có thể dùng lá. Bấm phải để đọc kỹ. Phím H gợi ý một nước đi.";}
            Border(R(23,203,269,222),C(0x081330,.94f),Thin,12);
            Racing(43,230,13,Mint);
            Text(R(42,258,231,40),a,23,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,17);
            Para(R(42,306,230,109),b,16,Pale,Face.Plain,14);
            if(Button(R(24,440,268,43),"Cách chơi",null,true,15))Pop(Overlay.Help);
        }
        void ResponseInfo()
        {
            var a=Board.chain[Board.chain.Length-1];
            Border(R(21,154,278,339),Panel,Team(a.side),12);
            Mid(R(34,163,252,37),human?"Đến lượt phản ứng":"Đang nối chuỗi",19,Sun,Face.Smash);
            Text(R(37,204,243,49),db.Name(a.id),20,Ivory,Face.Bold,TextAnchor.UpperLeft,true,14);
            if(a.id>=0)SummaryText(R(37,256,243,110),db.cards[a.id].text,14,Pale);
            Text(R(37,367,243,60),OpeningAction(),15,Sun,Face.Bold,TextAnchor.MiddleLeft,true,11);
            if(human){
                int response=Array.FindIndex(Board.actions,t=>t.verb!="pass");
                if(response>=0&&Button(R(40,432,240,46),"Chọn lá đáp trả",Mint,canPlay,16))
                    Select(Source(Board.actions[response]),0,Board.actions[response].from,response);
            }
        }
        void ChainCounter()
        {
            int n=Board.chain.Length;
            float y=82;
            var link=Board.chain[n-1];
            float w=Mathf.Clamp(Width(db.Name(link.id),17,Face.Bold)+182,318,672);
            Border(R(800-w/2,y,w,52),Panel,Team(link.side),9);
            Text(R(817-w/2,y,94,51),"Chuỗi "+n,16,Team(link.side),Face.Bold);
            Text(R(920-w/2,y,w-141,51),db.Name(link.id),17,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
            Chevron(new Vector2(800+w/2-19,y+26),1,Team(link.side),6);
            if(Hit(R(800-w/2,y,w,52),"Xem chuỗi")){chainPage=(n-1)/5;Pop(Overlay.Chain);}
            DrawThreat();
        }
        void HoverCard(int id)
        {
            var display=R(58,155,196,196f*Prints.FaceH/Prints.FaceW);
            Box(Inset(display,-5),Ink,11);
            prints.DrawFace(display,id,8);
            Mid(R(16,474,280,24),"Chuột phải để xem lớn",14,Pale);
        }
        static Rect MethodArrow(int sign)=>R(sign>0?249:33,302,35,35);
        static Rect CostArrow(int sign)=>R(sign>0?249:33,343,35,32);
        void CommandPanel()
        {
            var shade=isHint?Sun:Mint;
            Border(R(20,152,276,341),Panel,Alpha(shade,.79f),14);
            Text(R(35,159,192,28),isHint?"GỢI Ý":"ĐANG CHỌN",14,shade,Face.Bold);
            if(Button(R(247,159,36,28),"×",null,true,18)){GUIReset();return;}
            if(selectedId<0){
                if(picked<0)return;
                Text(R(37,207,239,68),VerbLabel(picked),24,Ivory,Face.Smash,TextAnchor.MiddleLeft,true,15);
                Para(R(37,284,239,133),"Máy đề xuất nước này theo bài trên tay và tình trạng công khai trên sân. Bạn vẫn có thể chọn hành động khác.",16,Pale);
                if(Button(R(33,435,250,45),VerbLabel(picked),Sun,canPlay,17,true))Do(picked);
                return;
            }
            var c=db.cards[selectedId];
            var card=R(34,196,60,96);
            prints.DrawFace(card,selectedId,5);
            if(Hit(card,"Phóng to"))Inspect(selectedId);
            Text(R(107,193,174,45),c.Name,17,Ivory,Face.Bold,TextAnchor.UpperLeft,true,12);
            Text(R(107,234,174,23),c.Kind+" • "+c.role,13,shade,Face.Bold,TextAnchor.MiddleLeft,false,11);
            if(Button(R(107,261,174,31),"Chi tiết",null,true,14))Inspect(selectedId);
            if(picked<0){
                SummaryText(R(35,305,246,112),c.text,14,Pale);
                Para(R(35,423,246,59),Board.actor==0?"Chưa có nước hợp lệ cho lá này trong pha hiện tại.":"Chờ tới lượt của bạn.",15,Sun,Face.Bold);
                return;
            }
            const float y=302;
            if(methods.Count>1){
                if(Arrow(MethodArrow(-1),-1))SetMethod((moveGroup+methods.Count-1)%methods.Count);
                if(Arrow(MethodArrow(1),1))SetMethod((moveGroup+1)%methods.Count);
                Mid(R(70,y-3,177,25),VerbLabel(picked),15,Mint,Face.Bold,11);
                Mid(R(70,y+18,177,19),"Cách "+(moveGroup+1)+" / "+methods.Count,11,Pale);
            }else Mid(R(32,y,252,34),VerbLabel(picked),17,Mint,Face.Bold,12);
            var method=methods[moveGroup];
            int options=method.payment.Count;
            string cost=Cost(picked);
            if(cost.Length>0){
                if(options>1){
                    if(Arrow(CostArrow(-1),-1))SetPayment((paymentIndex+options-1)%options);
                    if(Arrow(CostArrow(1),1))SetPayment((paymentIndex+1)%options);
                }
                if(Button(R(73,343,170,32),options>1?"Nhóm "+(paymentIndex+1)+" / "+options:"Xem nguyên liệu",null,canPlay,14))OpenPayments();
                Mid(R(33,376,251,20),Cost(picked),13,Ivory,Face.Plain,10);
            }else if(Board.actions[picked].verb=="pendulum"){
                Mid(R(33,344,251,24),PendulumWindow(),16,Mint);
                Mid(R(33,368,251,23),"Quái đã chọn    /    Cấp "+c.level,14,Pale);
            }else SummaryText(R(33,341,251,52),c.text,13,Pale);
            var targets=Targets();
            int m=targets.Count;
            if(m>1){
                int r=targets.IndexOf(picked);
                if(Arrow(R(33,397,35,34),-1))ChangeTarget(targets[(r+m-1)%m]);
                if(Arrow(R(249,397,35,34),1))ChangeTarget(targets[(r+1)%m]);
            }
            string target=TargetText(picked);
            if(m>1)target=(targets.IndexOf(picked)+1)+"/"+m+"  "+TargetText(picked);
            Text(R(m>1?70:33,394,m>1?176:250,41),target,14,Sun,Face.Bold,TextAnchor.MiddleCenter,true,10);
            var command=R(33,438,250,43);
            if(canPlay&&methods.Count>0&&HoldCard(command,selectedZone,selectedSide,selectedIndex,selectedId,false,true))return;
            if(Button(command,VerbLabel(picked),Sun,canPlay,17,true))Do(picked);
        }
        void ReplayControls()
        {
            bool done=Board.rev>=endStep&&!stage.Busy&&!waitingForSeal;
            string name=FromAlbum?db.Name(exampleId):archivePick<reel.clips.Length?reel.clips[archivePick].label:probeName??"Ván gần nhất";
            Border(R(25,151,267,343),Panel,Thin,14);
            Text(R(45,172,133,32),FromAlbum?"VÍ DỤ":runAt>=0?"CẢNH "+(runAt+1)+" / "+clipOrder.Length:"PHÁT LẠI",15,Mint,Face.Bold);
            if(Button(R(191,166,79,37),RateLabel(),null,true,15))NextRate();
            Text(R(45,210,223,86),name,25,Ivory,Face.Smash,TextAnchor.UpperLeft,true,17);
            Mid(R(43,289,232,40),FromAlbum?(Board.rev-clipStart)+"  /  "+(endStep-clipStart):Board.rev+"  /  "+endStep,25,Pale,Face.Number);
            Box(R(48,332,216,4),Thin);
            Box(R(48,332,216*(Board.rev-clipStart)/Mathf.Max(1f,endStep-clipStart),4),Mint);
            if(Arrow(R(43,357,46,46),-1,Board.rev>clipStart)){Step(-1);return;}
            if(Arrow(R(229,357,46,46),1,!done)){Step(1);return;}
            if(Button(R(98,357,122,46),done&&!NextScene?"Xem lại":playingReplay?"Tạm dừng":"Phát",Mint,true,15)){
                ToggleReview();return;
            }
            if(Button(R(42,422,233,48),FromAlbum?"Về chi tiết lá":fromClipRoom?"Căn lại clip X1":"Khoảnh khắc khác",null,true,15)){ExitReview();return;}
            if(FromAlbum&&!stage.Striking)ExamplePanel();
            if(done&&Board.Over){
                Border(R(456,309,688,137),Panel,Sun,15);
                Mid(R(470,322,660,57),Board.winner<0?"Hòa":(Board.winner==0?match.home:match.away)+" thắng",29,Sun,Face.Smash,16);
                Mid(R(475,381,650,44),VictoryLabel(Board),18,Ivory,Face.Bold,12);
            }
        }
        void SummonCaption()
        {
            var cue=stage.Shot;
            int n=stage.Channel;float t=stage.Elapsed;
            var accent=Color.Lerp(StylesColor[n],Ivory,n==4?.42f:.16f);
            var card=db.cards[cue.id];
            string rank=card.style=="link"?"LINK "+card.level:card.style=="xyz"?"HẠNG "+card.level:"CẤP "+card.level;
            if(t<1.21f){
                float p=Mathf.Clamp01(t/.27f);
                var rect=R(554,52-(1-p)*45,492,62);
                Border(rect,Fade,accent,8,2);
                Mid(rect,("Triệu hồi "+Styles[n]).ToUpperInvariant(),25,accent,Face.Smash);
                // Only visible faces contribute to the material readout.
                var materials=stage.Materials;
                var names=new System.Collections.Generic.List<string>(materials.Count);
                foreach(int id in materials)names.Add(id<0?"Lá úp":db.Name(id));
                if(names.Count>=2 && t<1.07f){
                    string list=string.Join("    +    ",names);
                    float width=Mathf.Clamp(Width(list,20,Face.Bold)+86,336,1412);
                    var band=R(800-width*.5f,757,width,58);
                    Box(band,Fade,11);
                    Mid(Inset(band,14),list,20,Ivory,Face.Bold,12);
                }
            }else if(t<3.07f){
                float p=Mathf.Min(Mathf.Clamp01((t-1.21f)/.25f),Mathf.Clamp01((3.07f-t)/.21f));
                float y=704+221*(1-p)*(1-p);
                float span=Mathf.Clamp(Width(card.Name,42,Face.Smash)+173,635,1012);
                float x=800-span*.5f;
                Box(R(x,y,span,142),C(0x040924,.969f),13);
                Box(R(x+30,y+1,span-60,4),accent,2);
                Racing(x+20,y+34,14,accent);
                Racing(x+span-53,y+34,14,accent);
                Mid(R(x+62,y+6,span-124,64),card.Name,42,Ivory,Face.Smash,20);
                var kind=card.style=="link"?rank:Styles[n].ToUpperInvariant()+"   /   "+rank;
                Mid(R(x+20,y+67,span-40,28),kind+"   /   "+card.original.code,17,accent,Face.Bold);
                string value="ATK "+stage.LiveAttack;
                if(card.style!="link")value+="      DEF "+stage.LiveGuard;
                Mid(R(x+16,y+94,span-32,42),value,31,Ivory,Face.Count);
                var tag=R(41,41,214,42);
                Box(tag,Fade,8);Diamond(66,62,11,Team(cue.side));
                Text(R(86,42,160,40),cue.side==0?"BÊN BẠN":"ĐỐI THỦ",16,Ivory,Face.Bold);
            }
            CutsceneKeys(accent);
        }
        void CutsceneKeys(Color accent)
        {
            if(isReview){
                if(Button(R(1296,33,129,42),playingReplay?"Tạm dừng":"Phát",null,true,14))ToggleReview();
                if(Button(R(1436,33,114,42),RateLabel(),null,true,15))NextRate();
            }
            if(Button(R(1358,816,192,46),isReview?"Bỏ qua   [Esc]":"Bỏ qua   [Space]",null,true,14)){stage.CancelScene();replayFrozen=false;}
            Box(R(0,895,1600*stage.BeatProgress,5),accent);
        }
        void ResultView()
        {
            Box(R(0,0,1600,900),C(0x020617,.71f));
            Color key=Board.winner==0?Mint:Board.winner==1?Rose:Sun;
            Border(R(386,145,828,587),Panel,key,21,2);
            Mid(R(445,189,710,49),"LƯỢT "+Board.turn+"     /     "+Board.rev+" NƯỚC ĐI",17,Pale);
            Mid(R(422,242,758,126),Board.winner==0?"BẠN THẮNG!":Board.winner==1?"THUA RỒI":"HÒA",71,key,Face.Smash);
            Mid(R(435,373,730,55),VictoryLabel(Board),23,Ivory,Face.Bold,15);
            if(!needsSave&&(episode<0||Board.winner!=0))Mid(R(451,448,698,46),Board.sides[0].lp+" LP      /      "+Board.sides[1].lp+" LP",31,Pale,Face.Number);
            if(NetworkMatch){NextRoundPanel();return;}
            bool story=episode>=0;
            if(needsSave&&!string.IsNullOrEmpty(saveIssue)){
                Text(R(442,429,717,75),saveIssue,17,Sun,Face.Bold,TextAnchor.MiddleCenter,true,13);
                if(Button(R(452,527,696,66),"Thử lưu kết quả",Sun,true,20,true))SaveGame();
                if(Button(R(452,615,696,57),"Rời không lưu"))Pop(Overlay.Abandon);
                return;
            }
            if(story&&Board.winner==0){
                Picture(R(390,137,144,144),Award(episode));
                Mid(R(528,422,574,41),"Đã nhận   /   "+Current.prize,21,Sun,Face.Bold,16);
                Mid(R(524,467,574,38),Board.sides[0].lp+" LP      /      "+Board.sides[1].lp+" LP",25,Pale,Face.Number);
            }
            if(Button(R(452,527,696,70),story?(Board.winner==0?"XEM ĐOẠN KẾT":"THỬ LẠI"):"ĐẤU LẠI",Sun,true,23,true)){
                if(story)BeginLines(episode,Board.winner==0?1:2);
                else RestartMatch(!Training);
                return;
            }
            if(Button(R(452,616,333,57),"Xem lại ván này")){LoadReplay(match);return;}
            if(Button(R(806,616,342,57),"Về sảnh"))Home();
        }
    }
}

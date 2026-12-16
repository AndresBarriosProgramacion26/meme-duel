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
        void AskEnd(int n)
        {
            bool left=false;
            foreach(var a in Board.actions)if(a.verb=="summon"||a.verb=="attack"||a.verb=="fuse"||a.verb=="ritual"||a.verb=="merge"||
                a.verb=="special"||a.verb=="pendulum"){
                left=true;break;
            }
            if(left)Pop(Overlay.EndTurn);else Do(n);
        }
        void ChainCounter()
        {
            int n=Board.chain.Length;
            var link=Board.chain[n-1];
            var area=R(304,75,289,48);
            Border(area,Panel,OwnerInk(link.side),9);
            Text(R(area.x+11,area.y+1,239,21),DuelLanguage.Display("Đang lập chuỗi")+"  #"+n,15,OwnerInk(link.side),Face.Bold,TextAnchor.MiddleLeft,false,11,true);
            Text(R(area.x+11,area.y+21,243,25),db.Name(link.id),16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
            Chevron(new Vector2(area.xMax-19,area.center.y),1,OwnerInk(link.side),6);
            if(Hit(area,"Xem chuỗi")){chainPage=(n-1)/5;Pop(Overlay.Chain);}
            DrawThreat();
        }
        void ReplayControls()
        {
            if(ChainStudyActive&&Board.rev>=chainStudy.prefix.moves.Length&&!stage.Busy){ChainStudyControls();return;}
            bool done=Board.rev>=endStep&&!stage.Busy&&!waitingForSeal;
            string name=ChainStudyActive?"Cùng một tình huống, hai kết quả":FromAlbum?db.Name(exampleId):archivePick<reel.clips.Length?reel.clips[archivePick].label:probeName??"Ván gần nhất";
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
            if(Button(R(42,422,233,48),ChainStudyActive?"Quay lại":FromAlbum?"Về chi tiết lá":fromClipRoom?"Căn lại clip X1":"Khoảnh khắc khác",null,true,15)){ExitReview();return;}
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
            if(stage.Responding){
                int id=stage.PickChainPrint();
                if(id>=0){Inspect(id);return;}
            }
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

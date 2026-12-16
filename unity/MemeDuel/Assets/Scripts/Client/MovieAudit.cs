using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // A QA-only pointer and frame clock. All button events use the same hit tests,
    // native session, public snapshots, camera and sound cues as the desktop player.
    internal sealed partial class DuelClient
    {
        const int movieRate=30;
        bool recording;
        float cursorOpacity;
        int tapFrame=-100;
        Vector2 tip,tapAt;
        readonly List<string> segments=new List<string>();
        void Mark(string title)
        {
            segments.Add(frame.ToString(CultureInfo.InvariantCulture)+"\t"+title);
            Debug.Log("Movie • "+frame+" • "+title);
        }
        void RecordMovieFrame()
        {
            try{
                Snap(frame.ToString("D5",CultureInfo.InvariantCulture),true);
                frame++;
                audioBus.CaptureFrame();
            }catch(Exception e){Fatal(e);}
        }
        void MovieCursor()
        {
            if(Event.current.type!=EventType.Repaint)return;
            float age=(frame-tapFrame)/11f;
            if(age>=0&&age<1f){
                float radius=Mathf.Lerp(11,42,1-(1-age)*(1-age));
                var a=tapAt+Vector2.right*radius;
                for(int n=1;n<=28;n++){
                    float r=n*(Mathf.PI*2/28);
                    var b=tapAt+new Vector2(Mathf.Cos(r),Mathf.Sin(r))*radius;
                    Line(a.x,a.y,b.x,b.y,Alpha(Sun,1-age),2.9f);
                    a=b;
                }
            }
            if(cursorOpacity<.001f)return;
            var p=tip+new Vector2(5,7);
            Diamond(p.x,p.y,21,Alpha(Ink,cursorOpacity));
            Diamond(p.x,p.y,16,Alpha(Ivory,cursorOpacity));
            Diamond(p.x,p.y,10,Alpha(Mint,cursorOpacity));
            Diamond(p.x,p.y,5,Alpha(Ink,cursorOpacity));
            Line(p.x+3,p.y+4,p.x+14,p.y+19,Alpha(Ink,cursorOpacity),7);
            Line(p.x+6,p.y+8,p.x+14,p.y+19,Alpha(Ivory,cursorOpacity),3);
        }
        IEnumerator Frames(int count)
        {
            for(int n=0;n<count;n++)yield return Drawn;
        }
        Vector2 Control(string label,int column=-1)
        {
            int i=controls.FindIndex(x=>x.label==label&&
                (column<0||column==0&&x.rect.center.x<800||column==1&&x.rect.center.x>=800));
            if(i<0)throw new InvalidOperationException("Movie missing control "+label+" at "+page+
                " • frame "+frame+" • "+string.Join(" | ",controls.ConvertAll(x=>x.label)));
            return controls[i].rect.center;
        }
        IEnumerator Follow(Vector2 target,string label,int travel=12,int hold=3,bool fade=true)
        {
            if(cursorOpacity<=0)tip=target+new Vector2(-69,39);
            var from=tip;
            for(int k=1;k<=travel;k++){
                float u=k/(float)travel;
                tip=Vector2.Lerp(from,target,Mathf.SmoothStep(0,1,u))+Vector2.up*Mathf.Sin(u*Mathf.PI)*18;
                cursorOpacity=Mathf.Min(1,cursorOpacity+.2f);
                G.Probe=tip;
                yield return Drawn;
            }
            yield return Frames(hold);
            tapFrame=frame;tapAt=target;
            G.Probe=target;G.ProbeClick=true;
            yield return Drawn;
            Verify(G.Consumed,"movie click "+label+" at "+frame);++clicks;
            if(fade){
                G.Probe=noPointer;
                for(int k=0;k<4;k++){cursorOpacity-=.25f;yield return Drawn;}
                cursorOpacity=0;
            }else yield return Drawn;
        }
        IEnumerator ShowControl(string label,int column=-1,int travel=12,int hold=3,bool fade=true)
            =>Follow(Control(label,column),label,travel,hold,fade);
        IEnumerator ShootClip(int index,bool useButton=false)
        {
            var clip=reel.clips[index];
            Mark(clipTitles[index]+" · "+clip.label);
            if(useButton)yield return ShowControl(clipTitles[index]);
            else {PlayClip(index);yield return Drawn;}
            Verify(isReview&&archivePick==index,"correct clip");
            for(int k=0;k<1800&&(playingReplay||stage.Busy);k++)yield return Drawn;
            Verify(!stage.Busy&&Board.rev==endStep&&stage.AtRest,"complete clip "+index);
            yield return Frames(Board.Over?23:8);
        }
        IEnumerator FreeOpening()
        {
            Mark("Đấu tự do với máy");
            seedForTest=981;
            yield return Frames(24);
            yield return ShowControl("VÀO TRẬN");
            Verify(page==Place.Arena&&episode==-1&&Board.rev==0,"free duel");
            yield return WaitForHuman(false);
            yield return Frames(14);
            int mm=Array.IndexOf(Board.sides[0].hand,db.Id("MM-01"));
            Verify(mm>=0,"MM-01 opening");
            Mark("Mèo “Hả?” gọi Mèo Xoay Vòng Vòng");
            yield return Follow(CardPoint(mm),"MM-01",13,12,false);
            yield return Frames(11);
            yield return ShowControl("Triệu hồi thường",-1,13,6);
            yield return WaitForHuman(false);
            Verify(Board.rev==1&&Board.sides[0].units[2].id==db.Id("MM-01"),"primary placement");
            yield return Frames(15);
            Mark("Đồng bộ Hoàng Thượng");
            yield return ShowControl("Bộ phụ");
            yield return Frames(18);
            yield return ShowControl("Hoàng Thượng");
            yield return Frames(11);
            Verify(Board.actions[picked].verb=="fuse"&&!Board.actions[picked].guard,"synchro selection");
            yield return ShowControl(VerbLabel(picked));
            yield return Frames(38);
            yield return ShowControl("DÙNG NHÓM NÀY");
            yield return Frames(8);
            yield return Follow(stage.Bounds(stage.Find(Zone.Unit,0,2)).center,"MM-E1",12,7);
            yield return WaitForHuman(false);
            Verify(Board.sides[0].units[2].id==db.Id("MM-E1"),"placed MM-E1");
            yield return Frames(24);
        }
        IEnumerator DemoMovie()
        {
            Mark("Meme Duel");
            yield return Frames(39);
            yield return ShowControl("Linh thú");
            Mark("Bốn linh thú");
            yield return Frames(28);
            yield return ShowControl("Thử Bit");
            yield return Frames(19);
            yield return ShowControl("CHỌN BIT");
            yield return Frames(21);
            yield return ShowControl("Đấu tự do");
            if(curatedMatch)yield return ShowControl(StockLabel);
            yield return FreeOpening();
            yield return ShowControl("Tạm dừng");
            yield return Frames(8);
            yield return ShowControl("LƯU VÀ VỀ SẢNH");
            Mark("Kho "+db.Playable+" lá và công cụ căn ảnh");
            yield return ShowControl("Kho bài");
            yield return Frames(32);
            yield return ShowControl("Căn ảnh");
            yield return Frames(24);
            yield return ShowControl("+",-1,8,3,false);
            yield return ShowControl("+",-1,3,3);
            yield return ShowControl("Ẩn lưới");
            yield return Frames(16);
            yield return ShowControl("LƯU ẢNH");
            yield return Frames(15);
            yield return ShowControl("Quay lại");
            yield return Frames(8);
            yield return ShowControl("Xem triệu hồi");
            yield return Frames(28);
            yield return ShootClip(3,true);
            yield return ShootClip(4);
            yield return ShootClip(9);
            yield return ShootClip(6);
            yield return ShootClip(12);
            yield return ShootClip(14);
            yield return Frames(20);
            ExitReview();Home();
            yield return Frames(42);
        }

        IEnumerator StoryTake()
        {
            int total=0;
            while(page==Place.Lines&&total++<60){
                if(deciding){
                    yield return Frames(52);
                    yield return ShowControl(Current.b);
                }else{
                    yield return Frames(Mathf.Clamp(19+line.Length*2,40,147));
                    var button=controls.FindLast(x=>x.rect.x>1190&&x.rect.y>680);
                    yield return Follow(button.rect.center,button.label,7,1);
                }
            }
            Verify(page!=Place.Lines,"chapter transition");
        }
        IEnumerator ChapterMovie()
        {
            Mark("Ai mời cả Internet?");
            yield return Frames(42);
            yield return ShowControl("CHƠI CỐT TRUYỆN");
            yield return StoryTake();
            Verify(episode==0&&Board.rev==0&&!isReview,"guided story");
            Mark("Trận đầu tiên");
            int turn=0,moves=0;
            for(int k=0;!showResult&&k<200;k++){
                yield return WaitForHuman();
                if(showResult)break;
                if(turn!=Board.turn){
                    turn=Board.turn;Mark("Lượt "+turn);
                }
                if(!isHint){
                    yield return Frames(11);
                    yield return ShowControl("Gợi ý nước đi   [H]",1,9,2);
                }
                var lesson=Lesson();int rev=Board.rev;
                Verify(lesson!=null&&picked>=0&&Board.actions[picked].Equals(lesson.tape.moves[rev]),"story move "+rev);
                yield return Frames(Mathf.Clamp(reasonHint.Length,65,115));
                yield return ShowControl(VerbLabel(picked),-1,10,4);
                if(overlay==Overlay.Materials){
                    yield return Frames(68);
                    yield return ShowControl("DÙNG NHÓM NÀY");yield return Frames(10);
                }
                Verify(Board.rev==rev+1,"story submission "+rev);
                moves++;
            }
            Verify(moves>0&&showResult&&Board.winner==0,"first win from controls");
            Mark("Vé vòng trong");
            yield return Frames(54);
            yield return ShowControl("XEM ĐOẠN KẾT");
            yield return StoryTake();
            yield return Frames(31);
            yield return ShowControl("Kỷ vật   1 / 8");
            yield return Frames(39);
            yield return ShowControl("Đeo khi vào trận");
            yield return Frames(40);
        }
        // Show optional priority without replacing either choice with a scripted
        // board. Both branches resume the same turn, then click a live command.
        IEnumerator ResponseMovie()
        {
            string prefix=null;
            int quick=db.Id("TG-20"),unit=db.Id("TG-08");
            for(int branch=0;branch<2;branch++){
                bool use=branch==1;
                Mark(use?"Cùng đòn đánh · Xem Nghỉ việc":"Lượt đối thủ · Bạn có thể đáp trả");
                if(use)ClosePopup();
                yield return Scenario("toang","cs",35,0,14);
                string sample=Engine.Save();
                if(!use)prefix=sample;
                var before=Board.sides[0];
                Verify(prefix==sample&&Board.active==1&&Board.actor==0&&Board.turn==2&&
                    Board.chain.Length==1&&Board.chain[0].id==db.Id("CS-E2")&&Board.chain[0].verb=="attack"&&
                    before.units[2].id==unit&&before.supports[0].id==quick&&before.supports[0].hidden&&
                    before.lp==8000&&Board.actions.Length==2&&Verb("pass")>=0,"same optional response");
                yield return Frames(use?39:72);
                yield return ShowControl("ready/0",-1,15,5);
                Verify(Board.rev==14&&picked>=0&&Board.actions[picked].verb=="trigger"&&
                    Board.actions[picked].from==0&&Verb("pass")>=0,"inspect without paying or committing");
                yield return Frames(use?48:67);
                Mark(use?"Đáp trả từ sân · Đòn đánh mất mục tiêu":"Không đáp trả · Giữ phép đang úp");
                yield return ShowControl(use?CommandKey(picked):"Không đáp trả",1,18,9);
                // Leave the result visible before the bot's next move.
                wait=8;
                Verify(Board.rev==15&&Board.active==1&&Board.actor==1&&Board.chain.Length==0,
                    "exactly one choice, no transfer of turn");
                var after=Board.sides[0];var r=Board.resolution;
                if(use){
                    Verify(after.lp==8000&&after.deck==31&&Array.IndexOf(after.hand,unit)>=0&&
                        Array.IndexOf(after.hand,db.Id("TG-01"))>=0&&Array.IndexOf(after.grave,quick)>=0&&
                        r.Length==2&&r[0].outcome=="lost"&&r[0].cause==2&&r[1].outcome=="applied","evacuate and draw");
                }else{
                    Verify(after.lp==6100&&after.deck==32&&after.supports[0].id==quick&&after.supports[0].hidden&&
                        Array.IndexOf(after.grave,unit)>=0&&r.Length==1&&r[0].outcome=="applied","pass keeps set spell");
                }
                yield return SettleTable();
                Mark(use?"8.000 LP · Cứu về tay và rút một lá":"6.100 LP · Cứu xuống mộ");
                yield return Frames(67);
                yield return ShowControl("Xem chuỗi vừa giải",-1,16,7);
                Verify(overlay==Overlay.Log&&chainFocus>=0&&history[chainFocus].resolution==r,"open actual result");
                yield return Frames(use?92:62);
            }
        }
        IEnumerator Movie()
        {
            string take=Option("-duelTake")??"demo";
            profile.shortEffects=profile.reduced=profile.muted=false;profile.coach=true;
            profile.first=0;profile.home=db.Preset("meo");profile.away=db.Preset("ai-hoi");
            profile.difficulty=1;profile.familiar=0;profile.skin=0;Apply();
            audioBus.BeginCapture(movieRate);
            stage.PrintsOnly=true; // Never include private local files in a demo export.
            recording=true;
            if(take=="chain")yield return ChainTest();
            else if(take=="response")yield return ResponseMovie();
            else if(take=="controls")yield return InteractionTest();
            else if(take=="companions")yield return CompanionMovie();
            else if(take=="ornaments")yield return SceneryMovie();
            else if(take=="foils")yield return FoilReel(true);
            else if(take=="impact"||take=="festival")yield return ImpactMovie(take=="festival");
            else if(take=="effects"){
                foreach(int i in clipOrder){
                    if(i==13)profile.familiar=3;
                    if(i==8){
                        profile.familiar=0;
                        yield return RecordProbe("hit-heavy","Mướp đỡ đòn · 3.200 công");
                        profile.skin=1;profile.familiar=3;
                        yield return RecordProbe("lp-run","Quạc trúng ba đòn · 8.000 LP về 0");
                        profile.familiar=2;
                        yield return RecordProbe("heal","Hồi phục nửa sân · 300 lên 1.700 LP");
                        profile.skin=0;profile.familiar=0;
                    }
                    yield return ShootClip(i);
                }
            }else if(take=="chapter")yield return ChapterMovie();
            else if(take=="sample"){
                GoSetup();yield return Drawn;yield return FreeOpening();
            }else if(take=="lab"){
                for(int i=0;i<reel.clips.Length;i++)if(i==1||i==3||i==9)yield return ShootClip(i);
            }else yield return DemoMovie();
            recording=false;
            audioBus.EndCapture(Path.Combine(audit,"audio.wav"));
            File.WriteAllLines(Path.Combine(audit,"chapters.tsv"),segments);
            Verify(frame==sampleCount&&frame>movieRate,"movie frame count");
            Debug.Log("Movie PASS • "+take+" • "+frame+" frames • "+clicks+" controls");
        }
    }
}

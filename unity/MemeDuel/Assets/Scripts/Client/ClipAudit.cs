using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        internal bool ClipPinned=>footage?.Matched==true;
    }
    internal sealed partial class DuelClient
    {
        // Sample the center of each block drawn into the synthetic clock.
        int ClockCode(float cx,float cy,float width)
        {
            int bits=0;
            for(int i=0;i<12;i++){
                float x=cx+width*((56+48*i)/640f-.5f);
                int px=Mathf.RoundToInt((x-800)*G.Scale+Screen.width*.5f);
                int py=Mathf.RoundToInt((450-cy)*G.Scale+Screen.height*.5f);
                if(capture.GetPixel(px,py).g>.5f)bits|=1<<i;
            }
            return bits;
        }

        bool VariableClip=>Option("-duelVariable")=="1";
        IEnumerator WaitForFrame(string label,double target=-1)
        {
            for(int i=0;i<600;i++){
                var v=clipDraft;
                if(v==null||!string.IsNullOrEmpty(v.Error))break;
                if(!v.Probing&&v.Stable&&!v.Playing){
                    yield return Drawn;
                    Debug.Log("Clip • "+label+" • "+v.Frame+" • "+v.Position);
                    Verify(target<0||Math.Abs(v.Position-target)<(VariableClip?.10:.51/v.Rate+.001),"X1 wrong frame at "+label+" • "+v.Position);
                    yield break;
                }
                yield return Drawn;
            }
            Snap("clip-timeout");
            throw new InvalidOperationException("X1 decode "+label+" • "+clipDraft?.Error+" • "+clipDraft?.Frame);
        }
        IEnumerator ClipTest()
        {
            profile.reduced=false;
            string file=Path.Combine(audit,"Clip đồng hồ.mp4");
            Verify(File.Exists(file),"clock fixture");
            Verify(SealSource.Read("https://example.org/test.mp4")==null&&SealSource.Read(@"\\host\share\test.mp4")==null
                &&SealSource.Read("C:relative.mp4")==null&&SealSource.Read(file+".txt")==null,"local MP4 only");
            yield return Press("Xem triệu hồi");Snap("clip-shortcut");
            yield return Press("Clip X1 của bạn");
            for(int i=0;i<400&&clipDraft.Probing;i++)yield return Drawn;
            yield return Drawn;
            Verify(page==Place.ClipRoom&&clipDraft.Source==null&&!stage.PrintsOnly,"empty preview");
            Snap("clip-prints");
            PasteClip(file+".txt");
            for(int i=0;i<400&&clipDraft.Probing;i++)yield return Drawn;
            Verify(!string.IsNullOrEmpty(clipDraft.Error)&&stage.Selection==null,"invalid path");
            yield return Drawn;Snap("clip-invalid");
            PasteClip("\""+file+"\"");
            yield return WaitForFrame("opening",5.2);Snap("clip-first");
            if(VariableClip)Verify(clipDraft.Variable,"variable-rate index");
            long start=clipDraft.Frame;
            double hz=clipDraft.Rate;
            double time=clipDraft.Position;
            Snap("clip-before-step");int beforeCode=ClockCode(533,414,962);
            yield return Press("Tới 1 khung");yield return WaitForFrame("next",time+1/hz);
            Snap("clip-after-step");int afterCode=ClockCode(533,414,962);
            Debug.Log("Codes • "+beforeCode+" -> "+afterCode);
            Verify(VariableClip?afterCode==beforeCode+5:clipDraft.Frame==start+1&&afterCode==beforeCode+1,"advance just one frame");
            yield return Press("Lùi 1 khung");yield return WaitForFrame("previous",5.2);
            Snap("clip-prev-step");
            Verify(ClockCode(533,414,962)==beforeCode,"single step back");
            yield return Press("Phát");
            for(int i=0;i<12;i++)yield return Drawn;
            yield return Press("Tạm dừng");
            yield return WaitForFrame("paused");
            Verify(clipDraft.Position>5.3,"clock advances");
            yield return HitPoint(new Vector2(172,763),"early cue");yield return WaitForFrame("ruler",1.2);
            yield return Press("Lùi 1 giây");yield return WaitForFrame("too early",.2);
            Verify(!clipDraft.Usable,"first 300ms");Snap("clip-early");
            clipDraft.Seek(2);clipDraft.Seek(4);clipDraft.Seek(1);clipDraft.Seek(10);
            yield return WaitForFrame("end",clipDraft.Length-1/hz);Snap("clip-last");
            yield return HitPoint(new Vector2(742,763),"late cue");
            yield return WaitForFrame("late",7.2);
            yield return Press("Tới 1 giây");
            yield return WaitForFrame("hit",8.2);
            double actual=clipDraft.Position;
            long chosen=clipDraft.Frame;
            if(VariableClip){
                Snap("clip-fast");int code=ClockCode(533,414,962);
                yield return Press("Tới 1 khung");yield return WaitForFrame("fast next",actual+1.0/60);
                Snap("clip-fast-next");
                Verify(code==492&&ClockCode(533,414,962)==493,"VFR fast next frame");
                yield return Press("Lùi 1 khung");yield return WaitForFrame("fast back",actual);
                Snap("clip-fast-back");
                Verify(ClockCode(533,414,962)==code,"VFR fast previous frame");
                yield return Press("Tới 1 khung");yield return WaitForFrame("fast commit",actual+1.0/60);
                actual=clipDraft.Position;
                chosen=clipDraft.Frame;
            }
            Snap("clip-marker");
            if(VariableClip)Debug.Log("VFR actual "+actual);
            int draftCode=ClockCode(533,414,962);
            bool stamped=false;
            Debug.Log("X1 preview stamp "+draftCode+" for "+chosen);
            yield return Press("Áp dụng và xem");
            for(int i=0;i<450&&page!=Place.Arena;i++)yield return Drawn;
            Verify(page==Place.Arena&&fromClipRoom&&clipDraft==null&&stage.Selection!=null
                &&Math.Abs(stage.Selection.Cue()-actual*1000)<1&&isReview&&reel.clips[archivePick].key=="seal","test original battle");
            string playback=Option("-duelClipSpeed")??"1";
            float wanted=playback=="0.75"?.75f:playback=="1.5"?1.5f:playback=="2"?2:1;
            for(int click=0;click<4&&rate!=wanted;click++)NextRate();
            Verify(rate==wanted,"requested replay rate");
            Debug.Log("X1 requested speed • "+playback);
            bool pausedBefore=false;
            bool revealed=false,simulateStall=Option("-duelHitch")=="1",crossed=false;
            for(int i=0;i<1100;i++){
                if(stage.SealFilmFrames>0&&!revealed&&stage.OutroTime>=7.15f){Snap("clip-used");revealed=true;}
                if(revealed&&!stamped&&stage.OutroTime<7.99994f)
                    Verify(!stage.ClipPinned,"contact was pinned before impact");
                if(!simulateStall&&revealed&&!pausedBefore&&stage.OutroTime>=7.933f&&stage.OutroTime<7.99994f){
                    float pauseAt=stage.OutroTime;
                    replayFrozen=true;
                    for(int k=0;k<3;k++){
                        yield return Drawn;
                        Verify(stage.OutroTime==pauseAt&&!stage.ClipPinned,"pause before contact");
                    }
                    replayFrozen=false;
                    pausedBefore=true;
                    Debug.Log("X1 held before hit • "+pauseAt);
                }
                if(simulateStall&&revealed&&!crossed&&stage.OutroTime>=7.89f){
                    float prior=stage.OutroTime;
                    Verify(prior<8,"enter injected hitch before contact");
                    // Advance one 170 ms stage step, then paint it before
                    // allowing Update to advance the replay again.
                    replayFrozen=true;
                    stage.Tick(.17f);
                    yield return Drawn;
                    replayFrozen=false;
                    Verify(stage.OutroTime==8,"hitch retained contact");
                    crossed=true;
                    Debug.Log("Seal crossing • "+prior+" + 0.17 • "+stage.OutroTime);
                }
                if(revealed&&!stamped&&stage.OutroTime==8){
                    Verify(stage.ClipPinned,"selected sample at contact");
                    Snap("clip-hit");
                    // Stage shake also offsets the video by up to 77 px at contact.
                    var area=stage.SealFilmArea;
                    Verify(area.width>790&&area.width<=795&&area.yMin>=0&&area.yMax<=900&&
                        Mathf.Abs(area.center.x-800)<45&&Mathf.Abs(area.center.y-448)<=78,
                        "visible landscape contact during shake");
                    int code=ClockCode(area.center.x,area.center.y,area.width);
                    Debug.Log("X1 rendered stamp "+code+" at "+stage.OutroTime+" • expected "+draftCode);
                    Verify(code==draftCode&&code>0,"same pixels at contact");
                    replayFrozen=true;
                    yield return Drawn;
                    Verify(stage.OutroTime==8&&stage.ClipPinned,"paused on selected impact");
                    replayFrozen=false;
                    stamped=true;
                }
                if(revealed&&!playingReplay&&!stage.Busy&&!waitingForSeal)break;
                yield return Drawn;
            }
            Debug.Log("Clip seal hit "+stage.SealSourceHit+" at "+stage.SealClosestHit+" • "+stage.SealSourceFrame+" / "+chosen+" • "+stage.SealFilmFrames+" frames");
            Verify(simulateStall?crossed:pausedBefore,"crossing case reached");
            Verify(stamped&&revealed&&stage.AtRest&&stage.SealSourceFrame==chosen&&Math.Abs(stage.SealSourceHit-actual)<.51/hz,"clock sync in a real match replay");
            ExitReview();yield return WaitForFrame("reopen",actual);
            var retained=stage.Selection;
            PasteClip(file+".png");
            for(int i=0;i<360&&clipDraft.Probing;i++)yield return Drawn;
            Verify(clipDraft.Source==null&&stage.Selection==retained&&!string.IsNullOrEmpty(clipDraft.Error),"reject replacement");
            Back();yield return Drawn;
            yield return Press("Căn lại clip X1");yield return WaitForFrame("after invalid file",actual);
            yield return Press("Lùi 1 giây");yield return WaitForFrame("draft",actual-1);
            Back();yield return Drawn;
            Verify(page==Place.Archive&&stage.Selection==retained&&clipDraft==null,"cancel must preserve applied timing");
            yield return Press("Căn lại clip X1");yield return WaitForFrame("restored",actual);
            yield return Press("Chỉ dùng sáu lá");
            Verify(page==Place.ClipRoom&&stage.Selection==null&&stage.PrintsOnly&&clipDraft.Source==null,"disable clip");
            yield return Press("Về sân khấu");
            Verify(page==Place.Archive&&clipDraft==null,"leave panel");
            yield return Press("Clip X1 của bạn");PasteClip(file);Back();yield return Drawn;
            Verify(page==Place.Archive&&clipDraft==null,"ignore callback after exit");
            for(int i=0;i<10;i++)yield return Drawn;
            // Test file is a disposable synthetic clock in the isolated QA folder.
            string swapped=Path.Combine(audit,"swapped.mp4");
            File.Copy(file,swapped);
            var old=SealSource.Read(swapped).WithImpact(500);
            Verify(old.Unchanged(),"stable digest");
            using(var stream=File.Open(swapped,FileMode.Open,FileAccess.ReadWrite)){
                stream.Position=stream.Length-1;
                int last=stream.ReadByte();stream.Position--;
                stream.WriteByte((byte)(last^255));
            }
            Verify(!old.Unchanged(),"reject a different film at the same name");
            // Exercise the stale selection through both entry points. Never
            // change the player's own file, even for this failure case.
            stage.PrintsOnly=false;
            stage.Selection=old;
            yield return Press("Xem Phá Phong Ấn");
            for(int i=0;i<1000&&!(stage.SealShown&&stage.OutroTime>1.4f);i++)yield return Drawn;
            Verify(stage.ClipUnavailable&&stage.Selection==old&&stage.SealShown&&!stage.SealHasFilm&&stage.VisibleSeals==0x3f,
                "stale selection must show all six original prints");
            Snap("clip-stale-cards");
            ExitReview();
            yield return Drawn;
            Verify(page==Place.Archive&&stage.ClipUnavailable,"show unavailable in archive");
            Snap("clip-stale-archive");
            yield return Press("Căn lại clip X1");
            for(int i=0;i<360&&clipDraft.Probing;i++)yield return Drawn;
            Verify(stage.ClipUnavailable&&stage.Selection==old&&clipDraft.Source==null&&!string.IsNullOrEmpty(clipDraft.Error),
                "warn and retain cue after replacement");
            Snap("clip-stale");
            File.Copy(file,swapped,true);
            yield return Press("Thử lại clip đã chọn");
            yield return WaitForFrame("same file restored",.5);
            Verify(!stage.ClipUnavailable&&stage.Selection==old,"same bytes recover marker");
            yield return Press("Chỉ dùng sáu lá");
            Back();yield return Drawn;
            Debug.Log("Clip PASS • "+clicks+" clicks • local replay, stale marker, restore, cancel and exit");
        }
    }
}

using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static bool Silent(AudioSource source)=>!source||source.mute&&source.volume<.0001f;
        // This tap runs in a QA player with a silent listener. Measure the
        // synthetic source independently from the gate and final mix level.
        sealed class ToneCheck
        {
            public bool low,high;
            public float peak;
            public void Read(AudioSource source)
            {
                if(!source||source.mute)return;
                var tap=source.GetComponent<ClipToneProbe>();
                if(!tap){source.gameObject.AddComponent<ClipToneProbe>();return;}
                if(tap.frames<1)return;
                // Only the synthetic channel with a running discard filter
                // can meter signal in a QA player with listener volume 0.
                if(!source.ignoreListenerVolume)source.ignoreListenerVolume=true;
                float rms=Mathf.Sqrt(tap.power);
                peak=Mathf.Max(peak,rms);
                if(rms<.005f)return;
                float hz=tap.periods*(float)AudioSettings.outputSampleRate/tap.frames;
                low|=Mathf.Abs(hz-440)<40;
                high|=Mathf.Abs(hz-880)<40;
            }
        }

        IEnumerator CheckTone(bool high)
        {
            var result=new ToneCheck();
            var deadline=Time.realtimeSinceStartupAsDouble+1.5;
            while(Time.realtimeSinceStartupAsDouble<deadline){
                yield return Drawn;
                result.Read(clipDraft.Output);
                if(high?result.high:result.low)break;
            }
            Debug.Log("X1 tone "+(high?880:440)+" Hz • RMS "+result.peak+" • "+clipDraft.Position+
                " • "+clipDraft.Output.volume+" • mute "+clipDraft.Output.mute);
            Verify(high?result.high:result.low,"X1 expected signal after seeking");
        }

        // This is the post-gain signal, before the filter zeros every
        // sample. Ignore the first buffers while Unity ramps levels.
        IEnumerator CheckLevel(float level)
        {
            var probe=clipDraft.Output.GetComponent<ClipToneProbe>();
            int initial=probe.reads;
            double until=Time.realtimeSinceStartupAsDouble+.7;
            float rms=-1;
            while(Time.realtimeSinceStartupAsDouble<until){
                yield return Drawn;
                if(probe.reads-initial<7)continue;
                rms=Mathf.Sqrt(probe.power);
                // The fixture encodes 0.35 peak mono at unity, split into
                // stereo. Each channel has RMS ~0.175 before the game gain.
                if(Mathf.Abs(rms-.175f*ClipSound.Headroom*level)<(level==0?.0001f:.014f))break;
            }
            Debug.Log("X1 gain "+level+" • measured RMS "+rms);
            Verify(Mathf.Abs(rms-.175f*ClipSound.Headroom*level)<(level==0?.0001f:.014f),"X1 mixer output level");
        }

        IEnumerator ClipAudioTest()
        {
            Verify(AudioListener.volume==0&&Time.captureFramerate==0,"private wall-clock audio check");
            profile.reduced=profile.muted=false;
            profile.effects=1;Apply();
            string file=Path.Combine(audit,"Đồng hồ âm.mp4");
            string silent=Path.Combine(audit,"Clip đồng hồ.mp4");
            yield return Press("Xem triệu hồi");
            yield return Press("Clip X1 của bạn");
            PasteClip(silent);
            yield return WaitForFrame("no track",5.2);
            Verify(!clipDraft.HasSound&&!clipDraft.Listen,"silent video must still play");
            Snap("no-track");
            PasteClip(file);
            yield return WaitForFrame("with track",5.2);
            var v=clipDraft;
            Snap("sound-off");
            Verify(v.HasSound&&!v.Listen&&Silent(v.Output),"opt in per file");
            v.Output.gameObject.AddComponent<ClipToneProbe>();
            yield return Press("Phát");yield return Drawn;
            Verify(Silent(v.Output),"no default audio");
            yield return Press("Tạm dừng");
            v.Seek(1);yield return WaitForFrame("early tone",1);
            yield return Press("Bật tiếng clip");
            Verify(v.Listen&&Silent(v.Output),"paused selection");
            Snap("sound-on");
            yield return Press("Phát");
            yield return CheckTone(false);
            Verify(Math.Abs(v.Output.volume-ClipSound.Headroom)<.001,"100% level");
            yield return CheckLevel(1);
            profile.effects=.5f;Apply();yield return Drawn;
            Verify(Math.Abs(v.Output.volume-ClipSound.Headroom*.5f)<.001,"50% level");
            yield return CheckLevel(.5f);
            profile.effects=0;Apply();yield return Drawn;
            Verify(Silent(v.Output),"0% level");
            yield return CheckLevel(0);
            profile.effects=1;profile.muted=true;Apply();yield return Drawn;
            Verify(Silent(v.Output),"game mute");
            profile.muted=false;Apply();yield return Drawn;
            yield return Press("Tắt tiếng clip");
            Verify(!v.Listen&&Silent(v.Output),"manual stop");
            yield return Press("Bật tiếng clip");
            yield return Drawn;
            v.Seek(7);
            Verify(Silent(v.Output),"seek hush");
            yield return WaitForFrame("late tone",7);
            yield return Press("Phát");yield return CheckTone(true);
            yield return Press("Tạm dừng");
            Verify(Silent(v.Output),"pause hush");
            yield return Press("Tới 1 khung");
            yield return WaitForFrame("single step");
            Verify(Silent(v.Output),"step hush");
            v.Seek(8);yield return WaitForFrame("mark",8);
            yield return Press("Áp dụng và xem");
            for(int i=0;i<450&&page!=Place.Arena;i++)yield return Drawn;
            Verify(page==Place.Arena&&fromClipRoom&&stage.Selection?.WithSound==true,"use local audio");
            var heard=new ToneCheck();
            bool frozen=false;
            var until=Time.realtimeSinceStartupAsDouble+48;
            while(Time.realtimeSinceStartupAsDouble<until){
                yield return Drawn;
                float t=stage.OutroTime;
                var source=stage.ClipOutput;
                if(t<2.86f||t>=8.14f)Verify(Silent(source),"leaked outside scene");
                heard.Read(source);
                if(!frozen&&t>4&&source&&!source.mute){
                    ToggleReview();yield return Drawn;yield return Drawn;
                    Verify(replayFrozen&&Silent(source),"frozen replay hush");
                    ToggleReview();frozen=true;
                }
                if(frozen&&!playingReplay&&!stage.Busy&&!waitingForSeal)break;
            }
            Debug.Log("X1 score • RMS "+heard.peak+" • low "+heard.low+" • high "+heard.high+" • hold "+frozen);
            Verify(frozen&&heard.low&&heard.high&&stage.AtRest&&Silent(stage.ClipOutput),"local audio followed replay");
            ExitReview();yield return WaitForFrame("restored",8);
            Verify(clipDraft.Listen&&Silent(clipDraft.Output),"restore preference paused");
            var previous=stage.Selection;
            yield return Press("Tắt tiếng clip");
            Verify(previous.WithSound&&!clipDraft.Listen,"edit is a draft");
            PasteClip(file);yield return WaitForFrame("replacement",5.2);
            Verify(!clipDraft.Listen&&Silent(clipDraft.Output),"new input starts silent");
            Back();yield return Drawn;
            yield return Press("Căn lại clip X1");yield return WaitForFrame("approved again",8);
            Verify(clipDraft.Listen,"cancel kept confirmed choice");
            // Reproduce rapid reopen and close. An exact VFR still must
            // not leave an unrelated native seek running in the background.
            for(int i=0;i<4;i++){
                var old=clipDraft.Output;
                var player=old.GetComponent<UnityEngine.Video.VideoPlayer>();
                Verify(!player.isPlaying&&Silent(old),"idle at close");
                yield return Press("Chỉ dùng sáu lá");
                double limit=Time.realtimeSinceStartupAsDouble+2;
                while((old||player)&&Time.realtimeSinceStartupAsDouble<limit)yield return Drawn;
                Verify(!old&&!player&&stage.Selection==null&&stage.PrintsOnly&&
                    !clipDraft.Listen&&!clipDraft.Ready&&!clipDraft.Output,"release old decoder");
                if(i==3)break;
                PasteClip(file);
                yield return WaitForFrame("reopen "+i,5.2);
                clipDraft.Seek(1+i*3);
                yield return WaitForFrame("scrub "+i,1+i*3);
            }
            Debug.Log("X1 released 4/4 decoders and audio channels");
        }
    }
}

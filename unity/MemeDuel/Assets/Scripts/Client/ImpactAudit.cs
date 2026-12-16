using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    // All snapshots here are generated from legal Rust moves. The script checks
    // the tape with the very DLL shipped next to this player before launching.
    internal sealed partial class DuelClient
    {
        string probeName;
        Highlights probes;
        Moment ProbeMoment(string key)
        {
            if(probes==null){
                string path=Option("-duelProbes");
                if(!isAudit||string.IsNullOrWhiteSpace(path)||new FileInfo(path).Length>1048576)
                    throw new InvalidDataException("Missing impact probes");
                probes=JsonUtility.FromJson<Highlights>(File.ReadAllText(path));
            }
            return Array.Find(probes.clips,p=>p.key==key)??throw new InvalidDataException("Missing probe "+key);
        }
        void OpenProbe(string key)
        {
            var clip=ProbeMoment(key);
            var initial=Engine.Review(clip.tape,clip.step);
            probeName=clip.label;
            archivePick=reel.clips.Length;runAt=exampleId=-1;
            match=new MatchFile{tape=clip.tape,first=clip.tape.first,mine=profile.familiar,rival=RivalPet(profile.familiar),
                home=clip.tape.decks[0].name,away=clip.tape.decks[1].name};
            clipStart=clip.step;endStep=clip.tape.moves.Length;episode=-1;playingReplay=true;
            OpenMatch(initial,true);wait=.47f;
        }
        IEnumerator RecordProbe(string key,string title)
        {
            Mark(title);
            OpenProbe(key);
            yield return Drawn;
            for(int n=0;n<1800&&(playingReplay||stage.Busy||waitingForSeal);n++)yield return Drawn;
            Verify(!stage.Busy&&!waitingForSeal&&Board.rev==endStep&&stage.AtRest,"record "+key);
            yield return Frames(Board.Over?24:11);
            probeName=null;
        }
        IEnumerator ImpactMovie(bool festival)
        {
            if(festival){
                yield return RecordProbe("p0-all-hand","Vũ Công Người Brazil · đủ sáu mảnh trên tay");
                yield break;
            }
            profile.skin=0;profile.familiar=3;
            yield return ShootClip(11);
            yield return ShootClip(0);
            yield return ShootClip(12);
            yield return ShootClip(13);
            profile.familiar=0;
            yield return RecordProbe("hit-heavy","Mướp đỡ đòn · 3.200 công");
            profile.familiar=2;
            yield return RecordProbe("hit-final","Yuzu trúng đòn quyết định");
            profile.skin=1;profile.familiar=3;
            yield return RecordProbe("lp-run","Bị đánh trực tiếp · từ 8.000 LP về 0");
            yield return RecordProbe("heal","Hồi phục · từ 300 lên 1.700 LP");
            profile.skin=0;profile.familiar=0;
            yield return RecordProbe("p0-all-hand","Sáu mảnh Phong Ấn · Vũ Công Người Brazil");
        }
        static readonly float[] sealMarks={.34f,.83f,1.57f,2.13f,2.51f,2.81f,3.13f,3.68f,
            4.17f,4.63f,5.35f,5.74f,6.12f,6.82f,7.38f,7.76f,7.94f,8.01f,8.22f,8.64f,9.16f};
        IEnumerator SealProbe(string key,bool through)
        {
            OpenProbe(key);
            bool started=false,ended=false;
            int image=0;
            bool pausing=false,printsSeen=false;
            for(int n=0;n<1100;n++){
                yield return Drawn;
                if(stage.SealShown){
                    Verify(audioBus.Performing,"seal has a dedicated score");
                    if(!started){
                        Verify(Board.Over&&DuelStage.Sealed(Board)&&Board.winner==(key.StartsWith("p0")?0:1),"confirmed cause "+key);
                        Verify(Array.TrueForAll(Board.sides[1].hand,id=>id<0),"no opponent hands "+key);
                        started=true;
                    }
                    float t=stage.OutroTime;
                    if(t>1.54f&&t<1.72f&&stage.VisibleSeals==63)printsSeen=true;
                    if(!through&&t>.38f) {
                        stage.CancelScene();
                        Verify(stage.AtRest&&!stage.Busy,"skipped cleanly "+key);
                        continue;
                    }
                    if(key=="p0-deal"&&through&&!pausing&&t>=3.70f){
                        pausing=true;ToggleReview();
                        for(int i=0;i<5;i++)yield return Drawn;
                        Verify(replayFrozen&&stage.OutroTime==t&&audioBus.Paused,"pause at the reveal");
                        ToggleReview();
                    }
                    if(image<sealMarks.Length&&t>=sealMarks[image]){
                        Snap(key+"-"+image.ToString("00"));image++;
                    }
                }
                if(!playingReplay&&!stage.Busy&&!waitingForSeal){ended=true;break;}
            }
            Verify(started&&ended&&Board.rev==endStep&&stage.AtRest&&!audioBus.Performing,"seal ending "+key);
            if(through){
                Verify(image==sealMarks.Length&&printsSeen,"all six prints "+key);
                Debug.Log("SEAL "+key+" • 6 cards • film frames "+stage.SealFilmFrames+" • advances "+stage.SealFilmChanges);
                // Only the dedicated 30 fps calibration clip has this duration.
                // A generic replay can legitimately have no file or a shorter one.
                string check=Option("-duelFilm");
                if(check=="play"||check=="late"||check=="early"||check=="edge"){
                    bool early=check=="early";
                    double expected=early?1.2:check=="late"?8.2:check=="edge"?9.999:5.2;
                    Debug.Log("Seal timing • first scene frame "+stage.SealFirstFilm+" • actual scene "+stage.SealClosestHit+" • source beat "+stage.SealSourceHit);
                    Verify(stage.SealFilmFrames>=(early?33:151)&&stage.SealFilmChanges>=(early?30:145),"local 30 fps clip under-ran");
                    Verify(Math.Abs(stage.SealFirstFilm-(early?6.86:2.86))<.14,"wrong source reveal "+check);
                    Verify(Math.Abs(stage.SealClosestHit-8)<.05&&Math.Abs(stage.SealSourceHit-expected)<.045,"wrong source beat "+check);
                }else if(check=="absent"){
                    Verify(stage.SealFilmFrames==0,"unexpected local media");
                }
            }
            if(key=="p0-deal"){
                ToggleReview();
                yield return Drawn;yield return Drawn;
                Verify(stage.SealShown&&Board.rev==0&&audioBus.Performing,"replay instant win");
                NextRate();NextRate();yield return Drawn;
                Verify(audioBus.ReplaySpeed==2,"speed up audio");
                stage.CancelScene();yield return Drawn;
                Verify(!audioBus.Performing,"cancel score");
            }
        }
        // A missed refresh must not erase the impact. Step the same command
        // on both seats without waiting for (or changing) the monitor refresh.
        void CoarseContact(Moment clip,int seat)
        {
            int step=clip.step;
            var a=Engine.Review(clip.tape,step).state;
            var b=Engine.Review(clip.tape,step+1).state;
            foreach(float dt in new[]{.01667f,.03333f,.057f,.085f,.124f,.17f}){
                stage.Play(a,b,clip.tape.moves[step],true,true);
                float peak=0;
                int crosses=0;
                bool impact=false;
                for(int i=0;i<180&&stage.Busy;i++){
                    stage.Tick(dt);
                    if(!stage.DirectContact)continue;
                    if(!impact){
                        Verify(stage.StrikeAge<=.027f&&stage.DefendingSeat==seat,"sampled impact "+dt);
                        Verify(stage.Points(seat,b.sides[seat].lp)==a.sides[seat].lp,"early count "+dt);
                        crosses++;
                    }
                    impact=true;
                    peak=Mathf.Max(stage.PeakBoard,peak);
                }
                Verify(crosses==1&&peak>.31f&&stage.AtRest&&stage.DefendingSeat<0,"coarse step "+dt);
            }
            Debug.Log("CONTACT "+clip.key+" • 6 rates • side "+seat);
        }
        IEnumerator PetImpact(int pet,int seat)
        {
            profile.familiar=seat==0?pet:(pet+DuelFamiliar.Count-2)%DuelFamiliar.Count;
            profile.skin=(pet+seat)%DuelStage.FieldCount;
            if(seat==0)OpenProbe("hit-heavy");
            else PlayClip(Array.FindIndex(reel.clips,c=>c.key=="direct"));
            bool aimed=false,hit=false,hurt=false;
            string name="guard-"+seat+"-"+pet;
            for(int i=0;i<590&&(playingReplay||stage.Busy);i++){
                yield return Drawn;
                if(!stage.Striking||!stage.Direct)continue;
                Verify(stage.DefendingSeat==seat&&stage.pets[seat].Model==pet,"guard seat "+name);
                Verify(Vector2.Distance(stage.StrikeDestination,stage.DefendedUI(seat))<.06f,"guard anchor "+name);
                Verify(Mathf.Abs(stage.pets[seat].transform.localPosition.y-.285f)<.00001f,"grounded impact "+name);
                if(!aimed&&stage.ActionTime>=.31f){
                    aimed=true;Snap(name+"-aim");
                }
                if(!hit&&stage.DirectContact){
                    hit=true;Snap(name+"-contact");
                    Verify(stage.EdgeIntensity(seat)>.2f&&stage.EdgeIntensity(1-seat)==0,"damage only on defender "+name);
                }
                if(!hurt&&stage.DirectContact&&stage.StrikeAge>=.139f){
                    hurt=true;Snap(name+"-recoil");
                }
            }
            Verify(aimed&&hit&&hurt&&stage.AtRest&&stage.DefendingSeat<0,"rest after recoil "+name);
        }
        void CheckCombatFeedback()
        {
            for(int side=0;side<2;side++){
                var strike=new Cue{kind="attack",dest=side,target=2};
                var shield=new Cue{kind="shield",side=side,slot=2};
                var equal=new Cue{kind="shield",side=side,slot=-1};
                var intact=DuelStage.StrikeNotice(strike,new[]{equal});
                var broken=DuelStage.StrikeNotice(strike,new[]{shield});
                Verify(!intact.broken&&intact.label=="Hòa chỉ số • Không mất LP","equal stats retain shield");
                Verify(broken.broken&&broken.label=="VỠ KHIÊN","shield lost at target");
                strike.target=1;
                Verify(DuelStage.StrikeNotice(strike,new[]{shield}).label==null,"unrelated shield");
                strike.target=2;strike.dest=1-side;
                Verify(DuelStage.StrikeNotice(strike,new[]{equal,shield}).label==null,"other seat");
                strike.dest=side;strike.target=-1;
                Verify(DuelStage.StrikeNotice(strike,new[]{equal}).label==null,"direct strike");
            }
            string key=DuelAudio.ResultCue(-1);
            Verify(key=="tie"&&DuelAudio.ResultCue(0)=="win"&&DuelAudio.ResultCue(1)=="lose",
                "match result has a distinct cue from drawing a card");
            string path=Path.Combine(audit,"tie.wav");
            audioBus.SetVolume(0,.5f);
            try{
                // Compare the actual source clip to the movie mix with music off.
                audioBus.Cue(key);
                var voice=Array.Find(audioBus.GetComponentsInChildren<AudioSource>(),s=>s.clip&&s.clip.name==key+" 0");
                Verify(voice!=null&&voice.clip.channels==2&&voice.pitch==1f&&voice.volume==.5f,"tie audio source");
                var pcm=new float[voice.clip.samples*2];
                Verify(voice.clip.GetData(pcm,0)&&pcm.Length>DuelAudio.Score.Sound("draw",0).Length,"tie audio samples");
                audioBus.BeginCapture(movieRate);
                try{
                    audioBus.Cue(key);
                    for(int i=0;i<2*movieRate;i++)audioBus.CaptureFrame();
                }finally{audioBus.EndCapture(path);}
                var wav=File.ReadAllBytes(path);
                Verify(wav.Length==44+2*voice.clip.frequency*4&&wav.Length>44+2*pcm.Length,"movie audio length");
                double power=0;
                for(int i=0;i<pcm.Length;i++){
                    int actual=BitConverter.ToInt16(wav,44+2*i);
                    if(Math.Abs(actual-pcm[i]*.5f*32767)>2)throw new InvalidDataException("Tie audio mismatch at "+i);
                    power+=pcm[i]*pcm[i];
                }
                Verify(power/pcm.Length>.00025,"audible tie cue");
            }finally{ApplyAudioSettings();}
            Debug.Log("FEEDBACK • shield, equal stats and tie audio in player and movie");
        }
        void CheckImpactAudio()
        {
            Verify(DuelAudio.Score.Pressure(8000,6900)==0&&DuelAudio.Score.Pressure(8000,5800)==1&&
                DuelAudio.Score.Pressure(8000,4600)==1&&DuelAudio.Score.Pressure(4600,1400)==2&&
                DuelAudio.Score.Pressure(2300,2000)==2&&DuelAudio.Score.Pressure(1400,1700)==0,
                "direct strike follows loss and remaining LP");
            float[] previous=null;
            for(int tier=0;tier<4;tier++){
                var pcm=DuelAudio.Score.Sound(tier==3?"finishHit":"directHit",tier);
                double energy=0,difference=0;
                for(int i=0;i<pcm.Length;i++){
                    float sample=pcm[i];
                    if(!(Math.Abs(sample)<1))throw new InvalidDataException("Invalid impact PCM");
                    energy+=sample*sample;
                    if(previous!=null&&i<previous.Length)difference+=Math.Abs(sample-previous[i]);
                }
                Verify(energy/pcm.Length>.00025&&(previous==null||difference/previous.Length>.003),
                    "distinct strike tier "+tier);
                previous=pcm;
            }
        }
        IEnumerator ImpactTest()
        {
            CheckImpactAudio();
            if(scenario=="impact")CheckCombatFeedback();
            profile.shortEffects=profile.reduced=false;profile.shake=0;profile.skin=0;profile.familiar=2;
            yield return SealProbe("p0-deal",true);
            if(scenario=="festival")yield break;
            foreach(string key in new[]{"p1-deal","p0-all-hand","p0-face5","p0-return","p1-face2","p1-parry"})
                yield return SealProbe(key,key=="p1-parry");
            OpenProbe("seal-vs-lp");
            bool loss=false;
            for(int n=0;n<480&&(playingReplay||stage.Busy);n++){
                yield return Drawn;
                Verify(!stage.SealShown,"LP takes priority over six pieces");
                if(stage.Finale&&!loss){Snap("seal-vs-lp");loss=true;}
            }
            Verify(loss&&Board.winner==1&&Board.reason=="LP về 0"&&stage.AtRest,"no false ceremony");
            int caseNumber=0;
            foreach(string key in new[]{"hit-heavy","hit-final","lp-run","heal"}){
                profile.familiar=caseNumber;profile.skin=caseNumber++%2;
                OpenProbe(key);
                yield return Drawn;
                Snap(key+"-before");
                int old=Board.sides[0].lp,last=old,seen=-1;
                int hits=0;
                bool released=false,impact=false,settled=false;
                int checkedFrames=0;
                var marks=new[]{-.325f,-.094f,.053f,.133f,.253f,.32f,.454f};
                for(int n=0;n<1350&&(playingReplay||stage.Busy);n++){
                    yield return Drawn;
                    Verify(!stage.SealShown,"wrong win cause");
                    int current=stage.Points(0,Board.sides[0].lp);
                    Verify(Mathf.Abs(stage.Wear(0)-Mathf.Clamp01(1-current/8000f))<.0001f,"near wear "+key);
                    Verify(Mathf.Abs(stage.Wear(1)-Mathf.Clamp01(1-stage.Points(1,Board.sides[1].lp)/8000f))<.0001f,"far wear "+key);
                    Verify(key=="heal"?current>=last:current<=last,"counter direction "+key);
                    last=current;
                    if(!stage.Striking||!stage.Direct)continue;
                    if(Board.rev!=seen){
                        seen=Board.rev;released=impact=settled=false;checkedFrames=0;
                    }
                    Verify(stage.DefendingSeat==0,"correct defending side");
                    Verify(Vector2.Distance(stage.StrikeDestination,stage.DefendedUI(0))<.06f,"target anchored under shake");
                    if(checkedFrames<marks.Length&&stage.StrikeAge>=marks[checkedFrames]){
                        Snap(key+"-recoil-"+seen+"-"+checkedFrames);
                        checkedFrames++;
                    }
                    if(!released&&stage.ActionTime>=.405f){
                        Verify(current==old&&stage.EdgeIntensity(0)==0,"no early LP loss "+key);
                        Snap(key+"-dash-"+seen);released=true;
                    }
                    if(!impact&&stage.DirectContact){
                        Verify(stage.EdgeIntensity(0)>.2f&&stage.HasCrater&&stage.HasChips,"contact "+key);
                        Snap(key+"-hit-"+seen);impact=true;hits++;
                    }
                    if(!settled&&stage.CounterTime>.49f){
                        Verify(stage.PeakBoard>.21f&&current<old&&current>Board.sides[0].lp,"impulse before count "+key+" rev="+seen+" peak="+stage.PeakBoard+" "+old+"/"+current+"/"+Board.sides[0].lp);
                        Snap(key+"-count-"+seen);
                        settled=true;old=Board.sides[0].lp;
                    }
                }
                Verify(Board.rev==endStep&&stage.AtRest&&!stage.Busy&&stage.DefendingSeat<0,"settled "+key);
                Verify(hits==(key=="heal"?0:key=="lp-run"?3:1),"impact count "+key);
                Snap(key+"-after");
                Debug.Log("LIFE "+key+" • hits "+hits+" • LP "+last+" • wear "+stage.Wear(0));
            }
            for(int seat=0;seat<2;seat++)for(int pet=0;pet<DuelFamiliar.Count;pet++)
                yield return PetImpact(pet,seat);
            Debug.Log("CONTACT • "+DuelFamiliar.Count+" companions • both seats");
            CoarseContact(ProbeMoment("hit-heavy"),0);
            CoarseContact(Array.Find(reel.clips,c=>c.key=="direct"),1);
            foreach(int option in new[]{0,1,2,3}){
                profile.reduced=option==3;profile.shake=Math.Min(2,option);
                OpenProbe("hit-heavy");
                float peak=0;
                for(int n=0;n<440&&(playingReplay||stage.Busy);n++){
                    yield return Drawn;peak=Mathf.Max(peak,stage.PeakBoard);
                    if(option==3)Verify(!stage.HasCrater&&!stage.HasChips&&stage.EdgeIntensity(0)==0,"reduced");
                }
                Verify(stage.AtRest&&!stage.Busy&&Board.rev==endStep,"reset "+option);
                Verify(option==0?peak>.4f:option==1?peak>.12f&&peak<.32f:peak==0,"camera amount "+peak+" "+option);
            }
            OpenProbe("p1-deal");yield return Drawn;
            Verify(!stage.Busy&&!waitingForSeal&&Board.winner==1,"static seal win");
            yield return FinishTest();
        }
    }
}

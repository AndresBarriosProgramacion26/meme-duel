using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MemeDuel
{
    // An opt-in deterministic player capture uses the same scenes and native commands as a duel.
    // Its save directory is isolated from normal play. It never takes input focus from the user.
    internal sealed partial class DuelClient
    {
        string audit,scenario;
        bool isAudit;
        int frame,sampleCount;
        readonly List<(string label,Rect rect)> controls=new List<(string,Rect)>();
        Texture2D capture;
        readonly List<string> surfaceLabels=new List<string>();
        void InitAudit()
        {
            audit=Option("-duelQA");isAudit=!string.IsNullOrWhiteSpace(audit);
            if(!isAudit)return;
            audit=Path.GetFullPath(audit);Directory.CreateDirectory(audit);
            AudioListener.volume=0;
            Journal.Root=Path.Combine(audit,"profile");
            scenario=Option("-scenario")??"smoke";
            G.Probe=new Vector2(1,1);
            G.Inspected=(name,r)=>{if(!string.IsNullOrEmpty(name)){controls.Add((name,r));if(scenario!="movie")surfaceLabels.Add(name+"    "+r);}};
        }
        void FailAudit(string why)
        {
            if(string.IsNullOrEmpty(audit))return;
            File.WriteAllText(Path.Combine(audit,"failure.txt"),why);
            Application.Quit(2);
        }
        void BeginAudit()
        {
            if(!isAudit)return;
            Debug.Log("Audit • "+audit+" • "+scenario);
            if(scenario=="companions"||scenario=="ornaments"||scenario=="movie"||scenario=="chain"||scenario=="impact"||scenario=="festival"||scenario=="clip")Time.captureFramerate=30;
            else if(scenario=="click")Time.captureFramerate=24;
            StartCoroutine(AuditGuard());
        }
        IEnumerator AuditGuard()
        {
            // Run nested tests here so failures in a sub-sequence cannot be mistaken for a pass.
            var stack=new Stack<IEnumerator>();
            stack.Push(AuditSequence());
            while(stack.Count>0){
                if(fatal!=null)yield break;
                object current;
                try{
                    var iter=stack.Peek();
                    if(!iter.MoveNext()){stack.Pop();continue;}
                    current=iter.Current;
                    if(current is IEnumerator nested){stack.Push(nested);continue;}
                }catch(Exception e){Fatal(e);yield break;}
                yield return current;
                if(recording&&current==Drawn)RecordMovieFrame();
            }
            if(fatal!=null)yield break;
            File.WriteAllText(Path.Combine(audit,"done.txt"),"PASS "+scenario+" "+sampleCount);
            Debug.Log("Audit • complete "+scenario+" "+sampleCount);
            Application.Quit(0);
        }
        void AuditUpdate(float dt){surfaceLabels.Clear();controls.Clear();}
        void Snap(string key,bool jpeg=false)
        {
            sampleCount++;
            if(capture==null)capture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            capture.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            var file=Path.Combine(audit,key);
            File.WriteAllBytes(file+(jpeg?".jpg":".png"),jpeg?capture.EncodeToJPG(93):capture.EncodeToPNG());
            if(!jpeg)File.WriteAllLines(file+".log",surfaceLabels);
        }
        static readonly WaitForEndOfFrame Drawn=new WaitForEndOfFrame();
        IEnumerator AuditSequence()
        {
            if(scenario=="firstopen"){yield return FirstOpenTest();yield break;}
            if(scenario=="performance"){yield return PerformanceTest();yield break;}
            for(int i=0;i<14;i++)yield return Drawn;
            if(scenario=="reader"){yield return RulesTest();yield break;}
            if(scenario=="settings"){yield return SettingsTest();yield break;}
            if(scenario=="lan"){yield return NetworkTest();yield break;}
            if(scenario=="clip"){yield return ClipTest();yield break;}
            if(scenario=="clipaudio"){yield return ClipAudioTest();yield break;}
            if(scenario=="curated"){yield return CuratedTest();yield break;}
            if(scenario=="recovery"){yield return RecoveryTest();yield break;}
            if(scenario=="framing"){yield return FramingTest();yield break;}
            if(scenario=="chain"){yield return ChainTest();yield break;}
            if(scenario=="movie"){yield return Movie();yield break;}
            if(scenario=="impact"||scenario=="festival"){yield return ImpactTest();yield break;}
            if(scenario=="click"){yield return ClickTest();yield break;}
            if(scenario=="room"){
#if DUEL_ROOM_LAB
                yield return RoomTest();yield break;
#else
                throw new InvalidOperationException("Requires the dedicated room test build.");
#endif
            }
            if(scenario=="album"){yield return AlbumTest();yield break;}
            if(scenario=="tactics"){yield return TacticsTest();yield break;}
            if(scenario=="fieldstress"){yield return AuditSceneryCache();yield break;}
            if(scenario=="companions"){yield return CompanionTest();yield break;}
            if(scenario=="ornaments"){yield return InspectFields();yield break;}
            if(scenario=="controls"){yield return InteractionTest();yield break;}
            if(scenario=="drag"){yield return DragTest();yield break;}
            if(scenario=="languages"){yield return LanguageTest();yield break;}
            if(scenario=="rarity"){yield return RarityTest();yield break;}
            if(scenario=="foils"){yield return FoilReel(false);yield break;}
            if(scenario=="academy"){yield return AcademyTest();yield break;}
            if(scenario=="practice"){yield return PracticeTest();yield break;}
            if(scenario=="long"){yield return LongTest();yield break;}
            if(scenario=="all"){yield return FramingTest();toastEnd=0;yield return Drawn;}
            Snap("home");
            GoSetup();yield return Drawn;yield return Drawn;Snap("setup");
            Change(Place.Mascots);yield return new WaitForSecondsRealtime(.48f);yield return Drawn;Snap("pets");
            stage.ShowOutfit(true);yield return Drawn;yield return Drawn;Snap("costume");stage.ShowOutfit(false);
            Change(Place.Chapters);yield return Drawn;yield return Drawn;Snap("chapters");
            BeginLines(0,0);yield return new WaitForSecondsRealtime(.55f);yield return Drawn;Snap("story");
            TalkNext();yield return new WaitForSecondsRealtime(.34f);yield return Drawn;Snap("bit");
            Change(Place.Home);OpenLibrary(false);yield return Drawn;yield return Drawn;Snap("collection");Home();
            Change(Place.Archive);clipPage=0;yield return Drawn;yield return Drawn;Snap("archive");
            Verify(reel.clips.Length==clipOrder.Length&&new HashSet<int>(clipOrder).Count==clipOrder.Length,"all scenes navigable");
            yield return Press("Xem Phá Phong Ấn");
            Verify(page==Place.Arena&&isReview&&!fromClipRoom&&reel.clips[archivePick].key=="seal"&&runAt<0,
                "direct six-piece showcase");
            ExitReview();yield return Drawn;
            Verify(page==Place.Archive&&clipPage==0,"back to summon selection");
            clipPage=1;yield return Drawn;yield return Drawn;Snap("artstage");
            clipPage=2;yield return Drawn;yield return Drawn;Snap("fights");clipPage=0;
            StartGame(0,true);EndDeal();
            yield return Drawn;yield return Drawn;Snap("tutorial");
            GUIReset();yield return Drawn;yield return Drawn;Snap("board");
            profile.skin=1;Apply();yield return Drawn;yield return Drawn;Snap("old");
            profile.skin=0;Apply();
            Hint(true);yield return Drawn;Do(picked);
            for(int k=0;k<150 && (waiting||!human);k++)yield return Drawn;
            yield return Drawn;Snap("two");OpenPile(0,Zone.Extra);yield return Drawn;yield return Drawn;Snap("pile");
            ClosePopup();Hint();yield return Drawn;yield return Drawn;Snap("selected");
            Pop(Overlay.Options);yield return Drawn;yield return Drawn;Snap("options");ClosePopup();
            Pop(Overlay.Help);yield return Drawn;yield return Drawn;Snap("help");ClosePopup();
            Inspect(db.Id("Q18"));yield return Drawn;yield return Drawn;Snap("inspect");ClosePopup();
            profile.shortEffects=false;profile.reduced=false;
            int count=scenario=="all"?reel.clips.Length:2;
            for(int i=0;i<count;i++){
                profile.familiar=i%DuelFamiliar.Count;
                PlayClip(i);
                bool gate=false,portrait=false,landed=false,handed=false,touch=false,wave=false,settling=false;
                string code=null;float peak=0,max=0;int moved=0;
                bool replied=false,finish=false,negated=false,attacked=false,connected=false,smashed=false,damage=false;
                int responses=0,lastIndex=0,duo=0;
                var loss=new[]{0,0};
                for(int n=0;n<1200;n++){
                    yield return Drawn;
                    if(stage.Responding){
                        if(!replied&&stage.ReplyCount==1&&stage.BeatProgress>.58f){Snap("offer"+i);replied=true;}
                        if(stage.Resolving){
                            if(lastIndex==0||lastIndex>stage.LinkNow){
                                responses++;lastIndex=stage.LinkNow;
                                if(responses>1)Snap("flow"+i+"-"+lastIndex);
                            }
                            if(!negated&&stage.BeatProgress>.32f){Snap("resolve"+i);negated=true;}
                        }
                    }else if(stage.Finale){
                        if(!finish&&stage.BeatProgress>.61f){finish=true;Snap("finish"+i);}
                    }else if(stage.Striking){
                        float p=stage.ActionTime;
                        if(!attacked&&p>.34f){
                            if(i==12)Verify(stage.PileMoving(stage.Find(Zone.Grave,1)),"shared zone still on table before impact");
                            Snap("aim"+i);attacked=true;
                        }
                        if(!connected&&p>.532f){Snap("strike"+i);connected=true;}
                        if(!smashed&&p>.66f){
                            if(i==12){
                                var hit=stage.Find(Zone.Unit,stage.Shot.dest,stage.Shot.target);
                                float yaw=hit.face.transform.localEulerAngles.y;
                                var old=Engine.Review(match.tape,Board.rev-1).state;
                                bool guard=old.sides[stage.Shot.dest].units[stage.Shot.target].guard;
                                Verify(Mathf.Abs(Mathf.DeltaAngle(yaw,180+(guard?90:0)))<26,"original enemy orientation");
                            }
                            Snap("shards"+i);smashed=true;
                        }
                    }
                    if(stage.Busy&&!stage.Responding&&!stage.Finale){
                        for(int side=0;side<2;side++)loss[side]=Math.Min(loss[side],stage.LifeChange(side));
                        if(!damage&&stage.PointFeedback>.52f&&(loss[0]<0||loss[1]<0)){damage=true;Snap("damage"+i);}
                    }
                    if(i==16&&stage.QuickPortrait&&stage.PortraitOnScreen&&stage.Elapsed>.35f){
                        string expected=duo==0?"Q15":"Q16";
                        if(duo<2&&stage.SummonedCode==expected){
                            Verify(stage.Channel<0&&stage.Weight==0,"ordinary reaction "+expected);
                            Snap("duo-"+expected);
                            duo++;
                        }
                    }
                    if(stage.Spotlight){
                        if(!gate&&stage.Elapsed>.54f){gate=true;Snap("gate"+i);}
                        if(!handed&&stage.Elapsed>1.451f){
                            handed=true;Snap("print"+i);
                            code=stage.SummonedCode;
                            if(!stage.ShowsCard(stage.Shot.id))throw new Exception("Wrong card shown "+code);
                            var slot=stage.Find(Zone.Unit,stage.Shot.side,stage.Shot.slot);
                            if(slot==null||slot.id!=stage.Shot.id||slot.concealed)throw new Exception("Invalid destination "+code);
                        }
                        if(!portrait&&stage.Elapsed>1.93f){portrait=true;Snap("impact"+i);}
                        if(!landed&&stage.Elapsed>2.23f){
                            landed=true;Snap("reveal"+i);
                            bool expected=SpotlightArt.Supports(code)&&!prints.Customized(stage.Shot.id);
                            Verify(stage.PortraitOnScreen==expected,"wrong 2D reveal "+code);
                        }
                    }else if(stage.Impacting){
                        if(!touch&&stage.SinceContact>.018f){touch=true;Snap("land"+i);}
                        if(!wave&&stage.SinceContact>.137f){wave=true;Snap("pulse"+i);}
                        if(!settling&&stage.HasCrater&&stage.SinceContact>.297f){settling=true;Snap("fissure"+i);}
                        peak=Mathf.Max(peak,stage.PeakBoard);max=Mathf.Max(max,stage.PeakNeighbor);moved=stage.NeighborCount;
                    }
                    if(!playingReplay&&!stage.Busy)break;
                }
                Snap("clip"+i);
                if(i==12)Verify(stage.Find(Zone.Grave,1).count==Board.sides[1].grave.Length,"grave updated after impact");
                Debug.Log("Audit clip "+i+" card="+code+" rev="+Board.rev+" end="+endStep+" board="+peak+" neighbor="+max+" n="+moved);
                if(i==6)Verify(responses==4&&damage&&loss[0]==-900,"four links and both LP charges");
                if(i==7)Verify(responses==2&&damage&&loss[1]==-1200,"counter from hand");
                if(i==8||i==14){
                    Verify(finish,"finish animation");
                    yield return Press("Khoảnh khắc khác");
                    Verify(page==Place.Archive&&!isReview&&match==null,"leave finished replay "+i);
                }
                if(i>=12&&i<=14)Verify(attacked&&connected&&smashed&&damage,"attack visibility "+i);
                if(i==16){
                    Verify(duo==2&&!portrait&&!touch&&!wave&&peak==0&&max==0,"two ordinary reactions without a board kick");
                    Verify(Board.sides[0].units[1].id==db.Id("Q15")&&Board.sides[0].units[3].id==db.Id("Q16"),
                        "Swole Doge and Cheems together on the field");
                }
                if(i>=9&&i<=11||i==15||i==18)Verify(landed&&portrait&&code==clipCovers[i]&&SpotlightArt.Supports(code),"2D art "+i);
                if(i<6 && (!portrait||!handed))throw new Exception("Missing summon in "+i);
                if(i==5||i==17)Verify(touch&&wave&&peak==0&&max==0,"light landing only "+i);
                if((i<5||i==15||i==18) && (!touch || peak<.04f || moved>0&&max<.002f))throw new Exception("Missing impact in "+i);
                if(!stage.AtRest)throw new Exception("Failed to settle "+i);
                if(Board.rev!=endStep)throw new Exception("Replay interrupted");
            }
            if(scenario=="all"){
                // End of one clip, pause between scenes and carry speed over the transition.
                PlayClip(clipOrder[16],true);rate=2;
                Step(endStep-Board.rev,true);
                ToggleReview();Advance(2);Advance(.1f);
                Verify(!playingReplay&&runAt==16,"pause playlist");
                ToggleReview();Advance(.01f);
                Verify(playingReplay&&runAt==17&&rate==2,"resume playlist");
                Step(endStep-Board.rev,true);Advance(2);Advance(.1f);
                Verify(runAt==18&&!NextScene,"last playlist clip");
                ExitReview();
                Verify(runAt==-1&&!isReview&&page==Place.Archive,"exit playlist");
            }
        }

    }
}

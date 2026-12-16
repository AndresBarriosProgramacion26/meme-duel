using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    // Account-free local profile. QA can substitute a private directory without touching a player's save.
    [Serializable] internal sealed class Profile
    {
        public int home=6, away=0, familiar, skin, first=0, difficulty=1, unlocked, choiceFlags;
        public bool reduced, shortEffects, muted, coach=true;
        public float music=.38f,effects=.68f;
        public Deck custom;
        // An absent flag means a profile saved before the reviewed decks existed.
        public bool preferVerified;
        public string language="vi";
        public string verifiedHome,verifiedAway;
        public string[] learned=Array.Empty<string>();
        public int completed,shake,badge,answered;
        public string[] lessonsDone=Array.Empty<string>();
        public string lastLesson;
        public int nextExercise;
    }
    [Serializable] internal sealed class MatchFile
    {
        public int episode=-1,mine,rival,level,first,answer;
        public string home,away,result,practice;
        public bool openingCompleted;
        public long closedUtc;
        public int outcome,turns;
        public Tape tape;
    }
    internal enum Place { Home, Setup, Rooms, Library, Framing, Mascots, Chapters, Lines, Archive, ClipRoom, Arena, Academy, Guided }
    internal enum Overlay { None, Pause, Options, Help, Log, Pile, Inspect, ConfirmNew, ConfirmQuit, EndTurn, LeaveEditor, LeaveFraming, Materials, Chain, Souvenirs, Training, ConfirmTraining, Roster, Abandon, LeaveRoom, Surrender, Language }
    [DefaultExecutionOrder(-500)]
    internal sealed partial class DuelClient:MonoBehaviour
    {
        Library db;
        Prints prints;
        DuelAudio audioBus;
        DuelStage stage;
        Season season;
        Highlights reel,tutorials,practice;
        Profile profile;
        Place page;
        Overlay overlay;
        Overlay returnTo;
        Place returnPlace=Place.Home;
        MatchFile match;
        Packet packet;
        Board Board=>packet?.state;
        readonly int[] companions=new int[2];
        readonly List<string> history=new List<string>();
        readonly List<int> historyTeam=new List<int>();
        string fatal,toast;
        float toastEnd,wait,uiTime,transition;
        int w,h,episode=-1,archivePick;
        bool playingReplay,isReview,showResult,savedAtEnd,hasLoaded;
        int endStep,clipStart;
        bool waiting=>dealing||stage.Busy||wait>0;
        bool human=>!isReview&&RoomInput&&Board!=null&&!Board.Over&&Board.actor==0;
        bool canPlay=>human&&!stage.Busy&&!dealing&&overlay==Overlay.None;
        static string[] args;
        static string Option(string flag)
        {
            int pos=Array.IndexOf(args,flag);
            return pos>=0 && pos+1<args.Length?args[pos+1]:null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()=>new GameObject("Meme Duel • Client").AddComponent<DuelClient>();
        void Awake()
        {
            args=Environment.GetCommandLineArgs();
            Application.targetFrameRate=60;QualitySettings.vSyncCount=1;QualitySettings.antiAliasing=4;
            Application.runInBackground=true;
            try{
                InitAudit();
                if(!isAudit&&!Application.isEditor&&!Screen.fullScreen&&Option("-screen-width")==null){
                    var display=Screen.currentResolution;
                    int limit=Math.Min(display.width-38,(display.height-110)*16/9);
                    if(limit>600&&(Screen.width>limit||Screen.height>display.height-90))
                        Screen.SetResolution(limit,limit*9/16,FullScreenMode.Windowed);
                }
                db=Engine.Load();
                profile=ReadProfile();
                DuelLanguage.Register(db);
                if(!DuelLanguage.Select(profile.language))DuelLanguage.Select("vi");
                profile.language=DuelLanguage.Code;
                pickHome=ReviewedPick(profile.verifiedHome,0);
                pickAway=ReviewedPick(profile.verifiedAway,1);
                profile.home=Mathf.Clamp(profile.home,0,db.decks.Length-1);
                profile.away=Mathf.Clamp(profile.away,0,db.decks.Length-1);
                profile.familiar=Mathf.Clamp(profile.familiar,0,3);
                profile.skin=Mathf.Clamp(profile.skin,0,1);
                profile.shake=Mathf.Clamp(profile.shake,0,2);
                profile.first=Mathf.Clamp(profile.first,0,2);
                profile.difficulty=profile.difficulty==0?3:Mathf.Clamp(profile.difficulty,1,3);
                profile.unlocked=Mathf.Clamp(profile.unlocked,0,7);
                if(!Won(profile.badge-1))profile.badge=0;
                season=JsonUtility.FromJson<Season>(Resources.Load<TextAsset>("Season").text);
                reel=JsonUtility.FromJson<Highlights>(Resources.Load<TextAsset>("GameArt/showcase").text);
                tutorials=JsonUtility.FromJson<Highlights>(Resources.Load<TextAsset>("GameArt/tutorials").text);
                ReadPractice();
                RecoverProgress();
                prints=new Prints(db);
                audioBus=gameObject.AddComponent<DuelAudio>();
                G.Touch=()=>audioBus.Cue("tap");
                stage=new DuelStage(transform,db,prints){sound=audioBus};
                chaptersPick=profile.unlocked;
                Apply();
                if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                    Debug.LogWarning("Không có GPU. Không thể ghi bản dựng 3D.");
                Change(Place.Home);
                hasLoaded=true;
                if(!isAudit)Application.wantsToQuit+=ReadyToQuit;
                Debug.Log("Meme Duel • native Rust v"+db.version+" • "+db.cards.Length+" cards • "+db.decks.Length+
                    " decks • "+db.curated.Length+" curated • "+reel.clips.Length+" clips • "+season.episodes.Length+" episodes • "+Application.unityVersion);
                BeginAudit();
            }catch(Exception e){Fatal(e);}
        }
        void Apply()
        {
            audioBus.SetVolume(profile.muted?0:profile.music,profile.muted?0:profile.effects);
            companions[0]=profile.familiar;
            companions[1]=match!=null&&page==Place.Arena?match.rival:(profile.familiar+1)%4;
            float shake=profile.shake==0?1:profile.shake==1?.43f:0;
            if(page==Place.Arena&&packet!=null&&(stage.reduced!=profile.reduced||stage.Shake!=shake)){
                if(stage.Busy){stage.CancelScene();stage.State(Board);replayFrozen=false;}
                if(profile.reduced&&dealing)EndDeal();
            }
            stage.Shake=shake;
            // The profile controls one seat. Offline opponents keep the same field on
            // resume because the companion choice is part of the saved match.
            int myField=NetworkMatch?roomHomeSkin:profile.skin;
            int farField=NetworkMatch?roomAwaySkin:page==Place.Arena&&match!=null?(match.rival&1):myField;
            stage.Dress(myField,companions[0],companions[1],profile.reduced,farField);
        }
        void Change(Place next)
        {
            CancelCarry();EndDragPayment();
            EndDeal();
            if(page==Place.Arena&&next!=Place.Arena&&arenaNotice)toastEnd=0;
            if(page==Place.ClipRoom&&next!=Place.ClipRoom)CloseClipRoom();
            if(next!=Place.Arena)fromClipRoom=false;
            if(next!=Place.Arena&&next!=Place.ClipRoom)clipFromLibrary=false;
            page=next;overlay=Overlay.None;returnTo=Overlay.None;transition=0;
            if(next==Place.Home)inShelf=false;
            if(next==Place.Home||next==Place.Chapters){freePending=Ongoing("table");storyPending=Ongoing("chapter");}
            GUIReset();
            bool onField=next==Place.Arena||next==Place.Guided;
            stage.SetMode(onField,next==Place.Mascots||next==Place.Lines);
            audioBus.SetBattle(onField);
            if(next==Place.Mascots){stage.studioIndex=profile.familiar;stage.spin=0;}
        }
        void Home(){FinishMoveSave();StopRoom();SaveProfile();stage.CancelScene();episode=-1;match=null;isReview=false;Change(Place.Home);}
        bool arenaNotice,toastOnResult;
        bool HasToast=>toastEnd>Time.unscaledTime&&!string.IsNullOrEmpty(toast);
        // The room header carries the version both players must be able to compare.
        float ToastTop=>page==Place.Rooms?826:page==Place.Setup?840:page==Place.Arena?75:38;
        void Tell(string msg,float life=3.6f,bool overResult=false)
        {
            arenaNotice=false;toastOnResult=overResult;toast=msg;toastEnd=Time.unscaledTime+life;
        }
        void Fatal(Exception e){clipDraft?.Pause();stage?.MixClip(0);fatal=e.Message;Debug.LogException(e);if(isAudit)FailAudit(e.Message);}
        void Update()
        {
            if(fatal!=null||!hasLoaded)return;
            try{
                if(moveSave!=null&&moveSave.IsCompleted)FinishMoveSave();
                if(w!=Screen.width||h!=Screen.height){FinishDrag();w=Screen.width;h=Screen.height;stage.Resize(w/(float)Math.Max(1,h));}
                bool fixedStep=recording||isAudit&&(scenario=="foils"||scenario=="festival"||scenario=="impact"||scenario=="clip");
                var dt=fixedStep?1f/movieRate:Mathf.Min(.085f,Time.unscaledDeltaTime);
                uiTime+=dt;transition+=dt;
                prints.LightTick(uiTime,dt,profile.reduced);
                if(Journal.Warning!=null&&toastEnd<=Time.unscaledTime){Tell(Journal.Warning,5);Journal.DismissWarning();}
                if(lan!=null||frames.Count!=0)PollRoom();
                CheckKeys();
                if(page==Place.ClipRoom){
                    clipDraft?.Tick(LocalClipVolume);
                    if(overlay!=Overlay.None){clipDraft?.Pause();dragCue=false;}
                }
                if(overlay==Overlay.None){
                    bool paused=page==Place.Arena && isReview && replayFrozen;
                    var tempo=page==Place.Arena && isReview?rate:1;
                    if(!paused){
                        if(page==Place.Arena&&waitingForSeal&&!dealing){
                            waitingForSeal=false;
                            stage.PlaySeal(Board);
                        }
                        stage.Tick(dt*tempo);
                    }
                    if(page==Place.Arena){
                        TrackLife();
                        if(dealing)TickDeal(dt);
                        else if(!paused&&!stage.Busy&&(!isAudit||scenario!="long"&&scenario!="recovery"&&scenario!="room"))Advance(dt*tempo);
                    }else if(page==Place.Guided)TrackLife();
                    else if(page==Place.Lines)TalkTick(dt);
                    else if(page==Place.Mascots&&spinPet&&!profile.reduced)stage.spin+=dt*51;
                }
                audioBus.SetPlayback(page==Place.Arena&&(overlay!=Overlay.None||isReview&&replayFrozen),
                    page==Place.Arena&&isReview?rate:1,stage.OutroTime);
                stage.MixClip((page==Place.Arena||page==Place.Guided)&&!(isReview&&replayFrozen)?LocalClipVolume:0);
                if(isAudit)AuditUpdate(dt);
            }catch(Exception e){Fatal(e);}
        }
        float LocalClipVolume=>overlay==Overlay.None&&!recording&&(isAudit?scenario=="clipaudio":Application.isFocused)?audioBus.ClipGain:0;
        void LateUpdate()
        {
            prints?.Trim();
            // Both docks have reserved space in the HUD, even while choosing a response.
        }
        void OnDestroy(){Application.wantsToQuit-=ReadyToQuit;FinishMoveSave();StopRoom();CloseClipRoom();framer?.Dispose();stage?.DisposeView();G.Touch=null;G.Inspected=null;StudioModel.Clear();}
        void CheckKeys()
        {
            if(isAudit)return;
            if(Input.GetKeyDown(KeyCode.F11))ToggleScreen();
            if(prints.HeldToInspect){
                if(Input.GetKeyDown(KeyCode.Escape))prints.ReleaseInspection();
                return;
            }
            if(CarryKeys())return;
            if(Input.GetKeyDown(KeyCode.Escape)){Back();return;}
            if(overlay!=Overlay.None)return;
            if(page==Place.Academy||page==Place.Guided){StudyKeys();return;}
            if(page==Place.Framing){FrameKeys();return;}
            if(page==Place.ClipRoom){ClipKeys();return;}
            if(page==Place.Lines){
                if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return))TalkNext();
                return;
            }
            if(page!=Place.Arena)return;
            if(Input.GetKeyDown(KeyCode.Space)){
                if(dealing)EndDeal();
                else if(isReview)ToggleReview();
                else if(stage.Busy)stage.CancelScene();
                else if(human)Hint();
                return;
            }
            if(dealing)return;
            if(isReview){
                if(Input.GetKeyDown(KeyCode.RightArrow))Step(1);
                if(Input.GetKeyDown(KeyCode.LeftArrow))Step(-1);
            }else if(canPlay){
                if(Input.GetKeyDown(KeyCode.H))Hint();
                if(Input.GetKeyDown(KeyCode.Return) && picked>=0)Do(picked);
                for(int i=0;i<Math.Min(9,Board.sides[0].hand.Length);i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Select(Zone.Hand,0,i);
            }
        }
        void Back()
        {
            if(overlay!=Overlay.None){ClosePopup();return;}
            if(page==Place.Home)Pop(Overlay.ConfirmQuit);
            else if(page==Place.Academy||page==Place.Guided)StudyBack();
            else if(page==Place.Rooms&&(editInvite||showCode))ConcealRoomCodes();
            else if(page==Place.Rooms&&RoomLocked)Pop(Overlay.LeaveRoom);
            else if(RoomInterrupted){if(lan==null)Home();else Pop(Overlay.LeaveRoom);}
            else if(page==Place.Arena){
                if(dealing)EndDeal();
                else if(stage.Busy){stage.CancelScene();replayFrozen=false;}
                else if(isReview)ExitReview();
                else if(hasChoice)GUIReset();
                else Pop(Overlay.Pause);
            }else if(page==Place.Mascots&&wardrobeFromSetup){GoSetup(curatedMatch);}
            else if(page==Place.Framing){LeaveFraming();}
            else if(page==Place.ClipRoom)Change(clipFromLibrary?Place.Library:Place.Archive);
            else if(page==Place.Library){EscapeLibrary();}
            else if(page==Place.Lines)Change(Place.Chapters);
            else Home();
        }
        void ToggleScreen(){FinishDrag();Screen.fullScreen=!Screen.fullScreen;}
        void Pop(Overlay next)
        {
            if(overlay==Overlay.Pile&&next==Overlay.Inspect){overlay=next;return;}
            bool fromPause=overlay==Overlay.Pause;
            bool fromChoice=(overlay==Overlay.Materials||overlay==Overlay.Chain||overlay==Overlay.Training||overlay==Overlay.Roster)&&next==Overlay.Inspect ||
                overlay==Overlay.Training&&next==Overlay.ConfirmTraining;
            returnTo=fromPause||fromChoice?overlay:Overlay.None;
            overlay=next;
        }
        void ClosePopup()
        {
            if(overlay==Overlay.Materials)EndDragPayment();
            if(overlay==Overlay.ConfirmQuit&&interruptQuit){RestoreMenu();return;}
            if(overlay==Overlay.Language){LeaveLanguages();return;}
            if(overlay==Overlay.Options)SaveProfile();
            if(overlay==Overlay.Inspect&&seeSource){seeSource=false;return;}
            if(overlay==Overlay.Inspect&&fromPile){fromPile=false;overlay=Overlay.Pile;return;}
            overlay=returnTo;returnTo=Overlay.None;
        }
        void OnGUI()
        {
            if(fatal!=null){
                GUI.Box(new Rect(30,40,Mathf.Max(460,Screen.width-60),145),"Meme Duel\n\n"+fatal);
                if(GUI.Button(new Rect(45,190,130,40),"Thoát"))Application.Quit();
                return;
            }
            if(!hasLoaded||Event.current.type==EventType.Layout)return;
            Begin();
            var previous=page;
            try{
                if(isAudit&&printIndex!=null){RarityProof();return;}
                TrackCarry();
                bool popup=overlay!=Overlay.None;
                G.Block=popup||RoomInterrupted||Carrying;
                if(Carrying)CarryBoard();
                else switch(page){
                    case Place.Home:Landing();break;
                    case Place.Academy:StudyMenu();break;
                    case Place.Guided:StudyBoard();break;
                    case Place.Setup:SetupPanel();break;
                    case Place.Rooms:RoomLobby();break;
                    case Place.Mascots:Wardrobe();break;
                    case Place.Chapters:Chapters();break;
                    case Place.Lines:Talk();break;
                    case Place.Archive:Archive();break;
                    case Place.ClipRoom:ClipRoom();break;
                    case Place.Arena:Hud();break;
                    case Place.Library:DrawLibrary();break;
                    case Place.Framing:DrawFraming();break;
                }
                G.Block=false;
                DrawReturningCard();
                if(previous==Place.Arena&&page==Place.Arena&&NetworkMatch&&!popup){
                    if(RoomInterrupted)BrokenLink();else NetworkBanner();
                }
                if(previous==page && popup && overlay!=Overlay.None)Popup();
                bool covering=overlay==Overlay.Training||page==Place.Arena&&overlay==Overlay.None&&(dealing||stage.Spotlight||stage.FullOverlay||(showResult&&!toastOnResult));
                if(!covering&&!RoomInterrupted&&!Carrying&&HasToast){
                    float width=Mathf.Clamp(Width(toast,17,Face.Bold)+66,420,1290);
                    Border(R(800-width/2,ToastTop,width,53),Ink,Mint,12,2);
                    Mid(R(817-width/2,ToastTop,width-34,53),toast,17,Ivory,Face.Bold,12);
                }
                if(recording)MovieCursor();
            }catch(ExitGUIException){throw;}
            catch(Exception e){Fatal(e);}
            finally{G.End();}
        }
    }
}

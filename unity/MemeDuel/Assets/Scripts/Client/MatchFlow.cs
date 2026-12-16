using System;
using UnityEngine;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int lastShotTurn=-1;
        bool needsSave,recordedAtEnd;
        float rate=1;
        bool replayFrozen,waitingForSeal;
        void QueueSeal()=>waitingForSeal=Sealed(Board)&&!profile.reduced&&(isReview||!profile.shortEffects);
        void ToggleReview()
        {
            if(!isReview)return;
            if(playingReplay){playingReplay=false;replayFrozen=stage.Busy;}
            else{
                replayFrozen=false;
                if(Board.rev==endStep&&!stage.Busy&&!NextScene)Step(0);
                playingReplay=true;
            }
        }
        void NextRate()=>rate=rate<1?1:rate<1.5f?1.5f:rate<2?2:.75f;
        string RateLabel()=>rate.ToString("0.##")+"×";
        public string ActiveFile => episode>=0?"chapter":Training?PracticeFile(db.Preset(match.practice)):"table";
        int queuedAnswer;
        void StartGame(int chapter,bool replace=false,int answer=0)
        {
            queuedAnswer=answer;episode=chapter;
            string file=chapter>=0?"chapter":"table";
            if(!replace&&Journal.Has(file)){
                try{
                    var old=ReadMatch(file,out var prior);
                    if(old!=null&&!prior.Over){
                        Pop(Overlay.ConfirmNew);return;
                    }
                }catch(Exception){Tell("Bản lưu trước không tương thích. Tệp cũ sẽ được giữ riêng.");}
            }
            var ep=chapter<0?null:season.episodes[chapter];
            int home=profile.home,away=ep!=null?db.Preset(ep.away):profile.away;
            uint seed=ep!=null?(uint)ep.seed:(uint)(DateTime.UtcNow.Ticks^(DateTime.UtcNow.Ticks>>32));
            if(ep==null&&isAudit&&seedForTest.HasValue)seed=seedForTest.Value;
            int first=ep!=null?0:profile.first==2?(int)(seed%2):profile.first;
            var built=profile.custom;
            if(chapter<0&&curatedMatch){
                home=db.decks.Length+pickHome;
                away=db.decks.Length+pickAway;
                built=null;
            }
            // Chapter 1 offers a reproducible learning line with the cat deck. Other rounds honour
            // the player's current deck. This is labelled on the campaign screen.
            if(chapter==0){home=db.Preset("meo");built=null;}
            try{
                var started=Engine.Start(db,home,away,seed,first,built);
                match=new MatchFile {
                    episode=episode,answer=chapter<0?0:answer,first=first,mine=profile.familiar,rival=RivalPet(profile.familiar,chapter<0?away:chapter),
                    level=ep!=null&&chapter<2?0:profile.difficulty,
                    home=built?.name??db.PlayDeck(home).name,away=db.PlayDeck(away).name
                };
                OpenMatch(started,false);
                SaveGame();
                if(chapter==0&&profile.coach)Hint(true);
                BeginDeal();
                audioBus.Cue("start");
            }catch(Exception e){Tell(e.Message);}
        }
        void OpenMatch(Packet initial,bool playback)
        {
            FinishMoveSave();
            needsSave=false;ClearSaveIssue();
            trainingNotice=null;isReview=playback;showResult=savedAtEnd=replayFrozen=recordedAtEnd=false;rate=1;lastShotTurn=-1;
            packet=initial;raisedIndex=-1;
            stage.CancelScene();
            Change(Place.Arena);
            Apply();
            stage.ResetCompanions();
            stage.State(Board);
            if(Board.rev==0)QueueSeal();else waitingForSeal=false;
            wait=initial.state.actor==1?.87f:.24f;
            BeginHistory(Board);
            if(episode==0 && profile.coach && !playback && Board.rev==0 && match.tape!=null)Hint(true);
        }
        void LoadGame(string file)
        {
            try{
                var saved=ReadMatch(file,out var _);
                if(saved==null||saved.tape==null)throw new InvalidOperationException("Chưa có ván để tiếp tục.");
                var next=Engine.Resume(saved.tape);
                if(next.state.Over){LoadReplay(saved);return;}
                match=saved;episode=match.episode;queuedAnswer=match.answer;
                OpenMatch(next,false);
                if(Training&&Lesson()!=null)Hint();
                Tell("Đã trở lại lượt "+Board.turn+".");arenaNotice=true;
            }catch(Exception e){Tell("Không mở được bản lưu. "+e.Message);}
        }
        void LoadReplay(MatchFile saved)
        {
            if(saved?.tape?.moves==null||!saved.KnownCompanions)throw new InvalidOperationException("Không tìm thấy ván gần nhất.");
            // Validate the entire tape on entry so a truncated ending cannot strand the player.
            Engine.Review(saved.tape,saved.tape.moves.Length);
            var head=Engine.Review(saved.tape,0);
            archivePick=reel.clips.Length;runAt=-1;
            match=saved;episode=-1;clipStart=0;endStep=saved.tape.moves.Length;
            playingReplay=true;
            OpenMatch(head,true);
        }
        bool NextScene=>runAt>=0&&runAt+1<clipOrder.Length;
        void PlayClip(int index,bool continuous=false)
        {
            if(index==reel.clips.Length){
                try{LoadReplay(Journal.Read<MatchFile>("last"));}catch(Exception e){Tell(e.Message);}
                return;
            }
            var clip=reel.clips[index];
            var initial=Engine.Review(clip.tape,clip.step);
            archivePick=index;
            runAt=continuous?Array.IndexOf(clipOrder,index):-1;
            match=new MatchFile{tape=clip.tape,mine=profile.familiar,rival=RivalPet(profile.familiar,1),
                home=clip.tape.decks[0].name,away=clip.tape.decks[1].name};
            endStep=clip.tape.moves.Length;
            clipStart=clip.step;episode=-1;
            playingReplay=true;
            OpenMatch(initial,true);
            wait=.72f;
        }
        void ExitReview()
        {
            var next=ChainStudyActive?chainStudyFrom:FromAlbum?Place.Library:Place.Archive;
            chainStudy=null;
            playingReplay=false;isReview=false;runAt=exampleId=-1;
            stage.CancelScene();match=null;
            if(fromClipRoom)OpenClipRoom();else Change(next);
        }
        void Step(int delta,bool keepGoing=false)
        {
            if(!isReview)return;
            if(ChainStudyActive){
                int choice=chainStudy.prefix.moves.Length;
                if(delta>0&&Board.rev>=endStep)return;
                if(delta<=0){endStep=choice;match.tape=chainStudy.prefix;}
            }
            replayFrozen=false;
            if(!keepGoing)playingReplay=false;
            int mark=Mathf.Clamp(Board.rev+delta,clipStart,endStep);
            bool restart=delta==0 || (mark==Board.rev&&delta>0);
            if(restart)mark=clipStart;
            Packet after;
            try{after=Engine.Review(match.tape,mark);}
            catch(Exception ex){ExitReview();Tell("Không đọc được nước tiếp theo. "+ex.Message);return;}
            waitingForSeal=false;
            if(mark==Board.rev+1){Observe(after,match.tape.moves[Board.rev]);return;}
            stage.CancelScene();
            stage.ResetCompanions();
            packet=after;lastShotTurn=-1;stage.State(Board);GUIReset();
            if(restart&&Board.rev==0)QueueSeal();
            history.Clear();logFocus=chainFocus=-1;Record(Board);
            wait=.35f;
        }
        const int LinkEvent=-2,TieEvent=-1,ChainEvent=-3;
        void AddHistory(string label,int side,int turn=0,int id=-1,Offering[] paid=null,ResolvedLink[] resolution=null)
        {
            if(history.Count==160){history.RemoveAt(0);if(logFocus>=0)logFocus--;if(chainFocus>=0)chainFocus--;}
            history.Add((label,side,turn,id,paid,resolution));
        }
        void BeginHistory(Board first)
        {
            history.Clear();logFocus=chainFocus=-1;
            // A resumed first packet can already be several moves into a new round.
            if(NetworkMatch)NoteRoomGap(0,first);
            Record(first);
        }
        void Record(Board state)
        {
            if(NetworkMatch&&RoomSurrender(state)&&(uint)state.winner<2)
                AddHistory("Xin thua ván này.",1-state.winner);
            // A final discard and the next draw share a Rust packet. Replay,
            // resume and live play must all show the discard on the old turn.
            int boundary=Array.FindIndex(state.cues,c=>c.kind=="turn");
            for(int n=0;n<state.cues.Length;n++){
                var evt=state.cues[n];
                string label=evt.text;
                if(string.IsNullOrWhiteSpace(label))
                    label=evt.kind=="attack"?db.Name(evt.id)+" tấn công":evt.id>=0?db.Name(evt.id):null;
                if(string.IsNullOrEmpty(label))continue;
                bool shown=(evt.kind=="extra"||evt.kind=="summon")&&(uint)evt.id<db.cards.Length;
                int side=evt.kind=="finish"&&state.winner==-1?TieEvent:evt.side;
                int turn=n<boundary&&state.turn>1?state.turn-1:state.turn;
                AddHistory(label,side,turn,shown?evt.id:-1,shown?evt.paid:null);
            }
            if(state.resolution?.Length>0)
                AddHistory(state.resolution.Length>1?"Đã giải chuỗi":"Đã xử lý 1 mắt xích",ChainEvent,state.turn,resolution:state.resolution);
        }
        void Observe(Packet next,Move? command)
        {
            var prev=Board;
            packet=next;raisedIndex=-1;
            bool focus=(isReview||!profile.shortEffects) && (lastShotTurn!=Board.turn||!Array.Exists(Board.cues,c=>c.entry=="pendulum"));
            stage.Play(prev,Board,command,focus,isReview);
            if(stage.PlannedSpotlight)lastShotTurn=Board.turn;
            GUIReset();
            Record(Board);
            if(!isReview&&!NetworkMatch)SaveMove();
            wait=isReview?.53f:Board.actor==1?.42f:.08f;
            if(Board.Over)wait=.34f;
            if(isReview&&NextScene&&Board.rev==endStep)wait=Board.Over?1.95f:1.04f;
        }
        void Do(int n)
        {
            if(!canPlay||n<0||n>=Board.actions.Length)return;
            if(NetworkMatch){PlayOnline(n);return;}
            // A player can skip the animation and confirm immediately. Honor
            // that input after the previous revision is durable, in order.
            FinishMoveSave();
            var move=Board.actions[n];
            try{
                var lesson=Training?Lesson():null;
                int step=Board.rev;
                var next=Engine.Play(step,n);
                RecordPractice(lesson,move,step);
                Observe(next,move);
                if(lesson!=null&&Lesson()!=null)Hint();
            }
            catch(InvalidOperationException e){Tell(e.Message);GUIReset();}
        }
        void Advance(float dt)
        {
            if(wait>0){wait-=dt;return;}
            if(moveSave!=null)return;
            if(Training&&trainingNotice!=null){
                if(saveIssue==null){Tell(trainingNotice,4.2f);arenaNotice=true;}
                trainingNotice=null;
            }
            if(isReview){
                if(Board.rev>=endStep){
                    if(NextScene&&playingReplay){
                        float speed=rate;
                        PlayClip(clipOrder[runAt+1],true);
                        rate=speed;
                    }else playingReplay=false;
                    return;
                }
                if(playingReplay)Step(1,true);
                return;
            }
            if(Board.Over){
                if(!showResult){
                    showResult=true;
                    if(!NetworkMatch&&!savedAtEnd)SaveGame();
                    for(int k=0;k<2;k++)stage.pets[k].React(Board.winner<0?"tap":Board.winner==k?"win":"lose");
                    audioBus.Cue(DuelAudio.ResultCue(Board.winner));
                }
            }else if(!NetworkMatch&&Board.actor==1)Observe(Engine.Bot(Board.rev,match.level),null);
        }
        bool Ongoing(string file)=>OngoingMatch(file)!=null;
        MatchFile OngoingMatch(string file)
        {
            if(!Journal.Has(file))return null;
            try{
                var loaded=ReadMatch(file,out var saved);
                return loaded!=null&&!saved.Over?loaded:null;
            }catch(Exception){return null;}
        }
    }
}

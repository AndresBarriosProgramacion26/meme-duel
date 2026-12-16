using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        Profile ReadProfile()
        {
            Profile player;
            try{player=Journal.Read<Profile>("player")??new Profile{preferVerified=true};}
            catch(Exception e){
                Debug.LogWarning(e.Message);
                Tell("Không đọc được tùy chọn cũ. Đang dùng mặc định.");
                return new Profile{preferVerified=true};
            }
            player.music=float.IsFinite(player.music)?Mathf.Clamp01(player.music):.38f;
            player.effects=float.IsFinite(player.effects)?Mathf.Clamp01(player.effects):.68f;
            var deck=player.custom;
            // Unity writes null inline class fields as an empty instance. A stock deck
            // must survive a cold restart without being treated as a corrupt custom one.
            if(deck!=null){
                if(string.IsNullOrEmpty(deck.id)&&string.IsNullOrEmpty(deck.name)&&
                   (deck.main?.Length??0)==0&&(deck.extra?.Length??0)==0)player.custom=null;
                else try{Engine.Validate(deck);}
                    catch(Exception e){Journal.Protect("player");player.custom=null;Tell(e.Message);}
            }
            return player;
        }
        bool profileDirty;
        string saveIssue;

        // Draws used by the earlier desktop builds. Preserve an unfinished
        // hand exactly as dealt. Lesson() only uses coaching text if the deck,
        // seed and entire prefix still match the current recording.
        static readonly HashSet<(int episode,ulong seed)> previousChapters=new HashSet<(int,ulong)>{
            (0,981),(1,424),(2,742),(3,959),(4,1302),(5,422),(6,484),(7,543),
            // Five guided replays replaced after reviewing the visible artwork.
            (0,1105460390),(2,32743121),(3,155602),(4,14113629),(6,1830177)
        };
        static readonly HashSet<(string key,ulong seed)> previousDrills=new HashSet<(string,ulong)>{
            ("ca-khia",3),("toang",135),("meo",105),("sinh-vien",11),("trieu-dinh",64),
            ("mixi",54),("mixi",19705),("ckg",5),("ngot",41),("f1",4),("chiikawa",20),("sekai",147),
            ("500bro",0),("one-piece",9),("vtuber",23),("bong-da",23),("cs",6),
            ("khoi",58),("murica",20),("lol",45),("reels",17),
            ("ca-khia",49091),("toang",13091),("doraemon",152),("f1",102),("chiikawa",822),("genshin",12),
            ("brainrot",135),("sinh-vien",17255074),("sekai",556)
        };

        // Validate the slot as well as the moves. A copied or stale practice file
        // must never cause the next autosave to use a different game mode.
        bool CompatibleSlot(string file,MatchFile m)
        {
            var t=m.tape;
            if(t?.moves==null||t.decks?.Length!=2||t.decks[0]==null||t.decks[1]==null||
                t.first!=m.first||m.level<0||m.level>3||!m.KnownCompanions||
                m.answer<0||m.answer>2||m.episode< -1||m.episode>=season.episodes.Length)return false;
            if(m.episode>=0){
                var ep=season.episodes[m.episode];
                return file=="chapter"&&string.IsNullOrEmpty(m.practice)&&t.first==0&&ep.away==t.decks[1].id&&
                    ((ulong)ep.seed==t.seed||previousChapters.Contains((m.episode,t.seed)))&&
                    (m.episode!=0||t.decks[0].id=="meo");
            }
            if(string.IsNullOrEmpty(m.practice))return file=="table";
            int index=db.Preset(m.practice);
            var line=practice.clips[index];
            return line.key==m.practice&&file==PracticeFile(index)&&t.first==0&&t.decks[0].id==m.practice&&
                t.decks[1].id==line.tape.decks[1].id&&
                (FindDrill(line,t.seed)!=null||previousDrills.Contains((line.key,t.seed)));
        }

        MatchFile ReadMatch(string file,out Board final)
        {
            Board state=null;
            var result=Journal.Read<MatchFile>(file,saved=>{
                if(!CompatibleSlot(file,saved))return false;
                state=Engine.Review(saved.tape,saved.tape.moves.Length).state;
                return true;
            });
            final=state;
            return result;
        }

        void AwardChapter(MatchFile game,bool recovery)
        {
            int i=game.episode,flag=1<<i;
            profile.completed|=flag;
            if((game.answer==1||game.answer==2)&&(!recovery||(profile.answered&flag)==0)){
                profile.answered|=flag;
                if(game.answer==2)profile.choiceFlags|=flag;else profile.choiceFlags&=~flag;
            }
            profile.unlocked=Math.Max(profile.unlocked,Math.Min(i+1,season.episodes.Length-1));
            chaptersPick=profile.unlocked;
        }

        void RecoverProgress()
        {
            // A crash after committing the chapter but before committing the profile
            // is recoverable from the legal winning tape. Never replay a reward twice.
            try{
                var completed=ReadMatch("chapter",out var state);
                if(completed==null||state.winner!=0)return;
                int previous=profile.completed,opened=profile.unlocked,answers=profile.answered;
                AwardChapter(completed,true);
                if(previous!=profile.completed||opened!=profile.unlocked||answers!=profile.answered)
                    SaveProfile();
            }catch(Exception){Tell("Chưa đọc được ván cốt truyện cũ. Tệp này sẽ được giữ riêng.");}
        }

        bool SaveProfile()
        {
            profileDirty=true;
            try{
                Journal.Store("player",profile);
                profileDirty=false;return true;
            }catch(Exception e){Tell("Không lưu được hồ sơ. "+e.Message);return false;}
        }

        // At most one immutable turn is in flight. Let the scene play while
        // the disk commits it, but accept no subsequent move until completion.
        Task moveSave;
        void CaptureMove()
        {
            match.tape=JsonUtility.FromJson<Tape>(Engine.Save());
            if(match.tape.moves.Length!=Board.rev||!CompatibleSlot(ActiveFile,match))
                throw new InvalidDataException("Bản ghi chưa khớp với ván đang mở.");
        }
        void SaveFailed(Exception error)
        {
            needsSave=true;
            saveIssue="Chưa lưu được ván. "+error.Message;
            Tell(saveIssue,6);
        }
        void ClearSaveIssue()
        {
            if(saveIssue!=null&&toast==saveIssue)toastEnd=0;
            saveIssue=null;
        }
        void FinishMoveSave()
        {
            if(moveSave==null)return;
            try{
                moveSave.GetAwaiter().GetResult();
                needsSave=false;ClearSaveIssue();
            }catch(Exception error){SaveFailed(error);}
            finally{moveSave=null;}
        }
        void SaveMove()
        {
            if(Board.Over||profileDirty||Journal.NeedsRecovery(ActiveFile)){
                SaveGame();
                return;
            }
            needsSave=true;ClearSaveIssue();
            try{
                CaptureMove();
                moveSave=Journal.StoreMove(ActiveFile,match);
            }catch(Exception error){SaveFailed(error);}
        }

        bool SaveGame()
        {
            FinishMoveSave();
            if(page==Place.Guided||isReview||NetworkMatch||match==null||packet==null)return false;
            needsSave=true;
            try{
                CaptureMove();
                Journal.Store(ActiveFile,match);
                if(Board.Over&&episode>=0&&Board.winner==0){
                    AwardChapter(match,false);
                    if(!SaveProfile())throw new IOException("Chưa lưu được phần thưởng vào hồ sơ.");
                }
                if(profileDirty&&!SaveProfile())throw new IOException("Chưa lưu được hồ sơ.");
                needsSave=false;ClearSaveIssue();
            }catch(Exception e){
                SaveFailed(e);return false;
            }
            if(Board.Over){
                // These are conveniences, independent of progress and the primary save.
                savedAtEnd=true;
                try{Journal.Store("last",match);}
                catch(Exception){Tell("Đã lưu kết quả. Chưa cập nhật được nút xem ván gần nhất.");}
                if(!recordedAtEnd){
                    try{recordedAtEnd=SaveRecording();}
                    catch(Exception){recordedAtEnd=false;}
                    if(!recordedAtEnd)Tell("Đã lưu kết quả. Chưa ghi được vào tủ phát lại.");
                }
            }
            return true;
        }

        // A tape may legally contain a card retired after its deal. Keep it
        // resumable, but check both lists as new decks before a fresh deal.
        bool RematchAllowed()
        {
            try{
                foreach(var deck in match.tape.decks)Engine.Validate(deck);
                return true;
            }catch(Exception e){
                Tell("Về sảnh để chọn bộ mới. "+e.Message,5,overResult:true);
                arenaNotice=true;
                return false;
            }
        }

        void RestartMatch(bool shuffle)
        {
            if(!RematchAllowed())return;
            // Respect the saved lists even if the player has since changed a preset
            // or deleted a local deck from the collection. A rematch gets a fresh draw.
            var last=match.tape;
            var initial=new Tape{version=last.version,first=last.first,decks=last.decks,
                seed=shuffle?(uint)(DateTime.UtcNow.Ticks^(DateTime.UtcNow.Ticks>>32)):last.seed,
                moves=Array.Empty<Move>()};
            try{
                var first=Engine.Resume(initial);
                match=new MatchFile{episode=match.episode,answer=match.answer,practice=match.practice,
                    home=match.home,away=match.away,level=match.level,mine=match.mine,rival=match.rival,first=match.first,
                    nearBoard=match.nearBoard,farBoard=match.farBoard};
                OpenMatch(first,false);
                SaveGame();
                if(Training&&Lesson()!=null)Hint();
                else if(episode==0&&profile.coach)Hint(true);
                BeginDeal();audioBus.Cue("start");
            }catch(Exception e){Tell("Chưa thể đấu lại. "+e.Message);}
        }
        bool allowQuit,interruptQuit;
        Overlay beforeQuit,parentBeforeQuit;
        bool draftPhoto=>page==Place.Framing&&framer!=null&&framer.Dirty;
        bool draftDeck=>(page==Place.Framing||page==Place.Library||FromAlbum||clipFromLibrary)&&libraryRoom!=null&&libraryRoom.HasDraft;
        bool Unsaved=>needsSave||profileDirty||draftPhoto||draftDeck;

        bool ReadyToQuit()
        {
            if(allowQuit||!hasLoaded||fatal!=null)return true;
            if(overlay==Overlay.ConfirmQuit)return false;
            FinishDrag();
            FinishMoveSave();
            if(needsSave)SaveGame();
            if(profileDirty)SaveProfile();
            if(!Unsaved&&!RoomLocked)return true;
            // Alt+F4 may interrupt a confirmation, a deck example or the image editor.
            // Cancel must restore the entire navigation path, not resume a paused duel.
            interruptQuit=true;beforeQuit=overlay;parentBeforeQuit=returnTo;
            overlay=Overlay.ConfirmQuit;returnTo=Overlay.None;
            return false;
        }
        string QuitText()
        {
            if(RoomLocked)return "Thoát trò chơi sẽ đóng phòng LAN. Trận đấu này không được lưu.";
            if(!Unsaved)return "Tiến trình chơi được lưu trên máy này.";
            var pending=new System.Collections.Generic.List<string>();
            if(needsSave)pending.Add("ván đấu");
            if(profileDirty)pending.Add("hồ sơ");
            if(draftPhoto)pending.Add("ảnh đang căn");
            if(draftDeck)pending.Add("bộ bài đang sửa");
            return "Chưa lưu xong "+string.Join(" và ",pending)+". Thoát bây giờ có thể làm mất thay đổi. Bạn có thể quay lại để lưu.";
        }
        void RestoreMenu()
        {
            interruptQuit=false;
            // A room can close while Alt+F4 covers its leave prompt. Pending
            // board updates still lock navigation, but there is no link to leave.
            if(beforeQuit==Overlay.LeaveRoom&&lan==null){
                overlay=returnTo=Overlay.None;
                return;
            }
            overlay=beforeQuit;returnTo=parentBeforeQuit;
        }
        void ExitGame(){allowQuit=true;Application.Quit();}
        void OnApplicationQuit()
        {
            StopRoom();
            FinishMoveSave();
            if(needsSave)SaveGame();
            if(profileDirty)SaveProfile();
        }
    }
}

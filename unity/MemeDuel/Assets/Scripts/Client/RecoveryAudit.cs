using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        void PreviousDraws()
        {
            void Check(Moment line,int chapter,string file,ulong prior)
            {
                var saved=new MatchFile{episode=chapter,practice=chapter<0?line.key:null,
                    tape=new Tape{decks=line.tape.decks,seed=prior,version=line.tape.version,moves=Array.Empty<Move>()}};
                Verify(CompatibleSlot(file,saved)&&!CompatibleSlot("table",saved),"retain opening "+line.key);
                Verify(Engine.Review(saved.tape,0).state.rev==0,"review previous draw "+line.key);
                saved.tape.seed=ulong.MaxValue;
                Verify(!CompatibleSlot(file,saved),"reject unknown seed "+line.key);
            }
            foreach(var entry in previousChapters){
                var line=tutorials.clips[entry.episode];
                Verify(line.tape.seed!=entry.seed,"current and previous differ "+line.key);
                Check(line,entry.episode,"chapter",entry.seed);
                var next=(entry.episode+1)%tutorials.clips.Length;
                var other=new MatchFile{episode=next,tape=new Tape{decks=tutorials.clips[next].tape.decks,
                    seed=entry.seed,version=line.tape.version,moves=Array.Empty<Move>()}};
                Verify(!CompatibleSlot("chapter",other),"reject another chapter's seed "+line.key);
            }
            foreach(var entry in previousDrills){
                int n=db.Preset(entry.key);
                Verify(practice.clips[n].key==entry.key,"previous deck exists");
                Check(practice.clips[n],-1,PracticeFile(n),entry.seed);
            }
            Debug.Log("Previous draws • "+previousChapters.Count+" chapter seeds • "+previousDrills.Count+" drills");
        }

        void CheckRetiredRematch(string table,string fresh)
        {
            foreach(string code in new[]{"BR-12","BR-13","N4","N22"}){
                for(int seat=0;seat<2;seat++){
                    var saved=JsonUtility.FromJson<MatchFile>(fresh);
                    saved.tape.decks[seat].main[16]=db.cards[db.Id(code)].original.id;
                    Journal.Store("table",saved);
                    string before=File.ReadAllText(table);
                    LoadGame("table");
                    Verify(page==Place.Arena&&Board.rev==0&&!isReview&&
                        match.tape.decks[seat].main[16]==saved.tape.decks[seat].main[16],"resume previous "+code);
                    var keep=match;
                    string tape=Engine.Save();
                    foreach(bool shuffle in new[]{false,true}){
                        toastEnd=0;
                        RestartMatch(shuffle);
                        Verify(match==keep&&HasToast&&toastOnResult&&toast.Contains(code)&&Engine.Save()==tape&&
                            File.ReadAllText(table)==before,"no new deal with "+code+" in seat "+seat);
                    }
                    Home();
                }
            }
        }

        IEnumerator RecoveryTest()
        {
            // Only create scratch files in a brand-new profile below an explicit test run.
            Verify(isAudit&&scenario=="recovery"&&Journal.Root==Path.Combine(audit,"profile")&&
                !Directory.Exists(Journal.Root),"recovery sandbox");
            PreviousDraws();
            profile.home=db.Preset("meo");profile.away=db.Preset("ai-hoi");
            profile.first=0;seedForTest=981;
            Verify(SaveProfile()&&ReadProfile().custom==null&&!Journal.NeedsRecovery("player"),"empty inline deck");
            profile.custom=db.decks[profile.home].Copy();
            profile.custom.id="player";profile.custom.name="Bộ để dành";
            Verify(SaveProfile()&&ReadProfile().custom?.name=="Bộ để dành","custom deck restored");
            profile.custom=null;
            StartGame(-1,true);EndDeal();
            var table=Journal.PathOf("table");
            var first=File.ReadAllText(table);
            Verify(Board.rev==0&&CompatibleSlot("table",match)&&!CompatibleSlot("chapter",match),"slot boundary");
            Home();StartGame(-1);
            Verify(overlay==Overlay.ConfirmNew,"replace fresh hand asks");
            ClosePopup();LoadGame("table");
            Pop(Overlay.Pause);yield return Drawn;
            yield return Press("Đấu lại từ đầu");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Pause,"cancel rematch restores pause");
            yield return Press("Xem khu loại đối thủ");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Pause,"return from rival cards");
            profile.home=0;profile.away=2;profile.difficulty=2;
            yield return Press("Đấu lại từ đầu");
            yield return Press("Chơi ván mới");
            EndDeal();
            Verify(Board.rev==0&&match.level==1&&match.tape.seed==981&&match.tape.decks[0].id=="meo"
                &&match.tape.decks[1].id=="ai-hoi","rematch preserves actual pair and draw");
            var oldAttributes=File.GetAttributes(table);
            File.SetAttributes(table,oldAttributes|FileAttributes.ReadOnly);
            try{
                Hint();Do(picked);
                Verify(moveSave!=null&&needsSave,"move waits for storage");
                for(int i=0;i<600&&moveSave!=null;i++)yield return Drawn;
                Verify(moveSave==null&&Board.rev==1&&needsSave&&saveIssue!=null&&File.ReadAllText(table)==first,"read-only save does not lose data");
                stage.CancelScene();
                Pop(Overlay.Pause);
                yield return Drawn;Snap("retry");
                yield return Press("Thử lưu lại");
                Verify(needsSave&&page==Place.Arena&&Board.rev==1&&overlay==Overlay.Pause,"failed retry remains in match");
                yield return Press("Rời không lưu");
                Verify(overlay==Overlay.Abandon,"explicit abandon");
                Verify(!ReadyToQuit()&&!ReadyToQuit()&&overlay==Overlay.ConfirmQuit,"quit catches failed save");
                yield return Drawn;Snap("quit");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Abandon&&returnTo==Overlay.Pause,"preserve nested dialog");
                yield return Press("Quay lại");
            }finally{File.SetAttributes(table,oldAttributes);}
            var previousWarning=saveIssue;
            yield return Press("Thử lưu lại");
            Verify(saveIssue==null&&(!HasToast||toast!=previousWarning),"no stale save warning at home");
            Verify(page==Place.Home&&!needsSave&&Ongoing("table"),"successful retry goes home");
            Verify(File.ReadAllText(table+".bak")==first&&Directory.GetFiles(Journal.Root,"*.new").Length==0,"backup and no temporary leftovers");
            File.WriteAllText(table,"{bad save");
            var rescued=ReadMatch("table",out var initial);
            Verify(initial.rev==0&&rescued.tape.seed==981&&Journal.NeedsRecovery("table"),"recover legal backup");
            LoadGame("table");
            Verify(SaveGame()&&!Journal.NeedsRecovery("table"),"resume and save recovered position");
            var older=Directory.GetFiles(Journal.Root,"table.json.old-*.json");
            Verify(older.Length==1&&File.ReadAllText(older[0])=="{bad save","archive damaged bytes");
            var wrong=JsonUtility.FromJson<MatchFile>(first);
            wrong.episode=0;
            File.WriteAllText(table,JsonUtility.ToJson(wrong));
            Verify(ReadMatch("table",out var valid)?.episode== -1&&valid.rev==0&&Journal.NeedsRecovery("table"),"wrong mode uses legal backup");
            Home();
            var chapter=tutorials.clips[0].tape;
            match=new MatchFile{episode=0,mine=0,rival=1,level=0,home=chapter.decks[0].name,away=chapter.decks[1].name,
                first=0,answer=2,tape=chapter};
            episode=0;
            OpenMatch(Engine.Resume(chapter),false);
            Verify(Board.winner==0&&CompatibleSlot("chapter",match),"won chapter fixture");
            var last=Journal.PathOf("last");
            File.WriteAllText(last,"unchanged");
            File.SetAttributes(last,FileAttributes.ReadOnly);
            try{
                Verify(SaveGame()&&savedAtEnd&&profile.completed==1&&profile.unlocked==1&&File.ReadAllText(last)=="unchanged",
                    "replay failure independent of main save");
            }finally{File.SetAttributes(last,FileAttributes.Normal);}
            profile.completed=profile.answered=profile.unlocked=profile.choiceFlags=0;
            Verify(SaveProfile(),"simulate interrupted reward");
            RecoverProgress();
            Verify(profile.completed==1&&profile.unlocked==1&&profile.answered==1&&profile.choiceFlags==1&&
                ReadProfile().choiceFlags==1,"recovered reward survives restart");
            profile.choiceFlags=0;
            RecoverProgress();
            Verify(profile.choiceFlags==0,"do not replace a newer choice");
            Home();OpenLibrary(false);
            int id=db.Id("Q18"),second=db.Id("Q19");
            OpenFraming(id);
            framer.Shift(18,-34);
            var at=framer.Offset;
            movingImage=true;
            framer.Position(at+new Vector2(.1f,.1f));
            LeaveFraming();
            Verify(overlay==Overlay.LeaveFraming&&!movingImage&&!ReadyToQuit()&&overlay==Overlay.ConfirmQuit,"draft photo protected");
            yield return Drawn;Snap("photo-exit");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.LeaveFraming,"preserve second confirmation");
            yield return Press("Quay lại");
            framer.Undo(-1);Verify(framer.Offset==at,"exactly one touch undone");
            SaveFraming();
            var key=prints.Frame(id).output;
            var saved=ImageFile.Local(key,false);
            File.WriteAllBytes(saved,new byte[]{1,2,3});
            var other=new Prints(db);
            Verify(other.Get(id)!=null&&other.NeedsRepair(id),"corrupt image detected");
            using(var edit=new FramingSession(other,db.cards[second],second)){
                edit.Shift(2,3);
                other.Commit(second,edit.crop,null,edit.Capture());
            }
            var again=new Prints(db);
            Verify(again.Frame(id).output==key&&again.Customized(second),"broken image retains original reference");
            again.Get(id);
            using(var repair=new FramingSession(again,db.cards[id],id)){
                Verify(repair.Dirty&&repair.Offset==at,"retain position after corruption");
                again.Commit(id,repair.crop,null,repair.Capture());
            }
            Verify(again.Customized(id)&&again.Frame(id).output==key&&ImageFile.Hash(ImageFile.Read(saved))==key,"regenerate from unchanged source");
            Home();OpenLibrary(true);yield return Drawn;
            yield return Press("− Bớt");
            Verify(draftDeck&&!ReadyToQuit(),"draft deck protected");
            yield return Drawn;Snap("deck-exit");
            yield return Press("Quay lại");
            yield return Press("Hoàn tác");
            Verify(!draftDeck&&ReadyToQuit(),"no false blocker after undo");
            // No yield between the move and quit request. Either the first
            // move is on disk or the player must see an unsaved-game prompt.
            Home();profile.custom=null;profile.home=db.Preset("meo");
            profile.away=db.Preset("ai-hoi");profile.first=0;seedForTest=981;
            StartGame(-1,true);EndDeal();
            Do(Verb("end"));
            Verify(Board.actor==1&&moveSave!=null&&needsSave&&Board.rev==1,"opponent turn pending before immediate quit");
            stage.CancelScene();wait=0;
            Advance(.1f);
            Verify(Board.rev==1,"bot waits for first commit");
            Verify(ReadyToQuit()&&moveSave==null&&!needsSave,"quit drains pending move");
            var onDisk=ReadMatch("table",out var finalMove);
            Verify(onDisk.tape.moves.Length==1&&finalMove.rev==1&&
                JsonUtility.FromJson<MatchFile>(File.ReadAllText(table+".bak")).tape.moves.Length==0,
                "quit has one current turn and its predecessor");
            // Check that a normal move can complete while a menu is open.
            RestartMatch(false);EndDeal();Hint();
            var clock=System.Diagnostics.Stopwatch.StartNew();
            Do(picked);
            double queued=clock.Elapsed.TotalMilliseconds;
            Pop(Overlay.Pause);
            int framesWaiting=0;
            while(moveSave!=null&&framesWaiting<600){framesWaiting++;yield return Drawn;}
            double elapsed=clock.Elapsed.TotalMilliseconds;
            Verify(!needsSave&&moveSave==null&&saveIssue==null&&overlay==Overlay.Pause&&
                Journal.Read<MatchFile>("table").tape.moves.Length==1,"save completes under pause");
            Debug.Log(FormattableString.Invariant($"Pause save • submit {queued:0.0} ms • observed {elapsed:0.0} ms • {framesWaiting} frames"));
            ClosePopup();Home();
            // Two successive player choices on the same frame must never
            // discard an input or reverse the order of the two commits.
            int lesson=Array.FindIndex(practice.clips,c=>c.hints.Length>=3);
            Verify(lesson>=0,"lesson for two consecutive actions");
            StartPractice(lesson);EndDeal();
            Hint();Do(picked);stage.CancelScene();
            Verify(canPlay&&Board.rev==1&&moveSave!=null,"second choice on same frame");
            Hint();Do(picked);
            Verify(Board.rev==2&&moveSave!=null,"rapid choice accepted");
            string slot=ActiveFile;
            FinishMoveSave();
            Verify(!needsSave&&saveIssue==null&&Journal.Read<MatchFile>(slot).tape.moves.Length==2&&
                JsonUtility.FromJson<MatchFile>(File.ReadAllText(Journal.PathOf(slot)+".bak")).tape.moves.Length==1,
                "rapid actions commit in order");
            Home();
            CheckRetiredRematch(table,first);
            Debug.Log("Recovery PASS • profile, slots, retry, backup, corrupt data, nested pause, progress, photo repair, unsaved edits and retired cards in either seat");
        }
    }
}
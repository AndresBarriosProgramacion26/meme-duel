using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Use real Rust moves, including the final counter that closes a chain in
        // the same revision. No synthetic cue, response or "correct" board.
        IEnumerator WatchChain(string key,int first,int total,bool closing)
        {
            int next=first,reverse=total,framesSeen=0;
            bool sealedOnce=false;
            for(int i=0;i<1900;i++){
                if(!stage.Busy&&Board.rev==endStep)break;
                if(stage.Responding){
                    framesSeen++;
                    Verify(stage.LinkNow>=1&&stage.LinkNow<=stage.VisibleLinks,"visible link "+key);
                    if(stage.Attaching||stage.Sealing){
                        for(int j=0;j<stage.VisibleLinks;j++)Verify(stage.OutcomeAt(j)==null,"no early verdict");
                        Verify(stage.ResultSource==0,"no early reason");
                    }
                    if(stage.Attaching&&stage.LinkProgress>=.52f&&stage.LinkNow==next){
                        Verify(!sealedOnce&&stage.VisibleLinks==next,"ascending link "+next);
                        if(!recording)Snap(key+"-add-"+next);
                        next++;
                    }
                    if(stage.Sealing&&stage.LinkProgress>=.5f&&!sealedOnce){
                        Verify(next==total+1&&stage.ReplyCount==total,"all activations before seal "+key);
                        if(!recording)Snap(key+"-seal");
                        sealedOnce=true;
                    }
                    if(stage.Resolving){
                        Verify(sealedOnce&&Board.resolution.Length==total&&Board.chain.Length==0,"seal before reverse "+key);
                        if(key=="three")Verify(stage.Find(Zone.Unit,1,2).id==-2,"pending summon stays off table");
                        for(int j=0;j<stage.LinkNow-1;j++)Verify(stage.OutcomeAt(j)==null,"earlier links still pending");
                        if(stage.LinkNow==reverse&&stage.LinkProgress>=.50f){
                            var item=Board.resolution[reverse-1];
                            Verify(stage.ShowsOutcome&&stage.OutcomeAt(reverse-1)==item.outcome&&
                                item.cause==stage.ResultSource,"public reason at "+reverse);
                            if(!recording)Snap(key+"-resolve-"+reverse);
                            if(key=="four"&&reverse==3){
                                if(recording)Mark("Dừng hình · Đọc Phản Đối! ở #4");
                                if(recording)yield return ShowControl("Tạm dừng",-1,4,0);
                                else yield return Press("Tạm dừng");
                                Verify(replayFrozen&&stage.LinkNow==3,"one click pauses the result");
                                float frozen=stage.LinkProgress;
                                yield return Frames(5);
                                yield return Demonstrate("read-link/4");
                                Verify(overlay==Overlay.Inspect&&inspectId==db.Id("CP20"),"read the reason while paused");
                                yield return Observe("source-in-motion",61);
                                yield return Demonstrate("Quay lại");
                                Verify(overlay==Overlay.None&&stage.LinkProgress==frozen,"still paused at the same result");
                                yield return Demonstrate("Phát");
                                Verify(!replayFrozen,"continue remaining results");
                            }
                            reverse--;
                        }
                    }
                }
                yield return Drawn;
            }
            Verify(!stage.Busy&&Board.rev==endStep&&framesSeen>0,"reached decision "+key);
            Verify(next==total+1&&sealedOnce==closing&&reverse==(closing?0:total),"both phases "+key);
            yield return Frames(3);
        }

        void CheckStudyEnding(bool more)
        {
            var r=Board.resolution;
            Verify(Board.sides[0].lp==7400&&Board.chain.Length==0&&r.Length==(more?4:3),"cost and chain length");
            Verify(r[0].link.id==db.Id("Q15")&&r[1].link.id==db.Id("AH-13")&&
                r[2].link.id==db.Id("CP20")&&r[2].link.side==1,"same physical prefix");
            Verify(r[0].cause==(more?2:0)&&r[0].outcome==(more?"negated":"applied")&&
                r[1].cause==(more?0:3)&&r[1].outcome==(more?"applied":"negated"),"counter applied to the correct activation");
            Verify(r[2].cause==(more?4:0)&&r[2].outcome==(more?"negated":"applied"),"first copy");
            if(more)Verify(r[3].link.id==r[2].link.id&&r[3].link.side==0&&r[3].outcome=="applied","second copy");
            Verify((Board.sides[1].units[2].id==db.Id("Q15"))==!more&&
                (Array.IndexOf(Board.sides[1].grave,db.Id("Q15"))>=0)==more,"correct destination");
            if(!stage.Busy)Verify(stage.Find(Zone.Unit,1,2).id==Board.sides[1].units[2].id,"table follows outcome");
            Verify(history.FindAll(e=>e.side==ChainEvent).Count==1,"one result per branch");
        }

        IEnumerator InspectChainLog(bool longer)
        {
            yield return Demonstrate(longer?"Xem chuỗi vừa giải":"Xem chuỗi");
            Verify(overlay==Overlay.Log&&chainFocus>=0&&history[chainFocus].resolution==Board.resolution,"result history");
            yield return Observe(longer?"log-four":"log-three",83);
            if(!recording||longer){
                yield return Demonstrate(longer?"resolved-source/1":"resolved-source/2");
                Verify(overlay==Overlay.Inspect&&inspectId==db.Id(longer?"AH-13":"CP20"),"real source from the chain");
                yield return Observe(longer?"why-four":"why-three",48);
                yield return Demonstrate("Quay lại");
                Verify(overlay==Overlay.Log&&chainFocus>=0,"back to the same chain");
            }
            yield return Demonstrate("Trở lại nhật ký");
            yield return Observe(longer?"journal-four":"journal-three",27);
            yield return Demonstrate("Quay lại");
        }

        Tape ReadChainCase(string name)=>JsonUtility.FromJson<Tape>(
            File.ReadAllText(Path.Combine(Option("-duelCases"),name+".json")));
        void ReviewChainCase(Tape tape,int start,string title,float speed=1)
        {
            var packetAtStart=Engine.Review(tape,start);
            probeName=title;archivePick=reel.clips.Length;runAt=exampleId=episode=-1;
            match=new MatchFile{tape=tape,episode=-1,mine=0,rival=2,home=tape.decks[0].name,away=tape.decks[1].name};
            clipStart=start;endStep=tape.moves.Length;playingReplay=true;
            OpenMatch(packetAtStart,true);wait=.37f;rate=speed;
        }
        IEnumerator ExtraChains()
        {
            var lost=ReadChainCase("chain-lost");
            if(recording)Mark("Bẫy rời ô · Phép mất mục tiêu");
            ReviewChainCase(lost,3,"Mất mục tiêu");
            yield return WatchChain("lost",1,2,true);
            Verify(Board.resolution[0].outcome=="lost"&&Board.resolution[0].cause==2&&
                Board.resolution[1].outcome=="applied","target left its slot");
            yield return Observe("lost-outcome",36);
            yield return Demonstrate("Nhật ký");
            yield return Demonstrate("Xem chuỗi");
            Verify(chainFocus>=0,"lost reason in history");
            yield return Observe("log-lost",67);
            ClosePopup();ClosePopup();ExitReview();

            var longChain=ReadChainCase("chain");
            var choices=Engine.Review(longChain,longChain.moves.Length).state;
            Verify(choices.chain.Length==9&&choices.actor==0,"nine-link decision");
            int pass=Array.FindIndex(choices.actions,a=>a.verb=="pass");
            Verify(pass>=0,"pass at nine");
            Array.Resize(ref longChain.moves,longChain.moves.Length+1);
            longChain.moves[longChain.moves.Length-1]=choices.actions[pass];
            if(recording)Mark("Chín mắt xích · Tốc độ 2×");
            ReviewChainCase(longChain,11,"Chín mắt xích",2);
            yield return WatchChain("long",1,9,true);
            Verify(Board.resolution.Length==9,"no invented tenth card");
            yield return Demonstrate("Nhật ký");
            yield return Demonstrate("Xem chuỗi");
            Verify(chainHistoryPage==0&&controls.Exists(x=>x.label=="resolved/9"),"most recent five first");
            yield return Observe("log-nine",47);
            yield return Demonstrate("Sau",0);
            Verify(chainHistoryPage==1&&controls.Exists(x=>x.label=="resolved/1"),"last four");
            yield return Observe("log-one",53);
            if(!recording){
                yield return Press("resolved/1");
                Verify(inspectId==Board.resolution[0].link.id,"read opening card");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Log&&chainHistoryPage==1,"page retained");
            }
            ClosePopup();ClosePopup();ExitReview();probeName=null;
        }

        IEnumerator ChainEdges()
        {
            Home();yield return Frames(3);
            yield return Press("HƯỚNG DẪN CHƠI");yield return Press("Danh sách bài");
            yield return Press("Nâng cao");yield return Press("Bài 12");yield return Press("Thử đáp trả");
            Verify(ChainStudyActive&&chainStudyFrom==Place.Academy,"academy entry");
            for(int i=0;i<90&&!stage.Responding;i++)yield return Drawn;
            Verify(stage.Attaching&&stage.LinkNow==1,"first beat");
            yield return Press("Tạm dừng");
            float held=stage.LinkProgress;
            yield return Frames(7);
            Verify(replayFrozen&&stage.LinkProgress==held,"pause does not consume a link");
            yield return Press("Phát");
            yield return Press("Bỏ qua   [Esc]");
            Verify(!stage.Responding&&stage.LinkNow==0,"skip clears pending visual steps");
            for(int i=0;i<500&&(Board.rev!=endStep||stage.Busy);i++)yield return Drawn;
            Verify(Board.rev==8&&endStep==8,"skip did not submit an answer");
            yield return Press("Nối #4");
            for(int i=0;i<185&&!stage.Sealing;i++)yield return Drawn;
            Verify(stage.Sealing,"last counter visibly attached");
            Verify(stage.Find(Zone.Unit,1,2).id==-2,"no premature summon during seal");
            yield return Press("read-link/4");
            Verify(overlay==Overlay.Inspect&&inspectId==db.Id("CP20"),"read public last reply on the spot");
            float stoppedAt=stage.LinkProgress;
            yield return Frames(7);
            Verify(stage.LinkProgress==stoppedAt&&stage.Sealing,"reading freezes chain");
            Snap("inspect-live");
            yield return Press("Quay lại");
            Verify(stage.Sealing&&overlay==Overlay.None,"resume same moment");
            yield return Press("Bỏ qua   [Esc]");
            CheckStudyEnding(true);
            Step(1);
            Verify(Board.rev==9&&endStep==9,"right arrow at end does not auto-answer another pass");
            yield return Frames(3);yield return Press("Thử cách khác");
            yield return Press("Xem lại từ đầu");
            Verify(playingReplay&&Board.rev==5&&endStep==8,"restart restores the decision");
            yield return WatchChain("repeat",1,3,false);
            yield return Press("Trở về");
            Verify(page==Place.Academy&&CurrentStudy.key=="chain"&&chainStudy==null,"returns to lesson 12");

            profile.reduced=true;Apply();
            yield return Press("Thử đáp trả");
            for(int i=0;i<230&&(Board.rev!=endStep||stage.Busy);i++){
                Verify(!stage.Responding,"reduced motion");yield return Drawn;
            }
            yield return Frames(2);yield return Press("Dừng ở #3");
            Verify(!stage.Responding,"reduced resolution");
            yield return SettleTable();
            CheckStudyEnding(false);
            yield return Press("Xem chuỗi");
            Verify(chainFocus>=0&&overlay==Overlay.Log,"accessible results with reduced motion");
            Snap("reduced");
            ClosePopup();ClosePopup();ExitReview();
            profile.reduced=false;Apply();
            Home();yield return Frames(3);
            // Also cover a true live, local command in compact mode. A single
            // pass resolves the pending attack without inventing a second link.
            profile.shortEffects=true;
            yield return Scenario("toang","cs",35,0,14);
            Verify(Board.chain.Length==1&&canPlay,"attack response window");
            yield return Press("Không đáp trả",1);
            Verify(Board.resolution.Length==1&&stage.Sealing,"single pass seals the one link");
            bool seen=false;
            for(int i=0;i<150&&stage.Busy;i++){
                if(stage.ShowsOutcome){seen=true;Verify(stage.LinkNow==1,"no extra card on pass");}
                yield return Drawn;
            }
            Verify(seen,"compact mode still resolves");
            Home();yield return Frames(2);
        }
        // Use the same authored example at measured beats for every locale.
        // Freeze the presentation clock only. The moves still come from Rust.
        IEnumerator TranslatedChain(string code)
        {
            yield return Press("Xem triệu hồi");yield return Press("Giao tranh và đáp trả");
            yield return Press("Thử đáp trả");
            Verify(ChainStudyActive,"chain practice loaded "+code);
            for(int i=0;i<3;i++){
                Step(1);replayFrozen=true;stage.Tick(.49f);
                yield return Drawn;stage.CancelScene();
            }
            yield return Frames(2);
            Snap("choice-"+code,true);
            yield return Press("Nối #4");
            replayFrozen=true;
            for(int i=0;i<55&&stage.Busy;i++){
                stage.Tick(.16f);yield return Drawn;
            }
            replayFrozen=false;yield return Frames(2);
            CheckStudyEnding(true);
            yield return Press("Xem chuỗi");
            Snap("chain-"+code,true);
            ClosePopup();ClosePopup();
            yield return Frames(2);yield return Press("Thử cách khác");yield return Press("Dừng ở #3");
            stage.CancelScene();yield return Frames(2);CheckStudyEnding(false);
            ExitReview();Home();yield return Frames(2);
        }
        IEnumerator ChainTest()
        {
            profile.shortEffects=profile.reduced=false;Apply();
            bool oldFree=Ongoing("table"),oldChapter=Ongoing("chapter");
            if(recording)Mark("Thử đáp trả");
            yield return Demonstrate("Xem triệu hồi");
            yield return Demonstrate("Giao tranh và đáp trả");
            yield return Observe("combat",27);
            if(recording)Mark("Lập chuỗi · Swole Doge, Y U NO, Phản Đối!");
            yield return Demonstrate("Thử đáp trả");
            Verify(ChainStudyActive&&chainStudyFrom==Place.Archive,"archive entry");
            yield return WatchChain("build",1,3,false);
            Verify(Board.chain.Length==3&&Board.actor==0&&Board.sides[0].lp==7400&&
                !history.Exists(e=>e.side==ChainEvent),"activation costs before effects");
            yield return Observe("decision",55);
            yield return Demonstrate("Xem chuỗi");
            Verify(overlay==Overlay.Chain,"open inspection");
            yield return Observe("live-three",40);
            yield return Demonstrate("Về bàn đấu");
            if(recording)Mark("Dừng ở #3 · Lần gọi thành công");
            yield return Demonstrate("Dừng ở #3");
            yield return WatchChain("three",4,3,true);
            CheckStudyEnding(false);
            yield return Observe("lands",50);
            yield return InspectChainLog(false);
            if(recording)Mark("Nối #4 · Chặn lá chặn");
            yield return Demonstrate("Thử cách khác");
            Verify(Board.rev==8&&Board.chain.Length==3&&endStep==8,"same decision");
            yield return Observe("again",28);
            yield return Demonstrate("Nối #4");
            yield return WatchChain("four",4,4,true);
            CheckStudyEnding(true);
            yield return Observe("denied",57);
            if(recording)Mark("Truy nguyên nhân trong Nhật ký");
            yield return InspectChainLog(true);
            yield return Demonstrate("Trở về");
            Verify(page==Place.Archive&&chainStudy==null&&clipPage==2,"return to combat");
            yield return ExtraChains();
            Verify(!ChainStudyActive&&oldFree==Ongoing("table")&&oldChapter==Ongoing("chapter"),"training leaves saves alone");
            if(!recording)yield return ChainEdges();
            Debug.Log("Chain PASS • build 1/2/3 • seal • resolve 3/2/1 and 4/3/2/1 • lost • nine");
        }
    }
}

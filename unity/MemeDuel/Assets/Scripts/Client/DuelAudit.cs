using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static readonly Vector2 noPointer=new Vector2(1,1);
        int clicks;
        uint? seedForTest;
        IEnumerator HitPoint(Vector2 at,string label)
        {
            G.Probe=at;
            G.ProbeClick=true;
            yield return Drawn;
            if(!G.Consumed){
                Snap("unclicked");
                throw new InvalidOperationException("Click missed "+label+" at "+at+" page="+page+" over="+overlay);
            }
            ++clicks;
            G.Probe=noPointer;
            yield return Drawn;
        }
        IEnumerator Press(string label,int column=-1,bool prefix=false)
        {
            var i=controls.FindLastIndex(x=>(prefix?x.label.StartsWith(label,StringComparison.Ordinal):x.label==label)&&
                (column<0||column==0&&x.rect.center.x<800||column==1&&x.rect.center.x>=800));
            if(i<0){
                Snap("missing");
                throw new InvalidOperationException("Control unavailable • "+label+" page="+page+" popup="+overlay+
                    " rev="+(Board?.rev??-1)+" busy="+(stage.Busy?"true":"false"));
            }
            yield return HitPoint(controls[i].rect.center,label);
        }
        IEnumerator WaitForHuman(bool allowResult=true)
        {
            for(int k=0;k<9000;k++){
                if((canPlay && !stage.Busy && moveSave==null) || (allowResult && showResult)){yield return Drawn;yield break;}
                yield return Drawn;
            }
            throw new Exception("Did not return to player on move "+Board.rev);
        }
        IEnumerator CheckAlbum()
        {
            libraryRoom.CheckQueries();
            yield return Drawn;
            yield return Press("Phóng to");
            Snap("printInfo");
            yield return Press("Lật lá");yield return Press("Lật lá");
            yield return Press("Lá phối hợp");
            libraryRoom.CheckConnections();
            Snap("affinity");
            yield return Press("Cùng MM-01",-1,true);
            libraryRoom.CheckQueries();
            yield return Drawn;
        }
        IEnumerator ClickTest()
        {
            yield return Press("Kho bài");
            Verify(page==Place.Library,"enter collection");Snap("library");
            yield return CheckAlbum();
            yield return Press("Chờ ảnh",-1,true);Snap("filter");
            yield return Press("Căn ảnh");
            Verify(framer!=null&&framer.IsWaiting,"edit waiting art from filtered collection");
            yield return Press("Trước");
            yield return Press("Chờ ảnh",-1,true);
            yield return Press("MM-01");
            yield return Press("Căn ảnh");
            Verify(framer.id==db.Id("MM-01"),"edit correct print");
            yield return Press("+");
            yield return Press("Ẩn lưới");Snap("edit");
            yield return Press("LƯU ẢNH");
            Verify(prints.Customized(db.Id("MM-01")),"store crop");
            yield return Press("Căn ảnh");yield return Press("Đặt lại");
            yield return Press("KHÔI PHỤC BẢN IN");
            Verify(!prints.Customized(db.Id("MM-01")),"reset crop");
            yield return Press("Ghim lá");yield return Press("Về kho bài");
            yield return Press("SỬA BỘ");Snap("editdeck");
            yield return Press("Lưu bản sao");yield return Press("Tủ bộ bài");Snap("shelf");
            Back();yield return Drawn;
            if(page==Place.Library){Back();yield return Drawn;}
            if(page==Place.Library){Back();yield return Drawn;}
            Verify(page==Place.Home,"return from collection");
            yield return Press("Linh thú");
            yield return Press("Thử Yuzu");
            yield return Press("CHỌN YUZU");
            Verify(profile.familiar==2,"use companion");
            yield return Press("Phố đèn lồng");
            yield return Press("Đấu tự do");
            Verify(curatedMatch,"wardrobe keeps the new player default");
            yield return Press(StockLabel);
            yield return Press("Bộ của máy");yield return Press("deck 0");
            yield return Press("Bộ của bạn");yield return Press("deck 6");
            yield return Press("Tập sự");yield return Press("Bạn");
            Verify(profile.difficulty==3&&profile.away==0&&profile.home==6,"setup");
            Snap("easy");
            seedForTest=105;
            yield return Press("VÀO TRẬN");
            Verify(page==Place.Arena&&!isReview&&match.level==3&&Board.rev==0,"new duel");
            for(int k=0;k<180&&dealing&&dealClock<1;k++)yield return Drawn;
            if(dealing){Snap("deal");yield return Press("Bỏ qua   [Space]");}
            yield return WaitForHuman();
            yield return Press("Tạm dừng");yield return Press("Cài đặt");
            yield return Press("Toàn cầu");yield return Press("Đã xong");
            yield return Press("TIẾP TỤC");
            Verify(overlay==Overlay.None&&profile.skin==0,"pause and settings");
            yield return Press("Bộ phụ");Snap("extra");yield return Press("Quay lại");
            yield return Press("Nhật ký");yield return Press("Quay lại");
            int count=0,saved=-1;
            while(!showResult&&count<450){
                yield return WaitForHuman();
                if(showResult)break;
                if(saved==-1&&Board.rev>=1){
                    saved=Board.rev;
                    string state=JsonUtility.ToJson(Board);
                    yield return Press("Tạm dừng");
                    yield return Press("LƯU VÀ VỀ SẢNH");
                    Verify(Journal.Has("table")&&page==Place.Home,"saved to home");
                    yield return Press("TIẾP TỤC ĐẤU TỰ DO");
                    Verify(Board.rev==saved&&JsonUtility.ToJson(Board)==state,"resume exact state");
                }
                int revision=Board.rev;
                if(count==0){
                    int i=Array.IndexOf(Board.sides[0].hand,db.Id("MM-01"));
                    Verify(i>=0,"first normal");
                    yield return HitPoint(CardPoint(i),"opening card");
                    Verify(selectedId==db.Id("MM-01"),"selected by hand");
                    int n=Array.FindIndex(Board.actions,a=>a.verb=="summon"&&!a.guard&&a.from==i&&a.to==2);
                    Verify(n>=0,"main summon destination");
                    Verify(!choosingTarget&&methods.Count>=2,"direct stance buttons");
                    Snap("choose");
                    yield return Press(VerbLabel(n));
                    Verify(Board.sides[0].units[2].id==db.Id("MM-01"),"normal summon placed in centre");
                }else{
                    yield return Press("Gợi ý nước đi   [H]");
                    Verify(picked>=0&&picked<Board.actions.Length,"valid tactical suggestion");
                    if(count==1)Snap("hint");
                    yield return Press(VerbLabel(picked));
                    if(overlay==Overlay.Materials)yield return Press("DÙNG NHÓM NÀY");
                }
                Verify(Board.rev>revision,"click advanced engine");
                if(count==1 && stage.Spotlight){
                    for(int j=0;j<300&&stage.Spotlight&&stage.Elapsed<2.02f;j++)yield return Drawn;
                    if(stage.Spotlight){Snap("cutin");yield return Press("Bỏ qua   [Space]");}
                    Verify(stage.AtRest,"skip resets table");
                }
                if(count==2){
                    if(stage.Busy)stage.CancelScene();
                    yield return Drawn;
                    yield return Press("Tạm dừng");yield return Press("Cài đặt");
                    yield return Press("Giảm");yield return Press("Đã xong");yield return Press("TIẾP TỤC");
                }
                count++;
            }
            Verify(count<450&&showResult&&Board.Over&&Journal.Has("last")&&saved>0,"finish from real controls");
            Snap("result");
            var goal=Board.winner;
            yield return Press("Xem lại ván này");
            Verify(isReview&&playingReplay&&Board.rev<=1,"watch last game");
            yield return Press("Tạm dừng",0);
            Verify(!playingReplay,"pause replay");
            yield return Press("Sau",0);
            int step=Board.rev;
            yield return Press("Trước",0);
            Verify(step>0&&Board.rev==step-1,"step back");
            yield return Press("Khoảnh khắc khác");
            Verify(page==Place.Archive&&!isReview,"return to archive");Snap("archive");
            yield return Press("Ván đã chơi");
            Verify(recorded.Count==1&&recorded[0].outcome==goal,"recent shelf stores one record");
            Snap("recorded");yield return Press("Ván 1");
            Verify(page==Place.Arena&&playingReplay,"play archived match");
            Step(endStep-Board.rev);yield return Drawn;
            Verify(Board.Over&&Board.winner==goal&&!stage.Busy,"replay final result");
            Snap("archive-end");
            yield return Press("Khoảnh khắc khác");
            yield return Press("Trước");
            Verify(page==Place.Home&&!freePending&&profile.familiar==2,"completed slot");
            yield return Press("Danh sách tập");
            yield return Press("VÀO TẬP 1");
            for(int k=0;k<20&&!deciding;k++)yield return Press("Tiếp lời");
            Verify(deciding&&part==0,"story choice");
            Snap("dialog");
            yield return Press(Current.b);
            yield return Press("Vào trận");
            Verify(page==Place.Arena&&episode==0&&match.level==0&&match.answer==2&&Journal.Read<MatchFile>("chapter").answer==2,"start story");
            EndDeal();yield return WaitForHuman(false);
            yield return Press("Tạm dừng");yield return Press("LƯU VÀ VỀ SẢNH");
            queuedAnswer=1; // stale value from another game, as after a program restart
            yield return Press("TIẾP TỤC CÂU CHUYỆN");
            Verify(queuedAnswer==2&&match.answer==2,"choice survives reopening");
            yield return Press("Tạm dừng");yield return Press("Đấu lại từ đầu");
            yield return Press("Chơi ván mới");
            Verify(match.answer==2&&Board.rev==0,"choice survives restart");
            for(int i=0;!showResult&&i<200;i++){
                yield return WaitForHuman();
                if(showResult)break;
                yield return Press("Gợi ý nước đi   [H]");
                Verify(Lesson()!=null&&Board.actions[picked].Equals(Lesson().tape.moves[Board.rev]),"chapter hint "+Board.rev);
                if(i<2)Snap("coach"+i);
                yield return Press(VerbLabel(picked));
                if(overlay==Overlay.Materials)yield return Press("DÙNG NHÓM NÀY");
            }
            Verify(Board.winner==0&&showResult&&profile.unlocked==1,"new player reaches chapter 2");
            Snap("chapter1");yield return Press("XEM ĐOẠN KẾT");
            Verify(dialogue[0]==Current.echo[1]&&(profile.choiceFlags&1)==1,"answer B acknowledged");
            Snap("echo");for(int i=0;page==Place.Lines&&i<30;i++)yield return Press("Tiếp lời");
            Verify(page==Place.Chapters&&chaptersPick==1,"new chapter visible");
            Snap("firstwin");
            yield return Press("Kỷ vật   ",-1,true);
            Verify(overlay==Overlay.Souvenirs&&tokenPick==0&&PrizeCount()==1,"first prize");
            Snap("earned");
            yield return Press("Kỷ vật 8");
            Verify(tokenPick==7&&!Won(tokenPick),"locked prize");
            yield return Press("Kỷ vật 1");
            yield return Press("Đeo khi vào trận");Snap("worn");
            Verify(profile.badge==1&&Journal.Read<Profile>("player").badge==1,"equip and save");
            yield return Press("Về danh sách tập");
            yield return Press("Vào thẳng trận");
            Verify(episode==1&&match.answer==0,"skipping dialogue");
            EndDeal();yield return WaitForHuman(false);Snap("badge");
            yield return Press("Tạm dừng");yield return Press("LƯU VÀ VỀ SẢNH");
            yield return Press("TIẾP TỤC CÂU CHUYỆN");
            Verify(episode==1&&Board.rev==0&&profile.badge==1,"continue with badge");
            Debug.Log("Click PASS • "+clicks+" controls • free result="+goal+" hands="+count+" • chapter 1 win");
        }
        IEnumerator LongTest()
        {
            // Fast-forward the same C# move handlers and native DLL. Render and inspect
            // a representative subset; the click and clip tests cover wall-clock timing.
            int played=0,hints=0,restored=0,tapes=0,chains=0,steps=0,won=0,lost=0,draws=0;
            var verbs=new HashSet<string>();
            var cues=new HashSet<string>();
            var counts=new List<string>{"scenario,home,away,difficulty,first,winner,turn,actions,reason"};
            var decks=db.decks.Length;
            int runs=int.TryParse(Option("-rounds"),out var groups)?Mathf.Clamp(groups,1,6):1;
            profile.shortEffects=false;
            for(int run=0;run<8+3*decks*runs;run++){
                bool story=run<8;
                int free=Math.Max(0,run-8);
                profile.home=story?db.Preset("meo"):free%decks;
                profile.away=(free*11+5+free/decks)%decks;
                profile.first=story?0:(free/decks+free)%2;
                profile.difficulty=story?1:new[]{3,1,2}[free/decks%3];
                profile.reduced=run%5==1;
                profile.skin=run%DuelStage.FieldCount;profile.familiar=run%DuelFamiliar.Count;profile.custom=null;
                seedForTest=unchecked((uint)(53511619+free*313721));
                StartGame(story?run:-1,true);EndDeal();
                Verify(page==Place.Arena&&Board.rev==0&&!isReview,"fresh match "+run);
                Verify(Board.sides[1].hand.Length>=5&&Board.sides[0].hand.Length>=5,"initial hand");
                while(!Board.Over){
                    stage.CancelScene();wait=0;
                    int rev=Board.rev;
                    Verify(rev<3000,"finite game");
                    Verify(Board.sides[1].hand.Length==0||Array.TrueForAll(Board.sides[1].hand,x=>x==-1),"private hand");
                    Verify(Array.TrueForAll(Board.sides[1].extra,x=>x==-1),"private extra");
                    if(rev>0&&(rev%53==0||rev==3&&run%4==0||rev%4==0&&Board.chain.Length>=2)){
                        var state=JsonUtility.ToJson(Board);
                        var seen=Board;
                        var tape=Journal.Read<MatchFile>(ActiveFile);
                        var prior=JsonUtility.FromJson<MatchFile>(System.IO.File.ReadAllText(Journal.PathOf(ActiveFile)+".bak"));
                        Verify(tape.tape.moves.Length==rev&&prior.tape.moves.Length==rev-1&&
                            prior.tape.seed==tape.tape.seed,"current and previous revisions on disk");
                        var replay=Engine.Review(tape.tape,rev);
                        Verify(JsonUtility.ToJson(replay.state)==state,"identical replay");
                        var resumed=Engine.Resume(tape.tape);
                        Verify(JsonUtility.ToJson(resumed.state)==state,"identical resume");
                        Verify(tape.level==match.level&&tape.episode==episode&&seen==Board,"metadata");
                        restored++;
                    }
                    if(human){
                        // Every action must be previewable in the UI, even alternatives
                        // that were not selected by the bot or walkthrough.
                        for(int i=0;i<Board.actions.Length;i++){
                            var a=Board.actions[i];verbs.Add(a.verb);
                            Verify(VerbLabel(i).Length>0,"verb label "+a.verb);
                            TargetText(i);Cost(i);
                        }
                        Hint(story&&run==0&&rev==0);hints++;
                        Verify(picked>=0&&picked<Board.actions.Length,"hint range");
                        if(story){
                            var line=Lesson();
                            Verify(line!=null&&line.tape.moves[rev].Equals(Board.actions[picked]),"tutorial "+run+" rev "+rev);
                        }
                        if(story)Verify(reasonHint==Lesson().hints[rev]&&!string.IsNullOrEmpty(reasonHint),"specific advice");
                        Do(picked);
                    }else Advance(1);
                    steps++;
                    Verify(Board.rev==rev+1,"one action at a time");
                    if(Board.chain.Length>0)chains++;
                    foreach(var e in Board.cues)cues.Add(e.kind);
                    // The speed test skips all animations. Do not fast-forward
                    // through a pending commit or rely on the in-memory tape.
                    FinishMoveSave();
                    Verify(!needsSave&&saveIssue==null&&match.tape.moves.Length==Board.rev,"durable save rev "+Board.rev);
                    if(profile.reduced)Verify(!stage.Spotlight&&stage.Weight==0,"reduced motion");
                    if((steps%29)==0)yield return Drawn;
                }
                stage.CancelScene();wait=0;Advance(.1f);
                Verify(showResult&&Board.Over&&stage.AtRest,"result visible");
                if(story)Verify(Board.winner==0&&(profile.completed&(1<<run))!=0,"walkthrough "+run);
                var end=Journal.Read<MatchFile>("last");
                var view=Engine.Review(end.tape,end.tape.moves.Length);
                Verify(view.state.winner==Board.winner&&view.state.reason==Board.reason,"recorded result");
                tapes++;
                if(Board.winner==0)won++;else if(Board.winner==1)lost++;else draws++;
                counts.Add(string.Join(",",story?"ep"+(run+1):"free",end.tape.decks[0].id,end.tape.decks[1].id,
                    match.level,match.first,Board.winner,Board.turn,Board.rev,Board.reason.Replace(",", " ")));
                if(story||run==decks||run%41==0){
                    yield return Drawn;Snap("result"+run);
                }
                played++;
                Home();
                if(run%15==0){yield return Drawn;Debug.Log("Progress games="+played+" steps="+steps);}
            }
            Verify(profile.completed==255&&profile.unlocked==7,"all story chapters available");
            Verify(won>0&&lost>0&&chains>0&&restored>0&&tapes==played,"win/loss/response/resume");
            RefreshRecordings();
            Verify(recorded.Count==RecordLimit&&invalidRecords==0,"twelve available recordings");
            for(int i=1;i<recorded.Count;i++)Verify(recorded[i-1].closedUtc>recorded[i].closedUtc,"unique descending history");
            Change(Place.Archive);clipPage=RecordingShelf;yield return Drawn;yield return Drawn;Snap("records");
            File.WriteAllLines(Path.Combine(audit,"matches.csv"),counts);
            Change(Place.Chapters);chaptersPick=7;yield return Drawn;yield return Drawn;Snap("unlocked");
            OpenSouvenirs(7);yield return Drawn;yield return Drawn;Snap("trophies");ClosePopup();
            Debug.Log("Long PASS • games="+played+" steps="+steps+" hints="+hints+" loads="+restored+
                " tapes="+tapes+" chains="+chains+" wins="+won+" losses="+lost+" draws="+draws);
            Debug.Log("Action coverage • "+string.Join(", ",verbs));
            Debug.Log("Events • "+string.Join(", ",cues));
        }
    }

    internal sealed partial class CollectionRoom
    {
        internal void CheckFirstShelf()
        {
            if (results.Count!=db.Playable||isEditor)throw new Exception("Default shelf hides cards");
            for(int n=0;n<18;n++){
                int id=results[n];
                if (counts[id]==0||!prints.Matched(id)||prints.Pending(id))
                    throw new Exception("Unexpected cat shelf entry "+n+": "+db.Name(id));
            }
        }

        internal void CheckQueries()
        {
            void Find(string text, int count)
            {
                query = text;
                Filter();
                if(results.Count != count) throw new Exception("Search " + text + " returned " + results.Count + ", expected " + count);
            }
            if (affinity >= 0) throw new Exception("Affinity filter did not clear");
            Find("TUNER", 28); Find("con lac", 46); Find("con lắc", 46); Find("Pendulum", 46);
            Find("Phép liên tục", 37); Find("bay lien tuc", 9);
            Find("LINK", 29); Find("đồng bộ", 24); Find("synchro", 24);
            Find("Link 3", 10); Find("Xyz 4", 15); Find("Thang 4", 5); Find("Thang", 46);
            Find("Bộ phụ", 96); Find("tốc độ 2", 162); Find("Quái Nghi lễ", 4); Find("Nghi lễ", 6);
            Find("Bẫy phản công", 41); Find("Mèo “Hả?”", 1); Find("Đồng đội", 127); Find("N4", 0); Find("N22", 0);
            Find("Công 2.300", 9); Find("ATK 2,300", 9); Find("Thắng", 6);
            Find("Ricardo Milos", 7);
            Find("tay trai ke nhay mua", 1);
            if(selected!=db.Id("X3"))throw new Exception("Left arm matches a leg via the word hand");
            Find("Vũ Công Người Brazil", 6);
            Find("Kẻ Nhảy Múa", 6); Find("ke nhay mua", 6);
            for(int piece=1;piece<=6;piece++){
                int id=db.Id("X"+piece);
                if(results[piece-1]!=id)throw new Exception("Incomplete legacy print search X"+piece);
            }
            for(int piece=1;piece<=6;piece++){
                int id=db.Id("X"+piece);
                Find(db.Evidence(id).alias,1);
                if(selected!=id)throw new Exception("Wrong legacy piece X"+piece);
            }
            Find("Confused Nick Young", 1);
            Find("MM-01", 1); Find("mm01", 1);
            if(selected!=db.Id("MM-01"))throw new Exception("Compact search mismatch");
            var two = db.cards[db.Id("PT27")];
            if(two.Connection(db.cards[db.Id("AE-01")])!="Nhóm Hội Anh Em")throw new Exception("Cross-group labels mismatch");
            Find("BR-13", 0); Find("BR-12", 0);
            Find("", db.Playable);
            Select(db.Id("MM-01"), false);
        }

        internal void CheckVerified()
        {
            if(results.Count!=verifiedCount||verifiedCount<500||!results.Contains(db.Id("X1"))||
                results.Contains(db.Id("VT9"))||results.Exists(id=>!prints.Matched(id)||prints.Pending(id)))
                throw new Exception("Identity filter mismatch");
        }

        internal void CheckConnections()
        {
            if(affinity!=db.Id("MM-01")||results.Count!=98||results.Contains(affinity)||!results.Contains(db.Id("MM-03")))
                throw new Exception("MM-01 connections " + affinity + " / " + results.Count);
        }
    }
}

using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        IEnumerator PracticeTest()
        {
            profile.reduced=true;profile.away=1;profile.custom=null;
            profile.first=0;seedForTest=981;
            foreach(int target in new[]{0,-1}){
                StartGame(target,true);EndDeal();stage.CancelScene();
                Hint();Do(picked);SaveGame();Home();
            }
            var table=File.ReadAllText(Journal.PathOf("table"));
            var chapter=File.ReadAllText(Journal.PathOf("chapter"));
            int count=0,reloads=0;
            for(int n=0;n<db.decks.Length;n++){
                profile.home=n;profile.first=1;profile.difficulty=n%3+1;
                GoSetup();
                yield return Drawn;yield return Drawn;
                if(n==6)Snap("setup");
                yield return Press("Học cách đánh");
                var line=practice.clips[n];
                Verify(overlay==Overlay.Training&&!resumeTraining,"new practice "+line.key);
                Verify(practiceMatches[n]>=0&&practiceMatches[n]<=line.shown.Length,"practice face count "+line.key);
                if(n==0){
                    int clean=0;
                    for(int k=0;k<practice.clips.Length;k++)
                        if(practiceMatches[k]==practice.clips[k].shown.Length)clean++;
                    Verify(clean==practice.clips.Length,"each practice opening uses verified pictures");
                    var seen=new System.Collections.Generic.HashSet<int>();
                    for(int j=0;j<clean;j++){
                        Verify(practiceMatches[trainingPick]==practice.clips[trainingPick].shown.Length&&seen.Add(trainingPick),
                            "verified lesson order "+j);
                        yield return Press("Bài khác đã khớp ảnh");
                    }
                    Verify(trainingPick==n&&profile.home==n&&!resumeTraining,"lesson cycle without changing free play");
                    Snap("checked-openings");
                    Debug.Log("Checked lesson art • "+clean+" / "+practice.clips.Length);
                }
                if(n==6||line.codes.Length>=6||n==db.decks.Length-1||n==10||n==20||n==27){
                    Snap("intro-"+n);
                    yield return Press("Đọc "+line.codes[0]);
                    Verify(inspectId==db.Id(line.codes[0])&&overlay==Overlay.Inspect,"see starter");
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.Training,"return to instructions");
                }
                yield return Press("Bắt đầu bài tập");
                for(int step=0;step<line.hints.Length;step++){
                    yield return WaitForHuman(false);
                    Verify(Training&&Board.rev==step&&Board.active==0&&!Learned(n),"training turn "+n+"/"+step);
                    Verify(match.level==profile.difficulty&&match.practice==line.key&&match.first==0,"practice settings");
                    Verify(ActiveFile==PracticeFile(n)&&Lesson()==line&&picked>=0&&isHint,"line recognized "+line.key);
                    Verify(Board.actions[picked].Equals(line.tape.moves[step])&&reasonHint==line.hints[step],"hint "+line.key);
                    if(n==6||n==db.decks.Length-1)Snap("teach-"+n+"-"+step);
                    if(step==1){
                        var before=JsonUtility.ToJson(Board);
                        if(n==6){
                            yield return Press("Tạm dừng");
                            yield return Press("LƯU VÀ VỀ SẢNH");
                            yield return Press("Chọn trận mới");
                            if(curatedMatch)yield return Press(StockLabel);
                            yield return Press("Học cách đánh");
                            Verify(resumeTraining,"practice save found");
                            yield return Press("Tập lại từ đầu");
                            yield return Press("Quay lại");
                            Verify(overlay==Overlay.Training,"still in practice sheet");
                            yield return Press("Tiếp tục ván tập");
                        }else{
                            Home();LoadGame(PracticeFile(n));
                        }
                        ++reloads;
                        Verify(before==JsonUtility.ToJson(Board)&&Lesson()==line&&picked>=0&&
                            Board.actions[picked].Equals(line.tape.moves[step]),"restore "+line.key);
                    }
                    Do(picked);
                    ++count;
                    Verify(Board.rev==step+1,"practice made progress");
                }
                yield return WaitForHuman(false);
                var completed=Journal.Read<MatchFile>(PracticeFile(n));
                Verify(completed.openingCompleted&&Learned(n)&&Lesson()==null&&!Board.Over,"complete "+line.key);
                Verify(!isHint&&Board.actions.Length>1,"player can continue");
                if(n==6)Snap("complete");
                int end=Verb("end");
                if(end<0&&Verb("stoppendulum")>=0){
                    Do(Verb("stoppendulum"));yield return WaitForHuman(false);end=Verb("end");
                }
                Verify(end>=0,"can pass "+line.key);
                int first=Board.rev;Do(end);
                for(int j=0;j<750 && Board.rev<=first+1&&!Board.Over;j++){
                    yield return Drawn;
                    if(canPlay)Do(packet.hint);
                }
                Verify(Board.turn>=2&&Board.rev>first+1,"bot continues "+line.key);
                Home();
            }
            Verify(profile.learned.Length==35&&Journal.Read<Profile>("player").learned.Length==35,"completed every lesson");
            // Resume old saves from move one and check the real second hint.
            // Test files are isolated in the QA profile.
            var archived=JsonUtility.FromJson<Highlights>(Resources.Load<TextAsset>("GameArt/practice-archive").text);
            Verify(archived.clips.Length>=12,"previous lesson data");
            int restored=0;
            foreach(var past in archived.clips){
                int n=db.Preset(past.key);
                var tape=past.tape;
                Verify(tape.seed!=practice.clips[n].tape.seed&&past.hints.Length==tape.moves.Length,"previous seed "+past.key);
                tape.moves=new []{tape.moves[0]};
                var saved=new MatchFile{episode=-1,tape=tape,level=1,practice=past.key,
                    home=tape.decks[0].name,away=tape.decks[1].name};
                Journal.Store(PracticeFile(n),saved);
                profile.home=n;
                GoSetup();
                yield return Drawn;
                yield return Press("Học cách đánh");
                Verify(resumeTraining&&olderTraining,"older lesson detected "+past.key);
                if(restored==0){
                    Snap("previous-hand");
                    yield return Press("Tập lại từ đầu");
                    yield return Press("Quay lại");
                }
                yield return Press("Tiếp tục ván tập");
                yield return WaitForHuman(false);
                Verify(Board.rev==1&&isHint&&Lesson()?.tape.seed==tape.seed&&reasonHint==past.hints[1]&&
                    Board.actions[picked].Equals(Lesson().tape.moves[1]),"previous hint "+past.key);
                Do(picked);
                Verify(Board.rev==2&&SaveGame()&&Journal.Read<MatchFile>(PracticeFile(n)).tape.seed==tape.seed,
                    "previous lesson still playable "+past.key);
                Home();
                restored++;
            }
            Debug.Log("Historical coaching • "+restored+" previous hands, moves and hints");
            // An alternative move never earns a second mark or keeps giving a scripted hint.
            StartPractice(6);stage.CancelScene();EndDeal();
            var plan=Lesson();int alternative=Array.FindIndex(Board.actions,x=>x.verb=="summon"&&!x.Equals(plan.tape.moves[0]));
            Verify(alternative>=0,"has an alternative");
            Do(alternative);yield return WaitForHuman(false);Hint();
            Verify(Lesson()==null&&!match.openingCompleted&&isHint&&picked==packet.hint,"dynamic fallback after a deviation");
            Home();
            Verify(table==File.ReadAllText(Journal.PathOf("table"))&&chapter==File.ReadAllText(Journal.PathOf("chapter")),
                "kept free and story saves intact");
            Debug.Log("Practice • "+db.decks.Length+" decks, "+count+" steps, "+reloads+" reloads, independent saves");
        }
    }
}

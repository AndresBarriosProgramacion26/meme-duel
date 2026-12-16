using System;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static string StudySlot(Zone z,int side,int at)=>z==Zone.Hand||z==Zone.Extra?
            "Chọn "+z+" "+at:"Ô "+z+" "+side+" "+at;

        IEnumerator StudyDragCheck()
        {
            // Repeat the second move by drag after verifying its click path.
            yield return Press("Tập lại bước này");
            Verify(StudyDragLesson&&StudyInstruction().Contains(db.Name(studySource)),"teach drag with Cheems");
            int rev=Board.rev;
            var slot=stage.Bounds(stage.Find(Zone.Unit,0,Intended.to)).center;
            for(int attempt=0;attempt<2;attempt++){
                var label=attempt==0?"Chỉ dẫn trên bàn":StudySlot(Zone.Hand,0,Intended.from);
                var from=controls.Find(x=>x.label==label).rect;
                Verify(from.width>0,"available drag source "+label);
                yield return DragEvent(CardPointer.Press,from.center);
                yield return DragEvent(CardPointer.Move,slot);
                Verify(Carrying&&DropAt(slot)==studyAction&&Board.rev==rev,"guided drop area");
                if(attempt==1)Snap("drag-cheems");
                yield return DragEvent(CardPointer.Release,slot);
                G.Probe=noPointer;yield return Drawn;
                Verify(pendingDrop!=null&&pendingDrop.action==studyAction&&Board.rev==rev&&
                    StudyInstruction().Contains(VerbLabel(studyAction)),"wait for explicit confirmation");
                if(attempt==0){
                    yield return Press("×");
                    Verify(pendingDrop==null&&Board.rev==rev&&studyPart==StudyPart.Card,"cancel keeps the hand");
                    // The animated card temporarily takes its hand hit box out
                    // of the control list. Wait for the real return to finish.
                    while(Returning)yield return Drawn;
                    yield return Drawn;
                }
            }
            Snap("drop-command");
            yield return Press("drop/"+studyAction);
            Verify(pendingDrop==null&&Board.rev==rev+1&&studyPart==StudyPart.Result,"drag commits once");
            if(stage.Busy)yield return Press("Bỏ qua hiệu ứng");
            yield return Drawn;
        }

        IEnumerator StudyPracticeCheck()
        {
            var id=studyLine.tape.decks[0].id;
            int index=Array.FindIndex(db.decks,d=>d.id==id);
            var home=profile.home;var custom=profile.custom;
            var lesson=CurrentStudy;
            var checkpoint=profile.lastLesson;
            yield return Press("Tập đấu với máy");
            Verify(index>=0&&overlay==Overlay.Training&&page==Place.Academy&&trainingPick==index&&
                practice.clips[index].key==id&&practice.clips[index].tape.decks[0].id==id,
                "lesson "+(studyPick+1)+" opens training for "+id);
            if(studyPick==0||studyPick==14)Snap("training-"+(studyPick+1));
            yield return Press("Quay lại");
            Verify(overlay==Overlay.None&&page==Place.Academy&&studySummary&&CurrentStudy==lesson&&
                profile.lastLesson==checkpoint&&profile.home==home&&profile.custom==custom,"return to recap "+id);
        }

        IEnumerator StudyPracticeResume()
        {
            var id=studyLine.tape.decks[0].id;
            int index=Array.FindIndex(db.decks,d=>d.id==id);
            yield return Press("Tập đấu với máy");
            Verify(!resumeTraining&&trainingPick==index,"new practice from the final recap");
            yield return Press("Bắt đầu bài tập");
            yield return WaitForHuman(false);
            Verify(Training&&match.practice==id&&ActiveFile==PracticeFile(index)&&isHint&&picked>=0,
                "start with the lesson deck");
            Do(picked);
            yield return WaitForHuman(false);
            Verify(Board.rev==1&&SaveGame(),"save the opening move");
            string state=JsonUtility.ToJson(Board);
            Home();yield return Drawn;
            yield return Press("HƯỚNG DẪN CHƠI");
            Verify(page==Place.Academy&&StudyDeck.id==id&&controls.Exists(c=>c.label=="Tập lại bài này"),
                "completed lesson offers replay separately");
            yield return Press("Tập đấu với máy");
            Verify(overlay==Overlay.Training&&trainingPick==index&&resumeTraining,"find the same practice save");
            yield return Press("Tập lại từ đầu");
            Verify(overlay==Overlay.ConfirmTraining,"restart requires confirmation");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Training&&resumeTraining,"cancel preserves the opening");
            Snap("training-resume");
            yield return Press("Tiếp tục ván tập");
            yield return WaitForHuman(false);
            Verify(Training&&match.practice==id&&ActiveFile==PracticeFile(index)&&state==JsonUtility.ToJson(Board),
                "restore exact position from the lesson list");
        }

        IEnumerator AcademyTest()
        {
            var oldFree=Ongoing("table");var oldStory=Ongoing("chapter");
            Snap("home");
            yield return Press("HƯỚNG DẪN CHƠI");
            Verify(page==Place.Guided&&book.lessons.Length==15&&studyStep==0&&studyPick==0,"first click reaches the hand");
            Verify(StudyInstruction().Contains("Swole Doge")&&StudyLocation().Contains("1"),"name and position");
            Verify(!SaveGame(),"cannot save an exercise as a normal match");
            Snap("first");
            yield return Press(StudySlot(Zone.Hand,0,1));
            Verify(studyMistake!=null&&Board.rev==0&&studyPart==StudyPart.Card,"wrong card leaves board");
            Snap("retry");
            yield return Press("Danh sách bài");
            Verify(page==Place.Academy,"lesson map");
            Snap("map");
            yield return Press("Nâng cao");
            yield return Press("Bài 15");
            Verify(studyPick==14&&controls.Exists(c=>c.label=="VÀO BÀI HỌC"),"advanced lessons unlocked");
            yield return Press("Cơ bản");
            yield return Press("Bài 1");
            yield return Press("Ôn bằng câu hỏi");
            yield return Press("Đáp án "+((CurrentStudy.answer+1)%3+1));
            Verify(quizChoice>=0&&quizChoice!=CurrentStudy.answer,"wrong optional quiz answer");
            Snap("quiz");
            yield return Press("HỌC TIẾP",1,true);
            Verify(page==Place.Guided&&studyPick==0&&studyStep==0,"quiz never gates the board");
            int steps=0;
            for(int i=0;i<book.lessons.Length;i++){
                var l=book.lessons[i];
                Verify(CurrentStudy==l&&!studySummary,"choose "+l.title);
                for(int j=0;j<l.turns.Length;j++){
                    string key=(i+1)+"-"+(j+1);
                    Verify(page==Place.Guided&&studyStep==j&&Board.rev==l.start+j,"load "+key);
                    if(i==0&&j==1){
                        yield return Press("Bước trước");
                        Verify(studyStep==0&&Board.rev==0&&ResumeStep==1,"revisit keeps checkpoint");
                        yield return Press("Danh sách bài");
                        yield return Press("Về sảnh");
                        profile=ReadProfile();
                        yield return Press("HƯỚNG DẪN CHƠI");
                        Verify(page==Place.Guided&&studyStep==1&&Board.rev==1&&studyPick==0,"resume directly on board");
                        Snap("cheems");
                        yield return Press("Ẩn gợi ý  [H]");
                        Verify(StudyFinding&&!controls.Exists(c=>c.label=="Chỉ dẫn trên bàn"),"optional self-practice");
                        yield return Press(StudySlot(Zone.Hand,0,1));
                        Verify(!StudyFinding&&studyMistake!=null&&Board.rev==1&&controls.Exists(c=>c.label=="Chỉ dẫn trên bàn"),
                            "wrong choice restores guidance");
                    }
                    if(i==3&&j==0){
                        Verify(Board.active==1&&Board.actor==0,"reply during the rival's turn");
                        Snap("counterturn");
                    }
                    var m=Intended;var aim=Aim(studyAction);var src=Source(m);
                    bool needsTarget=aim!=Target.None&&(aim!=Target.Empty||m.to>=5);
                    if(src==Zone.Extra){
                        Verify(StudyOpensExtra,"Extra Deck closed "+key);
                        yield return Press("Mở bộ phụ");
                        if(i==9)Snap("extra");
                    }
                    if(src!=Zone.None){
                        Verify(StudyFocus()==(src,0,m.from)&&StudyInstruction().Contains(db.Name(studySource)),"one source "+key);
                        yield return Press(StudySlot(src,0,m.from));
                    }
                    Verify(studyPart==StudyPart.Method&&StudyInstruction().Contains(VerbLabel(studyAction)),"specific command "+key);
                    if(src!=Zone.None){
                        var marker=StudyMarkerBounds(StudyAnchor());
                        Verify(!marker.Overlaps(G.R(738,380,124,60)),"command avoids turn marker "+key);
                        if(src==Zone.Unit&&m.from==2)Snap("central-command");
                    }
                    if(i==0&&j==0){
                        var button=controls.Find(x=>x.label==VerbLabel(studyAction)).rect;
                        Verify(button.height>=54&&button.yMax<StudyAnchor().y&&button.xMin<StudyAnchor().center.x&&
                            button.xMax>StudyAnchor().center.x,"command above the selected card");
                        Snap("place");
                        yield return Press("Đọc toàn bộ");
                        Verify(overlay==Overlay.Inspect&&inspectId==studySource&&Board.rev==0,"read without playing");
                        ClosePopup();yield return Drawn;
                    }
                    yield return Press(VerbLabel(studyAction));
                    if(m.via>=0){
                        Verify(studyPart==StudyPart.Spell&&StudyPreview()==packet.via[studyAction],"ritual spell "+key);
                        Snap("ritual");
                        yield return Press(StudySlot(m.reserve?Zone.Back:Zone.Hand,0,m.via));
                    }
                    if(m.material!=0){
                        if(i==1||i==9)Snap("cost-"+key);
                        for(int bit=63;bit>=0;bit--)if((m.material&(1UL<<bit))!=0){
                            Verify(studyPart==StudyPart.Material,"await material "+key);
                            var p=StudyFocus();
                            Verify(StudyWants(p.zone,p.side,p.index)&&StudyPreview()==At(p.zone,p.side,p.index),"material cue "+key);
                            string slot=StudySlot(bit<7?Zone.Unit:Zone.Hand,0,bit<7?bit:bit-7);
                            yield return Press(slot);
                            if(i==9&&StudyCount(studyPaid)==1){
                                yield return Press(slot);
                                Verify(studyMistake!=null&&StudyCount(studyPaid)==1,"duplicate material ignored");
                            }
                        }
                    }
                    if(needsTarget){
                        Verify(studyPart==StudyPart.Destination,"choose meaningful target "+key);
                        if(aim==Target.Direct){
                            if(i==2)Snap("direct");
                            yield return Press("Chọn linh thú");
                        }else{
                            if(i==1&&j==2){
                                yield return Press(StudySlot(Zone.Unit,0,0));
                                Verify(studyMistake!=null&&Board.rev==l.start+j,"wrong shield target leaves board");
                                Snap("target");
                            }
                            var z=aim==Target.Support?Zone.Back:Zone.Unit;
                            if(i==7||i==10)Snap("zone-"+key);
                            yield return Press(StudySlot(z,stage.Find(z,m.side,m.to).side,m.to));
                        }
                    }
                    Verify(studyPart==StudyPart.Result&&Board.rev==l.start+j+1,"resolve exactly once "+key);
                    if(m.verb=="scale"){
                        Verify(StudyFocus()==(Zone.None,0,-1)&&StudyPreview()==studySource,"read a placed scale "+key);
                    }
                    if(stage.Busy)yield return Press("Bỏ qua hiệu ứng");
                    yield return Drawn;
                    if(i==0&&j==0){
                        Verify(Board.sides[0].units[1].id==db.Id("Q15")&&ResumeStep==1,"auto placement");
                        Snap("doge-result");
                        yield return Press("Tập lại bước này");
                        Verify(Board.rev==0&&ResumeStep==1,"replay one move preserves progress");
                        yield return Press("Chọn lá mẫu");
                        Verify(studyPart==StudyPart.Method&&overlay==Overlay.None,"large image picks the same card");
                        yield return Press(VerbLabel(studyAction));
                        if(stage.Busy)yield return Press("Bỏ qua hiệu ứng");
                        yield return Drawn;
                    }
                    if(m.verb=="scale"&&j==0)Snap("scale-result");
                    if(i==0&&j==1)yield return StudyDragCheck();
                    if(j==l.turns.Length-1)Snap("result-"+(i+1));
                    yield return Press(j==l.turns.Length-1?"XEM TỔNG KẾT":"BƯỚC TIẾP THEO");
                    steps++;
                }
                Verify(page==Place.Academy&&StudyDone(l)&&studySummary,"study recorded "+l.title);
                if(i==4||i==14)Snap("recap-"+(i+1));
                yield return StudyPracticeCheck();
                if(i+1<book.lessons.Length)yield return Press("BÀI TIẾP THEO");
            }
            Verify(steps==39&&ReadProfile().lessonsDone.Length==15,"all checkpoints");
            yield return StudyPracticeResume();
            Verify(Ongoing("table")==oldFree&&Ongoing("chapter")==oldStory&&ReadProfile().lessonsDone.Length==15,"save isolation");
            Debug.Log("Academy • "+steps+" Rust revisions • "+clicks+" clicks • 15/15 lesson decks • practice resumed");
        }
    }
}

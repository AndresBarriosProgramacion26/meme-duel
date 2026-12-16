using System;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static string StudySlot(Zone z,int side,int at)=>z==Zone.Hand||z==Zone.Extra?
            "Chọn "+z+" "+at:"Ô "+z+" "+side+" "+at;
        IEnumerator AcademyTest()
        {
            var oldFree=Ongoing("table");var oldStory=Ongoing("chapter");
            Snap("home");
            yield return Press("HƯỚNG DẪN CHƠI");
            Verify(page==Place.Academy&&book.lessons.Length==15,"academy landing");
            Snap("map");
            int steps=0;
            for(int i=0;i<book.lessons.Length;i++){
                var l=book.lessons[i];
                if(studyPick!=i||studySummary){
                    yield return Press(Levels[l.level]);
                    yield return Press("Bài "+(i+1));
                }
                Verify(CurrentStudy==l&&!studySummary,"choose "+l.title);
                yield return Press("Đáp án "+((l.answer+1)%3+1));
                Verify(!controls.Exists(c=>c.label=="RA SÂN TẬP"),"explain wrong answer");
                if(i==0)Snap("retry");
                yield return Press("Đáp án "+(l.answer+1));
                yield return Press("RA SÂN TẬP");
                for(int j=0;j<l.turns.Length;j++){
                    string key=(i+1)+"-"+(j+1);
                    Verify(page==Place.Guided&&studyStep==j&&Board.rev==l.start+j,"load "+key);
                    if(i==0&&j==1){
                        yield return Press("Danh sách bài");
                        yield return Press("Về sảnh");
                        profile=ReadProfile();
                        yield return Press("HƯỚNG DẪN CHƠI");
                        Verify(ResumeStep==1&&studyPick==0,"persist exercise");
                        yield return Press("HỌC TIẾP",1,true);
                    }
                    var m=Intended;var aim=Aim(studyAction);var src=Source(m);
                    if(i==0&&j==0){
                        Verify(!SaveGame(),"cannot save an exercise as a normal match");
                        Snap("first");
                        yield return Press(StudySlot(Zone.Hand,0,1));
                        Verify(studyMistake!=null&&Board.rev==0,"wrong card leaves board");
                        yield return Press("Chọn lại bước này");
                    }
                    if(!studyHint)yield return Press("Hiện gợi ý  [H]");
                    if(src==Zone.Extra){
                        yield return Press("Mở bộ phụ");
                        if(i==9)Snap("extra");
                    }
                    if(src!=Zone.None)yield return Press(StudySlot(src,0,m.from));
                    Verify(studyPart==StudyPart.Method,"choose method "+key);
                    yield return Press(VerbLabel(studyAction));
                    if(m.via>=0)yield return Press(StudySlot(m.reserve?Zone.Back:Zone.Hand,0,m.via));
                    if(m.material!=0){
                        if(i==1||i==9)Snap("cost-"+key);
                        for(int bit=63;bit>=0;bit--)if((m.material&(1UL<<bit))!=0)
                            yield return Press(StudySlot(bit<7?Zone.Unit:Zone.Hand,0,bit<7?bit:bit-7));
                    }
                    if(aim==Target.Direct){
                        if(i==2)Snap("direct");
                        yield return Press("Chọn linh thú");
                    }else if(aim!=Target.None){
                        if(i==0&&j==0){
                            yield return Press(StudySlot(Zone.Unit,0,0));
                            Verify(studyMistake!=null&&Board.rev==0,"wrong target leaves board");
                            yield return Press("Ẩn gợi ý  [H]");
                            yield return Press("Hiện gợi ý  [H]");
                            Snap("place");
                        }
                        var z=aim==Target.Support?Zone.Back:Zone.Unit;
                        yield return Press(StudySlot(z,stage.Find(z,m.side,m.to).side,m.to));
                    }
                    Verify(studyPart==StudyPart.Result&&Board.rev==l.start+j+1,"resolve "+key);
                    if(stage.Busy)yield return Press("Bỏ qua hiệu ứng");
                    yield return Drawn;
                    if(j==l.turns.Length-1)Snap("result-"+(i+1));
                    yield return Press(j==l.turns.Length-1?"XEM TỔNG KẾT":"BƯỚC TIẾP THEO");
                    steps++;
                }
                Verify(page==Place.Academy&&StudyDone(l)&&studySummary,"study recorded "+l.title);
                if(i==4||i==14)Snap("recap-"+(i+1));
                if(i+1<book.lessons.Length)yield return Press("BÀI TIẾP THEO");
            }
            Verify(steps==39&&ReadProfile().lessonsDone.Length==15,"all checkpoints");
            Verify(Ongoing("table")==oldFree&&Ongoing("chapter")==oldStory,"save isolation");
            yield return Press("ĐẤU VỚI MÁY");
            Verify(page==Place.Setup,"from lesson to duel setup");
            Debug.Log("Academy • "+steps+" Rust revisions • "+clicks+" clicks • 15 lessons");
        }
    }
}

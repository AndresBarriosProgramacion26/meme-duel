using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static readonly string[] Syllabi={
            "Từ lá đầu tiên đến đòn kết thúc",
            "Chọn nguyên liệu và gọi quái từ bộ phụ",
            "Đọc tình huống và tính thứ tự ra đòn"
        };
        void StudyMenu()
        {
            Header("HƯỚNG DẪN CHƠI");
            if(page!=Place.Academy)return;
            var l=CurrentStudy;
            int count=0;
            foreach(var topic in book.lessons)if(StudyDone(topic))count++;
            var tone=StudyColor;
            Text(R(51,134,497,46),"LỘ TRÌNH",27,Ivory,Face.Smash);
            Right(R(304,136,250,39),count+" / "+book.lessons.Length+" bài đã xong",17,tone);
            for(int i=0;i<book.lessons.Length;i++){
                var item=book.lessons[i];
                var dot=item.level==0?Mint:item.level==1?Sky:Sun;
                Box(R(51+33.7f*i,187,29,6),StudyDone(item)?dot:Card,3);
            }
            for(int i=0;i<3;i++){
                if(Tab(R(50+171*i,213,164,51),Levels[i],l.level==i)){
                    int pick=Array.FindIndex(book.lessons,t=>t.level==i&&!StudyDone(t));
                    ChooseLesson(pick>=0?pick:Array.FindIndex(book.lessons,t=>t.level==i));return;
                }
            }
            Text(R(52,277,510,35),Syllabi[l.level],18,Pale,Face.Bold);
            int row=0;
            for(int i=0;i<book.lessons.Length;i++){
                var topic=book.lessons[i];
                if(topic.level!=l.level)continue;
                bool chosen=studyPick==i;
                var b=R(50,326+row++*91,506,82);
                Border(b,chosen?Color.Lerp(Panel,tone,.135f):Hot(b)?Card:Panel,chosen?tone:Thin,11,chosen?2:1);
                var ink=chosen?tone:Ivory;
                Mid(R(b.x+10,b.y+8,61,65),(i+1).ToString("00"),35,chosen?tone:Mute,Face.Number);
                Text(R(b.x+80,b.y+8,402,33),topic.title,21,ink,Face.Bold,TextAnchor.MiddleLeft,false,15);
                bool done=StudyDone(topic);
                var tag=topic.Token==profile.lastLesson&&profile.nextExercise>0?"Đang học • Bước "+profile.nextExercise:
                    done?"Đã hoàn thành":topic.turns.Length+" bước thực hành";
                Text(R(b.x+81,b.y+42,370,28),tag,16,done?Mint:Pale,Face.Plain);
                if(chosen)Box(R(b.x+480,b.y+43,8,20),tone,4);
                if(Hit(b,"Bài "+(i+1))){ChooseLesson(i);return;}
            }
            if(Button(R(51,801,240,51),"Về sảnh",null,true,17)){Home();return;}
            if(Button(R(307,801,249,51),"Tập đấu với máy",null,true,17)){GoSetup();return;}
            Border(R(584,147,965,709),Panel,Thin,17);
            Box(R(616,180,5,67),tone,2);
            Text(R(640,174,574,32),"BÀI "+(studyPick+1).ToString("00")+"    /    "+Levels[l.level].ToUpperInvariant(),16,tone,Face.Bold);
            Text(R(639,205,587,57),l.title,34,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,21);
            int cover=-1;
            foreach(var t in l.turns)if(!string.IsNullOrEmpty(t.code)){cover=db.Id(t.code);break;}
            if(cover>=0){
                var face=R(1264,179,235,329);
                Border(Inset(face,-6),Ink,Alpha(tone,.45f),13,2);
                prints.DrawFace(face,cover,9);
                Mid(R(1233,526,300,42),db.Name(cover),18,Ivory,Face.Bold,12);
                if(Hit(face,"Phóng to lá mẫu")){Inspect(cover);return;}
                Mid(R(1242,562,279,29),"Bấm lá để đọc chi tiết",15,Pale,Face.Plain);
            }
            if(studySummary){StudyRecap();return;}
            Para(R(640,269,569,121),l.intro,20,Pale,Face.Plain,17);
            Text(R(640,389,578,29),"THỬ TRẢ LỜI",15,tone,Face.Bold);
            Para(R(640,422,575,74),l.question,21,Ivory,Face.Bold,17);
            for(int i=0;i<l.choices.Length;i++){
                var choice=R(637,507+i*57,581,49);
                bool picked=quizChoice==i;
                Color col=picked?i==l.answer?Mint:Sun:Hot(choice)?Sky:Pale;
                Border(choice,picked?Color.Lerp(Ink,col,.13f):Hot(choice)?Card:Night,picked?col:Thin,8,picked?2:1);
                Mid(R(choice.x+7,choice.y+4,42,41),(i+1).ToString(),21,col,Face.Count);
                Text(R(choice.x+54,choice.y+1,515,47),l.choices[i],18,picked?col:Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);
                if(Hit(choice,"Đáp án "+(i+1)))quizChoice=i;
            }
            bool resume=ResumeStep>=0;
            var detail=quizChoice<0?resume?"Bài này đã lưu tới bước "+(ResumeStep+1)+". Bạn có thể học tiếp hoặc trả lời lại từ đầu.":
                "Chọn một câu trả lời. Bạn có thể thử lại bao nhiêu lần tùy thích.":l.feedback[quizChoice];
            Para(R(640,686,862,71),detail,19,quizChoice<0?Pale:quizChoice==l.answer?Mint:Sun,Face.Plain,16);
            if(Button(R(639,775,410,53),resume?"HỌC TIẾP • BƯỚC "+(ResumeStep+1):"RA SÂN TẬP",tone,resume||quizChoice==l.answer,21,true)){
                StartStudy(Math.Max(0,ResumeStep));return;
            }
            if(resume&&Button(R(1069,776,197,51),"Tập lại từ đầu",null,quizChoice==l.answer,16)){StartStudy(0);return;}
            Right(R(1278,779,227,47),l.turns.Length+" bước  •  Có gợi ý",16,Pale);
        }
        void StudyRecap()
        {
            var topic=CurrentStudy;
            int next=FollowingStudy();
            Text(R(640,290,563,37),"ĐÃ HOÀN THÀNH",24,Mint,Face.Smash);
            Para(R(640,344,568,167),topic.summary,23,Ivory,Face.Bold,18);
            Text(R(640,525,570,41),next>=0?"Tiếp theo":"Đã hoàn thành cả lộ trình",20,StudyColor,Face.Bold);
            Text(R(640,577,861,63),next>=0?book.lessons[next].title:"Tự thử một ván với máy",32,Ivory,Face.Smash);
            Para(R(640,647,856,83),next>=0?"Mở bài tiếp theo hoặc chọn bất kỳ bài nào bên trái để luyện lại.":
                "Bạn có thể tự chọn bộ và độ khó trong Đấu tự do. Thử bộ Mèo Meme để thực hành lại các nước vừa học.",20,Pale);
            if(Button(R(640,759,424,61),next>=0?"BÀI TIẾP THEO":"ĐẤU VỚI MÁY",StudyColor,true,21,true)){
                if(next>=0)ChooseLesson(next);else GoSetup();return;
            }
            if(Button(R(1084,759,199,61),"Tập lại bài này"))StartStudy(0);
            if(Button(R(1300,759,199,61),"Xem lộ trình"))ChooseLesson(studyPick);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // A lesson fixes the opening draw. The player still submits an ordinary legal action
    // on every step. Only a matching prefix can unlock the progress mark for a deck.
    internal sealed partial class DuelClient
    {
        bool Training=>!isReview&&episode<0&&!string.IsNullOrEmpty(match?.practice);
        int trainingPick;
        bool resumeTraining;
        string trainingNotice;
        string PracticeFile(int index)=>"practice-"+db.decks[index].id;
        bool Learned(int index)=>profile.learned!=null && Array.IndexOf(profile.learned,db.decks[index].id)>=0;

        void ReadPractice()
        {
            practice=JsonUtility.FromJson<Highlights>(Resources.Load<TextAsset>("GameArt/practice").text);
            if(practice?.clips==null||practice.clips.Length!=db.decks.Length)
                throw new InvalidOperationException("Bài tập không khớp với danh sách bộ mẫu.");
            var done=new List<string>();
            for(int i=0;i<db.decks.Length;i++){
                var line=practice.clips[i];
                if(line.key!=db.decks[i].id||line.tape.version!=db.version||line.tape.first!=0||
                    line.tape.decks[0].id!=line.key||line.hints.Length!=line.tape.moves.Length||
                    line.codes.Length<1||line.codes.Length>7||Array.Exists(line.codes,c=>db.Id(c)<0))
                    throw new InvalidOperationException("Lỗi bài tập "+db.decks[i].name);
                if(Learned(i))done.Add(line.key);
            }
            profile.learned=done.ToArray();
        }

        void ShowTraining(int index)
        {
            trainingPick=index;
            resumeTraining=Ongoing(PracticeFile(index));
            Pop(Overlay.Training);
        }

        void PracticeSheet()
        {
            var line=practice.clips[trainingPick];var t=line.tape;
            Sheet(R(163,42,1274,811),"TẬP MỞ MÀN    /    "+t.decks[0].name);
            Text(R(222,153,848,62),line.label,37,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,20);
            Right(R(1064,153,315,62),(Learned(trainingPick)?"Đã tập    /    ":"")+t.moves.Length+" bước",21,Mint,Face.Bold);
            Para(R(224,223,1147,72),line.tip,21,Pale,Face.Plain,16);
            float spacing=Mathf.Min(205,1158f/line.codes.Length);
            float width=Mathf.Min(166,spacing-14), height=width*Prints.FaceH/Prints.FaceW;
            for(int i=0;i<line.codes.Length;i++){
                int id=db.Id(line.codes[i]);
                float x=800+spacing*(i-(line.codes.Length-1)*.5f);
                var face=R(x-.5f*width,576-height,width,height);
                if(Hot(face))Border(R(face.x-4,face.y-4,width+8,height+8),Panel,Mint,11,3);
                Picture(face,prints.Get(id),null,7);
                Mid(R(x-spacing*.5f,585,spacing,34),line.codes[i],16,Sun,Face.Bold);
                if(Hit(face,"Đọc "+line.codes[i])){Inspect(id);return;}
            }
            Box(R(220,626,1160,2),Thin);
            Text(R(223,642,1154,42),"Bạn đi trước    /    Máy dùng bộ "+t.decks[1].name+"    /    Lưu riêng từng bộ",18,Mint,Face.Bold,TextAnchor.MiddleLeft,false,15);
            Text(R(223,686,1154,38),"Enter để theo gợi ý. Bạn có thể đổi nước hoặc đấu tiếp với máy sau bài tập.",18,Pale,Face.Plain,TextAnchor.MiddleLeft,false,14);
            if(Button(R(224,756,238,58),"Quay lại")){ClosePopup();return;}
            if(resumeTraining&&Button(R(629,756,306,58),"Tập lại từ đầu",null,true,18)){
                Pop(Overlay.ConfirmTraining);return;
            }
            if(Button(R(955,756,421,58),resumeTraining?"Tiếp tục ván tập":"Bắt đầu bài tập",Sun,true,21,true)){
                if(resumeTraining){ClosePopup();LoadGame(PracticeFile(trainingPick));}
                else StartPractice(trainingPick);
            }
        }

        void StartPractice(int index)
        {
            var line=practice.clips[index];
            var t=line.tape;
            int other=db.Preset(t.decks[1].id);
            try{
                Packet head=Engine.Start(db,index,other,checked((uint)t.seed),0,null);
                episode=-1;queuedAnswer=0;trainingPick=index;
                match=new MatchFile{
                    episode=-1,first=0,mine=profile.familiar,rival=(profile.familiar+1+other%3)%4,
                    level=profile.difficulty,home=db.decks[index].name,away=db.decks[other].name,practice=line.key
                };
                SaveProfile();
                OpenMatch(head,false);
                SaveGame();
                if(Lesson()!=null)Hint();
                BeginDeal();audioBus.Cue("start");
            }catch(Exception e){Tell("Không mở được bài tập. "+e.Message);}
        }

        void RecordPractice(Moment line, Move move, int step)
        {
            if(line==null)return;
            if(!line.tape.moves[step].Equals(move)){
                trainingNotice="Bạn đã đổi nước. Nhấn H để xem gợi ý theo thế trận mới.";
                return;
            }
            if(step+1!=line.tape.moves.Length)return;
            match.openingCompleted=true;
            if(Array.IndexOf(profile.learned,line.key)<0){
                var ids=new List<string>(profile.learned){line.key};
                profile.learned=ids.ToArray();SaveProfile();
            }
            trainingNotice="Đã tập xong "+line.label+". Bạn có thể đánh tiếp với máy.";
        }
    }
}

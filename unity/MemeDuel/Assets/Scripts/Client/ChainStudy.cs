using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // A shared prefix and two legal last moves. Review is a pure Rust query.
    // An exercise never takes the live engine slot or writes a match save.
#pragma warning disable CS0649
    [Serializable] internal sealed class ChainStudy
    {
        public int start;
        public Tape prefix;
        public Move pass,counter;
        public Tape Ending(bool add)
        {
            var moves=new Move[prefix.moves.Length+1];
            prefix.moves.CopyTo(moves,0);
            moves[moves.Length-1]=add?counter:pass;
            return new Tape{version=prefix.version,first=prefix.first,seed=prefix.seed,decks=prefix.decks,moves=moves};
        }
    }
#pragma warning restore CS0649

    internal sealed partial class DuelClient
    {
        ChainStudy chainStudy;
        Place chainStudyFrom;
        bool ChainStudyActive=>isReview&&chainStudy!=null;
        void StartChainStudy()
        {
            const string changed="Tình huống đã đổi trong bản luật này. Hãy chọn bài khác.";
            var resource=Resources.Load<TextAsset>("GameArt/chain-study");
            if(!resource){Tell(changed);return;}
            var lesson=JsonUtility.FromJson<ChainStudy>(resource.text);
            if(lesson?.prefix?.moves==null||lesson.start<0||lesson.start>=lesson.prefix.moves.Length){Tell(changed);return;}
            var tape=lesson.prefix;
            Packet head;
            try{
                // Do not give a stale prediction if a future balance update
                // changes this example or an older native plug-in is loaded.
                var a=Engine.Review(lesson.Ending(false),tape.moves.Length+1).state;
                var b=Engine.Review(lesson.Ending(true),tape.moves.Length+1).state;
                if(a.resolution?.Length!=3||b.resolution?.Length!=4||a.sides[0].lp!=7400||b.sides[0].lp!=7400||
                   a.resolution[0].outcome!="applied"||a.resolution[1].cause!=3||b.resolution[2].cause!=4||
                   b.resolution[0].cause!=2||a.sides[1].units[2].id!=db.Id("Q15")||
                   Array.IndexOf(b.sides[1].grave,db.Id("Q15"))<0){Tell(changed);return;}
                head=Engine.Review(tape,lesson.start);
            }catch(InvalidOperationException){Tell(changed);return;}
            chainStudyFrom=page;chainStudy=lesson;
            runAt=exampleId=episode=-1;archivePick=reel.clips.Length;
            match=new MatchFile{tape=tape,episode=-1,mine=profile.familiar,rival=RivalPet(profile.familiar,1),
                home=tape.decks[0].name,away=tape.decks[1].name};
            clipStart=lesson.start;endStep=tape.moves.Length;
            playingReplay=true;
            OpenMatch(head,true);
            wait=.48f;
        }
        void TryReply(bool respond)
        {
            // Only advance one actual move from the decision. No fake "pass" is
            // appended when the new counter closes the chain by itself.
            match.tape=chainStudy.Ending(respond);
            endStep=match.tape.moves.Length;
            playingReplay=true;
            Step(1,true);
        }
        void ChainStudyControls()
        {
            bool choose=Board.rev==chainStudy.prefix.moves.Length;
            bool denied=!choose&&Board.resolution?.Length==4&&Board.resolution[0].outcome=="negated";
            Color tone=choose?Sun:denied?Mint:Sky;
            var box=R(25,151,267,343);
            Border(box,Panel,Alpha(tone,.73f),14,2);
            var title=choose?"Dừng ở #3 hay nối #4?":denied?"Quái xuống mộ":"Quái vào sân";
            var reason=choose?"Đối thủ vừa dùng Phản Đối! để chặn Y U NO.":
                denied?"#4 chặn #3. Y U NO ở #2 chặn lần gọi ở #1.":"#3 chặn #2. Lần gọi ở #1 thành công.";
            Text(R(41,159,235,63),title,22,tone,Face.Smash,TextAnchor.MiddleLeft,true,15);
            Text(R(41,224,235,73),reason,17,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
            Text(R(41,298,235,53),"Bạn đã trả 600 LP để kích hoạt Y U NO.",15,Pale,Face.Plain,TextAnchor.MiddleLeft,true,12);
            if(choose){
                if(Button(R(41,359,111,56),"Dừng ở #3",null,true,15)){TryReply(false);return;}
                if(Button(R(159,359,117,56),"Nối #4",Mint,true,16)){TryReply(true);return;}
            }else{
                if(Button(R(41,359,235,56),"Xem chuỗi",tone,true,18)){
                    OpenLog();chainFocus=history.FindLastIndex(row=>row.side==ChainEvent);return;
                }
            }
            if(Button(R(41,428,235,47),choose?"Xem lại từ đầu":"Thử cách khác",null,true,16)){
                if(choose){playingReplay=true;Step(0,true);wait=.35f;}else Step(-1);
            }
        }
    }
}

using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        Episode Current=>season.episodes[episode];
        string[] dialogue;
        int speaker,lineNumber,part,lineChoice;
        string who,line;
        bool deciding;
        float lineAge;
        void Chapters()
        {
            Header("ĐANG CHỜ MỘT NGƯỜI");
            var e=season.episodes[chaptersPick];
            Text(R(52,142,310,37),"MÙA 01     /     8 TẬP",17,Mint,Face.Bold);
            if(Button(R(458,130,258,53),"Kỷ vật   "+PrizeCount()+" / 8",null,true,17,true)){
                OpenSouvenirs(chaptersPick);return;
            }
            for(int i=0;i<season.episodes.Length;i++){
                float y=200+76*i;
                bool done=(profile.completed&(1<<i))!=0,open=i<=profile.unlocked;
                var rect=R(51,y,666,65);
                bool active=i==chaptersPick;
                Border(rect,active?C(0x173962):Hot(rect)?C(0x263763):Panel,active?Mint:Thin,10,active?2:1);
                Mid(R(64,y,65,65),(i+1).ToString("00"),30,open?active?Mint:Ivory:Steel,Face.Number);
                Text(R(148,y+1,433,64),season.episodes[i].title,20,open?Ivory:Mute,Face.Bold,TextAnchor.MiddleLeft,false,15);
                if(done){
                    Picture(R(640,y+5,55,55),Award(i));
                    if(profile.badge==i+1)Mid(R(544,y,90,65),"Đang đeo",13,Sun);
                }
                else if(!open)Right(R(559,y,134,65),"Chưa mở",14,Mute);
                else Chevron(new Vector2(680,y+32),1,Sun);
                if(Hit(rect,"Tập "+(i+1))){
                    if(!open)Tell("Thắng tập "+i+" để mở chặng này.");
                    else {chaptersPick=i;e=season.episodes[i];}
                }
            }
            Border(R(753,150,793,512),Panel,Thin,17);
            Text(R(790,180,705,37),"TẬP "+(chaptersPick+1).ToString("00")+"    /    "+e.scene.ToUpperInvariant(),17,Mint,Face.Bold);
            Text(R(789,224,714,72),e.title,42,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,23);
            var cardId=db.Id(e.card);
            Para(R(793,318,427,174),e.pitch,24,Ivory,Face.Bold,18);
            Text(R(793,494,421,37),"Gặp  •  "+db.decks[db.Preset(e.away)].name,19,Rose,Face.Bold);
            Picture(R(789,538,48,48),Award(chaptersPick));
            Text(R(845,543,372,38),(Won(chaptersPick)?"Đã có":"Thắng nhận")+"  •  "+e.prize,
                17,Pale,Face.Bold,TextAnchor.MiddleLeft,false,13);
            if(Hit(R(789,538,432,48),"Xem kỷ vật")){OpenSouvenirs(chaptersPick);return;}
            string own=chaptersPick==0?"Mèo Meme  •  Hướng dẫn":profile.custom?.name??db.decks[profile.home].name;
            Text(R(793,590,424,40),"Bộ của bạn  •  "+own,16,Mint,Face.Bold,TextAnchor.MiddleLeft,false,13);
            var art=R(1273,296,208,335);
            var original=GUI.matrix;
            G.Rotate(4,art.center);prints.DrawFace(art,cardId,10);
            GUI.matrix=original;
            if(Hit(art,"Lá của tập"))Inspect(cardId);
            if(Button(R(753,688,794,65),"VÀO TẬP "+(chaptersPick+1),Sun,true,23,true))BeginLines(chaptersPick,0);
            if(storyPending){
                if(Button(R(753,770,383,55),"Tiếp tục trận đã lưu",Mint,true,18))LoadGame("chapter");
            }else if(Button(R(753,770,383,55),"Chọn bộ bài",null,chaptersPick!=0))OpenLibrary(false);
            if(Button(R(1151,770,396,55),"Vào thẳng trận",null,true,17,true))StartGame(chaptersPick);
        }
        void BeginLines(int chapter,int phase)
        {
            episode=chapter;part=phase;
            lineChoice=part==0?0:match?.answer??0;
            dialogue=part==0?Current.intro:part==1?Current.win:new[]{Current.lose};
            if(part==1&&lineChoice>=1&&lineChoice<=2){
                dialogue=new string[Current.win.Length+1];
                dialogue[0]=Current.echo[lineChoice-1];
                Array.Copy(Current.win,0,dialogue,1,Current.win.Length);
            }
            lineNumber=0;deciding=false;
            Change(Place.Lines);stage.spin=0;
            Speak(dialogue[0]);
        }
        void Speak(string sentence)
        {
            lineAge=0;
            var split=sentence.IndexOf('|');
            who=sentence.Substring(0,split);
            line=sentence.Substring(split+1);
            speaker=Array.IndexOf(Names,who);
            stage.studioIndex=speaker;
            var which=speaker>=0?speaker:1;
            if(speaker==-1)audioBus.Cue("flip");
            else{
                string cue=part==2?"lose":line.Contains("!")?"extra":line.Contains("?")?"trap":part==1?"win":"tap";
                stage.Preview(which,cue);
                audioBus.Cue("move");
            }
            if(speaker!=1&&line.Contains("Bit"))stage.Preview(1,"tap");
            // Use the original punctuation for acting and sound cues.
            string translated=DuelLanguage.Exact(sentence);
            line=translated.Substring(translated.IndexOf('|')+1);
            if(part==1&&episode==7&&lineNumber==dialogue.Length-1)
                for(int i=0;i<4;i++)stage.Preview(i,i==0?"damage":"win");
        }
        void TalkTick(float dt){lineAge+=dt;}
        void TalkNext()
        {
            if(deciding)return;
            if(lineNumber+1<dialogue.Length){Speak(dialogue[++lineNumber]);return;}
            if(part==0 && lineNumber==dialogue.Length-1){deciding=true;return;}
            EndTalk();
        }
        void Answer(bool second)
        {
            lineChoice=second?2:1;
            deciding=false;lineNumber=dialogue.Length;
            Speak(second?Current.br:Current.ar);
        }
        void EndTalk()
        {
            if(part==2)RestartMatch(false);
            else if(part==0)StartGame(episode,false,lineChoice);
            else{chaptersPick=Math.Min(episode+1,7);Change(Place.Chapters);}
        }
        void Talk()
        {
            if(Arrow(R(42,35,49,47),-1))Back();
            Text(R(121,33,266,50),"TẬP "+(episode+1).ToString("00")+"     /     "+Current.scene.ToUpperInvariant(),15,Mint,Face.Bold,TextAnchor.MiddleLeft,false,12);
            if(Button(R(1322,39,228,43),part==0?"Bỏ qua đoạn thoại":"Về danh sách tập",null,true,15)){
                if(part==0){EndTalk();return;}
                Change(Place.Chapters);return;
            }
            Mid(R(399,32,817,78),Current.title,41,Ivory,Face.Smash,23);
            float percent=deciding?1:Mathf.Min(1,(lineNumber+1f)/dialogue.Length);
            Box(R(479,126,642,3),Thin);Box(R(479,126,642*percent,3),Mint);
            if(speaker>=0){
                var at=stage.StudioPos(speaker);
                Diamond(at.x,196+(profile.reduced?0:Mathf.Sin(uiTime*5)*5),17,Pet(speaker));
            }else Picture(R(751,148,98,98),Tile("mark"));
            var tint=speaker>=0?Pet(speaker):Sun;
            float y=635+(profile.reduced?0:9*(1-Mathf.Clamp01(lineAge/.18f)));
            Border(R(80,y,1440,205),Panel,tint,15,2);
            Box(R(114,y-24,223,49),tint,7);
            Mid(R(114,y-24,223,49),deciding?"BẠN":who.ToUpperInvariant(),22,Ink,Face.Smash);
            if(deciding){
                Text(R(130,y+36,1140,43),"Bạn sẽ làm gì?",24,Pale,Face.Bold);
                if(Button(R(128,y+98,654,68),Current.a,Mint,true,20,true))Answer(false);
                if(Button(R(807,y+98,654,68),Current.b,Sun,true,20,true))Answer(true);
            }else{
                Text(R(131,y+30,1042,151),line,31,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,23);
                bool last=lineNumber>=dialogue.Length-1;
                string label=last?part==0?lineNumber==dialogue.Length?"Vào trận":"Trả lời":part==1?"Danh sách tập":"Thử lại":"Tiếp";
                if(Button(R(1204,y+87,267,65),label,Sun,true,21,true))TalkNext();
                if(Hit(R(90,157,1420,451),"Tiếp lời",true))TalkNext();
            }
        }
    }
}

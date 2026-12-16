using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int tokenPick;
        bool Won(int index)=>index>=0&&index<8&&(profile.completed&(1<<index))!=0;
        static Texture2D Award(int index)=>Tile("award-"+(index+1));
        int PrizeCount()
        {
            int count=0;
            for(int i=0;i<season.episodes.Length;i++)if(Won(i))count++;
            return count;
        }
        void OpenSouvenirs(int chapter)
        {
            tokenPick=chapter;
            if(!Won(chapter)&&PrizeCount()>0){
                if(profile.badge>0)tokenPick=profile.badge-1;
                else for(int i=0;i<8;i++)if(Won(i))tokenPick=i;
            }
            Pop(Overlay.Souvenirs);
        }
        void Souvenirs()
        {
            Sheet(R(131,75,1338,750),"KỶ VẬT MÙA 01");
            Right(R(976,98,332,41),PrizeCount()+" / 8 đã nhận",18,Mint);
            const float x=184;
            Text(R(x,185,660,47),"Mỗi tập thắng tặng bạn một kỷ vật.",20,Pale,Face.Bold);
            for(int i=0;i<8;i++){
                var rect=R(x+(i%4)*191,262+(i/4)*215,173,194);
                bool owned=Won(i),active=tokenPick==i;
                var key=active?Sun:Hot(rect)?Mint:Thin;
                Border(rect,active?C(0x1a3356):Card,key,13,active?2:1);
                Picture(R(rect.x+23,rect.y+11,127,127),Award(i),owned?Color.white:C(0x788aaa,.37f));
                Mid(R(rect.x+2,rect.y+143,169,40),profile.badge==i+1?"Đang đeo":
                    owned?"Tập "+(i+1).ToString("00"):"Chưa nhận",16,
                    owned?(profile.badge==i+1?Sun:Mint):Mute);
                if(Hit(rect,"Kỷ vật "+(i+1)))tokenPick=i;
            }
            Text(R(x,704,725,65),"Kỷ vật hiện cạnh tên bạn khi vào trận. Bạn có thể đổi bất cứ lúc nào.",
                 18,Pale,Face.Plain,TextAnchor.MiddleLeft,true,15);
            Box(R(964,202,1,572),Thin);
            var ep=season.episodes[tokenPick];
            bool got=Won(tokenPick),worn=profile.badge==tokenPick+1;
            var color=got?Mint:Mute;
            Mid(R(994,201,420,40),"TẬP "+(tokenPick+1).ToString("00")+"    /    "+(got?"ĐÃ NHẬN":"CHƯA NHẬN"),16,color);
            Picture(R(1113,262,184,184),Award(tokenPick),got?Color.white:C(0x92a2bf,.54f));
            Mid(R(992,463,423,49),ep.prize,26,Ivory,Face.Smash,17);
            if(got&&(profile.answered&(1<<tokenPick))!=0){
                bool second=(profile.choiceFlags&(1<<tokenPick))!=0;
                Mid(R(985,526,435,36),second?ep.b:ep.a,17,Sun,Face.Bold,14);
                var echo=DuelLanguage.Exact(ep.echo[second?1:0]).Split('|');
                Text(R(997,566,419,83),echo[0]+"   “"+echo[1]+"”",17,Pale,Face.Plain,TextAnchor.UpperCenter,true,13);
            }else{
                Text(R(1007,541,399,85),got?ep.title:"Thắng tập “"+ep.title+"” để mở.",19,
                     Pale,Face.Bold,TextAnchor.MiddleCenter,true,15);
            }
            if(Button(R(1008,657,397,54),got?(worn?"Tháo kỷ vật":"Đeo khi vào trận"):"Chưa mở",got?Sun:(Color?)null,got,18,true)){
                profile.badge=worn?0:tokenPick+1;
                SaveProfile();audioBus.Cue("flip");
            }
            if(Button(R(1008,727,397,50),"Về danh sách tập"))ClosePopup();
        }
    }
}

using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // The turn holder and the next player allowed to respond need not match.
        // On LAN, both fields are already rotated into the local player's view.
        static string OwnerLabel(int owner)=>owner==0?"LƯỢT CỦA BẠN":"LƯỢT ĐỐI THỦ";
        static Color OwnerInk(int owner)=>owner==0?Mint:C(0xff7297);
        static readonly Rect OwnerArea=R(605,76,390,46);
        static void VerticalPointer(float x,float y,bool down,Color color,float size,float weight)
        {
            float dy=(down?1:-1)*size*.63f;
            Line(x-size,y-dy*.4f,x,y+dy*.6f,color,weight);
            Line(x-.3f,y+dy*.6f,x+size,y-dy*.4f,color,weight);
        }
        void TurnFlag()
        {
            if(Board==null||Board.Over||Event.current.type!=EventType.Repaint)return;
            var r=OwnerArea;
            bool mine=Board.active==0;
            var ink=OwnerInk(Board.active);
            Box(R(r.x-4,r.y-3,r.width+8,r.height+7),Ink,12);
            Border(r,ink,Color.Lerp(ink,Ivory,.34f),9);
            for(int k=0;k<2;k++){
                float x=k==0?r.x+30:r.xMax-30;
                for(int j=-1;j<=1;j+=2)VerticalPointer(x,r.center.y+4*j,mine,Ink,9,3);
            }
            Mid(R(r.x+51,r.y,r.width-102,r.height),OwnerLabel(Board.active),24,Ink,Face.Smash,17);
        }
        void TurnPointer()
        {
            if(Board==null||Board.Over||Event.current.type!=EventType.Repaint||stage.Busy)return;
            // The open seam between the two shared zones belongs to neither player.
            bool mine=Board.active==0;
            float d=mine?1:-1;
            var key=OwnerInk(Board.active);
            const float y=410;
            for(int i=-1;i<=1;i+=2){
                float x=800+i*36;
                Line(x,y+d*2,x+i*25,y+d*2,Alpha(key,.8f),3);
                Line(x,y-d*3,x+i*17,y-d*3,Alpha(key,.32f),2);
            }
            Diamond(800,y,40,Ink);
            Diamond(800,y,36,key);
            Diamond(800,y,31,Night);
            VerticalPointer(800,y-5*d,mine,key,11,3);
            VerticalPointer(800,y+4*d,mine,key,11,3);
        }
        void RecentEvent()
        {
            if(stage.Busy||Board.rev==0||history.Count==0||ChainOpen||HasToast)return;
            int end=history.Count-1;
            var info=history[end].label;
            if(string.IsNullOrEmpty(info))return;
            bool chain=history[end].side==ChainEvent&&history[end].resolution?.Length>0;
            var r=R(311,77,282,44);
            if(chain)Border(r,Hot(r)?C(0x283159):Panel,Sun,9);
            else Box(r,C(0x040924,.94f),9);
            Diamond(r.x+15,r.center.y,8,history[end].side<0?Sun:Team(history[end].side));
            Text(R(r.x+29,r.y+1,r.width-(chain?60:39),r.height-2),info,15,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,12);
            if(chain)Chevron(new Vector2(r.xMax-17,r.center.y),1,Sun,6);
            if(Hit(r,chain?"Xem chuỗi vừa giải":"Xem nhật ký")){
                OpenLog();
                if(chain)chainFocus=end;
            }
        }
    }
}

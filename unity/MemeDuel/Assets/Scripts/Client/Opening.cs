using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool dealing;
        float dealClock;
        int dealSound;
        const float DealLength=2.08f;

        void BeginDeal()
        {
            dealing=!profile.reduced && !profile.shortEffects;
            dealClock=0;dealSound=0;
        }
        void EndDeal(){dealing=false;dealClock=0;}
        void TickDeal(float dt)
        {
            dealClock+=dt;
            if(dealClock>=dealSound*.088f && dealSound<6){audioBus.Cue("draw");dealSound++;}
            if(dealClock>=DealLength)EndDeal();
        }
        void Opening()
        {
            float t=dealClock;
            float k=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.28f));
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.62f,2.065f,t));
            Box(R(0,0,1600,900),C(0x040828,.36f*fade));
            for(int s=0;s<2;s++){
                bool mine=s==0;
                var hand=Board.sides[s].hand;
                int n=hand.Length;
                var src=stage.Bounds(stage.Find(Zone.Deck,s)).center;
                for(int j=0;j<n;j++){
                    float raw=Mathf.Clamp01((t-j*.088f-.041f*s)/.38f);
                    if(raw<=0)continue;
                    float u=1-(1-raw)*(1-raw)*(1-raw);
                    var dst=HandLayout.Center(s,n,j,false);
                    var at=Vector2.Lerp(src,dst,u);
                    at.y+=Mathf.Sin(Mathf.PI*u)*(mine?-134:94);
                    float w=Mathf.Lerp(74,HandLayout.Width(s),u);
                    float x=mine?w*Mathf.Max(.035f,Mathf.Abs(Mathf.Cos(raw*Mathf.PI))):w;
                    float h=w*Prints.FaceH/Prints.FaceW;
                    var rect=R(at.x-x*.5f,at.y-h*.5f,x,h);
                    var m=GUI.matrix;
                    G.Rotate(Mathf.Lerp(mine?-26:211,HandLayout.Angle(s,n,j),u),at);
                    Box(Inset(rect,-2),Team(s),7);
                    Picture(rect,prints.Get(mine&&raw>.5f?hand[j]:-1),null,6);
                    GUI.matrix=m;
                }
            }
            Life(0,-349+372*k,742);Life(1,1608-358*k,23);
            float inTime=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.82f,t));
            if(inTime>0){
                var m=GUI.matrix;
                G.Rotate(-4,new Vector2(800,445));
                float v=1-inTime, u=1-fade;
                float x=800-1710*v*v+1730*u*u;
                Box(R(x-1067,340,2134,189),C(0x040b24,.94f));
                Box(R(x-1067,344,2134,4),Team(Board.active));
                Box(R(x-1067,521,2134,4),Sun);
                for(int j=0;j<2;j++)Racing(x+(j==0?-398:288),398,51,Team(Board.active));
                Mid(R(x-391,347,782,121),"KHAI TRẬN",83,Ivory,Face.Smash);
                Mid(R(x-428,465,856,44),Board.active==0?"BẠN ĐI TRƯỚC":"ĐỐI THỦ ĐI TRƯỚC",21,Team(Board.active),Face.Bold);
                GUI.matrix=m;
            }
            if(Button(R(1368,811,186,46),"Bỏ qua   [Space]",null,true,14))EndDeal();
        }
    }
}

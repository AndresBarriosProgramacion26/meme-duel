using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        const float ArrivalAt=.46f;
        bool swung,collided;
        float drive;
        public bool Direct=>Shot.kind=="attack"&&Shot.target<0;
        public bool DirectContact=>Striking&&Direct&&collided;
        public float StrikeAge=>Elapsed-touchAt*ArrivalAt;
        bool Connected=>Direct&&lifeTo[Shot.dest]<lifeFrom[Shot.dest];
        float Severity=>Connected?Mathf.Clamp01((lifeFrom[Shot.dest]-lifeTo[Shot.dest])/3200f):0;
        float Power=>Connected?(deadly?1.18f:.64f+.46f*Severity):.18f;

        void DirectMotion(float p)
        {
            // Pull below the print, hold for recognition and accelerate in the
            // last few frames. The physical card and the beam travel together.
            if(Connected)DefendAt(StrikeAge);
            float take=Ease(.015f,.313f,p);
            float flight=Mathf.InverseLerp(.315f,ArrivalAt,p);
            drive=flight*flight*(.38f+.62f*flight);
            float back=Ease(.546f,.904f,p);
            float brace=take*(1-drive);
            float jab=drive*(1-back);
            float reach=Mathf.Min(4.43f,(dst-src).magnitude*.64f);
            float recoil=Throb(p,.467f,.555f,.7f);
            var here=src+strikeUnit*(-.83f*brace+reach*jab-.58f*recoil)
                +Vector3.up*(.55f*brace+.71f*jab+.4f*Sin(flight*Mathf.PI)+.09f*recoil)
                +strikeSide*(brace*.27f-recoil*.073f);
            float turn=Shot.side==0?0:180;
            var rotation=Quaternion.AngleAxis(-22*brace+14*jab-10*recoil,strikeSide)
                *Quaternion.Euler(0,turn-8*brace+3*jab,0);
            PlaceActing(attacker,Shot.id,here,rotation,Mathf.Clamp01(brace*.8f+jab*1.27f),
                1+.2f*brace+.119f*jab);
            if(!swung&&p>=.314f){
                swung=true;sound?.Cue("rush",Shot.side);
            }
            float heat=take*(1-Ease(.352f,.47f,p));
            float size=.82f+2.18f*heat;
            Panel(land,src,Quaternion.identity,size,size);
            Tint(land,Alpha(hue,heat));
            var focus=Vector3.Lerp(here,dst,drive);
            float bloom=Throb(p,.37f,ArrivalAt,.608f);
            float edge=1.07f*heat+(1.38f+.59f*Power)*bloom;
            Panel(flash,focus+Vector3.up*.16f,Quaternion.identity,edge,edge);
            Tint(flash,Alpha(Color.Lerp(hue,Ivory,bloom),Mathf.Clamp01(heat+.69f*bloom)*(1-Ease(.002f,.059f,StrikeAge))));
            if(p<ArrivalAt)return;
            float power=Power;
            if(!collided){
                collided=true;
                if(Connected){
                    CrackAt(dst,power,C(0xff3f2f),Shot.dest);
                    MakeWave(dst,Shake*power*1.25f,null,attacker);
                    if(deadly)sound?.Cue("finishHit");
                    else sound?.Cue("directHit",DuelAudio.Score.Pressure(lifeFrom[Shot.dest],lifeTo[Shot.dest]));
                    if(pets[Shot.dest]&&pets[Shot.dest].isActiveAndEnabled)
                        sound?.Cue("companion",petKinds[Shot.dest]);
                }
            }
            var age=StrikeAge;
            float hold=(bodyLength-touchAt*ArrivalAt)*.955f;
            float speed=Mathf.Max(1,.69f/hold);
            if(Connected){
                Shock(age*speed,power*Shake,strikeUnit);
                Widen(age,power,hold);
            }
            Spark(dst,Mathf.Clamp01(age/.47f),hue,32);
        }
        void DirectGuide()
        {
            float p=ActionTime;
            float visible=Ease(0,.096f,p)*(1-Ease(.36f,.452f,p));
            if(visible<=0||attacker==null)return;
            var a=ToUI(attacker.face.transform.position);
            var b=ToUI(arena.TransformPoint(dst));
            var v=(b-a).normalized;
            var normal=new Vector2(-v.y,v.x);
            var warm=Color.Lerp(hue,Ivory,.46f);
            float begin=Ease(.03f,.25f,p);
            var end=Vector2.Lerp(a,b,begin);
            Stroke(a,end,Alpha(hue,.23f*visible),13);
            Stroke(a,end,Alpha(warm,.74f*visible),2);
            for(int j=0;j<4;j++){
                float u=Mathf.Repeat(p*2.1f+.25f*j,1);
                var head=Vector2.Lerp(a,end,u);
                float w=10+10*u;
                float alpha=visible*Throb(u,0,.5f,1);
                for(int i=-1;i<=1;i+=2){
                    var tip=head-v*w+normal*w*i;
                    Stroke(tip,head,Alpha(hue,alpha),7);
                    Stroke(tip,head,Alpha(Ivory,alpha),2);
                }
            }
            for(int j=0;j<12;j++){
                var d=Rot2(j*Tau/12f+p*.8f);
                float r=65+45*(1-begin);
                Stroke(b+d*r,b+d*(r-(j%3==0?27:11)),Alpha(warm,visible*.96f),j%3==0?4:2);
            }
            float y=Shot.side==0?646:166;
            float offset=(1-visible)*89*(Shot.side==0?-1:1);
            var banner=R(504+offset,y,592,69);
            Box(banner,Alpha(Ink,.94f*visible),9);
            Box(R(banner.x+13,y+1,566*begin,3),Alpha(hue,visible),2);
            Mid(banner,"ĐÁNH TRỰC TIẾP    /    "+Shot.n+" ATK",27,Alpha(Ivory,visible),Face.Smash,19);
        }
        void DirectNumber()
        {
            if(!DirectContact||!Connected)return;
            float time=StrikeAge;
            float visible=Ease(.016f,.074f,time)*(1-Ease(.82f,.98f,ActionTime));
            if(visible<=0)return;
            bool local=Shot.dest==0;
            var point=new Vector2(local?433:1137,local?669:251);
            float scale=1+.43f*(1-Ease(.043f,.182f,time));
            point.y-=(1-Mathf.Exp(-time*5.3f))*41;
            point.x+=Mathf.Exp(-time*17)*(local?-75:75);
            var matrix=GUI.matrix;
            G.Rotate(local?5:-5,point);
            int font=Mathf.RoundToInt((78+17*Severity)*scale);
            var text="−"+(lifeFrom[Shot.dest]-lifeTo[Shot.dest]);
            for(int j=0;j<8;j++){
                var pos=point+Rot2(j*Tau/8)*6;
                Mid(Central(pos,590,187),text,font,C(0x260614,.93f*visible),Face.Number,52);
            }
            Mid(Central(point,590,187),text,font,Alpha(Color.Lerp(Ivory,C(0xff4139),Ease(.06f,.21f,time)),visible),Face.Number,52);
            GUI.matrix=matrix;
        }
    }
}

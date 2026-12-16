using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        sealed partial class Prop
        {
            // t is local time since contact. These functions use absolute
            // offsets from authored pivots, never incremental transforms.
            static float Ease(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            static float Arc(float t,float a,float b)
            {
                if(t<=a||t>=b)return 0;
                float f=(t-a)/(b-a);return 4*f*(1-f);
            }
            static float Spring(float t,float delay,float hz,float damping)
            {
                float x=t-delay;
                return x<=0||x>1.3f?0:Exp(-x*damping)*Sin(x*hz);
            }
            void Pose(float t,float now,bool still)
            {
                float wave=Sin(now*2.1f),turn=still?0:now;
                float bounce=Spring(t,0,17,4.8f);
                switch(id){
                    case 0:
                        model.SetLocalPositionAndRotation(up*(.047f*Arc(t,.04f,.36f)),Quaternion.Euler(0,0,5*bounce));
                        joints["Stick"].Set(x:14*Spring(t,0,31,3),z:wave*10+34*Spring(t,0,27,3.8f));
                        break;
                    case 1:
                        float pulse=Arc(t,0,.22f)+.73f*Arc(t,.23f,.47f);
                        joints["Icon"].Set(up*(.023f*wave+.17f*Arc(t,.08f,.56f)),y:10*wave+360*Ease(t,.12f,.72f),size:1+.19f*pulse);
                        break;
                    case 2: Emote(t,wave,bounce);break;
                    case 3:
                        float depth=.073f*(Ease(t,0,.082f)-Ease(t,.115f,.25f));
                        float hop=Arc(t,.127f,.59f);
                        joints["Key"].Set(down*depth);
                        joints["Cursor"].Set(new Vector3(.083f*hop,.023f*wave-depth+.28f*hop,0),z:-18*hop);
                        break;
                    case 4:
                        model.localRotation=Quaternion.Euler(0,14*bounce,0);
                        joints["Tassel"].Set(x:9*Arc(t,0,.82f),z:8*wave+34*Spring(t,.04f,16,2.8f));
                        break;
                    case 5:
                        float fire=Arc(t,.015f,.73f);
                        joints["Fire"].Set(up*(.012f*wave+.21f*fire),y:180*Sin(PI*Ease(t,.03f,.69f)),z:4*wave+12*bounce,size:1+.36f*fire);
                        break;
                    case 6:
                        float roof=.118f*Arc(t,0,.38f)+.041f*Arc(t,.38f,.61f);
                        joints["Roof"].Set(up*roof);
                        joints["Lamp"].Set(up*roof,x:10,z:4*wave+23*Spring(t,.065f,12,2.75f));
                        break;
                    case 7: Koi(t,wave);break;
                    case 8: case 9: case 18: case 19:
                        // This is one full-resolution module in the gallery.
                        // The actual street animates all sections on the GPU.
                        float light=Arc(t,0,.56f);
                        if(id==9)joints["Lights"].Set(x:4*wave+9*bounce);
                        else if(id==18)joints["Lights"].Set(z:3*wave+7*bounce);
                        else joints["Lights"].Set(up*.026f*light);
                        break;
                    case 10:
                        float close=Arc(t,0,.136f),open=Arc(t,.136f,.73f);
                        joints["Lid"].Set(x:-28*close+10*open);
                        joints["Pearl"].Set(up*(.015f*wave+.227f*Arc(t,.12f,.585f)),size:1+.125f*open);
                        break;
                    case 11:
                        float l=Arc(t,0,.09f),r=Arc(t,.135f,.25f);
                        joints["Left"].Set(z:-2*wave-15*l,x:-8*l);
                        joints["Right"].Set(z:-2*wave+15*r,x:-8*r);
                        model.localPosition=right*(.053f*(l-r));
                        break;
                    case 12: Duck(t,now);break;
                    case 13:
                        float lid=Ease(t,.075f,.207f)-Ease(t,.961f,1.19f);
                        float gem=Ease(t,.201f,.423f)-Ease(t,.731f,.929f);
                        joints["Lid"].Set(x:100*lid);
                        joints["Gem"].Set(up*.52f*gem,y:360*Ease(t,.212f,.922f));
                        break;
                    case 14:
                        float scan=Ease(t,.02f,.17f)-Ease(t,.29f,.68f);
                        joints["Dish"].Set(x:8*bounce,y:12*Sin(now)+82*scan-23*Arc(t,.68f,.96f));
                        break;
                    case 15: Planet(t,turn,wave);break;
                    case 16: Ufo(t,wave);break;
                    case 17: Launch(t);break;
                    case 20: Crane(t);break;
                    case 21:
                        Lantern("LanternL",t,0,wave);
                        Lantern("LanternC",t,.12f,Sin(now*1.75f));
                        Lantern("LanternR",t,.24f,Sin(now*2.41f));
                        break;
                    case 22:
                        float water=Arc(t,.01f,.91f);
                        joints["Wheel"].Set(z:wheelOffset+8*turn+180*Ease(t,0,1.23f));
                        joints["Foam"].Set(up*(.016f*wave+.082f*water+.031f*Sin(t*29)*water));
                        joints["Foam"].tr.localScale=new Vector3(1+.12f*water,1,1);
                        joints["Flow"].Set(new Vector3(0,-.11f*water-.012f*wave,-.035f*water));
                        break;
                    case 23: Portal(t,turn);break;
                }
            }
            void Lantern(string n,float t,float delay,float wave)
            {
                joints[n].Set(x:6+3*Spring(t,delay,12,2.45f),z:3*wave+15*Spring(t,delay,13,2.6f));
            }
            void Emote(float t,float wave,float bounce)
            {
                var head=joints["Head"];var drop=joints["Drop"];
                var lift=up*(.095f*Arc(t,.08f,.477f)+.011f*wave);
                var q=Quaternion.Euler(0,5*wave,14*bounce);
                head.Turn(lift,q);
                var tear=drop.home-head.home;
                float a=Arc(t,.078f,.46f);
                drop.Turn(lift+q*tear-tear+new Vector3(.117f*a,.112f*a,0),q);
            }
            void Koi(float t,float wave)
            {
                float u=InverseLerp(.10f,.78f,t);
                float height=Max(0,Sin(PI*u)),delta=Sin(2*PI*u);
                float splash=Arc(t,.748f,1.2f);
                joints["Fish"].Set(new Vector3(.065f*delta,.37f*height,0),
                    y:4*wave*(1-height)+8*delta,z:32*Cos(PI*u)*Pow(height,.4f));
                joints["Lotus"].Set(up*(.004f*wave+.015f*splash),y:6*wave,z:5*splash);
                joints["Ripple"].Set(up*.011f*splash,size:1+.18f*splash+.035f*wave);
            }
            void Duck(float t,float now)
            {
                var duck=joints["Duck"];var wing=joints["Flipper"];
                var hop=up*(.007f*Sin(now*2.45f)-.036f*Arc(t,0,.122f)+.157f*Arc(t,.12f,.52f));
                var q=Quaternion.Euler(4*Sin(now*2.1f),0,9*Spring(t,.12f,15,3));
                var arm=wing.home-duck.home;
                duck.Turn(hop,q);
                float flap=45*Arc(t,.14f,.42f)+31*Arc(t,.42f,.697f);
                wing.Turn(hop+q*arm-arm,q*Quaternion.Euler(0,0,flap));
            }
            void Planet(float t,float now,float wave)
            {
                float a=Arc(t,0,.69f);
                var lift=up*(.016f*wave+.096f*a);
                joints["Planet"].Set(lift,z:13*a,size:1+.045f*a);
                var tilt=Quaternion.Euler(0,0,-4*wave-9*a);
                joints["Ring"].Turn(lift,tilt);
                joints["Moon"].Turn(lift,tilt*Quaternion.AngleAxis(22*now+360*Ease(t,0,.61f),new Vector3(.25f,.8f,.54f).normalized));
            }
            void Ufo(float t,float wave)
            {
                float a=Ease(t,.05f,.241f)-Ease(t,.43f,.79f);
                var offset=up*(wave*.017f+.25f*a);
                var bank=Quaternion.Euler(0,5*wave,10*Spring(t,.096f,16,3.8f));
                joints["Ship"].Turn(offset,bank);
                joints["Ring"].Turn(offset,bank*Quaternion.Euler(0,360*Ease(t,.033f,.74f),0));
                joints["Ray"].tr.localScale=new Vector3(1,1+offset.y/.196f,1);
            }
            void Launch(float t)
            {
                float h=Ease(t,.106f,.41f)-Ease(t,.489f,.922f);
                var delta=new Vector3(.119206f,.848048f,.516335f)*(.407f*h);
                joints["Rocket"].Set(delta);
                joints["Fire"].Set(delta,size:1+.43f*h+.06f*Sin(t*70)*h+.14f*Arc(t,0,.11f));
            }
            void Crane(float t)
            {
                float lower=.34f*Ease(t,.074f,.41f)-.28f*Ease(t,.473f,.787f)-.06f*Ease(t,1.047f,1.25f);
                float grip=Ease(t,.36f,.481f)-Ease(t,.951f,1.047f);
                float lift=.28f*(Ease(t,.473f,.787f)-Ease(t,1.02f,1.251f));
                float radius=1-.14f*grip;
                joints["Claw"].Set(down*lower);
                joints["Claw"].tr.localScale=new Vector3(radius,1,radius);
                joints["Cable"].tr.localScale=new Vector3(1,1+lower/.175f,1);
                joints["Prize"].Set(up*(lift+.041f*Arc(t,1.25f,1.403f)));
                joints["Sign"].Set(up*.03f*Arc(t,.78f,1.164f));
            }
            void Portal(float t,float now)
            {
                var axis=new Vector3(0,.6691306f,-.7431448f);
                float r=Ease(t,0,.677f),rise=Arc(t,.11f,.74f);
                joints["Rotor"].Turn(zero,Quaternion.AngleAxis(7*now+360*r,axis));
                joints["Gimbal"].Turn(zero,Quaternion.AngleAxis(-12*now-360*r,axis));
                joints["Core"].Set(up*.033f*rise,y:24*now+360*Ease(t,0,.915f),size:1+.12f*rise);
            }
        }
    }
}

using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Quạc is a varsity runner. Its headband has two separately animated streamers.
        static readonly C Lemon=Hex(0xFFEA37), Corn=Hex(0xFFC512), Toast=Hex(0xFE7918),
            Cherry=Hex(0xEC1536), Maroon=Hex(0x9E1552), Pool=Hex(0x0FADDA), Marine=Hex(0x2749AB);

        void BuildDuck()
        {
            Joint(root,"Webbed feet",V.zero,DuckFeet);
            spine=Joint(root,"Varsity jacket",new V(0,.258f,0),DuckJacket);
            face=Joint(spine,"Duckling",new V(0,.803f,0),DuckHead);
            tail=Joint(spine,"Tail feathers",new V(0,.186f,.24f),DuckTail);
            flourish=Joint(face,"Quiff",new V(-.028f,.388f,-.036f),DuckCrest);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                upper[i]=Joint(spine,"Sleeve " + i,new V(.280f*s,.341f,-.005f),DuckSleeve);
                lower[i]=Joint(upper[i],"Wing " + i,new V(0,-.215f,0),g=>DuckWing(g,s));
                V center=new V(.222f*s,.009f,-.408f);
                eyes[i]=Joint(face,"Race eye " + i,center,g=>DuckEye(g,s,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>DuckEye(g,s,true));
                trails[i]=Joint(face,"Headband tail " + i,new V(.425f,.219f,.054f),g=>DuckRibbon(g,s));
            }
            grin=Joint(face,"Chirp",new V(0,-.014f,0),g=>DuckBeak(g,false));
            frown=Joint(face,"Ouch",new V(0,-.014f,0),g=>DuckBeak(g,true));
        }

        static void DuckFeet(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V ankle=new V(.184f*s,.136f,.015f);
                g.Blob(ankle,new V(.096f,.133f,.093f),Toast,.007f,Soft,.9f,16);
                g.Blob(ankle+new V(.037f*s,-.051f,-.126f),new V(.149f,.069f,.208f),Toast,.009f,Soft,
                    .87f,20,new V(0,-s*16,0));
                for(int i=-1;i<=1;i++)
                {
                    V toe=ankle+new V(s*(.056f+.098f*i),-.058f,-.252f+.023f*i+.032f*Mathf.Abs(i));
                    g.Blob(toe,new V(.082f,.065f,.124f),Orange,.006f,Satin,.95f,16,new V(0,-s*(11+i*21),0));
                }
            }
        }

        static void DuckJacket(FG g)
        {
            g.Blob(new V(0,.179f,.009f),new V(.334f,.292f,.295f),Lemon,.009f,Soft,.91f,26);
            g.Blob(new V(0,.261f,.009f),new V(.385f,.315f,.314f),Pool,.012f,Satin,.82f,31,
                default,(p,u)=>C.Lerp(Marine,Pool,Smooth((.56f+u.y)*1.24f)));
            // Contrasting knit at the waist and a stacked double collar.
            g.Ring(new V(0,.047f,.009f),.31f*V.right,.247f*V.forward,.051f,Marine,.005f,Soft,30);
            g.Ring(new V(0,.042f,.009f),.356f*V.right,.293f*V.forward,.015f,Cream,.001f,Soft,30);
            g.Ring(new V(0,.421f,.009f),.307f*V.right,.246f*V.forward,.063f,Cream,.006f,Soft,30);
            g.Ring(new V(0,.387f,.009f),.359f*V.right,.296f*V.forward,.036f,Marine,.005f,Soft,30);
            g.Ring(new V(0,.378f,.009f),.384f*V.right,.323f*V.forward,.012f,Sky,0,Soft,30);
            g.Arc(new V(0,.012f,-.288f),new V(0,.167f,-.326f),new V(0,.255f,-.322f),
                new V(0,.381f,-.317f),.017f,.016f,Deep,.003f,Soft);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(s*.289f,.107f,-.171f),new V(s*.264f,.135f,-.228f),new V(s*.201f,.151f,-.273f),
                    new V(s*.177f,.188f,-.292f),.017f,.015f,Marine,.003f,Soft);
                g.Arc(new V(s*.283f,.119f,-.182f),new V(s*.258f,.151f,-.235f),new V(s*.19f,.162f,-.283f),
                    new V(s*.175f,.197f,-.296f),.008f,.007f,Cream,0,Soft);
                g.Blob(new V(s*.177f,.188f,-.292f),V.one*.016f,Marine,.002f,Soft,1f,10);
            }
            for(int i=0;i<4;i++)g.Blob(new V(0,.077f+.078f*i,-.339f),new V(.020f,.020f,.020f),White,
                .003f,Satin,.92f,12);
            g.Prism(new V(-.143f,.270f,-.297f),new V(.084f,.088f,.014f),Cream,5,.004f,Satin,new V(0,19,0));
            g.Prism(new V(-.143f,.268f,-.308f),new V(.062f,.067f,.014f),Cherry,5,.003f,Satin,new V(0,19,0));
            g.Prism(new V(-.144f,.272f,-.329f),new V(.034f,.043f,.007f),Sun,4,.001f,Satin,new V(0,19,-8));
        }

        static void DuckSleeve(FG g)
        {
            g.Blob(new V(0,-.083f,0),new V(.139f,.158f,.139f),Cream,.009f,Soft,.84f,20);
            g.Blob(new V(0,-.19f,0),new V(.133f,.06f,.133f),Marine,.006f,Soft,.61f,20);
            g.Ring(new V(0,-.182f,0),V.right*.144f,V.forward*.144f,.015f,Sky,.001f,Soft);
            g.Ring(new V(0,-.210f,0),V.right*.145f,V.forward*.145f,.011f,Cream,.001f,Soft);
        }

        static void DuckWing(FG g,int s)
        {
            g.Blob(new V(0,-.092f,0),new V(.112f,.128f,.080f),Corn,.009f,Soft,.78f,20);
            for(int i=-1;i<=1;i++)
            {
                float height=i==0?.128f:.076f;
                V p=new V(.075f*i*s,-.127f-height*.36f,.003f*i);
                g.Blob(p,new V(.054f,height,.076f),Lemon,.005f,Soft,.91f,18,new V(0,0,19*i*s));
            }
            g.Blob(new V(.089f*s,-.077f,-.033f),new V(.064f,.087f,.077f),Lemon,
                .006f,Soft,.83f,15,new V(-4,0,46*s));
        }

        static void DuckTail(FG g)
        {
            for(int i=-1;i<=1;i++)
                g.Blob(new V(.071f*i,.021f,.1f),new V(.083f,.093f,.202f),i==0?Lemon:Corn,
                    .006f,Soft,.93f,18,new V(-28+7*i,21*i,0));
        }

        static void DuckHead(FG g)
        {
            g.Blob(V.zero,new V(.487f,.427f,.444f),Lemon,.014f,Soft,.897f,42,default,
                (p,u)=>C.Lerp(Hex(0xFFB21A),Lemon,Smooth(.61f+.98f*u.y)));
            foreach(int s in new[]{-1,1})
            {
                V angle=new V(-8,-s*32,0);
                g.Blob(new V(.302f*s,-.106f,-.327f),new V(.089f,.045f,.023f),Hex(0xFE855C),
                    0,Soft,.88f,18,angle);
                for(int n=-1;n<=1;n++)
                    g.Blob(new V(s*(.301f+n*.027f),-.102f,-.354f+n*.018f),new V(.006f,.016f,.005f),
                        Hex(0xFFCC8D),0,Flat,.87f,8,new V(0,-s*32,-s*21));
                g.Arc(new V(s*.109f,.119f,-.419f),new V(s*.160f,.113f,-.414f),
                    new V(s*.237f,.174f,-.384f),new V(s*.284f,.127f,-.345f),
                    .016f,.006f,Chocolat,.003f,Soft);
                g.Blob(new V(s*.109f,.119f,-.419f),new V(.016f,.016f,.016f),Chocolat,.002f,Soft,1f,12);
            }
            // A closed contoured band follows the surface of the duckling's head.
            V Stripe(float u,float v)
            {
                float a=Tau*u;
                float y=.163f+.135f*v-.016f*Mathf.Sin(a)+.018f*Mathf.Cos(a);
                float ring=Mathf.Sqrt(1-Mathf.Pow(y/.427f,2/.897f));
                V p=SuperPoint(new V(Mathf.Sin(a)*ring,0,-Mathf.Cos(a)*ring),
                    new V(.487f,1,.444f),.897f);
                return p*(1.042f+.009f*Mathf.Sin(Mathf.PI*v))+V.up*y;
            }
            g.Grid(50,9,(u,v)=>{
                V p=Stripe(u,v);
                V n=new V(p.x,p.y*.88f,p.z);
                return new Surface(p,n,C.Lerp(Maroon,Cherry,Smooth(v+.20f)));
            },.008f,Satin);
            foreach(float v in new[]{0f,1f})
                g.Pipe(t=>Stripe(t,v),t=>.017f,t=>Cherry,.005f,Soft,50,9,true);
            g.Pipe(t=>Stripe(t,.176f),t=>.010f,t=>Cream,.001f,Soft,50,8,true);
            g.Blob(new V(.421f,.217f,.05f),new V(.095f,.094f,.08f),Cherry,.009f,
                Satin,.75f,18,new V(0,0,26));
            g.Prism(new V(.033f,.242f,-.403f),new V(.112f,.092f,.027f),Maroon,4,.004f,Satin,new V(23,-5,-9));
            g.Prism(new V(.031f,.249f,-.421f),new V(.094f,.082f,.021f),White,4,.004f,Satin,new V(23,-5,-9));
            g.Prism(new V(.03f,.255f,-.438f),new V(.056f,.052f,.012f),Cherry,4,.003f,Satin,new V(23,-5,-9));
            g.Prism(new V(.029f,.257f,-.448f),new V(.026f,.033f,.009f),Sun,4,0,Flat,new V(23,-5,-9));
        }

        static void DuckEye(FG g,int s,bool closed)
        {
            V angle=new V(0,-s*23,0);
            var rot=Quaternion.Euler(angle);
            V P(float x,float y,float z)=>rot*new V(x,y,z);
            if (closed)
            {
                g.Arc(P(-.083f,0,-.028f),P(-.016f,.053f,-.043f),P(.031f,.066f,-.044f),
                    P(.081f,.003f,-.031f),.015f,.012f,Ink,.001f,Flat);
                return;
            }
            g.Blob(V.zero,new V(.081f,.104f,.043f),Deep,.006f,Soft,.85f,22,angle);
            g.Blob(P(0,-.010f,-.010f),new V(.068f,.083f,.036f),Pool,.002f,Glass,.84f,18,angle,
                (p,u)=>C.Lerp(Sky,Deep,Smooth(.73f+u.y*.73f)));
            g.Blob(P(-s*.005f,.006f,-.032f),new V(.049f,.071f,.023f),Ink,0,Soft,.90f,16,angle);
            g.Blob(P(-.025f,.045f,-.047f),new V(.029f,.031f,.011f),White,0,Flat,.93f,15,angle);
            g.Blob(P(.035f,-.019f,-.043f),new V(.012f,.011f,.007f),Pearl,0,Flat,1f,10,angle);
        }

        static void DuckBeak(FG g,bool sad)
        {
            // The two halves of the bill taper independently towards the cheeks.
            void Curve(V center,V size,C color,float bend,float gloss,float outline)
            {
                g.Grid(30,14,(u,v)=>{
                    float a=Tau*u,b=(v-.5f)*Mathf.PI;
                    V unit=new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
                    V p=SuperPoint(unit,size,.83f);
                    V n=SuperPoint(unit,new V(1/size.x,1/size.y,1/size.z),1.17f);
                    n.x-=n.y*2f*bend*p.x/(size.x*size.x);
                    p.y+=bend*p.x*p.x/(size.x*size.x);
                    return new Surface(center+p,n,color);
                },outline,gloss);
            }
            float open=sad?.013f:.091f;
            Curve(new V(0,-.156f-open,-.449f),new V(.181f,.042f,.134f),Toast,
                sad?-.023f:.090f,Satin,.007f);
            Curve(new V(0,-.144f-open*.46f,-.45f),new V(.181f,.046f+open*.46f,.128f),Plum,
                sad?-.02f:.065f,Soft,.004f);
            if (!sad)
                Curve(new V(0,-.222f,-.552f),new V(.098f,.031f,.034f),Pink,.024f,Soft,.002f);
            Curve(new V(0,-.125f,-.445f),new V(.199f,.058f,.179f),Orange,
                sad?-.024f:.031f,Satin,.008f);
            foreach(int s in new[]{-1,1})
            {
                g.Blob(new V(.164f*s,sad?-.14f:-.112f,-.411f),new V(.045f,.026f,.053f),Orange,
                    .004f,Satin,.9f,14,new V(0,-s*21,s*17));
                g.Blob(new V(.058f*s,-.077f,-.552f),new V(.013f,.008f,.019f),Chocolat,
                    .001f,Soft,.83f,12,new V(23,-s*19,0));
            }
        }

        static void DuckCrest(FG g)
        {
            g.Arc(new V(-.048f,-.044f,.004f),new V(-.154f,.074f,-.041f),new V(-.130f,.143f,.01f),
                new V(-.234f,.155f,.062f),.099f,.002f,Corn,.005f,Soft,18,13);
            g.Arc(new V(.083f,-.057f,0),new V(.128f,.053f,-.006f),new V(.129f,.096f,-.008f),
                new V(.213f,.098f,.004f),.083f,.002f,Lemon,.005f,Soft,18,13);
            g.Arc(new V(.009f,-.041f,-.05f),new V(.022f,.114f,-.053f),new V(-.038f,.216f,-.066f),
                new V(-.143f,.228f,.033f),.117f,.003f,Lemon,.005f,Soft,18,16);
        }

        static void DuckRibbon(FG g,int s)
        {
            V Path(float v) => Bezier(new V(0,0,.015f),new V(.152f,.112f*s,.114f),
                new V(.22f,.017f*s,.186f),new V((s==1?.35f:.298f),.094f*s,.125f),v);
            V Width(float v)=>Quaternion.Euler(8f+23f*v,-17f,12f*s*v)*V.up;
            g.Grid(12,17,(u,v)=>{
                float a=Tau*u;
                V width=Width(v);
                V depth=V.Cross(V.right,width).normalized;
                V n=width*Mathf.Sin(a)+depth*2.9f*Mathf.Cos(a);
                float taper=1-Smooth((v-.85f)/.15f);
                float w=.027f+.037f*Mathf.Sin(Mathf.PI*.84f*v);
                V p=Path(v)+taper*(width*w*Mathf.Sin(a)+depth*.021f*Mathf.Cos(a));
                return new Surface(p,n,s==1?Cherry:C.Lerp(Maroon,Cherry,v));
            },.005f,Satin);
            g.Pipe(t=>Path(t*.88f)-Width(t*.88f)*.023f-V.forward*.018f,
                t=>.008f,t=>Cream,.001f,Soft,15,7);
        }

        void PoseDuckWing(int i,float sign,float lean,float wave,float jab,float tilt,
            float recoil,float celebrate,float tired,float motion)
        {
            float flap=Mathf.Sin(clock*5.2f+i)*motion;
            float sprint=Mathf.Sin(elapsed*22f+i*1.7f)*wave;
            float cheer=Mathf.Max(celebrate,i==1?wave:.65f*wave);
            float outward=38+5*flap+7*tilt+66*cheer-14*tired+12*sprint+20*recoil;
            float stretch=22+lean*25+8*flap+39*jab*(i==0?1:-.5f);
            upper[i].localRotation=Quaternion.Euler(stretch,sign*(4f+21f*cheer),sign*outward);
            lower[i].localRotation=Quaternion.Euler(21f-8f*lean-35f*cheer,sign*(8+19*jab),
                sign*(5+23*cheer+6*flap-9*recoil));
            trails[i].localRotation=Quaternion.Euler(4f*flap,11f*tilt+17f*jab,
                6f*flap+10f*tilt+17f*cheer-20*recoil);
        }
    }
}

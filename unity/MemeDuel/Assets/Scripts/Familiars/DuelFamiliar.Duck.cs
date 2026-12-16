using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Quạc wears a track jacket. The enamel lightning crest repeats on the back.
        static readonly C DuckLemon=Hex(0xFFE83C), DuckGold=Hex(0xFFB311), DuckApricot=Hex(0xF46B18),
            DuckRed=Hex(0xFA2137), DuckBerry=Hex(0xAF123D), DuckBlue=Hex(0x1954DF),
            DuckAqua=Hex(0x10B5F5), DuckNavy=Hex(0x17235E), DuckBrowInk=Hex(0x52202A);

        void BuildDuck()
        {
            Joint(root,"Webbed feet",V.zero,DuckFeet,sole:true);
            spine=Joint(root,"Track jacket",new V(0,.258f,0),DuckJacket);
            face=Joint(spine,"Duckling",new V(0,.803f,0),DuckHead);
            tail=Joint(spine,"Tail feathers",new V(0,.11f,.255f),DuckTail);
            flourish=Joint(face,"Quiff",new V(-.028f,.388f,-.036f),DuckCrest);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                upper[i]=Joint(spine,"Sleeve " + i,new V(.280f*s,.341f,-.005f),DuckSleeve);
                lower[i]=Joint(upper[i],"Wing " + i,new V(0,-.215f,0),g=>DuckWing(g,s));
                V center=new V(.220f*s,0,-.418f);
                eyes[i]=Joint(face,"Race eye " + i,center,g=>DuckEye(g,s,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>DuckEye(g,s,true));
                // The two free ear channels on the shared rig drive Quạc's brows.
                ears[i]=Joint(face,"Brow " + i,new V(.215f*s,.133f,-.416f),g=>DuckBrow(g,s));
                trails[i]=Joint(face,"Headband tail " + i,new V(.427f,.226f,.075f),g=>DuckRibbon(g,s));
            }
            grin=Joint(face,"Chirp",new V(0,-.014f,0),g=>DuckBeak(g,false));
            frown=Joint(face,"Ouch",new V(0,-.014f,0),g=>DuckBeak(g,true));
        }

        static void DuckFeet(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V ankle=new V(.179f*s,.15f,.016f);
                g.Blob(ankle,new V(.10f,.13f,.102f),DuckApricot,.006f,Soft,.83f,14);
                // A single web with three rounded lobes spreads from the narrow heel.
                var turn=Quaternion.Euler(0,-16*s,0);
                g.Grid(64,10,(u,v)=>{
                    float a=Tau*(u-.5f), b=(v-.5f)*Mathf.PI;
                    float forward=Mathf.Cos(a), side=Mathf.Sin(a);
                    float toes=1+.067f*Smooth(1.46f*forward)*Mathf.Cos(a*8);
                    float width=.165f+.047f*forward;
                    V dir=new V(side*Mathf.Cos(b),Mathf.Sin(b),-forward*Mathf.Cos(b));
                    V p=SuperPoint(dir,new V(width*toes,.069f,.223f*toes),.84f);
                    V n=SuperPoint(dir,new V(1/width,1/.069f,1/.223f),1.16f);
                    C c=C.Lerp(DuckApricot,Hex(0xFFAA2E),Smooth(.38f+dir.y*.68f));
                    return new Surface(ankle+turn*(p+new V(0,-.075f,-.119f)),turn*n,c);
                },.008f,Satin);
                g.Ring(ankle+V.up*.032f,V.right*.100f,V.forward*.100f,.024f,Cream,.003f,Soft,18,6);
                g.Ring(ankle+V.up*.054f,V.right*.105f,V.forward*.105f,.013f,DuckBlue,.002f,Soft,18,6);
            }
        }

        static void DuckJacket(FG g)
        {
            g.Blob(new V(0,.151f,.009f),new V(.329f,.245f,.295f),DuckGold,.008f,Soft,.9f,18);
            // Racing chevrons follow both halves of the fabric, including the back.
            V Seam(float a,float y)
            {
                float h=Mathf.Clamp((y-.261f)/.315f,-1,1);
                float r=Mathf.Sqrt(1-Mathf.Pow(Mathf.Abs(h),2/.82f));
                V p=SuperPoint(new V(Mathf.Sin(a)*r,0,-Mathf.Cos(a)*r),new V(.385f,1,.318f),.82f);
                return new V(p.x,y,p.z+.009f);
            }
            void Panel(float bottom,float top,float slopeA,float slopeB,C low,C high,int rows)
            {
                g.Grid(40,rows,(u,v)=>{
                    float a=Tau*u;
                    float y=Mathf.Lerp(bottom,top,v)+Mathf.Abs(Mathf.Sin(a))*Mathf.Lerp(slopeA,slopeB,v);
                    V p=Seam(a,y);
                    V n=SuperPoint(new V(p.x/.385f,(y-.261f)/.315f,(p.z-.009f)/.318f),
                        new V(1/.385f,1/.315f,1/.318f),2/.82f-1);
                    return new Surface(p,n,C.Lerp(low,high,v));
                },.009f,Soft);
            }
            Panel(-.054f,.157f,0,.156f,DuckNavy,DuckBlue,7);
            Panel(.157f,.188f,.156f,.156f,DuckAqua,Sky,1);
            Panel(.188f,.246f,.156f,.156f,Cream,White,2);
            Panel(.246f,.576f,.156f,0,DuckBlue,DuckAqua,8);
            g.Ring(new V(0,.045f,.009f),.318f*V.right,.259f*V.forward,.055f,DuckNavy,.006f,Soft,32);
            g.Ring(new V(0,.031f,.009f),.372f*V.right,.314f*V.forward,.012f,Cream,.001f,Soft,32,6);
            g.Ring(new V(0,.411f,.009f),.318f*V.right,.26f*V.forward,.066f,DuckNavy,.006f,Soft,32);
            g.Ring(new V(0,.401f,.009f),.383f*V.right,.325f*V.forward,.019f,Cream,.003f,Soft,32);
            // The slider sits on the same curved track as the zipper tape.
            V Zip(float t)
            {
                float y=.075f+.318f*t;
                V p=Seam(0,y);
                p.z=Mathf.Min(p.z,-.314f+.024f*Mathf.Sin(t*Mathf.PI));
                return p;
            }
            g.Pipe(Zip,t=>.023f,t=>DuckNavy,.003f,Soft,14,8);
            g.Pipe(t=>Zip(t)-.021f*V.forward,t=>.008f,t=>Sky,0,Satin,14,6);
            g.Blob(Zip(.875f)-.032f*V.forward,new V(.042f,.041f,.019f),DuckApricot,.004f,Enamel,.56f,12);
            g.Ring(Zip(.78f)-.062f*V.forward,V.right*.029f,V.up*.044f,.013f,Sun,.002f,Enamel,14,6);
            DuckBadge(g,new V(0,.288f,.331f),new V(4,180,0),.77f);
        }

        static void DuckSleeve(FG g)
        {
            g.Blob(new V(0,-.077f,0),new V(.152f,.153f,.152f),DuckBlue,.009f,Soft,.8f,20,
                default,(p,u)=>C.Lerp(DuckBlue,DuckAqua,Smooth(.5f+u.y)));
            g.Ring(new V(0,-.104f,0),V.right*.147f,V.forward*.147f,.021f,Cream,.002f,Soft,20,7);
            g.Blob(new V(0,-.193f,0),new V(.14f,.063f,.14f),DuckRed,.007f,Soft,.58f,18,
                default,(p,u)=>C.Lerp(DuckBerry,DuckRed,Smooth(.63f+u.y)));
            g.Ring(new V(0,-.193f,0),V.right*.147f,V.forward*.147f,.011f,Cream,.001f,Soft,20,6);
        }

        static void DuckWing(FG g,int s)
        {
            // Stagger the quills across two planes so the silhouette fans out at the wrist.
            g.Blob(new V(0,-.090f,0),new V(.121f,.117f,.084f),DuckGold,.008f,Soft,.82f,16);
            for(int i=-1;i<=1;i++)
            {
                float length=.155f+.016f*i;
                V center=new V(s*(.082f*i+.011f),-.15f+.015f*i,.018f*i);
                var rot=Quaternion.Euler(-7,0,s*(i*20-3));
                g.Grid(16,9,(u,v)=>{
                    float a=Tau*u, b=(v-.5f)*Mathf.PI;
                    float h=Mathf.Sin(b), taper=1+.31f*h;
                    V dir=new V(Mathf.Cos(a)*Mathf.Cos(b),h,Mathf.Sin(a)*Mathf.Cos(b));
                    V p=new V(dir.x*.082f*taper,h*length,dir.z*.067f*taper);
                    V n=new V(dir.x/.082f,(h*taper-.31f*(1-h*h))/length,dir.z/.067f);
                    C color=C.Lerp(DuckGold,DuckLemon,Smooth(.29f-.95f*h));
                    return new Surface(center+rot*p,rot*n,color);
                },.006f,Soft);
            }
            for(int j=-1;j<=1;j+=2)
                g.Blob(new V(s*j*.049f,-.115f,-.063f),new V(.064f,.083f,.046f),DuckLemon,
                    .003f,Soft,.94f,12,new V(-15,0,22*j*s));
        }

        static void DuckTail(FG g)
        {
            for(int i=-1;i<=1;i++)
                g.Blob(new V(.077f*i,.024f,.114f),new V(.08f,.082f,.192f),DuckGold,
                    .006f,Soft,.9f,16,new V(-28+10*Mathf.Abs(i),28*i,0),
                    (p,u)=>C.Lerp(DuckGold,DuckLemon,Smooth(.54f+u.z)));
        }

        static void DuckHead(FG g)
        {
            g.Blob(V.zero,new V(.505f,.436f,.45f),DuckLemon,.013f,Soft,.89f,44,default,
                (p,u)=>C.Lerp(Hex(0xFFAC19),DuckLemon,Smooth(.71f+.95f*u.y)));
            foreach(int s in new[]{-1,1})
            {
                // Short tufts emerging from the round cheek give a scalloped profile.
                g.Arc(new V(.4f*s,-.115f,.006f),new V(.493f*s,-.128f,.038f),
                    new V(.53f*s,-.072f,.064f),new V(.542f*s,-.041f,.086f),
                    .088f,.001f,Sun,.005f,Soft,10,10);
                V cheek=new V(.334f*s,-.141f,-.344f);
                V angle=new V(-15,-s*36,0);
                g.Blob(cheek,new V(.087f,.043f,.017f),Hex(0xFF8163),0,Soft,.91f,18,angle);
                for(int n=-1;n<=1;n+=2)
                    g.Blob(cheek+Quaternion.Euler(angle)*new V(.018f*n,0,-.017f),new V(.008f,.016f,.005f),
                        Hex(0xFFD49A),0,Flat,.88f,8,new V(-15,-s*36,-s*24));
            }

            V Stripe(float u,float v)
            {
                float a=Tau*u;
                float y=.178f+.137f*v-.011f*Mathf.Sin(a)+.014f*Mathf.Cos(a);
                float ring=Mathf.Sqrt(1-Mathf.Pow(y/.436f,2/.89f));
                V p=SuperPoint(new V(Mathf.Sin(a)*ring,0,-Mathf.Cos(a)*ring),
                    new V(.505f,1,.45f),.89f);
                return p*(1.047f+.016f*Mathf.Sin(Mathf.PI*v))+V.up*y;
            }
            g.Grid(52,8,(u,v)=>{
                V p=Stripe(u,v);
                return new Surface(p,new V(p.x,p.y*.88f,p.z),C.Lerp(DuckBerry,DuckRed,Smooth(v+.24f)));
            },.008f,Satin);
            foreach(float v in new[]{0f,1f})
                g.Pipe(t=>Stripe(t,v),t=>.016f,t=>DuckRed,.005f,Soft,48,7,true);
            g.Pipe(t=>Stripe(t,.16f),t=>.010f,t=>Cream,.001f,Soft,48,6,true);
            // Paired flashes bend around the left temple with the band.
            for(int i=0;i<2;i++)
                g.Grid(3,6,(u,v)=>{
                    V p=Stripe(-.142f+.025f*i+.016f*u+.024f*v,.29f+.65f*v);
                    V n=new V(p.x,p.y*.88f,p.z).normalized;
                    return new Surface(p+n*.005f,n,i==0?Sun:White);
                },0,Soft);
            g.Blob(new V(.434f,.221f,.066f),new V(.099f,.095f,.088f),DuckRed,.009f,
                Satin,.74f,18,new V(0,0,26));
            DuckBadge(g,new V(0,.265f,-.411f),new V(32,0,0),1);
        }

        // One continuous yellow bolt, proud of a dark enamel disc edged with ivory.
        static void DuckBadge(FG g,V center,V angle,float size)
        {
            var r=Quaternion.Euler(angle);
            V Point(float x,float y,float z)=>center+r*new V(x,y,z)*size;
            g.Blob(center,new V(.119f,.119f,.031f)*size,White,.006f,Satin,.96f,24,angle);
            g.Blob(Point(0,0,-.014f),new V(.101f,.101f,.032f)*size,DuckNavy,.002f,Satin,1,22,angle);
            V a=new V(.052f,.081f,0), b=new V(-.067f,-.01f,0);
            V c=new V(-.004f,-.01f,0), d=new V(-.05f,-.081f,0);
            V e=new V(.068f,.014f,0), f=new V(.007f,.014f,0);
            void Strike(V p,V q,V t,V w)
            {
                g.Grid(4,5,(u,v)=>{
                    V xy=V.Lerp(V.Lerp(p,q,u),V.Lerp(t,w,u),v);
                    float z=-.017f-.032f*Mathf.Sqrt(1-xy.sqrMagnitude/(.101f*.101f));
                    return new Surface(Point(xy.x,xy.y,z),r*(-V.forward),Sun);
                },0,Flat);
            }
            Strike(a,a,b,f);
            Strike(b,f,c,e);
            Strike(c,e,d,d);
        }

        static void DuckBrow(FG g,int s)
        {
            V P(float x,float y,float z)=>new V(s*x,y,z);
            g.Arc(P(-.098f,-.025f,-.028f),P(-.044f,-.032f,-.017f),
                P(.054f,.046f,.014f),P(.112f,.015f,.072f),.023f,.006f,DuckBrowInk,.002f,Soft,14);
            g.Blob(P(-.098f,-.025f,-.028f),V.one*.023f,DuckBrowInk,.002f,Soft,1,10);
        }

        static void DuckEye(FG g,int s,bool closed)
        {
            V angle=new V(0,-s*23,0);
            var rot=Quaternion.Euler(angle);
            V P(float x,float y,float z)=>rot*new V(x,y,z);
            if (closed)
            {
                g.Arc(P(-.092f,-.012f,-.026f),P(-.046f,.068f,-.048f),P(.049f,.068f,-.048f),
                    P(.092f,-.012f,-.026f),.021f,.016f,Ink,.001f,Flat);
                return;
            }
            g.Blob(V.zero,new V(.100f,.118f,.038f),Ink,.005f,Soft,.88f,24,angle);
            g.Blob(P(0,-.007f,-.012f),new V(.091f,.103f,.034f),Cream,.001f,Soft,.91f,20,angle);
            g.Blob(P(-s*.012f,.002f,-.026f),new V(.080f,.103f,.031f),DuckBlue,.002f,Satin,.91f,20,angle,
                (p,u)=>C.Lerp(Hex(0x25F7F4),DuckNavy,Smooth(.76f+u.y*.96f)));
            g.Blob(P(-s*.013f,.015f,-.044f),new V(.063f,.078f,.021f),Ink,0,Soft,.9f,18,angle);
            g.Blob(P(-.031f,.047f,-.055f),new V(.032f,.035f,.015f),White,0,Flat,.92f,14,angle);
            g.Blob(P(.024f,-.029f,-.061f),new V(.015f,.015f,.012f),White,0,Flat,1,10,angle);
        }

        static void DuckBeak(FG g,bool sad)
        {
            void Curve(V center,V size,C color,float bend,float gloss,float outline)
            {
                g.Grid(24,11,(u,v)=>{
                    float a=Tau*u,b=(v-.5f)*Mathf.PI;
                    V unit=new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
                    V p=SuperPoint(unit,size,.83f);
                    V n=SuperPoint(unit,new V(1/size.x,1/size.y,1/size.z),1.17f);
                    n.x-=n.y*2f*bend*p.x/(size.x*size.x);
                    p.y+=bend*p.x*p.x/(size.x*size.x);
                    return new Surface(center+p,n,color);
                },outline,gloss);
            }
            float open=sad?.012f:.072f;
            Curve(new V(0,-.164f-open,-.455f),new V(.178f,.04f,.134f),DuckApricot,
                sad?-.02f:.072f,Satin,.006f);
            Curve(new V(0,-.154f-open*.46f,-.46f),new V(.18f,.04f+open*.46f,.134f),Hex(0x681633),
                sad?-.02f:.058f,Soft,.004f);
            if (!sad)
                Curve(new V(0,-.214f,-.562f),new V(.099f,.024f,.038f),Pink,.018f,Soft,.001f);
            Curve(new V(0,-.133f,-.449f),new V(.205f,.052f,.178f),Orange,
                sad?-.021f:.028f,Satin,.007f);
            foreach(int s in new[]{-1,1})
            {
                g.Blob(new V(.169f*s,sad?-.152f:-.118f,-.421f),new V(.051f,.027f,.051f),Orange,
                    .004f,Satin,.91f,14,new V(0,-s*21,s*17));
                g.Blob(new V(.063f*s,-.09f,-.552f),new V(.015f,.008f,.021f),DuckBrowInk,
                    .001f,Soft,.88f,12,new V(23,-s*19,0));
            }
        }

        static void DuckCrest(FG g)
        {
            g.Arc(new V(-.102f,-.044f,.004f),new V(-.177f,.068f,-.031f),new V(-.186f,.128f,.012f),
                new V(-.327f,.112f,.128f),.11f,.002f,DuckGold,.006f,Soft,14,12);
            g.Arc(new V(.111f,-.048f,.018f),new V(.157f,.057f,.004f),new V(.138f,.133f,.032f),
                new V(.048f,.175f,.166f),.105f,.002f,Sun,.005f,Soft,14,12);
            g.Arc(new V(.009f,-.046f,-.055f),new V(.022f,.145f,-.070f),new V(-.104f,.238f,-.066f),
                new V(-.266f,.239f,.117f),.146f,.003f,DuckLemon,.006f,Soft,18,16);
        }

        static void DuckRibbon(FG g,int s)
        {
            V Path(float v)=>Bezier(new V(0,0,.012f),new V(.167f,.146f*s,.122f),
                new V(.273f,.035f*s,.202f),new V(s==1?.394f:.339f,.121f*s,.139f),v);
            // A flattened, twisted cloth tube. Pull the centre of the hem back into a V.
            V Width(float v)=>Quaternion.Euler(5f+14f*v,-17f,14f*s*v)*V.up;
            V Hem(float a,float v,out V n)
            {
                float h=Mathf.Sin(a), d=Mathf.Cos(a);
                float t=v-.136f*Smooth((v-.72f)/.28f)*(1-Mathf.Abs(h));
                V width=Width(t), depth=V.Cross(V.right,width).normalized;
                float w=.033f+.041f*Mathf.Sin(Mathf.PI*.72f*t);
                n=width*h+depth*3.5f*d;
                return Path(t)+width*(h*w)+depth*(d*.02f);
            }
            g.Grid(16,16,(u,v)=>{
                V p=Hem(Tau*u,v,out V n);
                return new Surface(p,n,C.Lerp(DuckBerry,DuckRed,.58f+.35f*s*v));
            },.005f,Satin);
            g.Grid(8,1,(u,v)=>{
                V p=Hem(Mathf.PI*(u-.5f),1,out _);
                V q=Hem(Mathf.PI*(1.5f-u),1,out _);
                return new Surface(V.Lerp(p,q,v),V.right,DuckBerry);
            },0,Soft);
            foreach(float a in new[]{-.61f,Mathf.PI+.61f})
                g.Pipe(t=>Hem(a,.98f*t,out _),t=>.008f,t=>Cream,.001f,Soft,14,6);
        }

        void PoseDuckWing(int i,float sign,float lean,float wave,float jab,float tilt,
            float recoil,float celebrate,float tired,float motion)
        {
            float flap=Mathf.Sin(clock*5.2f+i)*motion;
            float sprint=Mathf.Sin(elapsed*22f+i*1.7f)*wave;
            float cheer=Mathf.Max(celebrate,i==1?wave:.65f*wave);
            float outward=48+5*flap+7*tilt+57*cheer-20*tired+12*sprint+20*recoil;
            float stretch=22+lean*25+8*flap+39*jab*(i==0?1:-.5f);
            upper[i].localRotation=Quaternion.Euler(stretch,sign*(4f+21f*cheer),sign*outward);
            lower[i].localRotation=Quaternion.Euler(21f-8f*lean-35f*cheer,sign*(8+19*jab),
                sign*(-2+28*cheer+6*flap-9*recoil));
            trails[i].localRotation=Quaternion.Euler(4f*flap,11f*tilt+17f*jab,
                6f*flap+10f*tilt+17f*cheer-20*recoil);
            float worry=Mathf.Max(tired,recoil);
            if(defending) worry=reducedMotion?(defense.wince?1f:0f):Mathf.Max(defense.brace,defense.slump);
            ears[i].localRotation=Quaternion.Euler(0,0,sign*(6*jab-14*cheer-26*worry+1.7f*flap));
        }
    }
}

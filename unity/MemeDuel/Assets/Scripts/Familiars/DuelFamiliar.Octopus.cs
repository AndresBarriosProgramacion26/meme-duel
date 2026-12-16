using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Mực. Two arms reach up to play, the remaining six form a skirt on the dock.
        static readonly C OctoCoral=Hex(0xFF483D), OctoPeach=Hex(0xFF9461), OctoRose=Hex(0xD91F54),
            OctoGold=Hex(0xFFB72F), OctoFoam=Hex(0x90FFE0), OctoReef=Hex(0x0ADDAC),
            OctoTeal=Hex(0x007E89), OctoDepth=Hex(0x163660), OctoBlue=Hex(0x167AC3);
        static readonly V OctoRadius=new V(.573f,.521f,.508f);
        const float OctoPower=.91f;

        static readonly V MantleCenter=new V(0,.050f,.018f), MantleRadius=new V(.404f,.290f,.355f);
        const float MantlePower=.92f;

        void BuildOctopus()
        {
            spine=Joint(root,"Mantle",new V(0,.304f,0),g=>{
                g.Blob(MantleCenter,MantleRadius,OctoCoral,.010f,Soft,MantlePower,26,
                    default,(p,u)=>C.Lerp(Cream,OctoCoral,Smooth(.62f+u.y*3.4f)));
                OctoPendant(g);
            });
            face=Joint(spine,"Reef explorer",new V(0,.608f,.012f),OctoHead);
            ears[0]=Joint(face,"Lagoon goggles",V.zero,OctoGoggles);
            ears[1]=Joint(ears[0],"Snorkel",new V(.534f,.150f,-.108f),OctoSnorkel);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                V center=OctoSkin(s*.235f,-.012f,.002f);
                eyes[i]=Joint(face,"Tide pool " + i,center,g=>OctoEye(g,s,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>OctoEye(g,s,true));
                upper[i]=Joint(spine,"Wave " + i,new V(.232f*s,.125f,-.133f),g=>OctoArm(g,s,0));
                lower[i]=Joint(root,"Front curl " + i,new V(.066f*s,.272f,-.131f),g=>OctoArm(g,s,1));
                trails[i]=Joint(root,"Side curl " + i,new V(.152f*s,.272f,.021f),g=>OctoArm(g,s,2));
                trails[i+2]=Joint(root,"Rear curl " + i,new V(.065f*s,.272f,.147f),g=>OctoArm(g,s,3));
            }
            grin=Joint(face,"Happy expressions",V.zero);
            flourish=Joint(grin,"Laugh",V.zero,g=>OctoMouth(g,false));
            trails[4]=Joint(grin,"Whistle",OctoSkin(0,-.214f,.014f),OctoWhistle);
            frown=Joint(face,"Pout",V.zero,g=>OctoMouth(g,true));
        }

        static V OctoSkin(float x,float y,float depth)
        {
            float e=2f/OctoPower;
            float z=1f-Mathf.Pow(Mathf.Abs(x/OctoRadius.x),e)-Mathf.Pow(Mathf.Abs(y/OctoRadius.y),e);
            return new V(x,y,-OctoRadius.z*Mathf.Pow(Mathf.Max(0,z),1f/e)-depth);
        }

        static void OctoHead(FG g)
        {
            // Both halves meet on a latitude that rises under the smile. Shared
            // boundary points keep the chin clean when the mascot turns side-on.
            void Dome(bool bib)
            {
                g.Grid(48,bib?8:18,(u,v)=>{
                    float a=Tau*u;
                    float limit=.119f+.366f*(1-Mathf.Exp(-2.15f*(1-Mathf.Cos(a))));
                    float pole=.5f*Mathf.PI;
                    float seam=Mathf.Acos(Mathf.Pow(limit/OctoRadius.y,1f/OctoPower))-pole;
                    float b=bib?Mathf.Lerp(-pole,seam,v):Mathf.Lerp(seam,pole,v);
                    V d=new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
                    V p=SuperPoint(d,OctoRadius,OctoPower);
                    V n=SuperPoint(d,new V(1/OctoRadius.x,1/OctoRadius.y,1/OctoRadius.z),2-OctoPower);
                    C color=bib?C.Lerp(OctoPeach,Cream,Smooth(v*1.7f)):
                        C.Lerp(OctoRose,OctoCoral,Smooth(.72f+d.y*.98f));
                    return new Surface(p,n,color);
                },.013f,bib?Soft:Satin);
            }
            Dome(false);
            Dome(true);
            void Freckle(float a,float b,float size,C color)
            {
                V d=new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
                V p=SuperPoint(d,OctoRadius,OctoPower);
                g.Blob(p,new V(size,size*.83f,.011f),color,0,Soft,1f,10,
                    new V(b*Mathf.Rad2Deg,-a*Mathf.Rad2Deg,0));
            }
            Freckle(-2.16f,.73f,.067f,OctoPeach);
            Freckle(-2.44f,.95f,.038f,OctoGold);
            Freckle(-2.61f,.70f,.028f,OctoPeach);
            Freckle(2.57f,.77f,.047f,OctoPeach);
            Freckle(2.31f,.65f,.026f,OctoGold);
            foreach(int s in new[]{-1,1})
            {
                V angles=new V(-16,-s*36,s*9);
                V cheek=OctoSkin(.358f*s,-.151f,.006f);
                g.Blob(cheek,new V(.097f,.049f,.020f),Hex(0xFF9587),0,Soft,.88f,16,angles);
                for(int i=-1;i<=1;i++)
                {
                    V p=cheek+Quaternion.Euler(angles)*new V(.029f*i,.002f,-.021f);
                    g.Blob(p,new V(.008f,.016f,.005f),Cream,0,Flat,.94f,8,new V(-16,-36*s,-18*s));
                }
                // Small crescent brows sit between the eyes and the mask.
                g.Arc(OctoSkin(s*.134f,.117f,.009f),OctoSkin(s*.162f,.161f,.011f),
                    OctoSkin(s*.229f,.162f,.009f),OctoSkin(s*.263f,.129f,.008f),
                    .013f,.005f,Ink,0,Flat,12,6);
                g.Blob(OctoSkin(s*.134f,.117f,.009f),V.one*.013f,Ink,0,Flat,1f,8);

                // A constellation of warm spots wraps around both temples to the back.
                for(int j=0;j<6;j++)
                {
                    float a=1.17f+.308f*j;
                    float b=(j%2==0?-.124f:-.299f)+.08f*Mathf.Sin(j*1.47f);
                    float size=(j==2||j==5)?.055f:j%2==0?.035f:.023f;
                    Freckle(s*a,b,size,j%2==0?OctoPeach:OctoGold);
                }
            }
        }

        static void OctoEye(FG g,int s,bool closed)
        {
            V angles=new V(-2,-21*s,0);
            V P(float x,float y,float z)=>Quaternion.Euler(angles)*new V(x,y,z);
            if(closed)
            {
                g.Arc(P(-.104f,0,-.011f),P(-.049f,.066f,-.028f),P(.055f,.069f,-.028f),
                    P(.104f,0,-.011f),.018f,.014f,Ink,0,Flat,16,7);
                return;
            }
            g.Blob(V.zero,new V(.112f,.124f,.050f),Ink,.003f,Soft,.92f,22,angles);
            g.Blob(P(0,-.006f,-.013f),new V(.101f,.110f,.046f),White,0,Flat,.94f,18,angles);
            g.Blob(P(-s*.010f,.004f,-.025f),new V(.090f,.104f,.044f),Ink,0,Soft,.92f,20,angles,
                (p,u)=>C.Lerp(Hex(0x32DCDD),Ink,Smooth(.94f+.98f*u.y)));
            g.Blob(P(-s*.009f,.009f,-.055f),new V(.065f,.079f,.025f),Ink,0,Soft,.95f,16,angles);
            g.Blob(P(-.034f,.046f,-.070f),new V(.034f,.034f,.015f),White,0,Flat,1f,14,angles);
            g.Blob(P(.035f,-.032f,-.066f),new V(.014f,.014f,.011f),White,0,Flat,1f,10,angles);
        }

        static void OctoMouth(FG g,bool sad)
        {
            if(sad)
            {
                g.Arc(OctoSkin(-.104f,-.226f,.012f),OctoSkin(-.051f,-.138f,.040f),
                    OctoSkin(.051f,-.138f,.040f),OctoSkin(.104f,-.226f,.012f),.015f,.015f,Ink,0,Flat,15);
                return;
            }
            float Jaw(float x)=>-.169f-.140f*Mathf.Pow(Mathf.Max(0,1-x*x/(.129f*.129f)),.87f);
            g.Grid(28,9,(u,v)=>{
                float x=.129f*(2*u-1);
                float y=Mathf.Lerp(Jaw(x),-.169f-.030f*Mathf.Sin(Mathf.PI*u),v);
                return new Surface(OctoSkin(x,y,.013f),V.back,Ink);
            },0,Flat);
            g.Grid(22,6,(u,v)=>{
                float x=.083f*(2*u-1);
                float y=Mathf.Lerp(Jaw(x)+.015f,-.232f+.021f*Mathf.Sin(Mathf.PI*u),v);
                return new Surface(OctoSkin(x,y,.020f),V.back,C.Lerp(Pink,Hex(0xFF978E),v));
            },0,Flat);
            foreach(int s in new[]{-1,1})
                g.Blob(OctoSkin(s*.125f,-.174f,.011f),new V(.014f,.016f,.012f),Ink,0,Flat,1f,10);
        }

        static void OctoWhistle(FG g)
        {
            V down=new V(-21,0,0);
            V dir=Quaternion.Euler(down)*V.back;
            g.Blob(V.zero,new V(.079f,.071f,.056f),OctoPeach,.005f,Satin,.96f,18,down);
            g.Blob(dir*.050f,new V(.049f,.042f,.015f),Ink,0,Flat,.95f,14,down);
        }

        static void OctoPendant(FG g)
        {
            // A short cord carries a little scallop shell under the chin.
            g.Ring(new V(0,.112f,.012f),V.right*.404f,V.forward*.367f,.022f,OctoTeal,.004f,Satin,32,7);
            g.Ring(new V(0,.121f,.012f),V.right*.412f,V.forward*.377f,.012f,OctoFoam,.001f,Soft,32,6);
            V c=new V(0,.066f,-.379f);
            g.Blob(c,new V(.092f,.075f,.031f),OctoGold,.007f,Satin,.9f,18);
            for(int j=-2;j<=2;j++)
            {
                V r=new V(0,0,-j*22);
                V p=c+new V(j*.025f,.010f-.012f*Mathf.Abs(j),-.024f);
                g.Blob(p,new V(.022f,.060f,.016f),j%2==0?Sun:Orange,0,Satin,.88f,10,r);
            }
            g.Blob(c+new V(0,-.039f,-.033f),V.one*.023f,White,.002f,Glass,1f,10);
        }

        static void OctoGoggles(FG g)
        {
            // A continuous swimming strap hugs the head, including at the rear clasp.
            V Strap(float t,float v)
            {
                float a=Tau*t;
                float y=.198f+.086f*Mathf.Cos(a)+.060f*(v*2-1);
                float h=Mathf.Sqrt(1-Mathf.Pow(y/OctoRadius.y,2/OctoPower));
                V p=SuperPoint(new V(h*Mathf.Sin(a),0,-h*Mathf.Cos(a)),OctoRadius,OctoPower);
                return p*1.024f+V.up*y;
            }
            g.Grid(40,4,(t,v)=>{
                V p=Strap(t,v);
                return new Surface(p,p,C.Lerp(OctoTeal,OctoReef,v));
            },.005f,Satin);
            foreach(float h in new[]{0f,1f})
                g.Pipe(t=>Strap(t,h),t=>.014f,t=>OctoDepth,.004f,Satin,40,6,true);
            g.Pipe(t=>Strap(t,.68f),t=>.008f,t=>OctoFoam,0,Soft,40,5,true);
            g.Blob(new V(0,.113f,.515f),new V(.117f,.087f,.028f),OctoDepth,.006f,Satin,
                .54f,16,new V(-10,0,0));
            g.Blob(new V(0,.114f,.533f),new V(.093f,.066f,.024f),OctoGold,.003f,Enamel,
                .54f,16,new V(-10,0,0));
            for(int i=-1;i<=1;i++)
                g.Blob(new V(.044f*i,.118f,.558f),new V(.009f,.039f,.005f),OctoDepth,0,Soft,
                    .64f,8,new V(-10,0,0));

            g.Blob(new V(0,.325f,-.430f),new V(.103f,.047f,.062f),OctoReef,.008f,Satin,.7f,16,
                new V(32,0,0));
            foreach(int s in new[]{-1,1})
            {
                V c=new V(s*.199f,.331f,-.382f);
                V tilt=new V(33,-s*20,-s*4);
                var r=Quaternion.Euler(tilt);
                V P(float x,float y,float z)=>c+r*new V(x,y,z);
                g.Blob(P(0,0,.016f),new V(.204f,.141f,.087f),OctoDepth,.009f,Satin,.69f,20,tilt);
                g.Blob(P(0,0,-.019f),new V(.198f,.134f,.071f),OctoReef,.004f,Enamel,.65f,20,tilt);
                g.Blob(P(0,0,-.048f),new V(.175f,.116f,.052f),OctoFoam,.002f,Enamel,.66f,20,tilt);
                g.Blob(P(0,0,-.065f),new V(.155f,.098f,.044f),OctoDepth,.003f,Soft,.68f,20,tilt);
                g.Blob(P(0,0,-.077f),new V(.142f,.086f,.039f),OctoBlue,0,Glass,.72f,20,tilt,
                    (p,u)=>C.Lerp(Sky,OctoDepth,Smooth(.58f+u.y*.76f)));
                // Reflected whitecaps are cut to the lens, with a smaller second streak.
                for(int j=0;j<2;j++)
                {
                    float dx=.074f*j-.087f;
                    g.Grid(4,8,(u,v)=>{
                        float x=dx+.058f*v+(u-.5f)*(j==0?.032f:.013f);
                        float y=-.043f+.106f*v;
                        float k=2f/.72f;
                        float d=1-Mathf.Pow(Mathf.Abs(x/.142f),k)-Mathf.Pow(Mathf.Abs(y/.086f),k);
                        V p=P(x,y,-.080f-.039f*Mathf.Pow(Mathf.Max(.001f,d),1/k));
                        return new Surface(p,r*V.back,j==0?White:Sky);
                    },0,Flat);
                }
                g.Blob(new V(.465f*s,.233f,-.218f),new V(.120f,.075f,.065f),OctoTeal,.006f,
                    Satin,.64f,16,new V(23,-s*53,-s*8));
                g.Blob(new V(.485f*s,.243f,-.243f),new V(.075f,.049f,.046f),OctoGold,.003f,
                    Enamel,.68f,16,new V(23,-s*53,-s*8));
            }
            OctoStarfish(g);
        }

        static void OctoStarfish(FG g)
        {
            V c=new V(-.450f,.249f,-.342f);
            var rot=Quaternion.Euler(13,31,18);
            // A puffed, five-lobed sea star with a pearl at the centre.
            g.Grid(50,10,(u,v)=>{
                float a=Tau*u, b=(v-.5f)*Mathf.PI;
                float crest=.5f+.5f*Mathf.Cos(5*a);
                float radius=.070f+.082f*crest*crest;
                V dir=new V(Mathf.Sin(a),Mathf.Cos(a),0);
                V p=dir*(radius*Mathf.Cos(b))-V.forward*(.041f*Mathf.Sin(b));
                V side=new V(Mathf.Cos(a),-Mathf.Sin(a),0);
                V outward=dir+side*(.41f*crest*Mathf.Sin(5*a)/radius);
                V n=outward*(.041f*Mathf.Cos(b))-V.forward*(radius*Mathf.Sin(b));
                return new Surface(c+rot*p,rot*n,C.Lerp(Orange,Sun,Smooth(v)));
            },.005f,Satin);
            for(int k=0;k<5;k++)
            {
                float a=k*Tau/5;
                V p=new V(.082f*Mathf.Sin(a),.082f*Mathf.Cos(a),-.032f);
                g.Blob(c+rot*p,V.one*.012f,Cream,0,Enamel,1f,8);
            }
            g.Blob(c+rot*new V(0,0,-.038f),V.one*.032f,White,.002f,Glass,1f,14);
        }

        static void OctoSnorkel(FG g)
        {
            g.Arc(new V(-.122f,-.285f,-.064f),new V(.030f,-.296f,-.063f),
                new V(.002f,-.119f,-.031f),V.zero,.037f,.047f,OctoDepth,.006f,Satin,15,10);
            g.Blob(V.zero,new V(.074f,.084f,.073f),OctoTeal,.006f,Satin,.72f,18);
            g.Blob(new V(.025f,.001f,-.061f),new V(.039f,.039f,.022f),OctoGold,.003f,Enamel,1f,12);
            V Tube(float t)=>Bezier(V.zero,new V(.036f,.255f,.034f),
                new V(.022f,.452f,.046f),new V(.153f,.496f,-.024f),t);
            g.Pipe(Tube,t=>.049f,t=>t<.19f?OctoTeal:t<.27f?OctoFoam:OctoReef,.008f,Enamel,24,12);
            V tip=Tube(1);
            V axis=(tip-Tube(.985f)).normalized;
            V angle=Quaternion.FromToRotation(V.forward,axis).eulerAngles;
            g.Blob(tip-axis*.028f,new V(.061f,.061f,.022f),Cream,.003f,Soft,.70f,14,angle);
            g.Blob(tip+axis*.017f,new V(.070f,.070f,.035f),OctoGold,.005f,Enamel,.66f,16,angle);
            g.Blob(tip+axis*.050f,new V(.045f,.045f,.008f),Ink,0,Soft,.8f,14,angle);
        }

        // Sweep a tapered tube over two tangent-matched curves. One radial frame
        // drives the cream stripe and cups so each follows its arm through the curl.
        static void OctoArm(FG g,int s,int pair)
        {
            bool wave=pair==0;
            V P(float x,float y,float z)=>new V(s*x,y,z);
            V joint=wave?P(.426f,-.004f,-.128f):P(.241f,-.144f,-.039f);
            V tangent=wave?P(.112f,.143f,-.023f):P(.136f,.003f,.037f);
            V endpoint=wave?P(.402f,.262f,-.096f):P(pair==2?.390f:.423f,pair==3?.052f:.011f,.089f);
            V Curve(float t)
            {
                if(t<.5f)
                    return Bezier(V.zero,wave?P(.114f,-.100f,-.061f):P(.067f,-.143f,-.007f),
                        joint-tangent,joint,2*t);
                return Bezier(joint,joint+tangent,
                    wave?P(.514f,.319f,-.069f):P(.474f,-.109f,.072f),endpoint,2*t-1);
            }
            float Width(float t)=>.149f-.091f*t+.005f*Mathf.Sin(Mathf.PI*t);
            void Frame(float t,out V along,out V under,out V across)
            {
                along=(Curve(Mathf.Min(1,t+.002f))-Curve(Mathf.Max(0,t-.002f))).normalized;
                V outside=V.Cross(along,V.forward*s).normalized;
                V side=V.Cross(outside,along)*s;
                under=wave?(.44f*outside-.90f*side).normalized:outside;
                across=V.Cross(along,under);
            }

            int segments=wave?26:20;
            g.Grid(16,segments+4,(u,v)=>{
                float step=v*(segments+4);
                float t=Mathf.Min(1f,step/segments);
                Frame(t,out V dir,out V under,out V across);
                float a=Tau*u, cap=Mathf.Max(0,step-segments)*Mathf.PI/8;
                V n=(under*Mathf.Cos(a)+across*Mathf.Sin(a))*Mathf.Cos(cap)+dir*Mathf.Sin(cap);
                C top=C.Lerp(OctoRose,OctoCoral,Smooth(.10f+1.8f*t));
                top=C.Lerp(top,OctoPeach,Smooth((t-.72f)/.34f)*.67f);
                float stripe=Smooth((Mathf.Cos(a)*Mathf.Cos(cap)-.49f)*4.6f);
                return new Surface(Curve(t)+Width(t)*n,n,C.Lerp(top,Cream,stripe));
            },.008f,Satin);

            int cups=wave?5:3;
            for(int j=0;j<cups;j++)
            {
                float t=wave?.404f+j*.127f:.665f+j*.134f;
                Frame(t,out V dir,out V under,out V across);
                float size=wave?.047f-.0046f*j:.030f-.003f*j;
                V c=Curve(t)+under*Width(t);
                // Rolled lip and a recessed coral well share a single small mesh.
                g.Grid(12,5,(u,v)=>{
                    int k=Mathf.RoundToInt(5*v);
                    float radius=k==0?.95f:k==1?1:k==2?.84f:k==3?.52f:k==4?.42f:0;
                    float rise=k==0?-.37f:k==1?.24f:k==2?.47f:k==3?.47f:k==4?.13f:.08f;
                    V d=dir*Mathf.Sin(Tau*u)+across*Mathf.Cos(Tau*u);
                    V n=k==0?d:k==1?d+under:k==4?under-d:under;
                    V p=c+size*(d*radius+under*rise);
                    return new Surface(p,n,k<=1?OctoPeach:k<=3?White:OctoRose);
                },0,Enamel);
            }
        }

        // Front, side and back curls share the same underside up to the
        // last bend. Roll around that contact point, keeping the tip free.
        static void PlantCurl(Transform curl,int side,float yaw,float roll)
        {
            float rad=roll*Mathf.Deg2Rad;
            var pos=curl.localPosition;
            pos.y=.262f*Mathf.Cos(rad)-.124f*Mathf.Sin(rad);
            curl.localPosition=pos;
            curl.localRotation=Quaternion.Euler(0,side*yaw,side*roll);
        }

        void PoseOctopus()
        {
            float m=reducedMotion?0:1;
            float lean=Mathf.Clamp01((lookElevation-22)/45f);
            bool win=reaction==Reaction.Win;
            bool greet=win||reaction==Reaction.Tap||reaction==Reaction.Heal||
                reaction==Reaction.Summon||reaction==Reaction.Extra;
            float joy=greet?Pulse(elapsed,.27f,1.15f)*m:0;
            float cheer=win?Smooth(elapsed/.29f)*m:0;
            float attack=reaction==Reaction.Attack?Pulse(elapsed,.19f,.48f)*m:0;
            float trap=reaction==Reaction.Trap?Pulse(elapsed,.11f,.46f)*m:0;
            float recoil=(reaction==Reaction.Damage||reaction==Reaction.Lose)?Pulse(elapsed,.13f,.57f)*m:0;
            float sink=(reaction==Reaction.Lose?Smooth(elapsed/.25f):defending?defense.slump:0)*m;
            float impact=defending?defense.impact*m:0;
            float kick=defending?defense.sway*m:0;
            float swell=Mathf.Sin(clock*2.35f)*m;
            bool whistle=(reaction==Reaction.Attack||reaction==Reaction.Trap)&&elapsed<.38f;
            Show(trails[4],whistle);
            Show(flourish,!whistle);
            trails[4].localScale=V.one*(1+.17f*(attack+trap));
            ears[0].localRotation=Quaternion.Euler(1.3f*swell+3*joy-4*impact,0,
                2f*trap+2f*attack-4*kick*defense.push);
            ears[1].localRotation=Quaternion.Euler(3*swell-11*recoil-8*kick,0,
                3*swell-9*joy+12*attack+14*impact);

            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                float ripple=Mathf.Sin(3.5f*clock+2.3f*i)*m;
                float hello=Mathf.Max(cheer,joy*(i==1?1:.53f));
                float swing=hello*Mathf.Sin(18*elapsed+1.5f*i);
                float jab=i==0?attack:0;
                float lag=.029f*(1+s*defense.push);
                float guard=defending?Smooth((defense.time+.409f-lag)/.228f)*
                    (1-Smooth((defense.time-.044f-lag)/.267f))*m:0;
                Quaternion play=Quaternion.Euler(-17*lean+5*ripple-12*jab,
                    s*(7+6*ripple+38*jab+16*trap),
                    s*(4+6*ripple+17*hello+11*swing+12*jab-15*sink+10*recoil));
                Quaternion shield=Quaternion.Euler(-14,62*s,s*(15+10*lean-5*impact));
                upper[i].localRotation=Quaternion.Slerp(play,shield,guard);
                upper[i].localScale=V.one*(1+.23f*jab+guard*(.28f+.08f*lean));

                // The planted curls ripple in sequence while keeping the body grounded.
                float flick=Mathf.Sin(2.7f*clock+1.4f*i)*m;
                float spread=7*joy+4*cheer-5*attack+5*kick;
                PlantCurl(lower[i],s,68+4*flick-spread,1+2*flick+6*joy);
                PlantCurl(trails[i],s,-4+6*ripple+2*trap,1+2*ripple+4*recoil);
                PlantCurl(trails[i+2],s,-65-4*flick+spread,2-2*flick+5*attack);
            }
        }
    }
}

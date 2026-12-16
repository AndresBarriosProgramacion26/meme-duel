using System;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        static readonly C TurboGinger = Hex(0xFF9027), TurboRust = Hex(0xDB4C18),
            TurboLime = Hex(0xB9FF2C), TurboPunch = Hex(0xFF227F),
            TurboSuit = Hex(0x202047), TurboVelvet = Hex(0x281326);

        void BuildTurbo()
        {
            Joint(root,"High tops",V.zero,TurboShoes,sole:true);
            spine=Joint(root,"Racing jacket",new V(0,.304f,0),TurboJacket);
            face=Joint(spine,"Shiba",new V(0,.765f,-.021f),TurboHead);
            flourish=Joint(spine,"Gamepad",V.zero,TurboGamepad);
            tail=Joint(spine,"Curled tail",new V(-.169f,.037f,.148f),TurboCurl);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                V center=TurboEyeCenter(s);
                ears[i]=Joint(face,"Ear "+i,new V(.299f*s,.131f,.024f),g=>TurboEar(g,s));
                eyes[i]=Joint(face,"Eye "+i,center,g=>TurboEye(g,center,s,false));
                eyelids[i]=Joint(face,"Wink "+i,center,g=>TurboEye(g,center,s,true));
                upper[i]=Joint(spine,"Sleeve "+i,new V(.251f*s,.279f,-.013f),g=>TurboArm(g,s));
                lower[i]=Joint(spine,"Paw "+i,V.zero,g=>TurboPaw(g,s));
            }
            grin=Joint(face,"Panting",V.zero,g=>TurboMouth(g,false));
            frown=Joint(face,"Whimper",V.zero,g=>TurboMouth(g,true));
        }

        // Rounded cranium, wide jowls and a projecting snout share one surface.
        // Its inverse lets the eyes, markings and smile follow it even in profile.
        static float TurboDepth(float x,float y,float c,float r)
        {
            float muzzle=.132f*Bell(x,0,.181f)*Bell(y,-.112f,.147f);
            float jowls=.042f*Bell(Mathf.Abs(x),.322f,.132f)*Bell(y,-.127f,.136f);
            float front=Mathf.Max(0,c);
            return -.428f*r*c-(muzzle+jowls)*front*front;
        }

        static V TurboFur(float x,float y,float depth)
        {
            float h=y/.426f;
            float r=Mathf.Pow(Mathf.Max(0,1-h*h),.436f);
            float u=x/(.559f*(1-.084f*h)*r);
            return new V(x,y,TurboDepth(x,y,Mathf.Sqrt(Mathf.Max(0,1-u*u)),r)-depth);
        }

        static void TurboStrip(FG g,Func<float,float> xAt,Func<float,float> high,Func<float,float> low,
            C color,float depth,V origin=default,int cols=18,int rows=4,Func<float,float,C> tint=null)
        {
            g.Grid(cols,rows,(t,v)=>{
                V p=TurboFur(xAt(t),Mathf.Lerp(low(t),high(t),v),depth);
                return new Surface(p-origin,new V(p.x,p.y*1.5f,p.z*1.5f),tint==null?color:tint(t,v));
            },0,Flat);
        }

        static void TurboSpot(FG g,float x,float y,float rx,float ry,C color,float depth,
            V origin=default,int sides=12,float slope=0)
        {
            g.Grid(sides,2,(u,t)=>{
                float dx=rx*t*Mathf.Cos(Tau*u);
                V p=TurboFur(x+dx,y+ry*t*Mathf.Sin(Tau*u)+slope*dx,depth);
                return new Surface(p-origin,V.back,color);
            },0,Flat);
        }

        static void TurboHead(FG g)
        {
            V Skull(float a,float b)
            {
                float h=Mathf.Sin(b), y=.426f*h;
                float r=Mathf.Pow(Mathf.Max(0,1-h*h),.436f);
                float x=.559f*(1-.084f*h)*r*Mathf.Sin(a);
                return new V(x,y,TurboDepth(x,y,Mathf.Cos(a),r));
            }
            // Put a shared latitude along the orange/cream boundary, keeping
            // the two cheek scallops crisp without a floating decal.
            void Coat(bool cream)
            {
                g.Grid(56,cream?12:16,(u,v)=>{
                    float a=Tau*u, w=Mathf.Abs(Mathf.Sin(a)), c=Mathf.Cos(a);
                    float edge=-.104f+.127f*Bell(w,0,.202f)*Smooth(c)+.063f*Bell(w,.795f,.205f)
                        -.148f*Smooth((.24f-c)/.92f);
                    float seam=Mathf.Asin(edge/.426f);
                    float b=cream?Mathf.Lerp(-Tau*.25f,seam,v):Mathf.Lerp(seam,Tau*.25f,v);
                    V p=Skull(a,b);
                    const float delta=.002f;
                    V n=Mathf.Abs(b)>1.567f?V.up*Mathf.Sign(b):V.Cross(
                        (Skull(a,b+delta)-Skull(a,b-delta))/(2*delta),
                        (Skull(a+delta,b)-Skull(a-delta,b))/(2*delta));
                    C coat=cream?C.Lerp(Cream,White,.56f*Smooth(c)):
                        C.Lerp(TurboRust,TurboGinger,.29f+.71f*Smooth(.54f*c+.44f+.73f*p.y));
                    return new Surface(p,n,coat);
                },.013f,Soft);
            }
            Coat(true);
            Coat(false);
            foreach(int s in new[]{-1,1})
            {
                TurboSpot(g,s*.212f,.182f,.072f,.034f,Cream,.006f,default,18,s*.28f);
                TurboSpot(g,s*.371f,-.099f,.082f,.041f,Hex(0xFF9279),.006f,default,18,s*.14f);
                for(int k=0;k<2;k++)
                {
                    float x=.325f+.049f*k;
                    TurboStrip(g,t=>s*(x+.036f*t),t=>-.117f+.055f*t,t=>-.135f+.055f*t,
                        TurboPunch,.011f,default,5,1);
                }
                TurboSpot(g,s*.205f,-.097f,.010f,.010f,TurboVelvet,.005f,default,8);
                TurboSpot(g,s*.231f,-.129f,.008f,.008f,TurboVelvet,.005f,default,8);
            }
            // A rounded inverted triangle, with a small reflected sky light.
            g.Grid(24,12,(u,v)=>{
                float b=(v-.5f)*Mathf.PI, h=Mathf.Sin(b), r=Mathf.Cos(b);
                V n=new V(r*Mathf.Sin(Tau*u),h,-r*Mathf.Cos(Tau*u));
                V p=new V(.083f*n.x*(1+.45f*h),-.051f+.061f*h,-.539f+.054f*n.z);
                return new Surface(p,new V(n.x,n.y*1.3f-.21f,n.z*1.4f),Ink);
            },.004f,Satin);
            g.Blob(new V(-.023f,-.027f,-.587f),new V(.025f,.008f,.006f),Hex(0xB9B5CE),0,Flat,.86f,10);
            g.Arc(new V(0,-.083f,-.562f),new V(0,-.101f,-.563f),new V(0,-.125f,-.555f),
                TurboFur(0,-.142f,.010f),.011f,.008f,TurboVelvet,0,Flat,6,6);
            TurboGoggles(g);
        }

        static V TurboEyeCenter(int s)=>new V(.232f*s,.035f,0);

        static void TurboEye(FG g,V center,int s,bool closed)
        {
            float X(float t)=>s*(.114f+.239f*t);
            float Arc(float t)=>Mathf.Sqrt(Mathf.Max(0,4*t*(1-t)));
            float Sweep(float t)=>Mathf.Sin(Mathf.PI*t);
            if(closed)
            {
                TurboStrip(g,X,t=>.009f+.067f*Sweep(t)+.031f*t+.013f*Arc(t),
                    t=>.009f+.032f*Sweep(t)+.031f*t-.007f*Arc(t),Ink,.018f,center);
                TurboStrip(g,t=>s*(.283f+.085f*t),t=>.053f+.046f*t,t=>.033f+.066f*t,
                    Ink,.021f,center,8,2);
                return;
            }
            float Center(float t)=>.011f+.046f*t;
            float Top(float t)=>Center(t)+(.064f+.048f*t)*Arc(t);
            float Base(float t)=>Center(t)-.108f*Arc(t);
            TurboStrip(g,X,t=>Top(t)+.012f*Arc(t),t=>Base(t)-.009f*Arc(t),Ink,.010f,center,24,7);
            TurboStrip(g,X,Top,Base,TurboVelvet,.016f,center,24,7,
                (t,v)=>C.Lerp(Hex(0xCE6421),Ink,Smooth((v+.06f)*1.85f)));
            TurboSpot(g,s*.222f,.044f,.084f,.077f,Ink,.024f,center,24);
            TurboStrip(g,t=>s*(.111f+.266f*t),t=>.011f+.103f*t+.080f*Sweep(t),
                t=>.011f+.103f*t+.043f*Sweep(t),Ink,.029f,center,20,3);
            TurboSpot(g,s*.224f-.034f,.071f,.032f,.031f,White,.036f,center,16);
            TurboSpot(g,s*.224f+.039f,.002f,.013f,.013f,Mint,.036f,center,10);
        }

        static void TurboMouth(FG g,bool sad)
        {
            if(sad)
            {
                TurboStrip(g,t=>.254f*t-.127f,t=>-.207f+.080f*Mathf.Sin(Mathf.PI*t),
                    t=>-.207f+.050f*Mathf.Sin(Mathf.PI*t),TurboVelvet,.013f,default,20,3);
                foreach(int s in new[]{-1,1})
                    TurboSpot(g,s*.319f,-.042f,.025f,.034f,Sky,.014f,default,12,-.31f*s);
                return;
            }
            float Lip(float t)=>-.131f+.047f*t-.041f*Mathf.Sin(Mathf.PI*t);
            float Jaw(float t)=>-.084f-.207f*Mathf.Pow(Mathf.Max(0,1-t*t),.83f);
            foreach(int s in new[]{-1,1})
            {
                TurboStrip(g,t=>s*.183f*t,Lip,Jaw,TurboVelvet,.010f,default,18,8);
                TurboStrip(g,t=>s*(.117f+.043f*t),t=>Lip((.117f+.043f*t)/.183f)-.009f,
                    t=>-.171f+.055f*t-.016f*Mathf.Sin(Mathf.PI*t),White,.017f,default,8,2);
            }
            TurboSpot(g,.017f,-.251f,.093f,.065f,TurboVelvet,.018f,default,24,.11f);
            TurboSpot(g,.017f,-.250f,.081f,.056f,Pink,.024f,default,24,.11f);
            TurboStrip(g,t=>.011f+.016f*t,t=>-.196f,t=>-.246f+.047f*Mathf.Abs(2*t-1),
                Berry,.029f,default,6,2);
        }

        static void TurboEar(FG g,int s)
        {
            V Point(float a,float t)
            {
                float r=Mathf.Pow(1-t,.62f)*Mathf.Sqrt(Mathf.Min(1,t*6));
                return new V(s*(.165f*t+.199f*r*Mathf.Sin(a)),.492f*t,
                    .032f*t-.148f*r*Mathf.Cos(a));
            }
            g.Grid(20,16,(u,t)=>{
                float a=Tau*u;
                V n=new V(s*Mathf.Sin(a),.42f-.26f*Mathf.Sin(a)+.76f*t*t,-1.26f*Mathf.Cos(a));
                return new Surface(Point(a,t),n,C.Lerp(TurboGinger,TurboRust,Smooth(2*t-.7f)));
            },.009f,Soft);
            void Inset(float size,float depth,C bottom,C peak)
            {
                g.Grid(12,10,(u,v)=>{
                    float t=.584f+(v-.5f)*.644f*size;
                    float a=(u-.5f)*2.17f*size*Mathf.Pow(Mathf.Max(0,4*v*(1-v)),.34f);
                    V n=new V(s*Mathf.Sin(a),.28f,-Mathf.Cos(a));
                    return new Surface(Point(a,t)+V.back*depth,n,C.Lerp(bottom,peak,v));
                },0,Soft);
            }
            Inset(1,.006f,Cream,Hex(0xFFC075));
            Inset(.80f,.011f,Hex(0xF89481),Hex(0x973444));
            for(int k=0;k<2;k++)
            {
                V tip=new V(s*(.129f+.049f*k),.246f-.043f*k,-.098f);
                g.Arc(new V(s*.072f,.101f,-.065f),new V(s*.112f,.155f,-.112f),
                    tip-V.up*.058f,tip,.047f,.002f,Cream,.001f,Soft,7,7);
            }
        }

        static void TurboGoggles(FG g)
        {
            // Raised over the eyebrows, with a continuous strap around the back.
            V Band(float t,float offset)
            {
                float a=.842f+t*(Tau-1.684f), c=Mathf.Cos(a);
                float y=.115f+.222f*Smooth((c+.16f)/.828f)-.026f*Smooth(-c);
                float h=y/.426f, r=Mathf.Pow(1-h*h,.436f);
                return new V(((.572f-.047f*h)*r+offset)*Mathf.Sin(a),y,-(.446f*r+offset)*c);
            }
            g.Pipe(t=>Band(t,0),t=>.049f,t=>TurboSuit,.006f,Satin,40,10);
            g.Pipe(t=>Band(t,.043f),t=>.016f,t=>TurboPunch,0,Flat,40,7);
            g.Blob(new V(0,.332f,-.307f),new V(.076f,.052f,.061f),Ink,.006f,Satin,.58f,12);
            g.Blob(new V(0,.347f,-.35f),new V(.044f,.024f,.024f),TurboLime,.003f,Flat,.55f,10);
            foreach(int s in new[]{-1,1})
            {
                V center=new V(.179f*s,.352f,-.245f);
                V angle=new V(30,-s*24,-s*6);
                var rot=Quaternion.Euler(angle);
                V normal=rot*V.back;
                g.Blob(center,new V(.186f,.126f,.078f),Ink,.008f,Satin,.63f,20,angle);
                g.Blob(center+normal*.038f,new V(.177f,.116f,.066f),TurboLime,.003f,Enamel,.59f,20,angle);
                g.Blob(center+normal*.062f,new V(.154f,.094f,.057f),TurboSuit,.004f,Satin,.56f,20,angle,
                    (p,u)=>C.Lerp(Hex(0x171447),Hex(0x16DCEC),Smooth((u.y+.63f)*.75f)));
                V stripe=angle+new V(0,0,-30);
                g.Blob(center+rot*new V(-.041f,.014f,-.121f),new V(.015f,.060f,.006f),
                    White,0,Flat,.56f,10,stripe);
                g.Blob(center+rot*new V(.008f,.024f,-.121f),new V(.006f,.045f,.005f),
                    Mint,0,Flat,.56f,8,stripe);
                V side=new V(s*.552f,.134f,.004f);
                g.Blob(side,new V(.044f,.073f,.104f),Ink,.006f,Satin,.53f,14,new V(-18,0,0));
                for(int k=0;k<2;k++)
                    g.Blob(side+new V(s*.045f,.009f-.011f*k,-.030f+.053f*k),new V(.009f,.047f,.015f),
                        k==0?TurboLime:Mint,0,Flat,.48f,10,new V(26,0,0));
            }
            g.Blob(new V(0,.089f,.486f),new V(.109f,.068f,.026f),Ink,.005f,Satin,.49f,14);
            for(int i=0;i<6;i++)
                g.Blob(new V((i-2.5f)*.030f,.089f,.512f),new V(.009f,.035f,.005f),
                    i<3?Mint:TurboPunch,0,Flat,.37f,8,new V(0,0,-22));
        }

        static void TurboJacket(FG g)
        {
            g.Blob(new V(0,.147f,.017f),new V(.309f,.302f,.235f),TurboSuit,.012f,Soft,.78f,26);
            g.Blob(new V(0,.015f,.011f),new V(.314f,.094f,.239f),Ink,.007f,Satin,.66f,18);
            g.Ring(new V(0,.021f,.011f),V.right*.313f,V.forward*.239f,.014f,Mint,.001f,Flat,26,6);
            g.Ring(new V(0,.345f,.026f),V.right*.254f,V.forward*.216f,.090f,TurboPunch,.010f,Satin,28,10);
            g.Ring(new V(0,.308f,.027f),V.right*.322f,V.forward*.292f,.015f,TurboLime,.002f,Flat,26,6);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(.248f*s,.313f,-.094f),new V(.186f*s,.292f,-.212f),
                    new V(.126f*s,.195f,-.238f),new V(0,.142f,-.232f),
                    .042f,.022f,Mint,.003f,Satin,12,8);
                g.Arc(new V(.237f*s,.313f,.135f),new V(.239f*s,.309f,.218f),
                    new V(.181f*s,.159f,.221f),new V(.162f*s,.057f,.214f),
                    .037f,.023f,TurboPunch,.003f,Satin,10,8);
            }
            g.Prism(new V(0,.246f,-.258f),new V(.080f,.082f,.018f),Ink,4,.006f,Enamel);
            g.Prism(new V(0,.246f,-.281f),new V(.051f,.053f,.009f),TurboLime,4,0,Flat);
            // Racer number on the back, framed by the two shoulder seams.
            g.Blob(new V(0,.159f,.246f),new V(.132f,.117f,.026f),Mint,.005f,Satin,.56f,16);
            g.Blob(new V(0,.159f,.258f),new V(.114f,.104f,.022f),Ink,.003f,Soft,.56f,14);
            g.Blob(new V(-.009f,.158f,.282f),new V(.022f,.073f,.007f),TurboLime,0,Flat,.33f,10,new V(0,0,11));
            g.Blob(new V(.008f,.201f,.282f),new V(.047f,.019f,.007f),TurboLime,0,Flat,.33f,10,new V(0,0,-29));
        }

        static void TurboShoes(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V angle=new V(0,-s*13,0);
                var rot=Quaternion.Euler(angle);
                V heel=new V(s*.161f,.129f,-.074f);
                g.Blob(new V(.151f*s,.235f,.014f),new V(.132f,.159f,.151f),Ink,.007f,Soft,.75f,16);
                g.Blob(heel-V.up*.071f,new V(.150f,.047f,.213f),Ink,.008f,Soft,.49f,18,angle);
                g.Blob(heel-V.up*.044f,new V(.149f,.035f,.216f),TurboLime,.003f,Satin,.52f,18,angle);
                g.Blob(heel,new V(.144f,.094f,.206f),TurboPunch,.007f,Satin,.60f,18,angle);
                g.Blob(heel+rot*new V(0,-.006f,-.121f),new V(.138f,.073f,.099f),White,.003f,Soft,.69f,16,angle);
                g.Blob(heel+rot*new V(0,.066f,-.029f),new V(.102f,.059f,.134f),TurboSuit,.005f,Soft,.66f,14,angle);
                for(int k=0;k<2;k++)
                    g.Blob(heel+rot*new V(0,.105f-.025f*k,-.093f-.049f*k),new V(.068f,.014f,.019f),
                        Mint,.001f,Satin,.57f,10,angle);
            }
        }

        static void TurboArm(FG g,int s)
        {
            g.Blob(new V(0,-.127f,0),new V(.120f,.186f,.117f),TurboSuit,.009f,Soft,.76f,18);
            g.Blob(new V(0,-.059f,0),new V(.128f,.106f,.124f),TurboPunch,.005f,Satin,.73f,16);
            g.Blob(new V(0,-.243f,0),new V(.118f,.070f,.114f),Ink,.006f,Soft,.62f,16);
            g.Ring(new V(0,-.251f,0),V.right*.118f,V.forward*.113f,.014f,s<0?TurboLime:Mint,.001f,Flat,18,6);
        }

        static void TurboPaw(FG g,int s)
        {
            g.Blob(V.zero,new V(.102f,.089f,.100f),Cream,.007f,Soft,.85f,16);
            for(int k=-1;k<=1;k++)
            {
                V toe=new V(k*.062f,.075f-.013f*Mathf.Abs(k),-.033f);
                V angle=new V(0,0,-k*16);
                g.Blob(toe,new V(.047f,.056f,.069f),White,.004f,Soft,.9f,12,angle);
                g.Blob(toe+V.back*.064f,new V(.021f,.027f,.013f),Pink,.001f,Satin,.92f,10,angle);
            }
            g.Blob(new V(-.085f*s,-.023f,-.033f),new V(.047f,.053f,.064f),White,.004f,Soft,.91f,12);
            g.Blob(new V(0,-.022f,-.095f),new V(.052f,.034f,.013f),Pink,.002f,Satin,.91f,12);
        }

        static void TurboGamepad(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V grip=new V(s*.217f,-.034f,0);
                g.Blob(grip,new V(.088f,.129f,.081f),s<0?Mint:TurboPunch,
                    .008f,Satin,.65f,16,new V(0,0,s*18));
                g.Blob(new V(s*.173f,.096f,.016f),new V(.077f,.026f,.039f),TurboLime,.003f,Soft,.48f,12);
            }
            g.Blob(V.zero,new V(.263f,.104f,.080f),Ink,.008f,Satin,.53f,22);
            g.Blob(new V(0,.006f,-.037f),new V(.253f,.095f,.056f),TurboSuit,.002f,Satin,.51f,20);
            V pad=new V(-.157f,.006f,-.098f);
            g.Blob(pad,new V(.023f,.064f,.013f),Mint,.002f,Flat,.34f,12);
            g.Blob(pad,new V(.064f,.023f,.014f),Mint,.002f,Flat,.34f,12);
            for(int k=0;k<4;k++)
            {
                float a=Tau*k*.25f;
                V button=new V(.157f+.047f*Mathf.Cos(a),.006f+.047f*Mathf.Sin(a),-.098f);
                g.Blob(button,new V(.021f,.021f,.014f),k%2==0?TurboPunch:TurboLime,.002f,Flat,.9f,10);
            }
            g.Prism(new V(0,.017f,-.097f),new V(.044f,.038f,.009f),White,3,.002f,Flat,new V(0,0,-90));
            for(int k=-1;k<=1;k++)
                g.Blob(new V(k*.031f,-.043f,-.096f),new V(.012f,.007f,.005f),k==1?TurboPunch:TurboLime,
                    0,Flat,.52f,8);
        }

        static void TurboCurl(FG g)
        {
            V Curl(float t)
            {
                V a=new V(-.491f,.174f,.227f), b=new V(-.221f,.303f,.197f);
                if(t<.4f) return Bezier(V.zero,new V(-.127f,-.056f,.249f),
                    new V(-.488f,-.096f,.234f),a,t/.4f);
                if(t<.75f) return Bezier(a,new V(-.493f,.364f,.223f),
                    new V(-.337f,.421f,.204f),b,(t-.4f)/.35f);
                return Bezier(b,new V(-.144f,.225f,.193f),new V(-.196f,.153f,.145f),
                    new V(-.314f,.175f,.113f),(t-.75f)*4);
            }
            g.Pipe(Curl,t=>.075f+.045f*Mathf.Sin(t*Mathf.PI),t=>t>.80f?Cream:
                C.Lerp(TurboRust,TurboGinger,Smooth(t*2.3f)),.009f,Soft,40,14);
            g.Blob(Curl(1),V.one*.076f,Cream,.006f,Soft,.96f,14);
        }

        void PoseTurbo()
        {
            float motion=reducedMotion?0:1, t=clock, a=elapsed;
            float lean=Mathf.Clamp01((lookElevation-22f)/45f);
            float guard=defending?defense.brace*motion:0;
            float hit=defending?defense.impact*motion:reaction==Reaction.Damage?Pulse(a,.14f,.63f)*motion:0;
            float push=defending?defense.push*defense.sway*motion:0;
            float startle=defending?defense.alert*motion:0;
            float low=(defending?defense.slump:reaction==Reaction.Lose?Smooth(a/.29f):0)*motion;
            float win=reaction==Reaction.Win?Smooth(a/.29f)*motion:0;
            bool greet=reaction==Reaction.Tap||reaction==Reaction.Heal||reaction==Reaction.Summon;
            float wave=win+(greet?Pulse(a,.30f,1.04f)*motion:0);
            float extra=reaction==Reaction.Extra?Pulse(a,.32f,.90f)*motion:0;
            float boost=reaction==Reaction.Attack?Pulse(a,.19f,.49f)*motion:0;
            float counter=reaction==Reaction.Trap?Pulse(a,.13f,.52f)*motion:0;
            float drive=motion*Mathf.Sin(t*2.43f)*(1-low);
            float steer=.27f*drive+counter+extra*Mathf.Sin(10*a)-.67f*boost+.55f*push;
            float wag=(motion-low)*Mathf.Sin(t*6.6f)+1.42f*(wave+extra)*Mathf.Sin(18*a);
            tail.localRotation=Quaternion.Euler(-6-7*lean+3*wag+5*hit,
                10*wag-11*boost+13*push,-4+3*drive-12*wave-9*startle+13*low);

            // The gamepad steers as one rigid object. Both paws follow its grips
            // through a boost or a block, with one released for a victory wave.
            V pad=new V(.036f*steer-.054f*wave,
                .145f+.013f*drive+.187f*guard-.039f*hit+.078f*extra-.082f*low,
                -.349f-.046f*guard-.122f*boost-.053f*extra+.043f*hit+.033f*low);
            var turn=Quaternion.Euler(13+25*lean+7*guard-11*hit-9*low,10*steer,24*steer-12*wave);
            flourish.localPosition=pad;
            flourish.localRotation=turn;
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                // Keep the compressed eyelid above the slope of the snout.
                float blink=Mathf.Max(0,1-eyes[i].localScale.y);
                eyes[i].localPosition=TurboEyeCenter(s)+V.back*(.028f*blink);
                float flick=Bell(Mathf.Repeat(t+.22f*i,4.2f),.87f,.13f)*motion;
                float lag=defending?Pulse(defense.time-.155f-.037f*i,.105f,.283f)*motion:0;
                ears[i].localRotation=Quaternion.Euler(16*hit-7*lag+11*low-6*startle,
                    s*(9*flick+5*guard),s*(2*drive+10*flick+8*lag-9*guard-14*hit-29*low+5*boost));
                V paw=pad+turn*new V(s*.333f,-.007f,.008f);
                Quaternion wrist=turn*Quaternion.Euler(0,s*14,s*12);
                if(i==1)
                {
                    float swing=Mathf.Sin(17*a);
                    paw=V.Lerp(paw,new V(.593f+.036f*swing,.451f+.027f*swing,-.294f),wave);
                    wrist=Quaternion.Slerp(wrist,Quaternion.Euler(17+24*lean,-8,23*swing-15),wave);
                }
                lower[i].localPosition=paw;
                lower[i].localRotation=wrist;
                V reach=paw-upper[i].localPosition;
                upper[i].localRotation=Quaternion.FromToRotation(V.down,reach);
                upper[i].localScale=new V(1,reach.magnitude/.349f,1);
            }
        }
    }
}

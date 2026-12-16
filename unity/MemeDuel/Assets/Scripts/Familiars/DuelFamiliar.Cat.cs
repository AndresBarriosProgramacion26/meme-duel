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
        // Mướp. Face details are curved strips on the skull, with depth for the
        // upper eyelids, fangs, microphone and nose. No sprite faces the camera.
        static readonly V HeadRadius = new V(.555f,.425f,.414f);
        const float HeadPower = .915f;
        static readonly C FurBlack = Hex(0x342941), Cocoa = Hex(0x48243D);

        void BuildCat()
        {
            Joint(root, "Sneakers", V.zero, CatFeet);
            spine=Joint(root,"Hoodie",new V(0,.304f,0),CatHoodie);
            face=Joint(spine,"Calico • face",new V(0,.779f,-.020f),CatFace);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                ears[i]=Joint(face,"Ear " + i,new V(.339f*sign,.237f,.018f),g=>CatEar(g,sign));
                V center = new V(.215f*sign,.044f,0);
                eyes[i]=Joint(face,"Iris " + i,center,g=>CatEye(g,sign,center,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>CatEye(g,sign,center,true));
                upper[i]=Joint(spine,"Sleeve " + i,new V(sign*.237f,.305f,-.012f),g=>CatSleeve(g,sign));
                lower[i]=Joint(upper[i],"Paw " + i,new V(0,-.194f,0),g=>CatPaw(g,sign));
            }
            grin=Joint(face,"Fangs & tongue",V.zero,g=>CatMouth(g,false));
            frown=Joint(face,"Frown",V.zero,g=>CatMouth(g,true));
            tail=Joint(spine,"Striped tail",new V(.166f,-.026f,.153f),CatTail);
        }

        static V Cheek(float x,float y,float offset)
        {
            float d = 2f/HeadPower;
            float b = 1f-Mathf.Pow(Mathf.Abs(x/HeadRadius.x),d)-Mathf.Pow(Mathf.Abs(y/HeadRadius.y),d);
            return new V(x,y,-HeadRadius.z*Mathf.Pow(Mathf.Max(0,b),1f/d)-offset);
        }

        static void FaceStrip(FG g, Func<float,float> xAt, Func<float,float> topAt, Func<float,float> lowAt,
            C color, float depth, int samples=20,int rows=4,V origin=default,Func<float,float,C> tint=null)
        {
            g.Grid(samples,rows,(t,y)=>{
                float x=xAt(t);
                V p=Cheek(x,Mathf.Lerp(lowAt(t),topAt(t),y),depth);
                V n=new V(p.x*1.24f,p.y*1.77f,p.z*2f);
                return new Surface(p-origin,n,tint==null?color:tint(t,y));
            },0,Flat);
        }

        static void Dot(FG g,float x,float y,float rx,float ry,C color,float depth,
            V origin=default,int sides=20,float power=1f)
        {
            g.Grid(sides,3,(a,b)=>{
                V xy=SuperPoint(new V(Mathf.Cos(a*Tau),Mathf.Sin(a*Tau),0),new V(rx,ry,0),power);
                V p=Cheek(x+xy.x*b,y+xy.y*b,depth);
                return new Surface(p-origin,new V(p.x*1.24f,p.y*1.77f,p.z*2f),color);
            },0,Flat);
        }

        static void CatFace(FG g)
        {
            g.Blob(V.zero,HeadRadius,Cream,.013f,-1f,HeadPower,52);
            foreach(int s in new[]{-1,1})
            {
                // Two forehead swoops and a slim brow maintain expression at thumbnail size.
                FaceStrip(g,u=>s*(.082f+.092f*u),u=>.127f+.090f*u+.012f*Mathf.Sin(Mathf.PI*u),
                    u=>.127f+.090f*u-.014f*Mathf.Sin(Mathf.PI*u),Ink,.004f,12,1);
                FaceStrip(g,u=>s*(.053f+.021f*u),u=>.113f+.056f*u+.002f,
                    u=>.113f+.056f*u-.003f,Cocoa,.004f,6,1);
                for(int i=0;i<3;i++)
                {
                    float x=(.302f+.040f*i)*s;
                    float y=-.095f+.007f*i;
                    FaceStrip(g,t=>x+.019f*t,u=>y+.031f*u+.008f*Mathf.Sin(u*Mathf.PI),
                        u=>y+.031f*u-.008f*Mathf.Sin(u*Mathf.PI),Hex(0xD85B65),.003f,8,1);
                }
                for(int i=0;i<3;i++)
                {
                    float x=(i==2?.227f:.204f)*s;
                    float y=-.070f-i*.021f;
                    float fall=i==0?.037f:i==1?-.042f:-.106f;
                    float extent=i==0?.609f:i==1?.631f:.576f;
                    g.Arc(Cheek(x,y,.006f),new V(s*.346f,y+.027f,-.39f),
                        new V(s*.5f,y+fall*.4f,-.36f),new V(s*extent,y+fall,-.33f),
                        .0076f,.0007f,Ink,0,Flat,12,5);
                }
                Dot(g,s*.160f,-.102f,.006f,.006f,Cocoa,.003f,default,8);
                Dot(g,s*.181f,-.089f,.0045f,.0045f,Cocoa,.003f,default,8);
                Dot(g,s*.172f,-.123f,.005f,.005f,Cocoa,.003f,default,8);
                Headset(g,s);
            }

            // Soft triangle nose. The tip is raised above the mouth curves.
            V nose=Cheek(0,-.043f,.006f);
            g.Blob(nose,new V(.042f,.022f,.014f),Cocoa,0,Soft,.84f);
            g.Blob(nose+new V(0,.003f,-.008f),new V(.034f,.016f,.011f),Pink,0,Enamel,.85f);
            g.Arc(new V(0,-.047f,-.424f),new V(.002f,-.064f,-.43f),new V(.002f,-.076f,-.425f),
                new V(0,-.087f,-.424f),.0075f,.006f,Ink,0,Flat,7,5);
            g.Arc(new V(-.093f,.384f,-.032f),new V(-.119f,.436f,-.042f),
                new V(-.075f,.45f,-.07f),new V(.05f,.466f,-.097f),.071f,.003f,Orange,.006f,Soft,12,9);
            g.Arc(new V(.017f,.395f,-.076f),new V(.03f,.431f,-.092f),
                new V(.07f,.449f,-.103f),new V(.146f,.443f,-.082f),.054f,.002f,Cream,.006f,Soft,12,9);

            Func<float,V> band=t=>new V(.558f*Mathf.Cos(t*Mathf.PI),.02f+.505f*Mathf.Sin(t*Mathf.PI),.086f);
            g.Pipe(band,t=>.063f,t=>Ink,.008f,Satin,36,10);
            g.Pipe(t=>band(t)+new V(0,.027f,0),t=>.046f,t=>Slate,.002f,Satin,36,8);
            g.Pipe(t=>band(t)+new V(0,.071f,-.003f),t=>.009f,t=>Mint,0,Enamel,36,6);

            g.Arc(new V(.557f,-.090f,-.153f), new V(.621f,-.209f,-.35f),
                new V(.439f,-.230f,-.485f), new V(.303f,-.21f,-.484f),.021f,.016f,Ink,.005f,Satin,18,8);
            g.Blob(new V(.271f,-.209f,-.482f),new V(.081f,.049f,.047f),Slate,.008f,Satin,.72f,20,new V(0,0,5));
            g.Blob(new V(.218f,-.214f,-.489f),new V(.032f,.047f,.045f),Ink,.004f,Soft,.88f,14);
            g.Blob(new V(.259f,-.196f,-.529f),new V(.016f,.014f,.006f),Mint,0,Flat,1f,10);
        }

        static void Headset(FG g,int s)
        {
            V origin=new V(s*.522f,.008f,-.088f);
            V angles=new V(0,s*23f,0);
            V dir=Quaternion.Euler(angles)*(V.right*s);
            V edge=Quaternion.Euler(angles)*V.forward;
            g.Blob(origin,new V(.104f,.229f,.197f),Ink,.009f,Satin,.72f,28,angles);
            g.Blob(origin+dir*.071f,new V(.063f,.215f,.185f),Slate,.004f,Satin,.70f,24,angles);
            g.Blob(origin+dir*.127f,new V(.078f,.202f,.169f),Sea,.008f,Enamel,.61f,26,angles);
            g.Blob(origin+dir*.149f,new V(.055f,.194f,.161f),Mint,.004f,Enamel,.83f,24,angles);
            g.Blob(origin+dir*.205f,new V(.030f,.158f,.135f),Night,.006f,Satin,.9f,24,angles);
            g.Ring(origin+dir*.229f,V.up*.126f,edge*.11f,.011f,Mint,.002f,Flat,28);
            // Emblem matching the mint card back.
            g.Prism(origin+dir*.239f,new V(.067f,.077f,.008f),Mint,4,.004f,Flat,new V(0,-s*67,0));
            for(int k=-1;k<=1;k+=2)
                g.Blob(origin+dir*.249f+edge*(k*.018f),new V(.008f,.022f,.010f),Ink,0,Flat,.44f,8,angles);
        }

        static void CatEye(FG g,int s,V center,bool closed)
        {
            float X(float t)=>s*(.060f+.318f*t);
            float S(float t)=>Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
            float T(float t)=>.016f+.092f*t+.064f*S(t);
            float B(float t)=>.016f+.092f*t-.123f*S(t);
            if (closed)
            {
                FaceStrip(g,X,t=>.010f+.082f*S(t)+.013f*t,t=>.010f+.034f*S(t)+.013f*t,
                    Ink,.014f,20,4,center);
                FaceStrip(g,t=>s*(.272f+.078f*t),t=>.040f+.056f*t,t=>.019f+.077f*t,
                    Ink,.015f,9,3,center);
                return;
            }
            FaceStrip(g,X,t=>T(t)+.017f*S(t),t=>B(t)-.016f*S(t), Ink,.006f,25,7,center);
            FaceStrip(g,X,T,B,White,.011f,25,7,center);
            // Iris boundaries are clipped analytically to the two eyelids.
            void Iris(float radius,float ry,C color,float depth,Func<float,float,C> tint=null)
            {
                float x0=.205f;
                float Y(float u,bool high)
                {
                    float dx=2f*u-1f;
                    float pos = (x0+radius*dx-.06f)/.318f;
                    float bound=ry*Mathf.Sqrt(Mathf.Max(0,1-dx*dx));
                    float y=.029f+(high?bound:-bound);
                    return Mathf.Clamp(y,B(pos),T(pos));
                }
                FaceStrip(g,t=>s*(x0+radius*(2*t-1)),u=>Y(u,true),u=>Y(u,false),color,depth,24,7,center,tint);
            }
            Iris(.115f,.126f,Ink,.015f);
            Iris(.102f,.115f,Sea,.019f,(u,v)=>C.Lerp(Mint,Hex(0x006656),Smooth(v)));
            Iris(.048f,.080f,Ink,.023f);
            Dot(g,.205f*s-.019f,.059f,.024f,.024f,White,.029f,center,16);
            Dot(g,.205f*s+.025f,.009f,.009f,.009f,White,.029f,center,10);
            // Winged top liner and tiny catchlight.
            FaceStrip(g,t=>s*(.055f+.355f*t),
                t=>.016f+.157f*t+.052f*S(t),
                t=>T(Mathf.Clamp01((.355f*t-.005f)/.318f))-.012f*S(t)
                    +.065f*Mathf.Max(0,(t-.90f)*10),
                Ink,.034f,29,4,center);
            FaceStrip(g,t=>s*(.29f+.088f*t), t=>.119f+.052f*t,
                t=>.096f+.075f*t,Ink,.034f,12,3,center);
        }

        static void CatMouth(FG g,bool sad)
        {
            if (sad)
            {
                FaceStrip(g,u=>.22f*u-.11f,u=>-.168f+.054f*Mathf.Sin(Mathf.PI*u),
                    u=>-.168f+.032f*Mathf.Sin(Mathf.PI*u),Ink,.009f,18);
                return;
            }
            float Lip(float x)=>-.088f-.024f*Mathf.Sin(Mathf.PI*Mathf.Abs(x)/.138f);
            float Jaw(float x)=>-.087f-.184f*Mathf.Pow(Mathf.Max(0,1-x*x/(.138f*.138f)),.82f);
            FaceStrip(g,u=>Mathf.Lerp(-.138f,.138f,u),u=>Lip((2*u-1)*.138f),
                u=>Jaw((2*u-1)*.138f),Ink,.006f,25,9);
            FaceStrip(g,u=>Mathf.Lerp(-.092f,.092f,u),
                u=>-.198f+.036f*Mathf.Sin(u*Mathf.PI),u=>Jaw((2*u-1)*.092f)+.016f,
                Pink,.011f,23,5,default,(u,v)=>C.Lerp(Hex(0xFF8E9E),Berry,v*.68f));
            foreach (int s in new[]{-1,1})
            {
                FaceStrip(g,u=>s*(.064f+.046f*u),u=>Lip(.064f+.046f*u),
                    u=>-.162f+.051f*Mathf.Abs(2*u-1),White,.013f,8,3);
                g.Arc(Cheek(0,-.084f,.009f),Cheek(.047f*s,-.13f,.008f),
                    Cheek(.126f*s,-.113f,.007f),Cheek(.146f*s,-.073f,.008f),
                    .009f,.007f,Ink,0,Flat,16,6);
                g.Arc(Cheek(.109f*s,-.077f,.005f),Cheek(.136f*s,-.067f,.004f),
                    Cheek(.157f*s,-.075f,.007f),Cheek(.164f*s,-.090f,.006f),.001f,.004f,Ink,0,Flat,11,5);
            }
        }

        static void CatEar(FG g,int s)
        {
            C fur = s<0?Orange:FurBlack;
            V Point(float t,float angle)
            {
                float taper=Mathf.Pow(1f-t,.71f);
                return new V(s*(.112f*t+.18f*taper*Mathf.Sin(angle)),t*.386f,
                    .017f*t-.123f*taper*Mathf.Cos(angle));
            }
            g.Grid(28,20,(u,t)=>{
                float a=Tau*u;
                V n=new V(s*Mathf.Sin(a),.22f+.18f*t,1.3f*-Mathf.Cos(a));
                return new Surface(Point(t,a),n,C.Lerp(fur,Cream,.13f*t));
            },.009f,Soft);
            void Inner(float top,float spread,float depth,Func<float,C> color)
            {
                g.Grid(14,13,(u,v)=>{
                    float a=(u-.5f)*spread*(1-.7f*Mathf.Pow(v,3));
                    V p=Point(.10f+v*(top-.10f),a);
                    return new Surface(p+V.back*depth,new V(s*Mathf.Sin(a),.12f,-1),color(v));
                },0,Soft);
            }
            Inner(.908f,1.83f,.007f,t=>Ink);
            Inner(.845f,1.49f,.011f,t=>C.Lerp(Hex(0xFFAEA9),Hex(0xEF3868),t));
            for(int i=0;i<3;i++)
            {
                float x=(i*.038f-.066f)*s;
                g.Arc(new V(x,.043f,-.115f),new V(x,.082f,-.153f),
                    new V(x+s*.027f,.086f,-.152f),new V(x+s*.056f,.086f+.024f*(2-i),-.142f),
                    .042f,.001f,i==0?White:Cream,.002f,Soft,8,7);
            }
        }

        static void CatFeet(FG g)
        {
            foreach (int s in new[]{-1,1})
            {
                V basePoint=new V(.157f*s,.121f,-.105f);
                V angles=new V(0,-s*10,0);
                g.Blob(basePoint+new V(0,.094f,.088f),new V(.132f,.181f,.131f),Night,.009f,Soft,.78f);
                g.Blob(basePoint+new V(0,-.055f,-.025f),new V(.146f,.054f,.192f),Ink,.008f,Soft,.52f,20,angles);
                g.Blob(basePoint+new V(0,-.035f,-.025f),new V(.146f,.042f,.194f),Cream,.003f,Soft,.52f,20,angles);
                g.Blob(basePoint+new V(0,.017f,-.016f),new V(.138f,.084f,.186f),Sun,.007f,Satin,.62f,20,angles);
                g.Blob(basePoint+new V(s*.015f,.004f,-.117f),new V(.128f,.066f,.098f),White,.004f,Soft,.72f,16,angles);
                g.Blob(basePoint+new V(0,.053f,-.020f),new V(.090f,.060f,.111f),Ink,.004f,Soft,.83f,14,angles);
                for (int i=0;i<2;i++)
                    g.Blob(basePoint+new V(s*.01f,.111f-i*.017f,-.033f-i*.047f),new V(.065f,.011f,.014f),
                        Mint,0,Soft,.73f,10,angles);
            }
        }

        static void CatHoodie(FG g)
        {
            g.Blob(new V(0,.155f,.031f),new V(.302f,.288f,.230f),Night,.012f,Soft,.76f,28,
                default,(p,u)=>C.Lerp(Ink,Slate,.64f*Mathf.Abs(u.x)));
            g.Blob(new V(0,.001f,.009f),new V(.300f,.082f,.231f),Ink,.006f,Soft,.71f,18);
            g.Ring(new V(0,.024f,.010f),V.right*.292f,V.forward*.226f,.012f,Sun,.002f,Soft,28);
            g.Blob(new V(0,.350f,.061f),new V(.403f,.187f,.311f),Sun,.012f,Satin,.78f,28);
            g.Ring(new V(0,.33f,.045f),V.right*.305f,V.forward*.252f,.075f,Ink,.007f,Soft,30,10);
            foreach(int s in new[]{-1,1})
            {
                V a=new V(.288f*s,.411f,-.081f);
                V b=new V(.118f*s,.295f,-.270f);
                V c=new V(.094f*s,.128f,-.234f);
                V d=new V(.126f*s,.096f,-.216f);
                g.Arc(a,b,c,d,.011f,.010f,White,.003f,Soft,16);
                g.Blob(d,new V(.016f,.029f,.015f),Sun,.003f,Enamel,.53f,10);
                g.Arc(new V(.109f*s,.333f,-.170f),new V(.161f*s,.355f,-.32f),
                    new V(.273f*s,.398f,-.19f),new V(.301f*s,.44f,-.147f),
                    .042f,.048f,Sun,.006f,Satin,14,9);
                g.Arc(new V(.105f*s,.043f,-.193f),new V(.182f*s,.064f,-.178f),
                    new V(.210f*s,.074f,-.163f),new V(.256f*s,.126f,-.138f),.010f,.008f,Slate,.002f,Soft);
            }
            g.Blob(new V(0,.125f,-.205f),new V(.023f,.145f,.013f),Slate,.004f,Enamel,.52f,12);
            g.Prism(new V(0,.205f,-.251f),new V(.082f,.09f,.02f),Mint,4,.008f,Enamel);
            foreach(int s in new[]{-1,1})
                g.Blob(new V(s*.022f,.205f,-.278f),new V(.013f,.026f,.008f),Ink,0,Flat,.49f,10);
            // Back patch on the hood, visible in the orbit shot.
            g.Prism(new V(0,.346f,.368f),new V(.119f,.098f,.014f),Ink,4,.003f,Soft);
            foreach(int s in new[]{-1,1})
                g.Blob(new V(s*.025f,.345f,.392f),new V(.013f,.023f,.008f),Mint,0,Flat,.41f,9);
        }

        static void CatSleeve(FG g,int s)
        {
            g.Blob(new V(0,-.092f,0), new V(.129f,.181f,.136f),Sun,.011f,Satin,.77f,20);
            for(int i=0;i<2;i++)
            {
                float h=-.049f-i*.057f;
                g.Arc(new V(.084f*s,h+.02f,.069f),new V(.162f*s,h,-.031f),
                    new V(.116f*s,h-.021f,-.106f),new V(.021f*s,h-.044f,-.14f),
                    .023f,.017f,Ink,.001f,Soft,14,6);
            }
        }

        static void CatPaw(FG g,int s)
        {
            g.Blob(new V(0,-.029f,0),new V(.127f,.12f,.128f),Sun,.007f,Satin,.75f,18);
            g.Blob(new V(0,-.103f,0),new V(.126f,.065f,.120f),Night,.008f,Soft,.61f,18);
            g.Ring(new V(0,-.088f,0), V.right*.125f,V.forward*.123f,.012f,Sun,.003f,Soft);
            g.Blob(new V(0,-.188f,0),new V(.122f,.118f,.101f),Cream,.009f,Soft,.90f,18);
            for(int i=-1;i<=1;i++)
            {
                V toe = new V(i*.074f,-.286f+.020f*Mathf.Abs(i),-.017f);
                V rot = new V(0,0,i*13f);
                g.Blob(toe,new V(.057f,.073f,.077f),White,.005f,Soft,.88f,14,rot);
                g.Blob(toe+new V(i*.004f,-.008f,-.069f),new V(.029f,.037f,.015f),Pink,.002f,Satin,.93f,12,rot);
            }
            g.Blob(new V(-s*.111f,-.189f,-.021f),new V(.058f,.064f,.070f),Cream,.005f,Soft,.91f,12);
            g.Blob(new V(-s*.117f,-.195f,-.080f),new V(.026f,.031f,.016f),Pink,0,Satin,.81f,10);
            g.Blob(new V(0,-.185f,-.096f),new V(.066f,.040f,.014f),Pink,.002f,Satin,.81f,14);
            g.Blob(new V(0,-.217f,-.093f),new V(.041f,.031f,.021f),Pink,.002f,Satin,.91f,14);
        }

        static void CatTail(FG g)
        {
            V curve(float t)
            {
                V a=new V(0,0,0), b=new V(.192f,-.143f,.48f), c=new V(.555f,-.031f,.39f);
                V d=new V(.563f,.153f,.265f),e=new V(.57f,.336f,.141f);
                V f=new V(.433f,.37f,.210f),h=new V(.456f,.501f,.259f);
                return t < .5f ? Bezier(a,b,c,d,t*2f) : Bezier(d,e,f,h,(t-.5f)*2);
            }
            g.Pipe(curve,t=>.062f+.033f*t,t=>t>.84f?Cream:t>.68f?FurBlack:t>.52f?Orange:
                t>.36f?Tea:t>.23f?Orange:Cream,.008f,Soft,41,12);
            g.Blob(curve(1),V.one*.094f,Cream,.008f,Soft,1f,16);
        }
    }
}

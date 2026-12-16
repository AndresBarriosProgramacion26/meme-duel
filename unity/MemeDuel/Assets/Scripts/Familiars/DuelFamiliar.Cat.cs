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
        static readonly V HeadRadius = new V(.568f,.445f,.426f);
        const float HeadPower = .89f;
        static readonly C FurBlack = Hex(0x342941), Cocoa = Hex(0x48243D);
        static readonly C CatGold=Hex(0xFFA321), CatTeal=Hex(0x006A69), CatIce=Hex(0xCEFFF2);
        static readonly V CatTailBend = new V(.592f,.169f,.250f);
        static V CatEyeAnchor(int s,float squint=0f)=>new V(.216f*s,.044f,-.046f*squint);
        static V CatEarAnchor(int s,float lift=0f)=>new V(.347f*s,.247f+.025f*lift,-.006f-.015f*lift);
        static V CatTailAnchor(float lean)=>new V(.166f+.025f*lean,-.026f+.072f*lean,.153f-.118f*lean);

        void BuildCat()
        {
            Joint(root, "Sneakers", V.zero, CatFeet,sole:true);
            spine=Joint(root,"Hoodie",new V(0,.304f,0),CatHoodie);
            face=Joint(spine,"Calico • face",new V(0,.779f,-.020f),CatFace);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                ears[i]=Joint(face,"Ear " + i,CatEarAnchor(sign),g=>CatEar(g,sign));
                V center=CatEyeAnchor(sign);
                eyes[i]=Joint(face,"Iris " + i,center,g=>CatEye(g,sign,center,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>CatEye(g,sign,center,true));
                upper[i]=Joint(spine,"Sleeve " + i,new V(sign*.237f,.305f,-.012f),g=>CatSleeve(g,sign));
                lower[i]=Joint(upper[i],"Paw " + i,new V(0,-.194f,0),g=>CatPaw(g,sign));
            }
            grin=Joint(face,"Fangs & tongue",V.zero,g=>CatMouth(g,false));
            frown=Joint(face,"Frown",V.zero,g=>CatMouth(g,true));
            tail=Joint(spine,"Striped tail",CatTailAnchor(0),CatTail);
            flourish=Joint(tail,"Tail curl",CatTailBend,CatTailTip);
        }

        void PolishCat()
        {
            float t=reducedMotion?0:clock;
            float bounce=(!reducedMotion && (reaction==Reaction.Tap || reaction==Reaction.Win ||
                reaction==Reaction.Summon || reaction==Reaction.Extra)) ? Pulse(elapsed,.22f,.78f) : 0f;
            float perk=reducedMotion?0f:Bell(Mathf.Repeat(t,4.3f),1.68f,.19f);
            // Lifting the chin pitches the spine back. Keep the lower curve clear
            // of the stage under that pitch, including the slump after a hit.
            float lean=Mathf.Clamp01((lookElevation-22f)/45f);
            tail.localPosition=CatTailAnchor(lean);
            // Sweep the tip behind the ear pad when the arms come up.
            float guard=defending&&!reducedMotion?Mathf.Max(defense.alert,defense.brace):0f;
            flourish.localRotation=Quaternion.Euler(9f*Mathf.Sin(2.35f*t)+25f*bounce+40f*guard,-13f*Mathf.Sin(1.5f*t),
                -4f-15f*lean+12f*Mathf.Sin(2.6f*t)+13f*perk-16f*bounce);
            for (int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                float lift=(defending||reducedMotion)?0f:Bell(Mathf.Repeat(t+.17f*i,4.3f),1.86f,.126f)+bounce;
                ears[i].localPosition=CatEarAnchor(s,lift);
                // Keep the upper edge above the curved skull as the eye squashes.
                eyes[i].localPosition=CatEyeAnchor(s,Mathf.Clamp01(1f-eyes[i].localScale.y));
            }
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
            g.Grid(sides,2,(a,b)=>{
                V xy=SuperPoint(new V(Mathf.Cos(a*Tau),Mathf.Sin(a*Tau),0),new V(rx,ry,0),power);
                V p=Cheek(x+xy.x*b,y+xy.y*b,depth);
                return new Surface(p-origin,new V(p.x*1.24f,p.y*1.77f,p.z*2f),color);
            },0,Flat);
        }

        static void CatFace(FG g)
        {
            g.Blob(V.zero,HeadRadius,Cream,.013f,-1f,HeadPower,48);
            foreach(int s in new[]{-1,1})
            {
                // Swept brows, two cheek marks and two whiskers leave a clean gap
                // between the smile, the microphone and the pads at table scale.
                FaceStrip(g,u=>s*(.069f+.110f*u),
                    u=>.156f+.085f*u+.034f*Mathf.Sin(Mathf.PI*u),
                    u=>.149f+.092f*u-.001f*Mathf.Sin(Mathf.PI*u),Ink,.006f,12,2);
                for(int i=0;i<2;i++)
                {
                    float x=(.310f+.043f*i)*s;
                    float y=-.103f+.014f*i;
                    FaceStrip(g,t=>x+.028f*t,u=>y+.036f*u+.013f*Mathf.Sin(u*Mathf.PI),
                        u=>y+.036f*u-.013f*Mathf.Sin(u*Mathf.PI),Hex(0xDB526B),.005f,8,1);
                    float y0=-.113f-.037f*i;
                    g.Arc(Cheek(s*(.202f-.007f*i),y0,.004f),
                        new V(s*.337f,y0+.024f,-.398f),new V(s*.487f,y0+.022f-.055f*i,-.373f),
                        new V(s*(.646f-.059f*i),y0+.069f-.119f*i,-.319f),
                        .011f,.001f,Cocoa,0,Flat,10,5);
                }
                Dot(g,s*.175f,-.126f,.009f,.008f,Cocoa,.004f,default,8);
                Headset(g,s);
            }

            V nose=Cheek(0,-.042f,.008f);
            g.Blob(nose,new V(.049f,.029f,.018f),Cocoa,0,Soft,.85f,14);
            g.Blob(nose+new V(0,.005f,-.012f),new V(.039f,.020f,.014f),Pink,0,Enamel,.83f,14);
            g.Arc(nose+V.down*.011f,new V(0,-.067f,-.44f),new V(0,-.079f,-.436f),
                Cheek(0,-.095f,.013f),.008f,.008f,Ink,0,Flat,5,5);

            // A high, swept ginger cowlick and a lighter forelock break the band silhouette.
            g.Arc(new V(-.112f,.391f,-.083f),new V(-.136f,.477f,-.157f),
                new V(-.031f,.508f,-.16f),new V(.081f,.503f,-.161f),.089f,.002f,Orange,.007f,Soft,14,10);
            g.Arc(new V(-.030f,.402f,-.128f),new V(.008f,.481f,-.168f),
                new V(.112f,.48f,-.168f),new V(.168f,.444f,-.134f),.060f,.002f,Cream,.005f,Soft,12,8);
            g.Arc(new V(-.087f,.381f,-.183f),new V(-.081f,.374f,-.244f),
                new V(-.037f,.35f,-.278f),new V(-.004f,.303f,-.333f),.044f,.002f,Orange,.004f,Soft,10,8);

            V Band(float t)=>new V(.572f*Mathf.Cos(t*Mathf.PI),.014f+.522f*Mathf.Sin(t*Mathf.PI),.088f);
            g.Pipe(Band,t=>.074f,t=>Ink,.008f,Satin,32,10);
            g.Pipe(t=>Band(t)+V.up*.039f,t=>.049f,t=>Slate,.002f,Satin,30,8);
            g.Pipe(t=>Band(t)+new V(0,.078f,-.021f),t=>.013f,t=>Mint,0,Flat,28,6);

            // Swivel, flexible arm, foam windscreen and illuminated mute switch.
            V pivot=new V(.582f,-.105f,-.277f);
            g.Blob(pivot,new V(.057f,.056f,.033f),Ink,.005f,Satin,.77f,14);
            g.Blob(pivot+V.back*.027f,new V(.038f,.037f,.016f),CatGold,.002f,Enamel,.8f,12);
            g.Arc(pivot+V.back*.033f,new V(.588f,-.255f,-.382f),
                new V(.439f,-.24f,-.493f),new V(.325f,-.238f,-.501f),.021f,.016f,Ink,.004f,Satin,16,7);
            V mic=new V(.284f,-.237f,-.501f);
            g.Blob(mic,new V(.090f,.052f,.052f),Slate,.007f,Satin,.64f,16);
            g.Blob(mic+V.left*.050f,new V(.047f,.054f,.054f),Night,.003f,Soft,.84f,14);
            g.Ring(mic+V.left*.014f,V.up*.052f,V.forward*.052f,.009f,Sea,0,Enamel,16,5);
            g.Blob(mic+new V(.035f,.005f,-.051f),new V(.022f,.010f,.006f),Mint,0,Flat,.57f,10);
        }

        static void Headset(FG g,int s)
        {
            V origin=new V(s*.536f,.010f,-.080f);
            V angles=new V(0,s*29f,0);
            V dir=Quaternion.Euler(angles)*(V.right*s);
            V edge=Quaternion.Euler(angles)*V.forward;
            V Pad(float x,float y=0f,float z=0f)=>origin+dir*x+V.up*y+edge*z;
            // Dark memory foam, segmented mint shell, recessed disc and gold hinges.
            g.Blob(origin,new V(.104f,.233f,.203f),Ink,.009f,Soft,.71f,22,angles);
            g.Blob(Pad(.071f),new V(.064f,.223f,.189f),Slate,.005f,Satin,.69f,18,angles);
            g.Blob(Pad(.138f),new V(.084f,.211f,.181f),Sea,.007f,Enamel,.63f,22,angles,
                (p,u)=>C.Lerp(CatTeal,Sea,Smooth(.79f+u.y*.68f)));
            g.Blob(Pad(.158f),new V(.058f,.206f,.180f),Mint,.003f,Enamel,.58f,22,angles);
            g.Blob(Pad(.206f),new V(.037f,.168f,.147f),Night,.005f,Satin,.80f,22,angles);
            g.Ring(Pad(.237f),V.up*.136f,edge*.12f,.015f,CatTeal,.002f,Satin,26,6);
            for (int i=0;i<2;i++)
            {
                float flip=i==0?-1f:1f;
                g.Pipe(t=>Pad(.244f,flip*.133f*Mathf.Sin(.27f+2.6f*t),
                       flip*.118f*Mathf.Cos(.27f+2.6f*t)),t=>.009f,t=>Mint,0,Flat,13,5);
                g.Blob(Pad(.244f,0,flip*.119f),new V(.010f,.017f,.014f),Sun,0,Flat,.55f,8,angles);
            }
            V tilt=new V(0,-s*61f,0);
            g.Prism(Pad(.247f),new V(.079f,.095f,.009f),Mint,4,.003f,Flat,tilt);
            foreach (int k in new[]{-1,1})
                g.Blob(Pad(.26f,0,k*.021f),new V(.008f,.032f,.010f),Ink,0,Flat,.44f,8,angles);
            g.Blob(Pad(.107f,.198f,.024f),new V(.042f,.066f,.080f),Night,.005f,Satin,.61f,14,angles);
            g.Blob(Pad(.116f,.203f,-.055f),new V(.028f,.034f,.013f),CatGold,.003f,Enamel,.75f,12,angles);
            g.Arc(Pad(.112f,.191f,.024f),Pad(.105f,.296f,.045f),
                Pad(.037f,.316f,.093f),Pad(-.056f,.311f,.138f),.038f,.040f,Ink,.004f,Satin,10,8);
        }

        static void CatEye(FG g,int s,V center,bool closed)
        {
            const float inset=.047f,width=.346f,irisX=.207f,irisY=.039f;
            float X(float t)=>s*(inset+width*t);
            float S(float t)=>Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
            float T(float t)=>.012f+.086f*t+.096f*S(t);
            float B(float t)=>.012f+.086f*t-.147f*S(t);
            if (closed)
            {
                FaceStrip(g,X,t=>.004f+.098f*S(t)+.024f*t,t=>.004f+.043f*S(t)+.024f*t,
                    Ink,.014f,18,3,center);
                FaceStrip(g,t=>s*(.275f+.103f*t),t=>.068f+.055f*t,t=>.034f+.089f*t,
                    Ink,.015f,9,2,center);
                return;
            }
            FaceStrip(g,X,t=>T(t)+.021f*S(t),t=>B(t)-.017f*S(t),Ink,.006f,22,6,center);
            FaceStrip(g,X,T,B,White,.012f,22,6,center,
                (u,v)=>C.Lerp(White,Hex(0xDACFE4),Smooth((v-.65f)/.35f)));
            // Conform all layers to the same socket. The jade crescent stays
            // beneath the pupil even at the steeper camera angle of the board.
            void Iris(float rx,float ry,C color,float depth,Func<float,float,C> tint=null)
            {
                float Y(float u,bool high)
                {
                    float d=2f*u-1f;
                    float t=(irisX+rx*d-inset)/width;
                    float bound=ry*Mathf.Sqrt(Mathf.Max(0,1-d*d));
                    return Mathf.Clamp(irisY+(high?bound:-bound),B(t),T(t));
                }
                FaceStrip(g,t=>s*(irisX+rx*(2*t-1)),u=>Y(u,true),u=>Y(u,false),color,depth,22,6,center,tint);
            }
            Iris(.127f,.153f,Ink,.017f);
            Iris(.111f,.121f,Sea,.022f,(u,v)=>C.Lerp(C.Lerp(Mint,Sea,Smooth(v*1.9f)),
                C.Lerp(CatTeal,Hex(0x0C304A),Smooth((v-.63f)*3.1f)),Smooth((v-.32f)*2.5f)));
            Iris(.059f,.090f,Ink,.027f,(u,v)=>C.Lerp(Hex(0x332B58),Ink,Smooth(v*2.9f)));
            FaceStrip(g,u=>s*(irisX+.114f*(u-.5f)),u=>-.059f-.001f*S(u),
                u=>-.059f-.015f*S(u),CatIce,.027f,12,1,center);
            float cx=s*irisX-.028f;
            Dot(g,cx,.074f,.034f,.035f,White,.034f,center,16);
            Dot(g,s*irisX+.040f,.005f,.013f,.013f,White,.035f,center,10);
            Dot(g,s*irisX+.064f,.086f,.012f,.012f,Mint,.034f,center,8);
            // One solid tapered wing instead of overlapping lash triangles.
            FaceStrip(g,t=>s*(inset+.381f*t),
                t=>T(Mathf.Min(1,t*1.101f))+.038f*S(t)+.086f*Smooth((t-.79f)/.21f),
                t=>T(Mathf.Min(1,t*1.101f))-.013f*S(t)+.086f*Smooth((t-.90f)/.10f),
                Ink,.034f,28,3,center);
        }

        static void CatMouth(FG g,bool sad)
        {
            if (sad)
            {
                FaceStrip(g,u=>.246f*u-.123f,u=>-.175f+.072f*Mathf.Sin(Mathf.PI*u),
                    u=>-.175f+.041f*Mathf.Sin(Mathf.PI*u),Ink,.010f,18,3);
                return;
            }
            float Lip(float x)=>-.094f-.023f*Mathf.Sin(Mathf.PI*Mathf.Abs(x)/.147f);
            float Jaw(float x)=>-.094f-.197f*Mathf.Pow(Mathf.Max(0,1-x*x/(.147f*.147f)),.84f);
            FaceStrip(g,u=>Mathf.Lerp(-.147f,.147f,u),u=>Lip((2*u-1)*.147f),
                u=>Jaw((2*u-1)*.147f),Ink,.007f,24,8,default,(u,v)=>C.Lerp(Hex(0x652343),Ink,Smooth(v*2f)));
            FaceStrip(g,u=>Mathf.Lerp(-.104f,.104f,u),
                u=>-.211f+.035f*Mathf.Sin(u*Mathf.PI),u=>Jaw((2*u-1)*.104f)+.017f,
                Pink,.014f,20,5,default,(u,v)=>C.Lerp(Hex(0xFFA096),Pink,v));
            Dot(g,-.040f,-.211f,.025f,.011f,Hex(0xFFB7B6),.018f,default,12);
            foreach (int s in new[]{-1,1})
            {
                FaceStrip(g,u=>s*(.061f+.058f*u),u=>Lip(.061f+.058f*u),
                    u=>-.174f+.063f*Mathf.Pow(Mathf.Abs(2*u-1),1.38f),White,.017f,10,3);
                g.Arc(Cheek(0,-.090f,.011f),Cheek(.044f*s,-.137f,.013f),
                    Cheek(.129f*s,-.120f,.010f),Cheek(.153f*s,-.076f,.010f),
                    .011f,.009f,Ink,0,Flat,13,6);
                g.Arc(Cheek(.117f*s,-.078f,.008f),Cheek(.141f*s,-.062f,.008f),
                    Cheek(.165f*s,-.069f,.008f),Cheek(.172f*s,-.093f,.008f),.002f,.005f,Ink,0,Flat,8,5);
            }
        }

        static void CatEar(FG g,int s)
        {
            C fur=s<0?Orange:FurBlack;
            V Point(float t,float angle)
            {
                float taper=Mathf.Pow(1f-t,.65f);
                return new V(s*(.118f*t+.039f*Mathf.Sin(t*Mathf.PI)+.197f*taper*Mathf.Sin(angle)),
                    t*.417f,.023f*t-.143f*taper*Mathf.Cos(angle));
            }
            g.Grid(23,15,(u,t)=>{
                float a=Tau*u;
                V n=new V(s*Mathf.Sin(a),.26f+.18f*t,1.3f*-Mathf.Cos(a));
                return new Surface(Point(t,a),n,C.Lerp(fur,Cream,.15f*t));
            },.009f,Soft);
            // Round the underside into the crown so an ear can swivel outward.
            g.Grid(23,3,(u,v)=>{
                V rim=Point(0,u*Tau);
                float a=v*Mathf.PI*.5f;
                V p=rim*Mathf.Cos(a)-V.up*(.114f*Mathf.Sin(a));
                V n=new V(p.x,p.y*2.4f,p.z*1.9f);
                return new Surface(p,n,fur);
            },.008f,Soft);
            void Inner(float top,float spread,float depth,Func<float,C> color)
            {
                g.Grid(12,10,(u,v)=>{
                    float a=(u-.5f)*spread*(1-.65f*Mathf.Pow(v,3));
                    V p=Point(.09f+v*(top-.09f),a);
                    return new Surface(p+V.back*depth,new V(s*Mathf.Sin(a),.15f,-1),color(v));
                },0,Soft);
            }
            Inner(.90f,1.95f,.007f,t=>Cocoa);
            Inner(.83f,1.56f,.012f,t=>C.Lerp(Hex(0xFFC3AC),Hex(0xF44F78),t));
            for(int i=0;i<2;i++)
            {
                float x=(i*.067f-.056f)*s;
                g.Arc(new V(x,.064f,-.125f),new V(x,.122f,-.158f),
                    new V(x+s*.040f,.145f,-.145f),new V(x+s*.089f,.190f-.055f*i,-.123f),
                    .046f,.001f,i==0?White:Cream,.003f,Soft,8,7);
            }
            if (s>0)
            {
                // A single gold ear cuff distinguishes the dark ear from the band.
                V edge=Point(.55f,Mathf.PI*.5f);
                g.Ring(edge+new V(.009f,0,-.020f),new V(.039f,.004f,.023f),
                    new V(0,.039f,-.014f),.013f,CatGold,.004f,Enamel,18,6);
            }
        }

        static void CatFeet(FG g)
        {
            foreach (int s in new[]{-1,1})
            {
                V basePoint=new V(.161f*s,.121f,-.105f);
                V angles=new V(0,-s*10,0);
                V Shoe(float x,float y,float z)=>basePoint+Quaternion.Euler(angles)*new V(s*x,y,z);
                g.Blob(Shoe(0,.094f,.088f),new V(.132f,.181f,.131f),Night,.009f,Soft,.78f,14,angles);
                g.Blob(Shoe(0,-.063f,-.025f),new V(.150f,.047f,.199f),Ink,.008f,Soft,.49f,16,angles);
                g.Blob(Shoe(0,-.041f,-.025f),new V(.152f,.041f,.202f),Cream,.003f,Soft,.50f,16,angles);
                g.Blob(Shoe(0,.022f,-.016f),new V(.144f,.092f,.191f),Sun,.006f,Satin,.63f,18,angles);
                g.Blob(Shoe(0,.004f,-.129f),new V(.139f,.060f,.100f),White,.004f,Soft,.69f,16,angles);
                g.Blob(Shoe(0,.053f,-.020f),new V(.091f,.063f,.116f),Ink,.004f,Soft,.83f,14,angles);
                for (int i=0;i<2;i++)
                    g.Blob(Shoe(0,.111f-i*.018f,-.037f-i*.045f),new V(.069f,.012f,.015f),
                        Mint,0,Soft,.73f,10,angles);
                g.Arc(Shoe(.136f,.015f,-.096f),Shoe(.167f,.018f,-.041f),
                    Shoe(.151f,.052f,.013f),Shoe(.13f,.084f,.089f),.013f,.023f,Night,.002f,Soft,9,6);
                g.Blob(Shoe(0,.041f,.171f),new V(.066f,.038f,.018f),Sea,.003f,Satin,.55f,10,angles);
            }
        }

        static void CatHoodie(FG g)
        {
            g.Blob(new V(0,.155f,.031f),new V(.306f,.288f,.247f),Night,.011f,Soft,.76f,22,
                default,(p,u)=>C.Lerp(Night,Slate,.8f*Mathf.Abs(u.x)));
            g.Blob(new V(0,.001f,.009f),new V(.303f,.074f,.239f),Ink,.006f,Soft,.66f,16);
            g.Pipe(t=>new V(0,.010f,.010f)+SuperPoint(new V(Mathf.Cos(t*Tau),0,Mathf.Sin(t*Tau)),
                new V(.304f,0,.241f),.66f),t=>.013f,t=>Sun,.002f,Soft,28,6,true);
            // Padded hood, a darker lining and two tapered folds over the shoulders.
            g.Blob(new V(0,.297f,.180f),new V(.364f,.190f,.243f),Sun,.011f,Soft,.76f,22,
                default,(p,u)=>C.Lerp(CatGold,Sun,Smooth(u.y+.68f)));
            g.Blob(new V(0,.357f,.009f),new V(.366f,.148f,.283f),Ink,.009f,Soft,.81f,20);
            foreach(int s in new[]{-1,1})
            {
                V collar=new V(.029f*s,.277f,-.271f);
                g.Arc(collar,new V(.294f*s,.365f,-.324f),new V(.418f*s,.402f,-.021f),
                    new V(.255f*s,.341f,.227f),.035f,.113f,Sun,.007f,Satin,18,9);
                g.Blob(collar,new V(.038f,.035f,.035f),Sun,.004f,Satin,1f,10);
                g.Arc(new V(.091f*s,.263f,-.277f),new V(.212f*s,.298f,-.301f),
                    new V(.324f*s,.321f,-.219f),new V(.355f*s,.323f,-.106f),.009f,.020f,CatGold,.002f,Soft,12,6);
                V eyelet=new V(.155f*s,.313f,-.318f);
                V tip=new V(.152f*s,s<0?.121f:.096f,-.222f);
                g.Blob(eyelet,new V(.028f,.027f,.020f),Night,.002f,Satin,.88f,10);
                g.Arc(eyelet+V.back*.017f,new V(.188f*s,.245f,-.335f),
                    new V(.118f*s,.173f,-.225f),tip,.015f,.012f,White,.003f,Soft,12,6);
                g.Blob(tip,new V(.019f,.031f,.017f),CatGold,.004f,Enamel,.53f,10);
                g.Arc(new V(.082f*s,.043f,-.211f),new V(.180f*s,.072f,-.204f),
                    new V(.213f*s,.095f,-.167f),new V(.262f*s,.170f,-.117f),.013f,.010f,Sea,.002f,Soft,11,6);
            }
            g.Blob(new V(0,.122f,-.218f),new V(.019f,.142f,.012f),Slate,.003f,Satin,.52f,10);
            g.Prism(new V(0,.178f,-.240f),new V(.112f,.113f,.018f),Ink,4,.005f,Satin);
            g.Prism(new V(0,.178f,-.262f),new V(.090f,.091f,.012f),Mint,4,.004f,Enamel);
            foreach(int s in new[]{-1,1})
                g.Blob(new V(s*.022f,.178f,-.277f),new V(.013f,.028f,.007f),Ink,0,Flat,.49f,8);

            // The hood has its own folded hem and winged badge on the back.
            g.Arc(new V(-.330f,.286f,.283f),new V(-.260f,.076f,.381f),
                new V(.260f,.076f,.381f),new V(.330f,.286f,.283f),.026f,.026f,CatGold,.004f,Soft,21,7);
            foreach(int s in new[]{-1,1})
                g.Arc(new V(.079f*s,.274f,.411f),new V(.166f*s,.287f,.408f),
                    new V(.219f*s,.334f,.397f),new V(.274f*s,.354f,.357f),.025f,.004f,Ink,.003f,Soft,10,6);
            g.Prism(new V(0,.307f,.418f),new V(.135f,.124f,.013f),Ink,4,.005f,Soft);
            g.Prism(new V(0,.307f,.435f),new V(.093f,.086f,.009f),Mint,4,.002f,Soft);
            foreach(int s in new[]{-1,1})
                g.Blob(new V(s*.022f,.307f,.446f),new V(.013f,.028f,.007f),Ink,0,Flat,.45f,8);
        }

        static void CatSleeve(FG g,int s)
        {
            g.Blob(new V(0,-.092f,0),new V(.135f,.184f,.139f),Sun,.011f,Satin,.77f,18);
            for(int i=0;i<2;i++)
            {
                float h=-.044f-i*.064f;
                g.Arc(new V(.081f*s,h+.027f,.082f),new V(.176f*s,h,-.014f),
                    new V(.143f*s,h-.025f,-.118f),new V(.014f*s,h-.049f,-.139f),
                    .021f,.016f,Ink,.001f,Soft,12,6);
            }
        }

        static void CatPaw(FG g,int s)
        {
            g.Blob(new V(0,-.029f,0),new V(.127f,.12f,.128f),Sun,.007f,Satin,.75f,14);
            g.Blob(new V(0,-.103f,0),new V(.132f,.065f,.124f),Night,.008f,Soft,.61f,14);
            g.Ring(new V(0,-.089f,0),V.right*.132f,V.forward*.124f,.012f,Mint,.002f,Satin,18,6);
            g.Blob(new V(0,-.188f,0),new V(.126f,.119f,.104f),Cream,.009f,Soft,.90f,16);
            for(int i=-1;i<=1;i++)
            {
                V toe = new V(i*.074f,-.286f+.020f*Mathf.Abs(i),-.017f);
                V rot = new V(0,0,i*13f);
                g.Blob(toe,new V(.057f,.073f,.077f),White,.005f,Soft,.88f,12,rot);
                g.Blob(toe+new V(i*.004f,-.008f,-.069f),new V(.030f,.038f,.015f),Pink,.002f,Satin,.93f,10,rot);
            }
            g.Blob(new V(-s*.111f,-.189f,-.021f),new V(.058f,.064f,.070f),Cream,.005f,Soft,.91f,12);
            g.Blob(new V(-s*.117f,-.195f,-.080f),new V(.026f,.031f,.016f),Pink,0,Satin,.81f,10);
            g.Blob(new V(0,-.185f,-.100f),new V(.067f,.041f,.015f),Pink,.002f,Satin,.81f,12);
            g.Blob(new V(0,-.216f,-.096f),new V(.042f,.031f,.021f),Pink,.002f,Satin,.91f,12);
        }

        static void CatTail(FG g)
        {
            V Curve(float t)=>Bezier(V.zero,new V(.182f,-.050f,.407f),
                new V(.446f,-.012f,.271f),CatTailBend,t);
            g.Pipe(Curve,t=>.059f+.029f*t,t=>t>.80f?Orange:t>.56f?FurBlack:
                t>.33f?Orange:Cream,.008f,Soft,25,11);
            g.Blob(CatTailBend,V.one*.091f,Orange,.003f,Soft,1f,12);
        }

        static void CatTailTip(FG g)
        {
            V Curl(float t)
            {
                float a=-.62f+2.16f*t;
                return new V(.18f*(Mathf.Cos(a)-Mathf.Cos(-.62f)),
                    .175f*(Mathf.Sin(a)-Mathf.Sin(-.62f)),-.053f*t);
            }
            g.Pipe(Curl,t=>.088f+.008f*Mathf.Sin(Mathf.PI*t),
                t=>t>.66f?Cream:t>.36f?FurBlack:Orange,.007f,Soft,24,11);
            g.Blob(Curl(1),V.one*.088f,Cream,.006f,Soft,1f,14);
        }
    }
}

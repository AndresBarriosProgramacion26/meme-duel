using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // A citrus bathhouse theme ties together the mandarin, robe and milk tea.
        static readonly C Flan=Hex(0xD9843C), Malt=Hex(0xAA502B), Biscuit=Hex(0xFFBF77),
            Chocolat=Hex(0x703338), Plum=Hex(0x3B1D37), Peacock=Hex(0x0EA399),
            YuzuTeal=Hex(0x076374), YuzuJade=Hex(0x24D5AE), YuzuGold=Hex(0xFFBF49),
            YuzuCoral=Hex(0xFF8055), YuzuLime=Hex(0xB9F64C), YuzuAqua=Hex(0xC3F8E8);
        static readonly V YuzuDrinkHome=new V(0,.278f,-.106f), YuzuStrawTip=new V(-.025f,.221f,-.535f);
        Transform shades, drink;

        void BuildYuzu()
        {
            Joint(root,"Paddling paws",V.zero,YuzuFeet,sole:true);
            spine=Joint(root,"Bathrobe",new V(0,.245f,0),YuzuBody);
            face=Joint(spine,"Capybara",new V(0,.712f,0),YuzuFace);
            shades=Joint(face,"Low riders",new V(0,.115f,.02f),YuzuShades);
            flourish=Joint(face,"Citrus",new V(.01f,.519f,.032f),YuzuOrange);
            drink=Joint(spine,"Citrus milk tea",YuzuDrinkHome,YuzuDrink);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                ears[i]=Joint(face,"Round ear " + i,new V(s*.398f,.275f,.055f),g=>YuzuEar(g,s));
                V center=new V(.247f*s,.155f,-.359f);
                eyes[i]=Joint(face,"Sleepy eye " + i,center,g=>YuzuEye(g,s,false));
                eyelids[i]=Joint(face,"Contented eye " + i,center,g=>YuzuEye(g,s,true));
            }
            grin=Joint(face,"Buck teeth",V.zero,g=>YuzuSmile(g,false));
            frown=Joint(face,"Grimace",V.zero,g=>YuzuSmile(g,true));
        }

        static void YuzuFeet(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V heel=new V(.31f*s,.158f,-.122f);
                g.Blob(heel+new V(.037f*s,.084f,.148f),new V(.207f,.210f,.276f),Flan,.010f,Soft,.83f,20);
                g.Blob(heel,new V(.148f,.130f,.208f),Malt,.011f,Soft,.86f,20,new V(-8,-s*22,0));
                g.Blob(heel+new V(s*.029f,-.014f,-.124f),new V(.126f,.098f,.091f),Chocolat,.005f,Soft,.78f);
                for(int i=-1;i<=1;i++)
                {
                    V toe=heel+new V(s*(.049f+.065f*i),-.051f+.01f*Mathf.Abs(i),-.179f+.021f*i);
                    g.Blob(toe,new V(.043f,.057f,.071f),Plum,.004f,Satin,.76f,12);
                }
            }
        }

        static readonly V CoatCenter=new V(0,.19f,.055f), CoatRadius=new V(.463f,.410f,.366f);
        const float CoatPower=.815f;

        static void YuzuBody(FG g)
        {
            // The deep jade coat shows below the towel and wraps around to a citrus crest.
            g.Blob(CoatCenter,CoatRadius,Peacock,
                .010f,Soft,CoatPower,30,default,(p,u)=>C.Lerp(YuzuTeal,Peacock,Smooth(.82f+u.y)));
            g.Blob(new V(0,.14f,-.192f),new V(.30f,.29f,.143f),YuzuJade,.004f,Soft,.85f,20);
            g.Ring(new V(0,.335f,.048f),V.right*.416f,V.forward*.328f,.112f,Cream,.007f,Soft,32,12);
            g.Ring(new V(0,.291f,.047f),V.right*.502f,V.forward*.410f,.031f,Peacock,.003f,Soft,32);
            g.Ring(new V(0,.350f,.05f),V.right*.517f,V.forward*.433f,.021f,YuzuAqua,0,Soft,32);

            foreach(int s in new[]{-1,1})
            {
                V collar=new V(s*.402f,.338f,-.166f);
                V fold=new V(s*.199f,-.051f,-.308f);
                g.Arc(collar,new V(s*.368f,.319f,-.305f),new V(s*.26f,.043f,-.362f),
                    fold,.097f,.071f,Cream,.005f,Soft,14,10);
                g.Blob(fold,new V(.073f,.041f,.071f),Cream,.003f,Soft,.68f,12,new V(0,0,-s*25));
                g.Arc(collar+new V(.033f*s,.008f,.014f),new V(s*.395f,.30f,-.405f),
                    new V(s*.281f,.07f,-.448f),fold+new V(.016f*s,-.019f,-.058f),
                    .021f,.015f,YuzuJade,0,Soft,10,6);
                // Follow the curved back so the embroidery stays flush in profile.
                V YuzuWave(float t,float x,float y)
                {
                    V p=Bezier(new V(x,-.050f,0),new V(.255f,-.028f,0),
                        new V(.29f,y,0),new V(.433f,y+.035f,0),t);
                    const float power=2f/.815f;
                    float z=1-Mathf.Pow(p.x/.463f,power)-Mathf.Pow(Mathf.Abs(p.y-.19f)/.410f,power);
                    return new V(s*p.x,p.y,.055f+.366f*Mathf.Pow(Mathf.Max(z,0),1/power));
                }
                g.Pipe(t=>YuzuWave(t,.058f,.157f),t=>.021f-.015f*t,t=>YuzuJade,.001f,Soft,14,6);
                g.Pipe(t=>YuzuWave(t,.161f,.101f),t=>.011f-.008f*t,t=>YuzuAqua,0,Soft,12,5);
            }
            YuzuSlice(g,new V(0,.116f,.414f),.138f,1);
        }

        // Raised white pith with six individually inset wedges on the robe and cup.
        static void YuzuSlice(FG g,V center,float radius,int side)
        {
            V front=V.forward*side*radius;
            g.Prism(center,new V(radius,radius,.118f*radius),Cream,20,.003f,Soft);
            g.Prism(center+front*.133f,new V(.84f,.84f,.044f)*radius,Orange,18,.001f,Satin);
            for(int i=0;i<6;i++)
            {
                V ray=Quaternion.Euler(0,0,60*i+18)*V.up*(.84f*radius);
                V start=center+front*.190f;
                g.Arc(start,start+ray*.31f,start+ray*.63f,start+ray,
                    .064f*radius,.031f*radius,Cream,0,Flat,2,5);
            }
            g.Prism(center+front*.20f,new V(.148f,.148f,.035f)*radius,Cream,8,0,Soft);
            g.Blob(center+front*.24f+new V(.48f,.92f,0)*radius,new V(.51f,.21f,.10f)*radius,
                YuzuLime,.002f,Soft,.81f,12,new V(0,0,26));
        }

        static void YuzuFace(FG g)
        {
            g.Blob(V.zero,new V(.505f,.406f,.415f),Flan,.014f,Soft,.8f,40,
                default,(p,u)=>C.Lerp(Malt,Biscuit,.72f*Smooth((u.y+.70f)*.85f)));
            foreach(int s in new[]{-1,1})
            {
                var angle=new V(0,-s*36,0);
                var cheek=new V(s*.371f,-.118f,-.266f);
                g.Blob(cheek,new V(.119f,.061f,.048f),YuzuCoral,0,Soft,.84f,18,angle);
                for(int k=-1;k<=1;k++)
                {
                    V dash=cheek+Quaternion.Euler(angle)*new V(.035f*k,.002f,-.047f);
                    g.Blob(dash,new V(.008f,.021f,.005f),Biscuit,0,Flat,.72f,9,new V(0,-s*36,-21));
                }
                g.Arc(new V(s*.171f,.246f,-.329f),new V(s*.203f,.268f,-.317f),
                    new V(s*.257f,.263f,-.302f),new V(s*.302f,.232f,-.284f),
                    .021f,.009f,Chocolat,.001f,Soft,9,7);
                // Side tufts break up the round head on the three-quarter view.
                g.Arc(new V(.433f*s,.046f,.064f),new V(.475f*s,.044f,.032f),
                    new V(.512f*s,-.022f,.093f),new V(.544f*s,-.052f,.125f),
                    .069f,.004f,Flan,.001f,Soft,8,8);
                g.Arc(new V(.432f*s,-.022f,.034f),new V(.463f*s,-.054f,.041f),
                    new V(.495f*s,-.091f,.071f),new V(.522f*s,-.126f,.112f),
                    .060f,.003f,Flan,.001f,Soft,8,8);
            }
            // Long capybara snout with rounded jowls, a wet nose and divided upper lip.
            g.Blob(new V(0,-.136f,-.363f),new V(.284f,.184f,.222f),Chocolat,.007f,Soft,.76f,28,
                default,(p,u)=>C.Lerp(Chocolat,Malt,.89f*Smooth(u.y+.56f)));
            foreach(int s in new[]{-1,1})
            {
                var cheek=new V(s*.12f,-.173f,-.493f);
                g.Blob(cheek,new V(.136f,.091f,.091f),Hex(0xA85735),.002f,Soft,.84f,18,new V(0,-s*19,0));
                for(int k=0;k<3;k++)
                {
                    V dot=new V(s*(.168f+.034f*k),-.166f+.024f*(k%2),-.580f+.021f*k);
                    g.Blob(dot,V.one*(.012f-k*.001f),Chocolat,0,Flat,1f,8);
                }
            }
            g.Blob(new V(0,-.094f,-.555f),new V(.197f,.082f,.071f),Plum,.004f,Satin,.76f,24,
                default,(p,u)=>C.Lerp(Plum,Chocolat,Smooth(.18f+u.y)));
            foreach(int s in new[]{-1,1})
            {
                g.Blob(new V(s*.113f,-.088f,-.615f),new V(.033f,.038f,.016f),
                    Ink,0,Soft,.81f,14,new V(0,-s*21,s*19));
                g.Blob(new V(s*.108f,-.052f,-.610f),new V(.027f,.008f,.008f),
                    Hex(0xEB9180),0,Satin,.86f,10,new V(0,-s*19,s*11));
            }
            g.Arc(new V(0,-.113f,-.617f),new V(0,-.134f,-.628f),new V(0,-.163f,-.592f),
                new V(0,-.190f,-.586f),.012f,.010f,Plum,0,Flat,8,6);
            for(int k=-1;k<=1;k++)
            {
                V start=new V(.059f*k,.351f,-.139f);
                g.Arc(start,start+new V(0,.044f,-.019f),start+new V(.04f,.063f,-.01f),
                    start+new V(.064f,.075f,.044f),.046f,.003f,Biscuit,.002f,Soft,9,7);
            }
        }

        static void YuzuEar(FG g,int s)
        {
            var tilt=new V(0,-s*18,-s*25);
            g.Blob(V.zero,new V(.124f,.14f,.099f),Chocolat,.009f,Soft,.83f,20,tilt);
            g.Blob(new V(.015f*s,.017f,-.058f),new V(.097f,.111f,.051f),Malt,.003f,Soft,.81f,16,tilt);
            g.Blob(new V(.024f*s,.023f,-.097f),new V(.073f,.084f,.023f),YuzuCoral,0,Soft,.91f,16,tilt);
            g.Blob(new V(.019f*s,-.021f,-.119f),new V(.045f,.021f,.014f),Biscuit,0,Soft,.75f,12,tilt);
        }

        static void YuzuEye(FG g,int s,bool closed)
        {
            var tilt=new V(0,-s*23,0);
            var rotation=Quaternion.Euler(tilt);
            V YuzuPoint(float x,float y,float z)=>rotation*new V(x,y,z);
            if (closed)
            {
                g.Arc(YuzuPoint(-.078f,-.005f,-.039f),YuzuPoint(-.049f,.052f,-.048f),
                    YuzuPoint(.053f,.052f,-.048f),YuzuPoint(.078f,-.005f,-.039f),
                    .016f,.014f,Ink,0,Flat,10,7);
                return;
            }
            // Relaxed lids sit just above the low-riding glasses even in the table view.
            g.Blob(V.zero,new V(.073f,.073f,.043f),Ink,.003f,Satin,.79f,18,tilt);
            g.Blob(YuzuPoint(0,-.011f,-.036f),new V(.059f,.057f,.019f),Chocolat,0,Satin,.9f,16,tilt,
                (p,u)=>C.Lerp(YuzuGold,Plum,Smooth(.77f+u.y*.83f)));
            g.Blob(YuzuPoint(-s*.006f,.008f,-.05f),new V(.041f,.042f,.012f),Ink,0,Satin,.88f,14,tilt);
            g.Arc(YuzuPoint(-s*.069f,.043f,-.027f),YuzuPoint(-s*.028f,.056f,-.065f),
                YuzuPoint(s*.023f,.051f,-.068f),YuzuPoint(s*.092f,.026f,-.021f),
                .012f,.009f,Ink,0,Flat,9,6);
            g.Blob(YuzuPoint(-.024f,.021f,-.061f),V.one*.019f,Cream,0,Flat,1f,10);
            g.Blob(YuzuPoint(.022f,-.005f,-.063f),V.one*.008f,YuzuAqua,0,Flat,1f,8);
        }

        static void YuzuSmile(FG g,bool sad)
        {
            if (sad)
            {
                g.Blob(new V(0,-.216f,-.563f),new V(.062f,.045f,.032f),Plum,0,Soft,.77f,16);
                g.Blob(new V(0,-.235f,-.591f),new V(.038f,.016f,.006f),YuzuCoral,0,Soft,.81f,12);
                return;
            }
            g.Blob(new V(0,-.219f,-.562f),new V(.102f,.053f,.029f),Plum,.003f,Soft,.85f,18);
            g.Blob(new V(0,-.249f,-.580f),new V(.061f,.021f,.009f),Pink,0,Soft,.85f,14);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(0,-.177f,-.592f),new V(s*.043f,-.211f,-.604f),
                    new V(s*.115f,-.21f,-.590f),new V(s*.148f,-.174f,-.584f),
                    .011f,.009f,Ink,0,Flat,10,6);
                g.Blob(new V(s*.030f,-.211f,-.592f),new V(.028f,.032f,.016f),Cream,
                    .002f,Soft,.49f,12,new V(9,0,-s*4));
            }
        }

        static void YuzuShades(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                var angle=new V(-6,-s*24,s*3);
                var rotation=Quaternion.Euler(angle);
                var center=new V(.255f*s,-.118f,-.445f);
                V YuzuPoint(float x,float y,float z)=>center+rotation*new V(x,y,z);
                g.Blob(center,new V(.216f,.112f,.045f),Ink,.007f,Enamel,.61f,24,angle);
                g.Blob(YuzuPoint(0,0,-.039f),new V(.192f,.095f,.019f),YuzuGold,.002f,Enamel,.63f,24,angle);
                g.Blob(YuzuPoint(0,.004f,-.048f),new V(.183f,.085f,.018f),Night,0,Enamel,.62f,24,angle,
                    (p,u)=>C.Lerp(Hex(0xE365AE),Hex(0x261454),Smooth(.6f+.62f*u.y)));
                g.Blob(YuzuPoint(0,.086f,-.017f),new V(.233f,.024f,.05f),Ink,.005f,Satin,.47f,18,angle);
                var stripeAngle=(rotation*Quaternion.Euler(0,0,-31)).eulerAngles;
                g.Blob(YuzuPoint(-.060f,.004f,-.067f),new V(.019f,.069f,.004f),Sky,0,Flat,.48f,12,stripeAngle);
                g.Blob(YuzuPoint(-.008f,.006f,-.069f),new V(.008f,.066f,.004f),White,0,Flat,.48f,10,stripeAngle);
                V hinge=YuzuPoint(s*.199f,.076f,-.003f);
                g.Arc(hinge,new V(s*.536f,-.01f,-.249f),new V(s*.526f,.068f,-.044f),
                    new V(s*.435f,.091f,.129f),.031f,.022f,Ink,.004f,Enamel,13,8);
                g.Arc(hinge+new V(s*.021f,.012f,0),new V(s*.559f,.007f,-.249f),
                    new V(s*.547f,.075f,-.067f),new V(s*.450f,.110f,.117f),
                    .010f,.008f,YuzuGold,0,Satin,13,6);
                g.Prism(YuzuPoint(s*.206f,.081f,-.052f),new V(.027f,.024f,.025f),YuzuGold,4,.002f,Enamel,angle);
            }
            g.Arc(new V(-.093f,-.044f,-.505f),new V(-.047f,-.012f,-.538f),
                new V(.047f,-.012f,-.538f),new V(.093f,-.044f,-.505f),
                .017f,.017f,Ink,.004f,Satin);
        }

        static void YuzuOrange(FG g)
        {
            // A fluted mandarin with a recessed stem and folded, tapered leaves.
            g.Grid(40,16,(u,v)=>{
                float a=u*Tau, b=(v-.5f)*Mathf.PI;
                float x=Mathf.Sin(a), z=-Mathf.Cos(a), h=Mathf.Sin(b), ring=Mathf.Cos(b);
                float ridge=.978f+.023f*Mathf.Cos(8*a);
                float r=.196f*ring*ridge;
                V p=new V(x*r,.158f*h-.036f*Mathf.Pow(Mathf.Abs(h),10),z*r);
                V n=new V((x+.11f*z*Mathf.Sin(8*a))*ring,h,(z-.11f*x*Mathf.Sin(8*a))*ring);
                C peel=C.Lerp(Tea,Orange,Smooth((v-.16f)*2.2f));
                return new Surface(p,n,C.Lerp(peel,YuzuGold,.67f*Smooth(2*v-1)));
            },.009f,Satin);
            g.Blob(new V(0,.125f,0),new V(.044f,.026f,.044f),YuzuTeal,.002f,Soft,1,12);
            g.Arc(new V(0,.119f,0),new V(0,.163f,0),new V(.014f,.172f,0),
                new V(.026f,.179f,0),.015f,.009f,Chocolat,.003f,Soft,7,6);
            foreach(int s in new[]{-1,1})
            {
                float size=s==1?1f:.78f;
                V YuzuMidrib(float t)=>new V(s*.238f*t*size,.144f+size*(.080f*t+.042f*Mathf.Sin(t*3.7f)),
                    -.077f*s*t+.018f*Mathf.Sin(t*Tau));
                // Each blade is a closed mesh with a crease along the midrib.
                g.Grid(12,11,(u,t)=>{
                    float width=Mathf.Sin(t*Mathf.PI)*size;
                    float cs=Mathf.Cos(u*Tau), sn=Mathf.Sin(u*Tau);
                    V p=YuzuMidrib(t)+width*new V(.017f*cs,.016f*sn-.019f*Mathf.Abs(cs)+.026f*cs,.071f*cs);
                    V n=new V(-s*.24f*sn,sn,.28f*cs-.36f*sn+.36f*sn*(cs>0?1:-1));
                    return new Surface(p,n,C.Lerp(Hex(0x05894F),YuzuLime,Smooth(.08f+t*.87f+cs*.16f)));
                },.004f,Satin);
                g.Pipe(t=>YuzuMidrib(t)+V.up*(.017f*size*Mathf.Sin(t*Mathf.PI)),
                    t=>.005f*(1-t),t=>YuzuLime,0,Soft,10,5);
            }
            g.Blob(new V(-.087f,.077f,-.129f),new V(.036f,.015f,.009f),Sun,0,Flat,.74f,12,new V(12,37,29));
            g.Blob(new V(-.036f,.094f,-.141f),V.one*.012f,Cream,0,Flat,1f,9);
        }

        static void YuzuDrink(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                // Wide sleeves and turned-back cuffs travel with the forepaws on a sip.
                V YuzuSleeve(float t)=>Bezier(new V(s*.322f,.011f,-.022f),new V(s*.515f,-.091f,-.132f),
                    new V(s*.371f,-.137f,-.291f),new V(s*.181f,-.112f,-.352f),t);
                g.Pipe(t=>YuzuSleeve(.57f+.43f*t),t=>.108f-.021f*t,t=>Flan,.005f,Soft,8,12);
                g.Pipe(t=>YuzuSleeve(.63f*t),t=>.114f+.022f*Smooth(t*3)-.016f*Smooth(6*t-4),
                    t=>C.Lerp(Peacock,YuzuTeal,.35f*Smooth(t)),.004f,Soft,14,16);
                g.Pipe(t=>YuzuSleeve(.51f+.28f*t),t=>.088f+.065f*Mathf.Pow(4*t*(1-t),.36f),
                    t=>C.Lerp(YuzuAqua,Cream,Smooth(t*2)),.004f,Soft,12,16);
                g.Pipe(t=>YuzuSleeve(.61f+.055f*t),t=>.156f,t=>YuzuJade,.001f,Soft,2,16);
                g.Blob(new V(s*.178f,-.097f,-.364f),new V(.110f,.096f,.099f),Chocolat,
                    .004f,Soft,.836f,16,new V(0,-s*34,0));
                for(int i=-1;i<=1;i++)
                    g.Blob(new V(.155f*s,-.101f+i*.045f,-.443f),new V(.056f,.033f,.044f),
                        Plum,.003f,Soft,.80f,12,new V(0,-s*18,-s*10));
            }
            V cup=new V(0,-.105f,-.403f);
            g.Grid(28,9,(u,v)=>{
                float angle=u*Tau;
                V rim=new V(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                C tea=C.Lerp(Hex(0xE28138),Hex(0xFFE9AC),Smooth(.04f+v*1.21f));
                return new Surface(cup+rim*(.118f+.037f*v)+V.up*(v-.5f)*.322f,rim-.115f*V.up,tea);
            },.005f,Satin);
            g.Blob(cup+V.down*.159f,new V(.121f,.014f,.121f),YuzuTeal,.002f,Satin,.78f,18);
            for(int i=0;i<12;i++)
            {
                float a=(i+.17f)*Tau/12;
                V rim=new V(Mathf.Sin(a),0,-Mathf.Cos(a));
                V pearl=cup+.115f*rim+new V(0,-.125f+.014f*(i%2),0);
                g.Blob(pearl,V.one*.029f,Plum,0,Satin,1,10);
                g.Blob(pearl+.025f*rim+V.up*.009f,V.one*.006f,Biscuit,0,Flat,1,7);
            }
            g.Blob(cup+V.up*.159f,new V(.179f,.023f,.179f),YuzuJade,.004f,Satin,.73f,24);
            g.Ring(cup+V.up*.151f,V.right*.167f,V.forward*.167f,.016f,YuzuTeal,.002f);
            g.Blob(cup+V.up*.173f,new V(.151f,.042f,.151f),Cream,.003f,Satin,.75f,20);
            g.Prism(cup+new V(0,.018f,-.138f),new V(.091f,.090f,.012f),Peacock,16,.002f,Satin);
            YuzuSlice(g,cup+new V(0,.018f,-.152f),.074f,-1);
            g.Pipe(t=>V.Lerp(cup+new V(.056f,.185f,-.071f),YuzuStrawTip,t),
                t=>.022f,t=>Mathf.FloorToInt(t*7)%2==0?Pink:Cream,.002f,Satin,22,10);
            g.Blob(YuzuStrawTip,new V(.020f,.005f,.020f),Plum,0,Soft,1,10,new V(-18,0,28));
        }

        void PoseYuzu(float sway,float wave,float tilt,float recoil,float jab,float motion,float tired)
        {
            bool sip=reaction==Reaction.Tap||reaction==Reaction.Heal;
            bool exclaim=reaction==Reaction.Trap||reaction==Reaction.Extra||reaction==Reaction.Win;
            float lift=(sip||exclaim?Pulse(elapsed,.25f,1.16f):0f)*motion;
            float citrus=(exclaim?Pulse(elapsed,.37f,.67f):0f)*motion;
            shades.localRotation=Quaternion.Euler(46f*lift+36f*recoil-4f*tired,0,2*tilt);
            // Give the lower rims enough clearance for the wink and the guard squint.
            float guard=defending ? Pulse(defense.time+.069f,.193f,.617f)*motion : 0;
            shades.localPosition=new V(0,.115f+.061f*lift+.089f*guard+.065f*recoil,.02f);
            flourish.localPosition=new V(.01f+.012f*sway,.516f+.132f*citrus+.034f*recoil,.032f);
            flourish.localRotation=Quaternion.Euler(6f*tilt,-8f*wave,-4f*sway+10f*recoil+13f*citrus);
            drink.localRotation=Quaternion.Euler((sip?15f:9f)*lift+12f*jab-9f*recoil,0,2.4f*sway);
            drink.localPosition=YuzuDrinkHome;
            if(sip && lift>0)
            {
                // Nod into the straw. Match the moving lip in spine space even from a high table camera.
                float nod=14f+20f*Mathf.Clamp01((lookElevation-14f)/46f);
                face.localRotation*=Quaternion.Euler(-nod*lift,4f*lift,0);
                V lip=face.localPosition+face.localRotation*new V(-.012f,-.229f,-.600f);
                drink.localPosition=V.Lerp(YuzuDrinkHome,lip-drink.localRotation*YuzuStrawTip,lift);
            }
        }
    }
}

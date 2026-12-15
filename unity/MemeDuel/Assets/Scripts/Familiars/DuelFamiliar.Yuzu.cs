using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Yuzu enjoys a long soak. The towel, orange, folding shades and fruit
        // drink stay attached to four different joints when the animal moves.
        static readonly C Flan=Hex(0xD08242), Malt=Hex(0xA45129), Biscuit=Hex(0xFFBC70),
            Chocolat=Hex(0x633033), Plum=Hex(0x3B1D37), Peacock=Hex(0x0EA399);
        Transform shades, drink;

        void BuildYuzu()
        {
            Joint(root,"Paddling paws",V.zero,YuzuFeet);
            spine=Joint(root,"Towel",new V(0,.245f,0),YuzuBody);
            face=Joint(spine,"Capybara",new V(0,.712f,0),YuzuFace);
            shades=Joint(face,"Low riders",new V(0,.115f,.02f),YuzuShades);
            flourish=Joint(face,"Citrus",new V(.01f,.519f,.032f),YuzuOrange);
            drink=Joint(spine,"Yuzu soda",new V(0,.278f,-.106f),YuzuDrink);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                ears[i]=Joint(face,"Round ear " + i,new V(s*.371f,.241f,.062f),g=>YuzuEar(g,s));
                V center=new V(.264f*s,.073f,-.363f);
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

        static void YuzuBody(FG g)
        {
            g.Blob(new V(0,.19f,.055f),new V(.456f,.412f,.355f),Flan,
                .010f,Soft,.815f,30,default,(p,u)=>C.Lerp(Malt,Flan,Smooth(1.05f+u.y)));
            g.Blob(new V(0,.165f,-.192f),new V(.337f,.297f,.143f),Biscuit,.003f,Soft,.88f,24);
            g.Ring(new V(0,.335f,.048f),V.right*.41f,V.forward*.322f,.109f,White,.007f,Soft,32,13);
            g.Ring(new V(0,.284f,.047f),V.right*.486f,V.forward*.397f,.028f,Peacock,.003f,Soft,32);
            g.Ring(new V(0,.375f,.062f),V.right*.501f,V.forward*.415f,.029f,Mint,0,Soft,32);

            foreach(int s in new[]{-1,1})
            {
                V center=new V(.311f*s,.211f,-.235f);
                V tilt=new V(12,-s*9,-s*8);
                g.Blob(center,new V(.118f,.219f,.092f),White,.007f,Soft,.58f,20,tilt);
                g.Blob(center+new V(-s*.015f,-.141f,-.022f),new V(.115f,.023f,.094f),Peacock,
                    .001f,Soft,.5f,14,tilt);
                g.Blob(center+new V(-s*.019f,-.171f,-.022f),new V(.111f,.012f,.093f),Mint,
                    .001f,Soft,.5f,14,tilt);
            }
        }

        static void YuzuFace(FG g)
        {
            g.Blob(V.zero,new V(.494f,.399f,.402f),Flan,.014f,Soft,.8f,42,
                default,(p,u)=>C.Lerp(Malt,Biscuit,.63f*Smooth((u.y+.62f)*.87f)));
            foreach(int s in new[]{-1,1})
            {
                g.Blob(new V(s*.345f,-.079f,-.252f),new V(.115f,.061f,.077f),
                    Hex(0xF89058),0,Soft,.93f,18,new V(0,34*s,0));
                g.Arc(new V(s*.17f,.19f,-.368f),new V(s*.210f,.235f,-.365f),
                    new V(s*.274f,.235f,-.322f),new V(s*.320f,.186f,-.289f),
                    .014f,.006f,Chocolat,.002f,Soft);
            }
            // Long charcoal muzzle, separated nostrils and the center groove.
            g.Blob(new V(0,-.114f,-.348f),new V(.286f,.188f,.236f),Chocolat,.007f,Soft,.720f,30,
                default,(p,u)=>C.Lerp(Chocolat,Malt,.68f*Smooth(u.y+.18f)));
            g.Blob(new V(0,-.074f,-.528f),new V(.219f,.097f,.082f),Chocolat,.005f,Satin,.71f,24);
            foreach(int s in new[]{-1,1})
            {
                g.Blob(new V(s*.130f,-.062f,-.597f),new V(.037f,.041f,.015f),Plum,
                    0,Satin,.89f,16,new V(0,s*18,s*14));
                g.Blob(new V(s*.122f,-.051f,-.608f),new V(.018f,.017f,.006f),Ink,0,Flat,.89f,12);
                for(int k=0;k<3;k++)
                {
                    float j=k*.022f;
                    g.Blob(new V(s*(.157f+j),-.179f+.011f*(k%2),-.544f+j*.76f),
                        V.one*(.007f-k*.0007f),Plum,0,Flat,1f,9);
                }
            }
            g.Arc(new V(0,-.073f,-.607f),new V(0,-.110f,-.624f),new V(0,-.155f,-.593f),
                new V(0,-.18f,-.581f),.009f,.008f,Plum,0,Flat);
            for(int k=-1;k<=1;k++)
                g.Arc(new V(.037f*k,.337f,-.120f),new V(.043f*k,.36f,-.125f),
                    new V(.055f*k,.386f,-.12f),new V(.074f*k,.405f,-.108f),
                    .029f,.003f,Biscuit,.002f,Soft,9);
        }

        static void YuzuEar(FG g,int s)
        {
            g.Blob(V.zero,new V(.116f,.135f,.091f),Chocolat,.011f,Soft,.83f,22,new V(0,-s*18,-s*25));
            g.Blob(new V(.018f*s,.017f,-.061f),new V(.096f,.101f,.045f),Malt,.004f,Soft,.81f,18);
            g.Blob(new V(.023f*s,.018f,-.093f),new V(.069f,.076f,.023f),Hex(0xE58564),0,Soft,.91f,16);
            g.Blob(new V(.005f*s,-.014f,-.111f),new V(.032f,.016f,.014f),Biscuit,0,Soft,.75f,12);
        }

        static void YuzuEye(FG g,int s,bool closed)
        {
            if (closed)
            {
                g.Arc(new V(-.076f,0,-.039f),new V(-.049f,.054f,-.024f),
                    new V(.053f,.054f,-.024f),new V(.076f,0,-.039f),.011f,.009f,Ink,0,Flat);
                return;
            }
            g.Blob(V.zero,new V(.049f,.055f,.032f),Ink,.004f,Satin,.86f,16,new V(0,-s*23,0));
            g.Blob(new V(-.014f,.018f,-.027f),new V(.015f,.014f,.009f),Cream,0,Flat,1f,10);
        }

        static void YuzuSmile(FG g,bool sad)
        {
            if (sad)
            {
                g.Blob(new V(0,-.213f,-.560f),new V(.056f,.032f,.021f),Plum,0,Soft,.66f,14);
                return;
            }
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(0,-.178f,-.580f),new V(s*.046f,-.211f,-.58f),
                    new V(s*.095f,-.209f,-.555f),new V(s*.135f,-.178f,-.553f),.009f,.007f,Ink,0,Flat);
                g.Blob(new V(s*.025f,-.217f,-.558f),new V(.023f,.027f,.018f),Cream,
                    .003f,Soft,.53f,12,new V(13,0,-s*4));
            }
        }

        static void YuzuShades(FG g)
        {
            foreach (int s in new[]{-1,1})
            {
                var angle=new V(0,-s*19,s*4);
                var rotation=Quaternion.Euler(angle);
                var center=new V(.240f*s,0,-.416f);
                V Local(float x,float y,float z)=>center+rotation*new V(x,y,z);
                g.Blob(center,new V(.220f,.142f,.049f),Ink,.010f,Enamel,.52f,26,angle);
                g.Blob(Local(0,.003f,-.040f),new V(.192f,.118f,.025f),Grape,.005f,Enamel,.53f,26,angle,
                    (p,u)=>C.Lerp(Hex(0xC55BD5),Deep,Smooth(.51f+u.y*.56f)));
                g.Blob(Local(0,.108f,-.008f),new V(.244f,.034f,.058f),Ink,.006f,Satin,.43f,20,angle);
                g.Blob(Local(s*.214f,.090f,-.066f),new V(.027f,.024f,.013f),Sun,.002f,Flat,.58f,12,angle);
                var stripeAngle=(rotation*Quaternion.Euler(0,0,-28)).eulerAngles;
                g.Blob(Local(-.063f,0,-.068f),new V(.021f,.095f,.003f),Sky,0,Flat,.48f,12,stripeAngle);
                g.Blob(Local(-.007f,0,-.068f),new V(.009f,.088f,.003f),Pearl,0,Flat,.48f,10,stripeAngle);
                g.Arc(Local(s*.189f,.088f,.008f),new V(s*.498f,.077f,-.28f),
                    new V(s*.443f,.005f,-.047f),new V(s*.429f,.038f,.154f),
                    .028f,.015f,Ink,.004f,Enamel);
            }
            g.Arc(new V(-.079f,.055f,-.457f),new V(-.031f,.096f,-.482f),
                new V(.031f,.096f,-.482f),new V(.079f,.055f,-.457f),
                .028f,.028f,Ink,.006f,Satin);
        }

        static void YuzuOrange(FG g)
        {
            // A fluted peel and two separate curled leaves make the fruit readable from above.
            g.Grid(46,18,(u,v)=>{
                float a=u*Tau, b=(v-.5f)*Mathf.PI;
                float x=Mathf.Sin(a), z=-Mathf.Cos(a);
                float ridge=.985f+.018f*Mathf.Cos(9*a);
                float r=.172f*Mathf.Cos(b);
                V p=new V(x*r*ridge,.147f*Mathf.Sin(b)-.034f*Mathf.Pow(Mathf.Abs(Mathf.Sin(b)),10),z*r*ridge);
                V n=new V((x+.08f*z*Mathf.Sin(9*a))*Mathf.Cos(b),Mathf.Sin(b),(z-.08f*x*Mathf.Sin(9*a))*Mathf.Cos(b));
                return new Surface(p,n,C.Lerp(Tea,Orange,Smooth((v-.04f)*2)));
            },.009f,Satin);
            g.Blob(new V(0,.117f,0),new V(.041f,.028f,.042f),Hex(0x198E4A),.003f);
            g.Arc(new V(0,.122f,0),new V(0,.158f,0),new V(.014f,.169f,0),
                new V(.027f,.172f,0),.014f,.009f,Chocolat,.003f);
            foreach(int s in new[]{-1,1})
            {
                float size=s==1?1f:.69f;
                V leaf=new V(.082f*s,.166f,-.026f*s);
                V tilt=new V(15,s*11,s*29);
                g.Blob(leaf,new V(.113f,.029f,.066f)*size,Hex(0x60D547),.005f,Satin,.86f,18,tilt,
                    (p,u)=>C.Lerp(Hex(0x077E5E),Hex(0xAAFF32),Smooth(.54f+u.x*.54f*s)));
                g.Arc(leaf+new V(-s*.078f,-.033f,0)*size,leaf+new V(-s*.04f,.016f,-.019f)*size,
                    leaf+new V(s*.021f,.045f,-.028f)*size,leaf+new V(s*.079f,.047f,-.033f)*size,
                    .005f,.002f,Mint,0,Soft,9,5);
            }
            g.Blob(new V(-.086f,.073f,-.111f),new V(.032f,.014f,.011f),Sun,0,Flat,.74f,14,new V(12,37,29));
            g.Blob(new V(-.042f,.088f,-.117f),V.one*.011f,Cream,0,Flat,1f,10);
        }

        static void YuzuDrink(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(s*.372f,0,-.036f),new V(s*.487f,-.081f,-.148f),
                    new V(s*.327f,-.137f,-.263f),new V(s*.164f,-.109f,-.335f),
                    .106f,.090f,Flan,.008f,Soft,16,12);
                g.Blob(new V(s*.158f,-.097f,-.354f),new V(.104f,.088f,.096f),Chocolat,
                    .006f,Soft,.836f,16,new V(0,-s*34,0));
                for(int i=-1;i<=1;i++)
                    g.Blob(new V(.135f*s,-.104f+i*.04f,-.428f),new V(.051f,.031f,.047f),
                        Plum,.003f,Soft,.831f,12,new V(0,-s*18,-s*10));
            }
            V cup=new V(0,-.1f,-.384f);
            g.Grid(28,7,(u,v)=>{
                float angle=u*Tau;
                V rim=new V(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                return new Surface(cup+rim*(.098f+.04f*v)+V.up*(v-.5f)*.284f,rim-.14f*V.up,
                    C.Lerp(Peacock,Mint,Smooth(.912f*v)));
            },.005f,Satin);
            g.Blob(cup+V.down*.142f,new V(.101f,.015f,.101f),Deep,.004f,Soft,.78f,18);
            g.Blob(cup+V.up*.144f,new V(.161f,.024f,.161f),Cream,.004f,Satin,.93f,26);
            g.Ring(cup+V.up*.14f,V.right*.166f,V.forward*.166f,.015f,Peacock,.002f);
            g.Blob(cup+V.up*.151f,new V(.128f,.048f,.128f),White,.004f,Satin,.85f,18);
            g.Prism(cup-.125f*V.forward,new V(.069f,.068f,.011f),Cream,12,.003f);
            g.Prism(cup-.135f*V.forward,new V(.054f,.054f,.006f),Orange,12,.002f);
            for(int i=0;i<6;i++)
            {
                var delta=Quaternion.Euler(0,0,60*i)*V.up*.047f;
                g.Arc(cup-.142f*V.forward,cup-.142f*V.forward,cup+delta-.142f*V.forward,
                    cup+delta-.142f*V.forward,.005f,.003f,Cream,0,Flat,3,5);
            }
            g.Pipe(t=>cup+new V(-.031f-.074f*t,.173f+.124f*t,-.048f*t),
                t=>.017f,t=>Mathf.FloorToInt(t*8)%2==0?Pink:Cream,.002f,Satin,25,8);
        }

        void PoseYuzu(float sway,float wave,float tilt,float recoil,float jab,float motion,float tired)
        {
            bool sip=reaction==Reaction.Tap||reaction==Reaction.Heal;
            bool exclaim=reaction==Reaction.Trap||reaction==Reaction.Extra||reaction==Reaction.Win;
            float lift=(sip||exclaim?Pulse(elapsed,.25f,1.16f):0f)*motion;
            float citrus=(exclaim?Pulse(elapsed,.37f,.67f):0f)*motion;
            shades.localRotation=Quaternion.Euler(35f*lift+24f*recoil-4f*tired,0,2*tilt);
            flourish.localPosition=new V(.01f+.012f*sway,.516f+.132f*citrus+.034f*recoil,.032f);
            flourish.localRotation=Quaternion.Euler(6f*tilt,-8f*wave,-4f*sway+10f*recoil+13f*citrus);
            drink.localRotation=Quaternion.Euler((sip?15f:9f)*lift+12f*jab-9f*recoil,0,2.4f*sway);
            if(sip) face.localRotation *= Quaternion.Euler(-10f*lift,4f*lift,0);
        }
    }
}

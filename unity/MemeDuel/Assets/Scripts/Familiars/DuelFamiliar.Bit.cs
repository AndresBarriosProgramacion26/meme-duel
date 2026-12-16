using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        static readonly C Azure=Hex(0x3872EF), Candy=Hex(0xFF418A), Grape=Hex(0x602BBA),
            Pearl=Hex(0xC4FFFF), Lilac=Hex(0xBDABFF), Deep=Hex(0x100F36);
        static readonly C BitIce=Hex(0x93F6FF), BitBlue=Hex(0x2661DB), BitGold=Hex(0xFFB21B),
            BitRose=Hex(0xFFB0CD), BitWave=Hex(0x3E2D92);
        static readonly V VisorHalf=new V(.458f,.258f,.104f);
        const float VisorPower=.535f;

        void BuildBit()
        {
            spine=Joint(root,"Pixel jacket",new V(0,.296f,0),BitCollar);
            face=Joint(spine,"Receiver",new V(0,.657f,0),BitHelmet);
            flourish=Joint(face,"High score",new V(-.044f,.411f,.008f),BitCrown);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                V center=Panel(.184f*s,.020f,-.006f);
                eyes[i]=Joint(face,"LED " + i,center,BitEye);
                eyelids[i]=Joint(face,"LED wink " + i,center,BitWink);
                ears[i]=Joint(face,"Tuner " + i,new V(s*.585f,.155f,-.021f),g=>BitAntenna(g,s));
                upper[i]=Joint(root,"Cloud glove " + i,V.zero,g=>BitGlove(g,s));
            }
            grin=Joint(face,"Arcade smile",V.zero,g=>BitSmile(g,false));
            frown=Joint(face,"Low signal",V.zero,g=>BitSmile(g,true));
            for(int i=0;i<trails.Length;i++)
            {
                int offset=i-2;
                trails[i]=Joint(spine,"Ribbon " + i,new V(offset*.137f,.126f,.106f*Mathf.Abs(offset)-.119f),
                    g=>BitRibbon(g,offset));
            }
        }

        // The second set of pixels lives on the reverse of each eye, just inside
        // the glass. The rig's blink and wink still operate on the same joints.
        void PolishBit()
        {
            bool win=reaction==Reaction.Win;
            bool reward=win||reaction==Reaction.Extra||reaction==Reaction.Heal||reaction==Reaction.Tap;
            bool hearts=win||(reward&&elapsed>=.08f&&elapsed<.84f);
            float motion=reducedMotion?0f:1f;
            float spring=reward?Pulse(elapsed-.04f,.28f,.67f)-.30f*Pulse(elapsed-.71f,.09f,.25f):0;
            float cheer=motion*(spring+(win?.36f*Smooth(elapsed/.42f):0));
            float strike=reaction==Reaction.Attack?motion*Pulse(elapsed,.16f,.59f):0;
            float slump=defending?defense.slump:reaction==Reaction.Lose?Smooth(elapsed/.23f):0;
            float hit=defending?defense.impact:reaction==Reaction.Damage?Pulse(elapsed,.14f,.55f):0;
            float wince=defending?Smooth((defense.time+.38f)/.285f)*
                (defense.lethal?1:1-Smooth((defense.time-.18f)/.28f)):0;
            float droop=motion*Mathf.Max(slump,Mathf.Max(hit,wince));
            float squint=reducedMotion&&(defending||reaction==Reaction.Lose)?1:droop;
            float pop=defending?Pulse(defense.time-.025f,.138f,.35f):0;
            flourish.localPosition=new V(-.044f,.411f+.081f*cheer+.064f*pop*motion,.008f);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                float ripple=motion*Mathf.Sin(clock*3.1f+i*1.1f);
                ears[i].localRotation=Quaternion.Euler(7*ripple-20*strike,0,
                    s*(5*ripple+21*cheer-46*droop-12*strike));
                eyes[i].localRotation=Quaternion.Euler(0,hearts?180:0,s*19*strike);
                eyelids[i].localRotation=Quaternion.Euler(0,0,s*84*squint);
            }
        }

        static void BitHelmet(FG g)
        {
            g.Blob(V.zero,new V(.544f,.420f,.375f),Sky,.012f,Enamel,.721f,36,default,
                (p,u)=>C.Lerp(BitBlue,BitIce,Smooth(.45f+u.y*.67f)));
            g.Blob(new V(0,-.023f,-.273f),new V(.507f,.303f,.129f),Grape,.009f,Satin,.585f,28,default,
                (p,u)=>C.Lerp(BitWave,Violet,Smooth(.55f+u.y*.78f)));
            g.Blob(new V(0,-.021f,-.303f),new V(.484f,.280f,.122f),Pearl,.004f,Glass,.56f,28);
            g.Blob(new V(0,-.022f,-.334f),VisorHalf,Deep,.005f,Satin,VisorPower,36,default,
                (p,u)=>C.Lerp(Deep,Hex(0x3A376F),Smooth(u.y)));
            g.Arc(Panel(-.397f,.139f,.005f),Panel(-.362f,.194f,.007f),Panel(-.299f,.193f,.006f),
                Panel(-.183f,.196f,.005f),.012f,.004f,Hex(0xA8B4EF),0,Flat,10,6);
            for(int i=0;i<3;i++)
            {
                float h=.010f+i*.008f;
                g.Blob(Panel(.217f+.045f*i,.149f+h,.006f),new V(.015f,h,.007f),
                    i==2?Sun:Mint,0,Flat,.35f,8);
            }
            foreach(int s in new[]{-1,1})
            {
                BitPhones(g,s);
                for(int i=0;i<3;i++)
                {
                    V dot=Panel((.244f+.048f*i)*s,-.114f+.012f*i,.008f);
                    g.Blob(dot,new V(.016f,.025f,.008f),i==1?Pink:Candy,0,Flat,.37f,8,new V(0,0,-18));
                }
            }
            BitConsole(g);
        }

        static V Panel(float x,float y,float depth)
        {
            float d=2f/VisorPower;
            float b=1-Mathf.Pow(Mathf.Abs(x/VisorHalf.x),d)-Mathf.Pow(Mathf.Abs((y+.022f)/VisorHalf.y),d);
            return new V(x,y,-.334f-VisorHalf.z*Mathf.Pow(Mathf.Max(0,b),1f/d)-depth);
        }

        // Flat strips keep whole rows of the LED matrix in one pair of triangles.
        static void BitLed(FG g,V center,float w,float h,C color,bool rear=false)
        {
            g.Grid(1,1,(u,v)=>new Surface(center+new V((u-.5f)*w,(v-.5f)*h,0),
                rear?V.forward:V.back,color),0,Flat);
        }

        static void BitHeart(FG g,V center,float pitch,C color,C light,bool rear=false)
        {
            for(int row=0;row<5;row++)
            {
                float width=1+2*Mathf.Min(3,row);
                BitLed(g,center+V.up*((row-2.5f)*pitch),pitch*width,pitch,C.Lerp(color,light,row*.12f),rear);
            }
            for(int s=-1;s<=1;s+=2)
                BitLed(g,center+new V(s*1.5f,2.5f,0)*pitch,2*pitch,pitch,C.Lerp(color,light,.60f),rear);
            BitLed(g,center+new V(-1.5f*pitch,1.5f*pitch,rear?.002f:-.002f),pitch*1.26f,pitch,White,rear);
        }

        static void BitEye(FG g)
        {
            g.Blob(new V(0,0,-.015f),new V(.106f,.119f,.009f),Azure,0,Flat,.57f,16);
            g.Blob(new V(0,.004f,-.022f),new V(.092f,.107f,.010f),Mint,0,Flat,.55f,16,default,
                (p,u)=>C.Lerp(Sky,Mint,Smooth(.74f-u.y)));
            g.Blob(new V(-.005f,.010f,-.032f),new V(.055f,.076f,.008f),Deep,0,Flat,.63f,14);
            g.Blob(new V(-.045f,.064f,-.041f),new V(.033f,.033f,.006f),White,0,Flat,.44f,10);
            g.Prism(new V(.028f,-.037f,-.041f),new V(.021f,.022f,.004f),Pearl,4,0,Flat);
            BitHeart(g,new V(0,0,.024f),.032f,Candy,BitRose,true);
        }

        static void BitWink(FG g)
        {
            for(int k=-2;k<=2;k++)
                BitLed(g,new V(.041f*k,.040f-.035f*Mathf.Abs(k),-.012f),.044f,.055f,Mint);
        }

        static void BitSmile(FG g,bool sad)
        {
            float y=sad?-.106f:-.147f;
            BitLed(g,Panel(0,y,.008f),.118f,.039f,Pearl);
            for(int s=-1;s<=1;s+=2)
            {
                float h=y+(sad?-.035f:.035f);
                BitLed(g,Panel(.076f*s,h,.008f),.043f,.049f,Pearl);
            }
            if(sad)
                g.Prism(Panel(.173f,-.132f,.009f),new V(.029f,.052f,.010f),Sky,4,0,Flat);
            else
                BitLed(g,Panel(.011f,-.181f,.008f),.064f,.030f,Pink);
        }

        // A raised cartridge with a heart and a little stereo meter on the back.
        static void BitConsole(FG g)
        {
            V Arch(float t)
            {
                float a=(t-.5f)*Mathf.PI;
                float y=.21f+.47f*Mathf.Cos(a), r=Mathf.Sqrt(1-y*y);
                V unit=new V(Mathf.Sin(a)*r,y,Mathf.Cos(a)*r);
                return SuperPoint(unit,new V(.546f,.421f,.376f),.721f);
            }
            g.Pipe(Arch,t=>.036f,t=>BitBlue,.004f,Satin,28,8);
            g.Pipe(t=>Arch(t)+new V(0,.026f,.022f),t=>.011f,t=>Pearl,0,Enamel,28,6);
            V p=new V(0,.058f,.358f);
            g.Blob(p,new V(.328f,.176f,.054f),BitBlue,.006f,Enamel,.56f,22);
            g.Blob(p+V.forward*.023f,new V(.307f,.153f,.043f),Pearl,.003f,Enamel,.55f,20);
            g.Blob(p+V.forward*.041f,new V(.286f,.134f,.037f),Deep,.003f,Satin,.48f,20);
            p+=V.forward*.083f;
            BitHeart(g,p,.030f,Candy,BitRose,true);
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=0;k<3;k++)
                {
                    float h=k==1?.137f:k==0?.079f:.046f;
                    BitLed(g,p+V.right*(s*(.142f+.043f*k)),.027f,h,k==1?Mint:Sky,true);
                }
            }
        }

        static void BitPhones(FG g,int s)
        {
            V origin=new V(s*.505f,-.010f,-.021f);
            V angles=new V(0,s*27,0);
            var rot=Quaternion.Euler(angles);
            V dir=rot*(s*V.right);
            V plane=rot*V.forward;
            g.Blob(origin,new V(.098f,.224f,.196f),Deep,.010f,Satin,.75f,20,angles);
            g.Blob(origin+dir*.072f,new V(.102f,.224f,.186f),Grape,.006f,Enamel,.72f,20,angles);
            g.Blob(origin+dir*.113f,new V(.087f,.209f,.164f),Candy,.007f,Enamel,.71f,20,angles,
                (p,u)=>C.Lerp(Berry,Candy,Smooth(.79f+u.y*.82f)));
            V pad=origin+dir*.181f;
            g.Blob(pad,new V(.041f,.156f,.126f),Deep,.005f,Satin,.63f,18,angles);
            g.Ring(pad,V.up*.166f,plane*.129f,.013f,BitRose,.002f,Glass,20,6);
            pad+=dir*.043f;
            if(s==1)
            {
                g.Blob(pad,new V(.014f,.088f,.029f),Sun,.001f,Flat,.37f,10,angles);
                g.Blob(pad,new V(.014f,.030f,.077f),Sun,.001f,Flat,.37f,10,angles);
            }
            else for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                g.Blob(pad+plane*(.054f*Mathf.Sin(a))+V.up*(.068f*Mathf.Cos(a)),
                    new V(.024f,.031f,.031f),i%2==0?Sun:Mint,.002f,Enamel,.76f,10,angles);
            }
        }

        static void BitAntenna(FG g,int s)
        {
            V tip=new V(s*.107f,.209f,-.023f);
            g.Blob(V.up*.026f,new V(.046f,.057f,.047f),Deep,.004f,Satin,.63f,12);
            g.Arc(V.up*.045f,new V(s*.022f,.130f,0),tip*.72f,tip,.020f,.016f,BitWave,.003f,Satin,7,6);
            g.Prism(tip,new V(.071f,.082f,.047f),BitGold,4,.006f,Enamel,new V(0,s*16,0));
            g.Prism(tip,new V(.055f,.065f,.052f),Sun,4,.001f,Enamel,new V(0,s*16,0));
            g.Prism(tip,new V(.027f,.036f,.054f),White,4,0,Flat,new V(0,s*16,0));
        }

        // Hollow gold band. The peaks widen outwards and the inner return is
        // shaded amber so that even the steep table camera sees a real crown.
        static void BitCrown(FG g)
        {
            const int slices=40;
            V Point(float u,float rise,float inset=0)
            {
                float a=u*Tau;
                float peak=1f-Mathf.Abs(Mathf.Repeat(4*u+.5f,1f)-.5f)*2;
                float top=.089f+peak*(.142f+.055f*Mathf.Cos(a));
                return new V(Mathf.Sin(a)*(.217f+.067f*rise-inset),Mathf.Lerp(.018f,top,rise),
                    -Mathf.Cos(a)*(.146f+.044f*rise-inset));
            }
            for(int i=0;i<4;i++)
            {
                int strip=i;
                g.Grid(slices,2,(u,v)=>{
                    bool edge=strip==1||strip==3;
                    float rise=edge?(strip==1?1:0):v;
                    float inset=edge?v*.034f:strip==0?0:.034f;
                    V normal=edge?(strip==1?V.up:V.down):new V(Mathf.Sin(Tau*u),-.26f,-Mathf.Cos(Tau*u))*(strip==0?1:-1);
                    C color=edge?Cream:strip==0?C.Lerp(BitGold,Sun,v):C.Lerp(Tea,Orange,v);
                    return new Surface(Point(u,rise,inset),normal,color);
                },.002f,Enamel);
            }
            g.Blob(new V(0,.018f,0),new V(.239f,.048f,.164f),Tea,.006f,Satin,.67f,18);
            g.Ring(new V(0,.046f,0),V.right*.231f,V.forward*.157f,.025f,BitGold,.004f,Enamel,24,8);
            for(int s=-1;s<=1;s+=2)
            {
                V p=new V(.276f*s,.225f,0);
                g.Blob(p,V.one*.043f,Sun,.004f,Enamel,.80f,12);
                g.Prism(new V(.146f*s,.083f,-.136f),new V(.029f,.032f,.019f),Pearl,4,.001f,Glass,new V(0,-s*25,0));
            }
            V gem=new V(0,.126f,-.182f);
            g.Prism(gem,new V(.103f,.119f,.027f),Cream,4,.004f,Enamel);
            g.Prism(gem+V.back*.019f,new V(.085f,.100f,.019f),Berry,4,.003f,Enamel);
            g.Prism(gem+V.back*.034f,new V(.064f,.077f,.012f),Candy,4,0,Glass);
            g.Prism(gem+new V(-.019f,.024f,-.049f),new V(.022f,.031f,.004f),White,4,0,Flat);
            g.Prism(new V(0,.278f,-.189f),new V(.039f,.046f,.032f),Sun,4,.003f,Enamel);
        }

        static void BitCollar(FG g)
        {
            g.Blob(new V(0,.178f,0),new V(.365f,.184f,.303f),Grape,.008f,Satin,.78f,24,default,
                (p,u)=>C.Lerp(BitWave,Violet,Smooth(.48f+u.y)));
            g.Ring(new V(0,.266f,0),V.right*.343f,V.forward*.279f,.110f,Berry,.008f,Soft,28,10);
            g.Ring(new V(0,.304f,0),V.right*.352f,V.forward*.291f,.081f,Candy,.005f,Satin,28,10);
            g.Ring(new V(0,.061f,0),V.right*.319f,V.forward*.266f,.040f,Deep,.004f,Soft,28,8);
            g.Ring(new V(0,.044f,0),V.right*.344f,V.forward*.295f,.013f,Mint,.001f,Flat,28,6);
            for(int s=-1;s<=1;s+=2)
            {
                g.Arc(new V(.325f*s,.271f,-.188f),new V(.272f*s,.256f,-.338f),
                    new V(.208f*s,.223f,-.356f),new V(.083f*s,.163f,-.343f),
                    .068f,.043f,Candy,.005f,Satin,10,8);
                g.Arc(new V(.267f*s,.273f,-.311f),new V(.227f*s,.197f,-.400f),
                    new V(.180f*s,.081f,-.349f),new V(.204f*s,.068f,-.299f),.015f,.013f,Pearl,.003f,Soft,10,6);
                g.Blob(new V(.204f*s,.068f,-.299f),new V(.027f,.039f,.028f),BitGold,.003f,Enamel,.6f,10);
            }
            V pin=new V(0,.166f,-.379f);
            g.Blob(pin,new V(.157f,.128f,.049f),BitGold,.006f,Enamel,.59f,18);
            g.Blob(pin+V.back*.021f,new V(.137f,.109f,.044f),Deep,.003f,Satin,.53f,16);
            BitHeart(g,pin+V.back*.071f,.027f,BitGold,Sun);
        }

        static void BitGlove(FG g,int s)
        {
            g.Blob(new V(0,-.070f,.014f),new V(.112f,.069f,.094f),Grape,.006f,Satin,.63f,14);
            g.Ring(new V(0,-.073f,.014f),V.right*.109f,V.forward*.094f,.012f,Sun,.002f,Enamel,16,6);
            g.Blob(new V(0,.011f,0),new V(.114f,.108f,.103f),Pearl,.007f,Satin,.65f,14);
            for(int k=-1;k<=1;k++)
            {
                V off=new V(k*.073f,.105f-.017f*Mathf.Abs(k),-.042f);
                g.Blob(off,new V(.046f,.061f,.072f),White,.005f,Enamel,.72f,12);
            }
            g.Blob(new V(s*.107f,.014f,-.063f),new V(.056f,.071f,.069f),Pearl,.004f,Satin,.76f,12);
            g.Prism(new V(0,.001f,-.098f),new V(.072f,.068f,.014f),Grape,4,.003f,Enamel);
            g.Prism(new V(0,.001f,-.115f),new V(.046f,.043f,.009f),Mint,4,0,Flat);
        }

        static void BitRibbon(FG g,int i)
        {
            float len=i==0?.311f:.277f-.031f*Mathf.Abs(i);
            V Tip(float t)=>Bezier(V.zero,new V(-.059f,-len*.36f,-.032f),
                new V(.026f,-len*.65f,.019f),new V(.016f,-len,-.029f),t);
            g.Pipe(Tip,t=>.058f-.020f*t,t=>C.Lerp(Azure,Violet,.10f+.86f*t),
                .005f,Enamel,10,8);
            V tip=Tip(1);
            g.Blob(tip+V.up*.044f,new V(.063f,.043f,.064f),Deep,.003f,Satin,.67f,10);
            g.Blob(tip+new V(0,-.015f,-.014f),new V(.069f,.056f,.076f),
                i%2==0?Mint:Pink,.005f,Enamel,.64f,12);
            g.Blob(tip+new V(0,-.036f,-.077f),new V(.039f,.016f,.014f),Pearl,0,Flat,.40f,8);
        }
    }
}

using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Bit is a floating cloud jelly with a five-fold ribbon skirt, a tilting
        // three-key crown and a curved LED visor. Its silhouette differs from Mướp.
        static readonly C Azure = Hex(0x3872EF), Candy=Hex(0xFF418A), Grape=Hex(0x602BBA),
            Pearl=Hex(0xC4FFFF), Lilac=Hex(0xBDABFF), Deep=Hex(0x100F36);
        static readonly V VisorHalf = new V(.458f,.258f,.104f);
        const float VisorPower=.535f;

        void BuildBit()
        {
            spine=Joint(root,"Pixel jacket",new V(0,.296f,0),BitCollar);
            face=Joint(spine,"Receiver",new V(0,.657f,0),BitHelmet);
            flourish=Joint(face,"High score",new V(-.056f,.397f,.02f),BitCrown);
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                V center=new V(.187f*sign,.034f,-.414f);
                eyes[i]=Joint(face,"LED " + i,center,g=>BitEye(g,sign,center,false));
                eyelids[i]=Joint(face,"LED wink " + i,center,g=>BitEye(g,sign,center,true));
                upper[i]=Joint(root,"Cloud glove " + i,V.zero,g=>BitGlove(g,sign));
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

        static void BitHelmet(FG g)
        {
            g.Blob(V.zero,new V(.544f,.420f,.375f),Sky,.013f,Enamel,.721f,40,default,
                (p,u)=>C.Lerp(Azure, Sky, Smooth(.51f+u.y*.94f)));
            g.Blob(new V(0,-.023f,-.273f),new V(.501f,.296f,.132f),Violet,.011f,Satin,.575f,32);
            g.Blob(new V(0,-.021f,-.298f),new V(.486f,.279f,.126f),Pearl,.005f,Glass,.56f,32);
            g.Blob(new V(0,-.022f,-.334f),VisorHalf,Deep,.006f,Satin,VisorPower,42,default,
                (p,u)=>C.Lerp(Deep,Hex(0x35305F),Smooth(u.y)));
            // A broken reflection follows the rounded upper corner of the visor.
            for(int i=0;i<2;i++)
            {
                float x=-.378f+i*.159f;
                g.Arc(Panel(x,.163f,.009f),Panel(x+.028f,.197f,.009f),Panel(x+.065f,.193f,.009f),
                    Panel(x+.120f,.194f,.006f),.009f-i*.003f,.003f,Hex(0x959DDC),0,Flat,14,6);
            }
            for(int i=0;i<3;i++)
            {
                g.Blob(new V(.256f+.042f*i,.174f,-.427f),new V(.014f,.009f+i*.007f,.008f),
                    i==2?Sun:Mint,0,Flat,.35f,8);
            }
            foreach(int s in new[]{-1,1})
            {
                BitPhones(g,s);
                for(int i=0;i<3;i++)
                {
                    V point=Panel((.217f+.042f*i)*s,-.101f+.008f*(i-1),.009f);
                    g.Blob(point,new V(.014f,.023f,.009f),Candy,0,Flat,.37f,9,new V(0,0,-16));
                }
            }
            // A small rear status strip stays legible when seen from behind.
            g.Blob(new V(0,-.063f,.375f),new V(.235f,.101f,.032f),Ink,.006f,Satin,.51f);
            for(int k=-3;k<=3;k++)
            {
                float h=.021f+.038f*Mathf.Abs(Mathf.Sin(k*1.4f+.48f));
                g.Blob(new V(.055f*k,-.064f,.406f),new V(.013f,h,.006f),k<1?Mint:Pink,0,Flat,.33f,8);
            }
        }

        static V Panel(float x,float y,float depth)
        {
            float d=2f/VisorPower;
            float b=1-Mathf.Pow(Mathf.Abs(x/VisorHalf.x),d)-Mathf.Pow(Mathf.Abs((y+.022f)/VisorHalf.y),d);
            return new V(x,y,-.334f-VisorHalf.z*Mathf.Pow(Mathf.Max(0,b),1f/d)-depth);
        }

        static void Pixel(FG g,float x,float y,float r,C color,V origin=default,float depth=.009f)
        {
            g.Blob(Panel(x,y,depth)-origin,new V(r,r,.010f),color,0,Flat,.28f,8);
        }

        static void BitEye(FG g,int side,V center,bool closed)
        {
            if(closed)
            {
                for(int u=-2;u<=2;u++)
                    Pixel(g,center.x+.038f*u,center.y+.028f-.033f*Mathf.Abs(u),.023f, Mint,center);
                return;
            }
            // Rounded square lamps with a stepped border and a hard inner glint.
            V origin=Panel(center.x,center.y,.010f)-center;
            var tilt=new V(0,side*.5f,0);
            g.Blob(origin,new V(.089f,.107f,.021f),Azure,0,Flat,.53f,18,tilt);
            g.Blob(origin+new V(0,.006f,-.015f),new V(.076f,.093f,.019f),Mint,0,Flat,.48f,18,tilt);
            g.Blob(origin+new V(-.007f,.006f,-.031f),new V(.039f,.062f,.013f),Deep,0,Flat,.53f,14);
            Pixel(g,center.x-.034f,center.y+.056f,.031f,White,center,.053f);
            Pixel(g,center.x+.028f,center.y-.044f,.012f,Pearl,center,.052f);
        }

        static void BitSmile(FG g,bool sad)
        {
            for(int i=-2;i<=2;i++)
            {
                float y=-.103f+(sad?.018f:-.019f)+(sad?-.036f:.036f)*Mathf.Max(0,Mathf.Abs(i)-1);
                Pixel(g,i*.038f,y,.021f,Pearl);
            }
            if(!sad)
            {
                Pixel(g,.000f,-.157f,.017f,Pink);
                Pixel(g,.029f,-.157f,.017f,Pink);
            }
        }

        static void BitPhones(FG g,int s)
        {
            V origin=new V(s*.510f,-.012f,-.003f);
            V angles=new V(0,s*19,0);
            var rot=Quaternion.Euler(angles);
            V dir=rot*(s*V.right);
            V plane=rot*V.forward;
            g.Blob(origin,new V(.092f,.233f,.192f),Deep,.012f,Satin,.71f,22,angles);
            g.Blob(origin+dir*.073f,new V(.104f,.225f,.179f),Grape,.007f,Satin,.52f,22,angles);
            g.Blob(origin+dir*.113f,new V(.081f,.199f,.152f),Candy,.008f,Enamel,.48f,24,angles);
            g.Blob(origin+dir*.181f,new V(.034f,.147f,.111f),Deep,.005f,Satin,.55f,18,angles);
            V pad=origin+dir*.219f;
            if (s==1)
            {
                g.Blob(pad,new V(.016f,.079f,.023f),Sun,.001f,Flat,.33f,12,angles);
                g.Blob(pad,new V(.016f,.027f,.066f),Sun,.001f,Flat,.33f,12,angles);
            }
            else for (int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                g.Blob(pad+plane*(.046f*Mathf.Sin(a))+V.up*(.062f*Mathf.Cos(a)),V.one*.026f,
                    i%2==0?Sun:Mint,.003f,Enamel,1f,10);
            }
            g.Arc(origin+dir*.050f+V.up*.121f,origin+dir*.080f+V.up*.210f,
                origin+dir*.106f+V.up*.306f,origin+dir*.159f+V.up*.356f,.022f,.014f,Night,.004f,Enamel);
            V tip=origin+dir*.157f+V.up*.354f;
            g.Blob(tip,new V(.048f,.05f,.048f),Sun,.006f,Enamel,.49f,12);
        }

        static void BitCrown(FG g)
        {
            g.Blob(V.zero,new V(.243f,.058f,.154f),Tea,.008f,Enamel,.48f,18);
            g.Blob(new V(0,.041f,0),new V(.239f,.069f,.148f),Sun,.006f,Enamel,.43f,20);
            for(int i=-1;i<=1;i++)
            {
                var center=new V(i*.179f,.143f-.018f*Mathf.Abs(i),0);
                g.Blob(center,new V(.061f,i==0?.117f:.094f,.134f),Sun,.005f,Enamel,.32f,18,
                    new V(0,0,-i*13));
                g.Prism(center+new V(.013f*i,.105f,-.086f),new V(.056f,.053f,.061f),
                    i==0?Pink:Sun,4,.006f,Enamel);
            }
            g.Prism(new V(0,.060f,-.155f),new V(.064f,.060f,.016f),Berry,4,.005f,Glass);
            g.Prism(new V(0,.060f,-.179f),new V(.042f,.037f,.005f),Pink,4,0,Flat);
            foreach (int s in new[]{-1,1})
                g.Blob(new V(s*.151f,.052f,-.141f),new V(.022f,.022f,.013f),White,.002f,Glass,.49f,10);
        }

        static void BitCollar(FG g)
        {
            g.Blob(new V(0,.193f,0),new V(.319f,.197f,.267f),Grape,.008f,Satin,.79f,25);
            g.Blob(new V(0,.165f,0),new V(.359f,.174f,.305f),Candy,.011f,Satin,.83f,27);
            g.Ring(new V(0,.273f,0),V.right*.35f,V.forward*.283f,.115f,Berry,.008f,Soft,32,14);
            g.Ring(new V(0,.267f,0),V.right*.352f,V.forward*.270f,.097f,Candy,.005f,Satin,32,12);
            g.Ring(new V(0,.047f,0),V.right*.319f,V.forward*.271f,.034f,Deep,.004f,Soft,28);
            g.Ring(new V(0,.021f,0),V.right*.316f,V.forward*.269f,.013f,Mint,.002f,Flat,28);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(.173f*s,.281f,-.250f),new V(.128f*s,.185f,-.435f),
                    new V(.128f*s,.126f,-.321f),new V(.165f*s,.091f,-.314f),.014f,.011f,White,.004f,Soft);
                g.Blob(new V(.165f*s,.091f,-.314f),new V(.020f,.031f,.021f),Sun,.002f,Satin,.5f,10);
            }
            V pin=new V(0,.143f,-.335f);
            g.Blob(pin,new V(.105f,.086f,.032f),Deep,.007f,Satin,.48f,16);
            for(int x=-2;x<=2;x++)
            for(int y=-1;y<=2;y++)
            {
                bool active = y==-1?x==0:y==0?Mathf.Abs(x)<2:y==1||Mathf.Abs(x)==1;
                if(active)
                    g.Blob(pin+new V(x*.030f,y*.030f-.014f,-.032f),new V(.016f,.016f,.008f),Sun,0,Flat,.25f,8);
            }
        }

        static void BitGlove(FG g,int s)
        {
            g.Blob(new V(0,-.048f,.014f),new V(.107f,.074f,.094f),Grape,.008f,Satin,.63f);
            g.Ring(new V(0,-.063f,.014f),V.right*.104f,V.forward*.083f,.013f,Sun,.003f,Flat);
            g.Blob(new V(0,.011f,0),new V(.114f,.108f,.103f),Pearl,.007f,Satin,.65f,16);
            for(int k=-1;k<=1;k++)
            {
               var off=new V(k*.073f,.105f-.017f*Mathf.Abs(k),-.042f);
               g.Blob(off,new V(.046f,.061f,.072f),White,.005f,Enamel,.72f,13);
            }
            g.Blob(new V(s*.107f,.014f,-.063f),new V(.056f,.071f,.069f),Pearl,.004f,Satin,.76f,13);
            g.Prism(new V(0,.001f,-.105f),new V(.063f,.059f,.012f),Grape,4,.003f,Enamel);
            g.Prism(new V(0,.001f,-.119f),new V(.038f,.036f,.006f),Mint,4,0,Flat);
        }

        static void BitRibbon(FG g,int i)
        {
            float len=i==0?.344f:.306f-.031f*Mathf.Abs(i);
            V Tail(float t)=>Bezier(new V(0,0,0), new V(-.072f,-len*.36f,-.032f),
                new V(.064f,-len*.61f,-.041f),new V(.031f,-len,-.015f),t);
            g.Pipe(Tail,t=>.071f-.029f*t,t=>C.Lerp(Sky,Violet,.15f+.83f*t),
                .005f,Enamel,14,10);
            V tip=Tail(1);
            g.Blob(tip,V.one*.064f,i%2==0?Mint:Pink,.006f,Enamel,.71f,14);
            g.Ring(tip+V.up*.052f,V.right*.048f,V.forward*.048f,.012f,Deep,.001f,Satin,15,6);
        }
    }
}

using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        static readonly C LunaFur=Hex(0xFFF9F3), LunaSilver=Hex(0xCDCFF9), LunaDeep=Hex(0x332467),
            LunaIris=Hex(0x7742E5), LunaLilac=Hex(0xAE8AFF), LunaAqua=Hex(0x50F9ED),
            LunaTeal=Hex(0x089AB1), LunaGold=Hex(0xFFCE3C), LunaRose=Hex(0xFF91AE);

        void BuildLuna()
        {
            trails[2]=Joint(root,"Moon boots",V.zero,LunaBoots,sole:true);
            spine=Joint(root,"Flight suit",new V(0,.304f,0),LunaSuit);
            face=Joint(spine,"Luna • open helmet",new V(0,.612f,-.024f),LunaHelmet);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                ears[i]=Joint(face,"Ear "+i,new V(s*.223f,.288f,0),g=>LunaEar(g,false,s));
                trails[i]=Joint(ears[i],"Fold "+i,new V(0,.246f,0),g=>LunaEar(g,true,s));
                V eye=new V(s*.200f,.017f,-.429f);
                eyes[i]=Joint(face,"Night sky "+i,eye,g=>LunaEye(g,s,false));
                eyelids[i]=Joint(face,"Wink "+i,eye,g=>LunaEye(g,s,true));
                upper[i]=Joint(spine,"Sleeve "+i,new V(s*.244f,.174f,-.038f),LunaSleeve);
                lower[i]=Joint(upper[i],"Mitten "+i,new V(0,-.166f,0),g=>LunaGlove(g,s));
            }
            grin=Joint(face,"Bunny smile",V.zero,g=>LunaMouth(g,false));
            frown=Joint(face,"Wince",V.zero,g=>LunaMouth(g,true));
            tail=Joint(spine,"Cottontail",new V(0,-.090f,.195f),LunaTail);
            flourish=Joint(face,"Pocket comet",V.zero,LunaComet);
        }

        static void LunaHelmet(FG g)
        {
            g.Blob(new V(0,0,-.060f),new V(.486f,.374f,.396f),LunaFur,.009f,Soft,1,44,
                default,(p,u)=>C.Lerp(LunaSilver,LunaFur,Smooth(.88f+.74f*u.y-.34f*u.z)));
            // The shell stops at the seal. Its open front leaves the muzzle clear at every angle.
            g.Grid(44,16,(u,v)=>{
                float a=Tau*u,b=Mathf.Lerp(-.54f,Mathf.PI*.5f,v);
                V dir=new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b));
                V p=new V(.544f*dir.x,.429f*dir.y,.04f+.434f*dir.z);
                C color=C.Lerp(LunaIris,LunaLilac,Smooth(.54f+.83f*dir.y));
                return new Surface(p,new V(dir.x*.79f,dir.y,dir.z),color);
            },.012f,Satin);
            g.Ring(new V(0,0,-.182f),V.right*.465f,V.up*.359f,.044f,LunaDeep,.005f,Soft,48,10);
            g.Ring(new V(0,0,-.160f),V.right*.491f,V.up*.381f,.036f,LunaSilver,.005f,Enamel,48,10);
            g.Ring(new V(0,0,-.191f),V.right*.495f,V.up*.382f,.014f,LunaAqua,.002f,Flat,48,7);
            g.Ring(new V(0,0,.154f),V.right*.519f,V.up*.413f,.018f,LunaDeep,.002f,Satin,40);
            g.Ring(new V(0,0,.152f),V.right*.533f,V.up*.422f,.009f,LunaAqua,0,Flat,40,6);
            foreach(int s in new[]{-1,1})
            {
                V pod=new V(s*.509f,-.037f,.054f);
                g.Blob(pod,new V(.084f,.149f,.148f),LunaDeep,.008f,Satin,.74f,20);
                g.Blob(pod+V.right*(s*.045f),new V(.055f,.127f,.127f),LunaSilver,.005f,Enamel,.76f,20);
                g.Ring(pod+V.right*(s*.097f),V.up*.082f,V.forward*.082f,.016f,LunaTeal,.003f,Enamel,20,7);
                g.Blob(pod+V.right*(s*.1f),new V(.021f,.060f,.060f),LunaAqua,.003f,Flat,.78f,14);

                V cheek=new V(s*.317f,-.103f,-.343f),angle=new V(-15,-s*36,0);
                g.Blob(cheek,new V(.086f,.042f,.014f),LunaRose,0,Flat,.89f,18,angle);
                for(int i=-1;i<=1;i++)
                    g.Blob(cheek+Quaternion.Euler(angle)*new V(.026f*i,.001f,-.014f),
                        new V(.006f,.014f,.004f),White,0,Flat,1,8,new V(-15,-s*36,-s*26));
                g.Arc(new V(s*.131f,.166f,-.403f),new V(s*.166f,.193f,-.391f),
                    new V(s*.213f,.197f,-.361f),new V(s*.244f,.181f,-.351f),
                    .012f,.005f,LunaDeep,0,Flat,10,6);
                g.Blob(new V(s*.049f,-.084f,-.441f),new V(.073f,.058f,.037f),White,0,Soft,.94f,16);
            }
            g.Blob(new V(0,-.062f,-.477f),new V(.047f,.029f,.018f),Night,.002f,Soft,.88f,14);
            g.Blob(new V(0,-.056f,-.488f),new V(.035f,.018f,.012f),Pink,0,Enamel,.85f,12);
            // A raised gold crescent on the brow, repeated on the back of the pressure shell.
            LunaBadge(g,new V(0,.330f,-.293f),new V(31,0,-18),.110f);
            LunaBadge(g,new V(0,.018f,.460f),new V(0,180,-18),.189f);
            V Orbit(float t)
            {
                float u=.347f*Mathf.Cos(Tau*t),v=.107f*Mathf.Sin(Tau*t);
                float x=.94f*u-.34f*v,y=.018f+.34f*u+.94f*v;
                float z=.040f+.434f*Mathf.Sqrt(1-x*x/(.544f*.544f)-y*y/(.429f*.429f));
                return new V(x,y,z);
            }
            g.Pipe(Orbit,t=>.010f,t=>LunaGold,0,Flat,44,6,true);
            g.Blob(Orbit(.042f),V.one*.032f,LunaAqua,.003f,Enamel,1,12);
            g.Blob(Orbit(.457f),V.one*.023f,LunaGold,.002f,Enamel,1,10);
            g.Prism(new V(-.238f,.154f,.402f),new V(.027f,.047f,.012f),White,4,0,Flat,new V(-19,-20,8));
            g.Prism(new V(-.174f,.201f,.401f),new V(.015f,.024f,.009f),White,4,0,Flat,new V(-23,-13,8));
        }

        static void LunaBadge(FG g,V center,V angle,float radius)
        {
            var q=Quaternion.Euler(angle);
            V Point(float x,float y,float z)=>center+q*(new V(x,y,z)*radius);
            g.Blob(center,new V(1,1,.30f)*radius,LunaDeep,.005f,Satin,.94f,24,angle);
            g.Ring(Point(0,0,-.12f),q*V.right*(radius*.92f),q*V.up*(radius*.92f),
                radius*.074f,LunaGold,.002f,Enamel,28,7);
            g.Pipe(t=>{
                float a=(t-.5f)*4.52f;
                return Point(.056f-.519f*Mathf.Cos(a),.584f*Mathf.Sin(a),-.328f);
            },t=>radius*(.015f+.203f*Mathf.Sin(t*Mathf.PI)),t=>LunaGold,.001f,Satin,22,9);
            g.Prism(Point(.333f,.054f,-.364f),new V(.18f,.255f,.034f)*radius,White,4,0,Flat,angle);
        }

        static void LunaEye(FG g,int s,bool closed)
        {
            V angle=new V(2,-s*21,0);
            var q=Quaternion.Euler(angle);
            V P(float x,float y,float z)=>q*new V(x*s,y,z);
            if(closed)
            {
                g.Arc(P(-.100f,-.015f,-.012f),P(-.040f,.071f,-.032f),P(.053f,.071f,-.032f),
                    P(.102f,-.010f,-.013f),.019f,.014f,Ink,0,Flat);
                g.Arc(P(.061f,.021f,-.021f),P(.083f,.017f,-.022f),P(.115f,.025f,-.015f),
                    P(.134f,.047f,-.007f),.012f,.001f,Ink,0,Flat,7,6);
                return;
            }
            g.Blob(V.zero,new V(.118f,.136f,.051f),Ink,.005f,Soft,.94f,24,angle);
            g.Blob(P(-.002f,-.008f,-.011f),new V(.103f,.111f,.049f),LunaIris,0,Satin,.95f,22,angle,
                (p,u)=>C.Lerp(LunaAqua,C.Lerp(LunaIris,LunaDeep,Smooth(.54f+.87f*u.y)),Smooth((u.y+1f)*2)));
            g.Blob(P(-.005f,.018f,-.034f),new V(.075f,.086f,.033f),Ink,0,Soft,.97f,20,angle);
            g.Arc(P(.061f,.095f,-.012f),P(.101f,.077f,-.014f),P(.119f,.085f,-.008f),
                P(.141f,.114f,0),.022f,.001f,Ink,0,Flat,9,7);
            g.Blob(P(-s*.032f,.061f,-.064f),new V(.034f,.036f,.010f),White,0,Flat,.98f,16,angle);
            g.Prism(P(s*.045f,-.027f,-.065f),new V(.023f,.031f,.005f),White,4,0,Flat,angle);
            g.Blob(P(-s*.029f,-.064f,-.057f),V.one*.012f,LunaAqua,0,Flat,1,8);
        }

        static void LunaMouth(FG g,bool sad)
        {
            if(sad)
            {
                g.Arc(new V(-.067f,-.161f,-.441f),new V(-.041f,-.105f,-.479f),
                    new V(.041f,-.105f,-.479f),new V(.067f,-.161f,-.441f),.012f,.012f,Ink,0,Flat);
                return;
            }
            g.Blob(new V(0,-.140f,-.447f),new V(.074f,.065f,.021f),Night,0,Flat,.92f,18);
            g.Blob(new V(0,-.173f,-.458f),new V(.049f,.025f,.011f),Pink,0,Flat,.96f,14);
            g.Blob(new V(0,-.129f,-.466f),new V(.026f,.019f,.008f),White,0,Flat,.49f,12);
            foreach(int s in new[]{-1,1})
                g.Arc(new V(0,-.095f,-.477f),new V(s*.020f,-.136f,-.487f),
                    new V(s*.073f,-.152f,-.464f),new V(s*.096f,-.093f,-.472f),.011f,.008f,Ink,0,Flat);
        }

        static void LunaEar(FG g,bool tip,int s)
        {
            if(tip)
            {
                g.Blob(new V(0,.082f,0),new V(.129f,.177f,.084f),LunaFur,.008f,Soft,.97f,22,
                    default,(p,u)=>C.Lerp(LunaFur,LunaLilac,Smooth((u.y-.39f)*2.2f)));
                g.Blob(new V(0,.074f,-.064f),new V(.078f,.125f,.025f),LunaRose,0,Soft,.87f,16);
                return;
            }
            g.Blob(new V(0,.169f,0),new V(.115f,.219f,.077f),LunaFur,.007f,Soft,.94f,22);
            g.Blob(new V(0,.170f,-.058f),new V(.066f,.167f,.026f),LunaRose,0,Satin,.89f,18);
            if(s>0) return;
            g.Blob(new V(0,.240f,0),new V(.126f,.032f,.092f),LunaDeep,.004f,Satin,.69f,16);
            g.Ring(new V(0,.240f,0),V.right*.127f,V.forward*.091f,.014f,LunaGold,.002f,Enamel,20,7);
        }

        static void LunaSuit(FG g)
        {
            g.Blob(new V(0,.068f,0),new V(.279f,.216f,.218f),LunaDeep,.009f,Soft,.81f,24);
            g.Blob(new V(0,.114f,-.008f),new V(.286f,.161f,.222f),LunaFur,.008f,Satin,.77f,22);
            g.Ring(new V(0,.224f,0),V.right*.263f,V.forward*.227f,.045f,LunaTeal,.007f,Satin,28);
            g.Ring(new V(0,.209f,0),V.right*.297f,V.forward*.267f,.014f,LunaAqua,.002f,Flat,28,7);
            g.Ring(new V(0,-.019f,0),V.right*.267f,V.forward*.210f,.025f,LunaLilac,.004f,Satin,26);
            V plate=new V(0,.083f,-.227f);
            g.Blob(plate,new V(.133f,.084f,.033f),LunaDeep,.005f,Satin,.52f,18);
            g.Prism(plate+new V(-.054f,0,-.036f),new V(.04f,.059f,.009f),LunaGold,4,.002f,Flat);
            for(int i=0;i<2;i++)
                g.Blob(plate+new V(.047f,.025f-.048f*i,-.035f),new V(.043f,.011f,.010f),
                    i==0?LunaAqua:LunaLilac,0,Flat,.67f,10);

            V pack=new V(0,.059f,.233f);
            g.Blob(pack,new V(.263f,.166f,.118f),LunaDeep,.009f,Satin,.53f,20);
            g.Blob(pack+V.forward*.079f,new V(.177f,.144f,.073f),LunaLilac,.005f,Enamel,.53f,18);
            for(int k=0;k<3;k++)
                g.Blob(pack+new V(0,.079f-.046f*k,.153f),new V(.103f,.012f,.009f),
                    k==0?LunaAqua:LunaDeep,.001f,Flat,.60f,10);
            foreach(int s in new[]{-1,1})
            {
                V tank=pack+V.right*(s*.212f);
                g.Blob(tank,new V(.077f,.189f,.084f),LunaSilver,.007f,Enamel,.70f,16);
                g.Blob(tank+V.down*.112f,new V(.082f,.044f,.089f),LunaTeal,.004f,Satin,.57f,14);
                g.Ring(tank+V.down*.114f,V.right*.082f,V.forward*.09f,.009f,LunaAqua,0,Flat,16,6);
            }
        }

        static void LunaBoots(FG g)
        {
            foreach(int s in new[]{-1,1})
            {
                V basePoint=new V(.157f*s,.099f,-.074f),angle=new V(0,-s*12,0);
                g.Blob(new V(.143f*s,.192f,.013f),new V(.125f,.129f,.125f),LunaLilac,.006f,Soft,.81f,16);
                g.Blob(basePoint+V.down*.052f,new V(.143f,.039f,.187f),LunaDeep,.007f,Soft,.58f,18,angle);
                g.Blob(basePoint+V.down*.025f,new V(.146f,.024f,.193f),LunaAqua,.002f,Satin,.52f,18,angle);
                g.Blob(basePoint+V.up*.030f,new V(.141f,.080f,.187f),LunaFur,.005f,Satin,.65f,18,angle);
                g.Blob(basePoint+new V(.021f*s,.030f,-.101f),new V(.128f,.068f,.105f),
                    LunaTeal,.004f,Enamel,.72f,16,angle);
                g.Blob(basePoint+new V(.014f*s,.102f,-.043f),new V(.081f,.016f,.028f),
                    LunaGold,.003f,Satin,.70f,12,angle);
            }
        }

        static void LunaSleeve(FG g)
        {
            g.Blob(new V(0,-.060f,0),new V(.119f,.148f,.116f),LunaSilver,.007f,Satin,.80f,18);
            g.Blob(new V(0,-.128f,0),new V(.112f,.076f,.112f),LunaIris,.004f,Soft,.8f,16);
            g.Ring(new V(0,-.117f,0),V.right*.117f,V.forward*.117f,.014f,LunaLilac,.002f,Soft,18,6);
        }

        static void LunaGlove(FG g,int s)
        {
            g.Blob(new V(0,-.021f,0),new V(.113f,.061f,.111f),LunaDeep,.005f,Soft,.68f,16);
            g.Ring(new V(0,-.044f,0),V.right*.108f,V.forward*.108f,.017f,LunaGold,.003f,Enamel,20,7);
            g.Blob(new V(0,-.130f,0),new V(.116f,.115f,.098f),LunaFur,.008f,Soft,.80f,18);
            g.Blob(new V(-s*.097f,-.123f,-.038f),new V(.053f,.069f,.059f),LunaFur,
                .005f,Soft,.92f,14,new V(0,0,-s*19));
            g.Blob(new V(0,-.125f,-.091f),new V(.061f,.052f,.012f),LunaTeal,.001f,Satin,.81f,14);
            g.Prism(new V(0,-.124f,-.106f),new V(.025f,.034f,.006f),LunaAqua,4,0,Flat);
        }

        static void LunaTail(FG g)
        {
            g.Blob(new V(0,-.012f,.167f),new V(.122f,.111f,.121f),LunaFur,.008f,Soft,1,20);
            for(int i=-1;i<=1;i++)
                g.Blob(new V(i*.073f,-.009f-.044f*Mathf.Abs(i),.217f),
                    new V(.061f,.067f,.075f),LunaFur,.003f,Soft,1,12);
        }

        static void LunaComet(FG g)
        {
            // A faceted, double-sided star with two tiny trailing sparks.
            foreach(int s in new[]{-1,1})
                g.Grid(10,3,(u,v)=>{
                    float a=u*Tau;
                    float r=(Mathf.RoundToInt(u*10)%2==0?.113f:.054f);
                    V d=new V(Mathf.Sin(a),Mathf.Cos(a),0);
                    V p=d*(r*v)+V.forward*(s*.052f*(1-v*v));
                    return new Surface(p,d*v+V.forward*s,C.Lerp(White,LunaGold,Smooth(v)));
                },.005f,Satin);
            g.Blob(new V(.05f,-.112f,.050f),V.one*.025f,LunaAqua,.002f,Flat,1,10);
            g.Blob(new V(.063f,-.164f,.092f),V.one*.015f,LunaGold,.002f,Flat,1,8);
        }

        void PoseLuna()
        {
            float m=reducedMotion?0f:1f;
            float lean=Mathf.Clamp01((lookElevation-22f)/45f);
            float drift=m*Mathf.Sin(2.35f*clock), bob=m*Mathf.Sin(3.63f*clock);
            bool greet=reaction==Reaction.Tap||reaction==Reaction.Summon||reaction==Reaction.Heal;
            bool extra=reaction==Reaction.Extra;
            float cheer=(greet||extra)?m*Pulse(elapsed,.27f,1.13f):0f;
            float win=reaction==Reaction.Win?m*Smooth(elapsed/.23f):0f;
            float lose=m*(reaction==Reaction.Lose?Smooth(elapsed/.23f):defending?defense.slump:0f);
            float reach=reaction==Reaction.Attack?m*Pulse(elapsed,.19f,.49f):0f;
            float alert=reaction==Reaction.Trap?m*Pulse(elapsed,.12f,.49f):defending?m*defense.alert:0f;
            float recoil=reaction==Reaction.Damage?m*Pulse(elapsed,.14f,.63f):
                defending?m*defense.impact*defense.power:0f;
            float brace=defending?m*defense.brace:0f;
            float land=defending?m*defense.land:0f;
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1:1;
                float flick=m*Bell(Mathf.Repeat(clock+.19f*i,4.8f),1.21f,.125f);
                // The ear tips follow the base with a delay, including the return after a hit.
                float lag=m*Bell(Mathf.Repeat(clock+.19f*i,4.8f),1.34f,.142f);
                if(defending) lag+=m*Pulse(defense.time-.061f-.043f*i,.13f,.42f);
                float t=elapsed-.038f*i;
                float tuck=reaction==Reaction.Tap?m*(Pulse(t,.126f,.327f)
                    -.52f*Pulse(t-.241f,.147f,.381f)+.21f*Pulse(t-.532f,.108f,.274f)):0f;
                float spread=(i==0?23f:28f)+4*drift+9*flick+16*tuck+21*brace+13*recoil+31*lose
                    -12*alert-8*win-7*cheer;
                float fold=(i==0?7f:50f)+6*bob+17*lag+22*tuck-16*flick+15*lose+9*land-22*alert-14*cheer;
                ears[i].localRotation=Quaternion.Euler(2*drift+12*reach-18*brace+14*recoil,
                    s*(4+6*flick),-s*spread);
                trails[i].localRotation=Quaternion.Euler(-9-25*i+6*drift-16*lag+12*recoil,
                    s*7*bob,-s*fold);

                // Both forearms aim independently. The left mitten reaches for the comet.
                float lift=Mathf.Max(win,cheer*(i==0||extra?1f:.39f));
                float wave=lift*m*Mathf.Sin(elapsed*17f+i);
                float jab=reach*(i==0?1f:-.4f);
                float side=defending?s*defense.push:0f;
                float idle=1-lift-brace;
                // Interpolate the bend and twist separately. A palm aimed nearly along the
                // forearm has no stable up vector to use as a look-rotation reference.
                Quaternion arm=Quaternion.Euler((31+17*lean+5*drift+42*jab)*idle+104*lift+(96-9*side)*brace,
                    -s*10*idle,s*((36+4*bob-14*lose+15*recoil+17*alert)*idle+61*lift+55*brace));
                Quaternion glove=Quaternion.Euler((52+12*lean+5*bob+27*jab-23*lose)*idle
                    +145*lift+(123-6*side)*brace,0,s*((-7+8*drift+17*alert)*idle+31*lift+12*wave+6*brace))
                    *Quaternion.Euler(0,s*(127*lift+57*brace),0);
                upper[i].localRotation=arm;
                lower[i].localRotation=Quaternion.Inverse(arm)*glove;
            }
            float smile=1f+.26f*cheer+.19f*win+.15f*alert;
            grin.localScale=new V(1,smile,1);
            grin.localPosition=V.up*(.093f*(smile-1f));
            // The puff lifts clear of the dock as the suit leans.
            float flinch=reaction==Reaction.Lose?m*Pulse(elapsed,.14f,.63f):recoil;
            float raise=20*lean+16*flinch+7*lose+11*land;
            tail.localRotation=Quaternion.Euler(5*drift-14*cheer-raise,12*bob+18*reach,0);

            // Orbit beside the helmet on a tilted ellipse so the eyes are never covered.
            float angle=m*clock*1.88f;
            float arc=Mathf.Cos(angle),depth=Mathf.Sin(angle);
            float twirl=(extra||greet||reaction==Reaction.Win)?m*Smooth(elapsed/.94f)*360f:0f;
            flourish.localPosition=new V(-.697f+.035f*arc-.035f*recoil,.158f+.09f*arc
                +.078f*cheer-.204f*lose-.099f*brace,-.098f+.172f*depth-.133f*reach);
            flourish.localRotation=Quaternion.Euler(11*depth,19*arc,-12+18*bob+twirl-31*recoil);
            flourish.localScale=V.one*(1+.17f*cheer+.20f*alert-.29f*lose);
        }
    }
}

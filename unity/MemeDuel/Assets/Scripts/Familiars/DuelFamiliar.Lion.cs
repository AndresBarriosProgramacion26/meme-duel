using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;
using FG = MemeDuel.FamiliarGeometry;
using static MemeDuel.FamiliarGeometry;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Lân • a little festival dancer. The eye cups, cheeks and lower jaw
        // stand proud of the mask so its profile reads through a full turn.
        static readonly C LionRed=Hex(0xF72739), LionCoral=Hex(0xFF623E), LionWine=Hex(0x981432),
            LionGold=Hex(0xFFBE29), LionLight=Hex(0xFFEB82), LionJade=Hex(0x12D8AE),
            LionTeal=Hex(0x007572), LionFur=Hex(0xFFF4DD), LionPlum=Hex(0x391633);
        static readonly V LionHinge=new V(0,-.152f,-.250f);

        void BuildLion()
        {
            spine=Joint(root,"Brocade",new V(0,.304f,0),LionCoat);
            face=Joint(spine,"Festival mask",new V(0,.786f,-.016f),LionMask);
            flourish=Joint(face,"Silk pompom",new V(0,.373f,-.049f),LionCrest);
            tail=Joint(spine,"Tasselled tail",new V(.122f,.018f,.182f),LionTail);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                ears[i]=Joint(face,"Fan ear " + i,new V(.389f*s,.217f,.022f),g=>LionEar(g,s));
                V center=LionSocket(s);
                eyes[i]=Joint(face,"Pearl eye " + i,center,g=>LionEye(g,s,false));
                eyelids[i]=Joint(face,"Wink " + i,center,g=>LionEye(g,s,true));
                trails[i]=Joint(face,"Temple bell " + i,new V(.547f*s,-.027f,-.063f),LionChime);
                upper[i]=Joint(spine,"Brocade sleeve " + i,new V(.252f*s,.302f,-.004f),LionSleeve);
                lower[i]=Joint(upper[i],"Drum paw " + i,new V(0,-.187f,0),LionPaw);
                trails[i+2]=Joint(root,"Dancing boot " + i,V.zero,LionBoot,sole:true);
            }
            grin=Joint(face,"Laughing jaw",LionHinge,g=>LionJaw(g,false));
            frown=Joint(face,"Closing jaw",LionHinge,g=>LionJaw(g,true));
        }

        static V LionSocket(int s)=>new V(s*.226f,.043f,-.351f);

        static void LionMask(FG g)
        {
            g.Blob(V.zero,new V(.533f,.395f,.384f),LionRed,.013f,Satin,.88f,40,default,
                (p,u)=>C.Lerp(LionWine,LionRed,Smooth(.76f+u.y*.9f)));
            LionEmbroidery(g);
            foreach(int s in new[]{-1,1})
            {
                V center=LionSocket(s);
                V tilt=new V(0,-19*s,0);
                Quaternion q=Quaternion.Euler(tilt);
                V P(float x,float y,float z)=>center+q*new V(x*s,y,z);
                // Each rim stays rigid while the lens blinks inside it.
                g.Blob(center,new V(.222f,.214f,.098f),LionPlum,.006f,Satin,.96f,20,tilt);
                g.Blob(P(0,0,-.026f),new V(.210f,.202f,.086f),LionGold,.003f,Enamel,1f,20,tilt);
                g.Blob(P(0,0,-.052f),new V(.187f,.181f,.068f),LionRed,.002f,Satin,1f,18,tilt);
                g.Ring(P(0,0,-.065f),q*V.right*.184f,V.up*.178f,.014f,LionPlum,.002f,Soft,26,6);
                // The arched white eyebrows roll out into a pair of soft curls.
                V brow=P(.215f,.114f,-.003f);
                g.Pipe(t=>t<.625f
                        ?Bezier(P(-.161f,.139f,-.05f),P(-.092f,.252f,-.014f),P(.078f,.247f,-.002f),brow,t/.625f)
                        :Bezier(brow,P(.297f,.034f,-.003f),P(.329f,.173f,.084f),P(.266f,.192f,.088f),(t-.625f)/.375f),
                    t=>t<.625f?.033f+.042f*t:.059f-.056f*Smooth((t-.625f)/.375f),
                    t=>LionFur,.005f,Soft,24,9);
                g.Blob(P(-.153f,.15f,-.047f),new V(.049f,.043f,.042f),White,.003f,Soft,1f,12);
                g.Arc(P(-.130f,.192f,-.056f),P(-.03f,.269f,-.034f),P(.123f,.234f,-.035f),
                    P(.190f,.151f,-.049f),.021f,.004f,White,0,Soft,12,7);
                // Scalloped mane and the lacquered boss supporting the bell.
                for(int k=0;k<3;k++)
                {
                    V c=new V(s*(.439f-.057f*k),-.066f-.093f*k,-.072f-.042f*k);
                    g.Blob(c,new V(.137f,.113f,.163f),k==1?White:LionFur,.005f,Soft,.92f,14,
                        new V(0,-s*21,s*(14+10*k)));
                }
                g.Blob(new V(.527f*s,.004f,-.068f),new V(.067f,.075f,.088f),LionGold,.005f,Enamel,1f,13);
                g.Blob(new V(.544f*s,.009f,-.121f),V.one*.048f,LionJade,.002f,Enamel,1f,12);
                g.Blob(new V(.319f*s,-.166f,-.327f),new V(.089f,.043f,.040f),LionCoral,
                    .002f,Soft,.87f,14,new V(0,-26*s,17*s));
                // A turned-up moustache and short whisker tips above the hinge.
                g.Blob(new V(.102f*s,-.161f,-.435f),new V(.139f,.063f,.079f),
                    LionFur,.004f,Soft,.91f,20,new V(0,-10*s,0));
                g.Arc(new V(.116f*s,-.178f,-.447f),new V(.21f*s,-.201f,-.452f),
                    new V(.298f*s,-.183f,-.409f),new V(.307f*s,-.124f,-.392f),
                    .051f,.003f,White,.003f,Soft,12,8);
                g.Arc(new V(.183f*s,-.202f,-.429f),new V(.226f*s,-.253f,-.415f),
                    new V(.313f*s,-.255f,-.346f),new V(.342f*s,-.196f,-.312f),
                    .023f,.003f,LionGold,.002f,Enamel,10,7);
            }
            // The forehead mirror and the small raised nose share a gold bezel.
            V slant=new V(29,0,0);
            g.Prism(new V(0,.275f,-.314f),new V(.104f,.133f,.042f),LionGold,4,.006f,Enamel,slant);
            g.Prism(new V(0,.293f,-.35f),new V(.076f,.093f,.024f),LionTeal,4,.003f,Satin,slant);
            g.Prism(new V(0,.303f,-.369f),new V(.054f,.069f,.016f),LionJade,4,0,Glass,slant);
            g.Prism(new V(-.012f,.325f,-.382f),new V(.015f,.024f,.008f),White,4,0,Flat,slant);
            g.Blob(new V(0,-.102f,-.468f),new V(.113f,.069f,.071f),LionGold,.005f,Enamel,.84f,18);
            g.Blob(new V(0,-.115f,-.514f),new V(.100f,.059f,.060f),LionPlum,.003f,Satin,.83f,18);
            g.Blob(new V(-.028f,-.092f,-.566f),new V(.027f,.010f,.007f),LionFur,0,Flat,1f,10);
        }

        static void LionEmbroidery(FG g)
        {
            // Gold cloud scrolls wrap around the back, following the same
            // superellipsoid as the mask rather than floating on a flat panel.
            V Back(float a,float h)
            {
                float r=Mathf.Sqrt(1-Mathf.Pow(Mathf.Abs(h/.395f),2f/.88f));
                return SuperPoint(new V(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r),new V(.539f,1,.390f),.88f)+V.up*h;
            }
            g.Pipe(t=>Back((t-.5f)*3.62f,-.192f+.032f*Mathf.Cos(t*Tau*5)),
                t=>.072f+.009f*Mathf.Cos(t*Tau*10),t=>LionFur,.005f,Soft,48,9);
            g.Pipe(t=>Back((t-.5f)*3.34f,-.099f+.032f*Mathf.Cos(t*Tau*5)),
                t=>.016f,t=>LionGold,.002f,Enamel,44,7);
            foreach(int s in new[]{-1,1})
            {
                V Scroll(float t)
                {
                    float a=t*Tau*1.26f+.6f;
                    float r=1f-.84f*t;
                    return Back(s*(.794f-.518f*r*Mathf.Cos(a)),.092f+.168f*r*Mathf.Sin(a));
                }
                g.Pipe(Scroll,t=>(.034f-.013f*t)*Smooth(t/.092f),t=>LionGold,.003f,Satin,31,7);
                g.Blob(Scroll(1),V.one*.043f,LionJade,.002f,Enamel,1f,11);
            }
            g.Blob(new V(0,.089f,.379f),new V(.139f,.132f,.035f),LionTeal,.005f,Satin,.93f,18);
            g.Ring(new V(0,.089f,.388f),V.right*.133f,V.up*.128f,.016f,LionGold,.003f,Enamel,21,7);
            g.Prism(new V(0,.089f,.415f),new V(.072f,.091f,.009f),LionLight,4,.003f,Satin);
            g.Prism(new V(0,.089f,.427f),new V(.034f,.046f,.005f),LionRed,4,.001f,Satin);
        }

        static void LionEye(FG g,int s,bool closed)
        {
            V tilt=new V(0,-19*s,0);
            Quaternion q=Quaternion.Euler(tilt);
            V P(float x,float y,float z)=>q*new V(x,y,z);
            if(closed)
            {
                g.Arc(P(-.146f,-.019f,-.108f),P(-.065f,.074f,-.144f),
                    P(.064f,.077f,-.144f),P(.146f,-.017f,-.108f),.021f,.018f,Ink,.001f,Flat,17,8);
                g.Arc(P(.086f*s,.015f,-.126f),P(.120f*s,.018f,-.119f),
                    P(.134f*s,.027f,-.112f),P(.16f*s,.056f,-.104f),.014f,.002f,Ink,0,Flat,8,6);
                return;
            }
            g.Blob(P(0,0,-.082f),new V(.174f,.171f,.071f),White,.001f,Soft,1f,24,tilt);
            V iris=P(-s*.043f,-.005f,-.117f);
            g.Blob(iris,new V(.126f,.137f,.057f),Ink,.003f,Soft,1f,22,tilt);
            g.Blob(iris+P(0,-.009f,-.020f),new V(.109f,.117f,.049f),LionJade,0,Satin,1f,20,tilt,
                (p,u)=>C.Lerp(LionJade,Ink,Smooth(1.06f+u.y*1.04f)));
            g.Blob(iris+P(0,.016f,-.044f),new V(.087f,.093f,.034f),Ink,0,Soft,.94f,18,tilt);
            // Conform both catchlights to the lens, including in a side view.
            void Glint(float x,float y,float r)
            {
                g.Grid(14,3,(u,v)=>{
                    float px=x+r*v*Mathf.Cos(u*Tau),py=y+r*v*Mathf.Sin(u*Tau);
                    float d=2f/.94f;
                    float shape=1-Mathf.Pow(Mathf.Abs(px/.087f),d)-Mathf.Pow(Mathf.Abs(py/.093f),d);
                    float z=Mathf.Pow(Mathf.Max(0f,shape),1/d);
                    return new Surface(iris+P(px,py+.016f,-.046f-.034f*z),P(px*4,py*4,-z),White);
                },0,Flat);
            }
            Glint(-.031f,.034f,.039f);
            Glint(.046f,-.044f,.017f);
        }

        static void LionJaw(FG g,bool sad)
        {
            // A curved jaw pivots at the cheeks. Keep the deep lining behind
            // the upper lip even on the widest of the two festival calls.
            V P(float x,float y,float z)=>new V(x,y,z)-LionHinge;
            float rise=sad?.044f:0f;
            g.Blob(P(0,-.275f+rise,-.288f),new V(.261f,.097f,.166f),LionRed,.008f,Satin,.78f,22);
            for(int k=-2;k<=2;k++)
                g.Blob(P(.073f*k,-.363f+rise+.012f*k*k,-.309f+.011f*k*k),
                    new V(.080f,.066f,.091f),LionFur,.004f,Soft,.93f,13,new V(0,-k*12,13*k));
            if(sad)
            {
                g.Blob(P(0,-.239f,-.415f),new V(.189f,.072f,.067f),LionFur,.003f,Soft,.87f,18);
                g.Arc(P(-.134f,-.275f,-.463f),P(-.091f,-.197f,-.503f),
                    P(.091f,-.197f,-.503f),P(.134f,-.275f,-.463f),.012f,.012f,Ink,0,Flat,16,7);
                return;
            }
            g.Blob(P(0,-.221f,-.389f),new V(.211f,.115f,.086f),LionPlum,.004f,Soft,.83f,22);
            g.Blob(P(0,-.294f,-.458f),new V(.095f,.041f,.024f),Pink,.001f,Satin,.9f,17);
            g.Blob(P(-.031f,-.280f,-.482f),new V(.027f,.008f,.005f),Hex(0xFFA3A6),0,Flat,1f,10);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(P(0,-.338f,-.445f),P(.108f*s,-.339f,-.449f),
                    P(.177f*s,-.305f,-.420f),P(.224f*s,-.217f,-.390f),
                    .019f,.025f,LionGold,.002f,Enamel,13,7);
                g.Blob(P(s*.139f,-.208f,-.458f),new V(.029f,.048f,.029f),
                    White,.002f,Soft,.82f,13,new V(0,0,-s*9));
            }
        }

        static void LionEar(FG g,int s)
        {
            V tilt=new V(-7,-s*23,-s*36);
            Quaternion q=Quaternion.Euler(tilt);
            V P(float x,float y,float z)=>q*new V(s*x,y,z);
            g.Blob(P(0,.092f,0),new V(.146f,.178f,.085f),LionRed,.009f,Soft,.88f,20,tilt);
            g.Blob(P(0,.104f,-.037f),new V(.139f,.162f,.067f),LionFur,.004f,Soft,.9f,18,tilt);
            g.Blob(P(0,.111f,-.075f),new V(.105f,.127f,.045f),LionGold,.003f,Enamel,.86f,17,tilt);
            g.Blob(P(0,.112f,-.091f),new V(.081f,.097f,.039f),LionTeal,.002f,Satin,.92f,15,tilt);
            g.Arc(P(-.053f,.043f,-.111f),P(.006f,.046f,-.151f),
                P(.059f,.105f,-.148f),P(.007f,.157f,-.12f),.026f,.005f,LionJade,.002f,Satin,10,7);
            g.Blob(P(0,.131f,.068f),new V(.074f,.089f,.024f),LionCoral,.002f,Soft,.91f,13,tilt);
        }

        static void LionPom(FG g,V center,float radius)
        {
            // Scalloped flutes keep the silk ball soft from every angle.
            g.Grid(32,14,(u,v)=>{
                float a=u*Tau,b=(v-.5f)*Mathf.PI;
                float r=Mathf.Cos(b), pleat=Mathf.Cos(a*8f+1.6f*b)*r;
                V n=new V(Mathf.Sin(a)*r,Mathf.Sin(b),-Mathf.Cos(a)*r);
                V p=n*(radius*(1f+.070f*pleat));
                return new Surface(center+p,n,C.Lerp(LionRed,LionCoral,Smooth(.48f+.53f*pleat+.33f*n.y)));
            },.008f,Soft);
        }

        static void LionCrest(FG g)
        {
            g.Blob(new V(0,.032f,0),new V(.088f,.073f,.087f),LionTeal,.004f,Satin,.83f,15);
            g.Ring(new V(0,.047f,0),V.right*.084f,V.forward*.084f,.018f,LionGold,.003f,Enamel,18,7);
            LionPom(g,new V(0,.163f,0),.112f);
            g.Blob(new V(-.038f,.200f,-.093f),new V(.032f,.012f,.013f),LionLight,0,Satin,.99f,11,
                new V(0,0,32));
        }

        static void LionBell(FG g,V center,float r)
        {
            g.Blob(center,V.one*r,LionGold,.005f,Enamel,1f,16,default,
                (p,u)=>C.Lerp(Orange,LionLight,Smooth(.54f+u.y*.69f)));
            g.Ring(center+V.up*r*.11f,V.right*r,V.forward*r,.092f*r,LionGold,.001f,Satin,16,6);
            g.Blob(center+new V(0,-.34f,-.928f)*r,V.one*(.192f*r),LionPlum,0,Flat,1f,9);
            g.Arc(center+new V(0,-.32f,-.947f)*r,center+new V(0,-.80f,-.78f)*r,
                center+new V(0,-1f,-.42f)*r,center+V.down*r,.073f*r,.061f*r,LionPlum,0,Flat,8,5);
        }

        static void LionChime(FG g)
        {
            g.Blob(new V(0,-.066f,0),new V(.019f,.099f,.019f),LionGold,.002f,Satin,.82f,10);
            g.Blob(new V(0,-.078f,0),V.one*.037f,LionRed,.003f,Satin,1f,11);
            LionBell(g,new V(0,-.156f,0),.069f);
        }

        static void LionCoat(FG g)
        {
            g.Blob(new V(0,.146f,.031f),new V(.316f,.298f,.252f),LionRed,.010f,Soft,.79f,26,default,
                (p,u)=>C.Lerp(LionWine,LionRed,Smooth(.56f+u.y*.71f)));
            g.Blob(new V(0,.114f,-.034f),new V(.257f,.235f,.208f),LionTeal,.006f,Satin,.8f,21);
            g.Ring(new V(0,.025f,.023f),.297f*V.right,.233f*V.forward,.039f,LionTeal,.005f,Soft,27);
            g.Ring(new V(0,.008f,.023f),.333f*V.right,.267f*V.forward,.013f,LionGold,.002f,Satin,26,7);
            g.Ring(new V(0,.317f,.037f),.301f*V.right,.243f*V.forward,.082f,LionFur,.007f,Soft,28,10);
            foreach(int s in new[]{-1,1})
            {
                g.Arc(new V(.260f*s,.281f,-.112f),new V(.198f*s,.216f,-.253f),
                    new V(.091f*s,.209f,-.264f),new V(0,.160f,-.271f),
                    .036f,.019f,LionJade,.003f,Satin,12,8);
                g.Arc(new V(.260f*s,.246f,-.120f),new V(.198f*s,.177f,-.261f),
                    new V(.091f*s,.170f,-.273f),new V(0,.125f,-.277f),
                    .012f,.010f,LionGold,.002f,Enamel,12,6);
            }
            LionBell(g,new V(0,.128f,-.299f),.096f);
        }

        static void LionSleeve(FG g)
        {
            g.Blob(new V(0,-.072f,0),new V(.126f,.163f,.127f),LionRed,.008f,Soft,.84f,18);
            g.Blob(new V(0,-.148f,0),new V(.133f,.066f,.130f),LionTeal,.005f,Satin,.7f,16);
            g.Ring(new V(0,-.135f,0),V.right*.132f,V.forward*.131f,.016f,LionGold,.002f,Enamel,19,7);
            g.Ring(new V(0,-.184f,0),V.right*.121f,V.forward*.117f,.016f,LionJade,.002f,Satin,18,6);
        }

        static void LionPaw(FG g)
        {
            g.Blob(new V(0,-.098f,0),new V(.123f,.117f,.101f),LionFur,.007f,Soft,.84f,17);
            for(int k=-1;k<=1;k++)
            {
                V toe=new V(.076f*k,-.183f+.021f*k*k,-.011f);
                g.Blob(toe,new V(.056f,.066f,.073f),White,.004f,Soft,.86f,13,new V(0,0,15*k));
                g.Blob(toe+new V(0,-.006f,-.066f),new V(.028f,.030f,.013f),LionCoral,
                    .001f,Soft,.88f,10);
            }
            g.Blob(new V(0,-.087f,-.095f),new V(.067f,.043f,.018f),LionRed,.002f,Satin,.85f,13);
            g.Prism(new V(0,-.087f,-.116f),new V(.031f,.031f,.004f),LionGold,4,0,Flat);
        }

        static void LionBoot(FG g)
        {
            g.Blob(new V(0,.206f,.020f),new V(.121f,.163f,.123f),LionWine,.006f,Soft,.8f,14);
            g.Blob(new V(0,.072f,-.069f),new V(.154f,.061f,.186f),LionTeal,.007f,Soft,.62f,17);
            g.Blob(new V(0,.120f,-.051f),new V(.153f,.085f,.174f),LionRed,.006f,Soft,.82f,17);
            g.Ring(new V(0,.182f,.001f),V.right*.121f,V.forward*.123f,.024f,LionGold,.003f,Satin,17,7);
            for(int k=-1;k<=1;k++)
                g.Blob(new V(.090f*k,.098f,-.196f+.032f*k*k),new V(.067f,.064f,.086f),
                    LionFur,.004f,Soft,.85f,13,new V(0,-12*k,0));
        }

        static void LionTail(FG g)
        {
            V Path(float t)=>Bezier(V.zero,new V(.190f,-.144f,.407f),
                new V(.570f,.025f,.383f),new V(.552f,.247f,.183f),t);
            g.Pipe(Path,t=>.058f+.012f*t,t=>t<.54f?LionRed:t<.69f?LionTeal:t<.79f?LionGold:LionFur,
                .007f,Soft,27,10);
            LionPom(g,Path(1),.122f);
            g.Arc(Path(1)+V.right*.011f,Path(1)+new V(.058f,.064f,.014f),
                Path(1)+new V(.092f,.111f,.01f),Path(1)+new V(.060f,.174f,-.019f),
                .070f,.003f,LionCoral,.004f,Soft,12,8);
        }

        void PoseLion()
        {
            float a=elapsed,t=clock,motion=reducedMotion?0f:1f;
            bool win=reaction==Reaction.Win,loss=reaction==Reaction.Lose;
            bool festival=win||reaction==Reaction.Summon||reaction==Reaction.Extra;
            bool greet=reaction==Reaction.Tap||reaction==Reaction.Heal;
            float lean=Mathf.Clamp01((lookElevation-22f)/45f);
            float sway=Mathf.Sin(t*2.35f)*motion;
            float step=(festival||greet?Pulse(a,.25f,1.15f):0f)*motion;
            float cheer=win?Smooth(a/.26f)*motion:0f;
            float lunge=(reaction==Reaction.Attack?Pulse(a,.17f,.49f):0f)*motion;
            float startle=(reaction==Reaction.Trap?Pulse(a,.11f,.58f):0f)*motion;
            float hurt=(loss||reaction==Reaction.Damage?Pulse(a,.14f,.58f):0f)*motion;
            float tired=(loss?Smooth(a/.23f):defending?defense.slump:0f)*motion;
            float brace=defending?defense.brace*motion:0f;
            float hit=defending?defense.impact*motion:0f;
            float echo=defending?defense.sway*motion:0f;
            // Short-long drum call. Paws answer on alternating beats while
            // the pompom bends a fraction later than the chin.
            float call=(festival||greet?Pulse(a,.145f,.318f)+Pulse(a-.272f,.205f,.60f):0f)*motion;
            float answer=(festival||greet?Pulse(a-.073f,.165f,.345f)+Pulse(a-.35f,.23f,.64f):0f)*motion;
            float clap=cheer*Mathf.Sin(12.8f*a);
            float jaw=call+.63f*startle+.95f*lunge+.26f*clap;
            grin.localRotation=Quaternion.Euler(-2f*sway-14f*jaw+4f*brace,0,0);
            flourish.localRotation=Quaternion.Euler(6f*sway+17f*answer-18f*lunge-24f*echo,
                9f*step,-8f*sway+12f*clap+16f*hurt+18f*tired-18f*echo*defense.push);
            // Lift the tassel as the hips rotate back in a flinch. The
            // counter-motion is strongest in the steep view on the field.
            float curl=14f*lean+16f*brace+19f*hurt+9f*tired;
            tail.localRotation=Quaternion.Euler(6f*sway+13f*brace-14f*echo-curl,
                -11f*sway+13f*lunge+15f*echo*defense.push,
                8f*Mathf.Sin(t*3.18f)*motion+12f*step+9f*clap-15f*tired);
            for(int i=0;i<2;i++)
            {
                float s=i==0?-1f:1f;
                float flick=Bell(Mathf.Repeat(t+.24f*i,4.2f),1.53f,.127f)*motion;
                float drum=step*Mathf.Sin(14.7f*a+i*Mathf.PI);
                float beat=Mathf.Clamp01(drum+s*clap*.68f);
                float lift=Mathf.Max(cheer,(festival||i==1?1f:.48f)*step);
                float paw=lunge*(i==0?1f:.28f);
                float swing=motion*Mathf.Sin(t*3.34f+i*.78f);
                ears[i].localRotation=Quaternion.Euler(13f*flick+14f*hit-10f*startle,
                    s*(8f*sway+12f*brace),s*(3f*swing+16f*flick+12f*lift+11f*drum
                    -18f*hurt-24f*tired-17f*brace-16f*hit));
                trails[i].localRotation=Quaternion.Euler(-9f*lean-6f*sway+17f*answer-16f*echo,
                    0,s*(8f+5f*swing+6f*drum+12f*startle+13f*brace)+17f*echo*defense.push);
                trails[i+2].localPosition=new V(.165f*s,.075f*beat,-.024f-.056f*beat);
                trails[i+2].localRotation=Quaternion.Euler(14f*beat,-s*(11f+8f*beat),s*3f*beat);
                Quaternion shoulder=Quaternion.Euler(34f+18f*lean+43f*paw+9f*startle,
                    -s*6f,s*(37f+4f*swing-11f*paw+13f*hurt-9f*tired));
                Quaternion wrist=Quaternion.Euler(31f+19f*lean+55f*paw+11f*startle,
                    s*7f,s*(4f+7f*sway+14f*hurt-9f*tired));
                upper[i].localRotation=shoulder;
                lower[i].localRotation=Quaternion.Inverse(shoulder)*wrist;
                Shield(i,new V(s*.162f,.032f+.085f*beat,-.123f),
                    new V(s*(.097f+.055f*drum),.122f+.036f*beat,-.094f),lean,lift);
                if(defending&&!reducedMotion)
                {
                    float delay=.035f*(1f+s*defense.push);
                    float guard=Smooth((defense.time+.391f-delay)/.216f)
                        *(1f-Smooth((defense.time-.06f-delay)/.258f));
                    Shield(i,new V(s*.062f,-.028f,-.218f),
                        new V(-s*.18f,.160f+.019f*hit,-.066f),lean,guard);
                }
            }
        }
    }
}

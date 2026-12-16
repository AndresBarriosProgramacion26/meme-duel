using System;
using UnityEngine;

namespace MemeDuel
{
    public sealed partial class DuelAudio
    {
        AudioSource parade,cadence,companion;
        AudioSource[] timed;
        bool performing,paused;
        float speed=1;
        public bool Performing=>performing;
        public bool Paused=>paused;
        public float ReplaySpeed=>speed;

        void TimelineSources()
        {
            parade=Source();cadence=Source();companion=Source();
            timed=new AudioSource[7+props.Length];
            new[]{charge,impact,body,meter,companion,parade,cadence}.CopyTo(timed,0);
            props.CopyTo(timed,7);
        }

        public void BeginSealScore()
        {
            performing=true;
            Cue("parade");    // Paper, locks, air and the spin.
            Cue("cadence");   // Music has its own slider.
        }
        public void EndSealScore()
        {
            if(!performing)return;
            performing=false;
            if(bus==null)return;
            StopVoice(parade);StopVoice(cadence);
        }
        float Underscore(float now)=>performing?.045f:now<duckUntil?DuckGain:1f;

        // Follow the same speed and pause as the cards. A menu tap and the
        // ordinary looping music remain independent from the battle clock.
        public void SetPlayback(bool freeze,float ratio,float time)
        {
            if(capture!=null||bus==null)return;
            ratio=Mathf.Clamp(ratio,.75f,2);
            if(paused!=freeze||speed!=ratio){
                foreach(var s in timed){
                    if(speed!=ratio)s.pitch=ratio;
                    if(paused!=freeze){
                        if(freeze)s.Pause();else s.UnPause();
                    }
                }
                paused=freeze;speed=ratio;
            }
            if(!paused&&performing&&time>.20f){
                // Only correct a real stall. Repeated seeks produce crackles on
                // small buffers, so allow a few frames of device latency.
                Align(parade,time);
                Align(cadence,time);
            }
        }
        static void Align(AudioSource source,float time)
        {
            if(source.isPlaying&&time<source.clip.length-.15f&&Mathf.Abs(source.time-time)>.135f)
                source.timeSamples=Mathf.RoundToInt(time*Rate);
        }

        internal sealed partial class Score
        {
            // Six locks, each delayed by half a beat. Leave the final tenth of
            // a second clear for the separate finishHit on the first contact frame.
            void Unlock()
            {
                int[] lockHz={392,466,524,587,698,784};
                for(int i=0;i<6;i++){
                    double at=.456+.2*i;
                    float pan=(i-2.5f)*.28f;
                    Brush(at-.174,.164,.45f,.82f,pan,true);
                    Glide(at-.09,.086,261,610,.079f,pan,true);
                    Brush(at,.048,.86f,.87f,pan);
                    Glide(at,.133,241,72,.4f,pan*.4f);
                    Plate(at+.003,lockHz[i],.21f,pan);
                    Note(Voice.Chime,at+.023,67+(i==0?0:i==1?3:i==2?5:i==3?7:i==4?10:12),.345,.135f,pan);
                }
                Brush(1.53,.861,.71f,.62f,-.37f,true);
                Brush(1.72,.654,.62f,.86f,.54f,true);
                Glide(1.56,.826,99,749,.187f,0,true);
                Glide(2.04,.358,702,1292,.098f,.37f,true);
                Clap(2.42,.83f);
                Glide(2.42,.53,167,44,.68f);
                Brush(2.439,.71,.48f,.56f);
                for(int i=0;i<10;i++){
                    float pan=Noise()*.85f;
                    Plate(2.443+i*.026,573+437*Math.Abs(Noise()),.109f*(1-i*.064f),pan);
                }
                Brush(2.751,.296,.43f,.91f,-.58f);
                Glide(2.769,.29,387,97,.21f);
                for(int i=0;i<5;i++){
                    double beat=3.24+.60*(i+1);
                    float pan=-.71f+.15f*i;
                    Glide(beat,.086,755+61*i,462,.112f,pan);
                    Brush(beat,.077,.32f,.63f,pan);
                }
                Brush(6.38,.776,.55f,.78f,.46f,true);
                Brush(6.91,.728,.72f,.50f,-.41f,true);
                Glide(6.79,.84,375,79,.21f,0,true);
                Glide(7.745,.217,126,1001,.273f,0,true);
                Brush(7.736,.237,.91f,.88f,.08f,true);
                Brush(8.24,.701,.31f,.76f,-.42f);
                Brush(8.26,.864,.27f,.51f,.41f);
            }
            // A syncopated 150 BPM cue. The visual cadence is 0.4 s, with the
            // first full bass attack at 2.4 s and a break before the final hit.
            void ParadeMusic()
            {
                Note(Voice.Air,0,43,1.91,.23f);
                Note(Voice.Bass,.19,31,1.81,.22f);
                for(int i=0;i<4;i++)Note(Voice.Air,1.23+i*.162,50+i*5,1.1-i*.17,.129f,(i%2==0?-.54f:.46f));
                int[] keys={31,34,36};
                int[] lead={74,79,77,74,72,70,72,74,79,82,81,77,74,72,77,74,72,74};
                for(int group=0;group<3;group++){
                    double s=2.4+1.6*group;
                    int bass=keys[group];
                    for(int i=0;i<16;i++){
                        double t=s+i*.10+(i%2)*.012;
                        if(t>=7.10)break;
                        if(i==0||i==3||i==6||i==8||i==11||i==14){
                            Kick(t,i==0||i==8?.81f:.54f);
                            Note(Voice.Bass,t+.042,bass+(i==6||i==14?7:0),.187,.37f);
                        }
                        if(i==4||i==12)Clap(t,.63f);
                        if(i%2==1)Brush(t,.058,.29f,.93f,(i%4==1?.48f:-.38f));
                        if(i%4==2){
                            Brush(t,.103,.37f,.77f,-.25f);
                            Glide(t,.087,824,369,.174f,-.45f);
                        }
                        if(i==1||i==5||i==9||i==13){
                            int a=bass+24;
                            Note(Voice.Keys,t,a,.176,.22f,-.39f);
                            Note(Voice.Keys,t,a+(group==0?3:4),.173,.19f,.39f);
                            Note(Voice.Keys,t,a+7,.196,.21f,-.09f);
                        }
                    }
                    int[] hits={0,3,5,8,10,14};
                    for(int j=0;j<hits.Length;j++){
                        double at=s+hits[j]*.1;
                        int k=lead[group*6+j];
                        Note(Voice.Lead,at,k,j==5?.278:.185,.301f,.10f);
                        Note(Voice.Keys,at+.003,k-12,.23,.148f,-.31f);
                        Note(Voice.Air,at+.116,k,.291,.086f,.54f);
                    }
                }
                for(int i=0;i<6;i++){
                    double u=7.104+.071*i;
                    Glide(u,.093,218+72*i,95+29*i,.251f);
                    Brush(u,.051,.36f,.57f);
                }
                // Resolve to G major as the result becomes readable.
                int[] triad={55,62,67,71,74,79};
                for(int i=0;i<triad.Length;i++){
                    float p=i%2==0?-.30f:.33f;
                    Note(Voice.Lead,8.224+.049*i,triad[i],1.23-i*.045,.205f,p);
                    Note(Voice.Chime,8.244+.061*i,triad[i]+12,.85,.14f,-p);
                }
                Kick(8.368,.6f);
                Note(Voice.Bass,8.419,31,1.17,.29f);
            }

            // Tiny material details after the main hit land between the boom
            // and the falling counter. The four sounds come from the rigs.
            void Companion(int model)
            {
                switch(model){
                    case 0: // headphones
                        Glide(.039,.071,741,1051,.196f,-.23f,true);
                        Glide(.107,.158,1051,388,.214f,.16f);
                        Brush(.114,.172,.187f,.62f);
                        break;
                    case 1: // pixel display
                        for(int i=0;i<4;i++){
                            int hz=1440-i*207;
                            Glide(.048+i*.037,.034,hz,hz,.161f,(i%2==0?.3f:-.3f));
                        }
                        break;
                    case 2: // cup
                        Plate(.114,1041,.145f,.19f);
                        Plate(.241,804,.115f,-.20f);
                        Brush(.18,.11,.21f,.75f);
                        break;
                    case 3: // two flaps
                        for(int i=0;i<2;i++){
                            double t=.072+i*.096;
                            Brush(t,.079,.48f,.58f,i==0?-.45f:.45f);
                            Glide(t,.097,573,356,.183f);
                            Glide(t+.008,.089,1137,716,.112f);
                        }
                        break;
                    default:
                        MateImpact(model);
                        break;
                }
            }
        }
    }
}

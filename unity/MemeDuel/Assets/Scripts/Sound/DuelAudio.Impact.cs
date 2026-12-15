using System;

namespace MemeDuel
{
    public sealed partial class DuelAudio
    {
        // These layers belong to a single visual gesture. A replay seek must also
        // retire its scrape, counter and low tail. Menu and music voices are separate.
        public void DropAction()
        {
            if(bus==null)return;
            StopVoice(charge);StopVoice(impact);StopVoice(body);StopVoice(meter);
            StopVoice(companion);EndSealScore();
            duckUntil=0;
        }

        internal sealed partial class Score
        {
            // Detuned plate resonances give fractures a material sound. The high
            // partials survive small phone speakers, the low body stays mono.
            void Plate(double at,double hz,float gain,float pan)
            {
                Glide(at,.127,hz*1.11,hz,gain,pan);
                Glide(at+.003,.17,hz*1.61,hz*1.53,gain*.46f,-pan);
                Glide(at+.008,.09,hz*2.29,hz*2.16,gain*.26f,pan);
            }
            void Fracture(float level)
            {
                Brush(.002,.036,.77f*level,.89f,.07f);
                Brush(.017,.078,.43f*level,.72f,-.23f);
                Plate(.013,316,.18f*level,.26f);
                Plate(.031,248,.15f*level,-.25f);
                double when=.041;
                for(int i=0;i<31;i++){
                    float softness=Math.Abs(Noise());
                    float pan=Noise()*.84f;
                    float weight=level*(1f-.68f*i/31)*(.36f+.64f*softness);
                    when+=.0028+.0176*i/31+.013*Math.Abs(Noise());
                    Brush(when,.012+.04*softness,.38f*weight,.55f+softness*.36f,pan);
                    if(i%3==0)
                        Plate(when+.002,450+881*softness,.106f*weight,pan);
                    if(i%4==1)
                        Glide(when,.054,236+146*softness,86,.154f*weight,pan);
                }
            }
            // Choose from the actual public LP change. A fresh hit at full health
            // and a hit that leaves a quarter of the bar should sound different.
            internal static int Pressure(int before,int after)
            {
                if(after<=0||before<=after)return 0;
                if(after<=2000)return 2;
                return before-after>=2200?1:0;
            }
            void Pulse(double at,float level)
            {
                Glide(at,.095,187,73,.34f*level);
                Glide(at+.012,.145,114,56,.27f*level);
                // Include the midrange so the knock survives a phone speaker.
                Glide(at+.002,.058,368,176,.14f*level);
                Brush(at+.006,.049,.32f*level,.24f);
            }
            void GroundHit(bool lethal,bool direct,int pressure)
            {
                if(direct&&!lethal&&pressure==0){
                    Glide(0,.12,257,76,.59f);
                    Glide(.011,.286,137,58,.43f);
                    Plate(.004,456,.245f,-.09f);
                    Clap(.008,.52f);
                    Brush(.022,.21,.54f,.3f,.27f);
                    Fracture(.41f);
                    return;
                }
                // Coherent low transient followed by a delayed body and a short
                // stereo tail. No pre-echo on the downbeat.
                Glide(.0,.155,226,55,.73f);
                Glide(.016,.46,119,49,.52f);
                Glide(.024,.66,82,37,.43f);
                Brush(.012,.43,.70f,.29f,-.24f);
                Brush(.036,.54,.62f,.22f,.33f);
                Brush(.083,.69,.46f,.135f);
                Note(Voice.Bass,.058,direct?33:30,.63,.25f);
                Plate(.004,direct?378:207,.29f,.08f);
                Fracture(direct?.78f:1f);
                if(direct){
                    Clap(.016,.62f);
                    Glide(.031,.21,952,144,.139f,.35f);
                    Glide(.054,.34,621,89,.094f,-.41f);
                    Brush(.135,.26,.45f,.63f,-.47f);
                }
                if(!lethal&&direct&&pressure==2){
                    // The second, quieter knock lands between the LP clicks.
                    Plate(.067,186,.194f,-.28f);
                    Pulse(.214,1f);
                    Pulse(.38,.77f);
                    Glide(.181,.45,407,159,.124f,.18f);
                }
                if(lethal){
                    Glide(.13,.76,92,32,.39f);
                    Brush(.176,.69,.64f,.39f,.32f);
                    Note(Voice.Air,.119,52,1.02,.148f,-.58f);
                    Plate(.198,164,.156f,.37f);
                    Glide(.083,.29,740,94,.152f,-.14f);
                    Brush(.113,.27,.62f,.83f,.25f);
                    for(int i=0;i<5;i++)
                        Plate(.182+i*.054,520-i*76,.113f-.013f*i,i%2==0?-.56f:.56f);
                }
            }
            void Sweep(int side)
            {
                float pan=side==0?-.67f:.67f;
                Brush(.0,.091,.72f,.76f,pan,true);
                Brush(.077,.133,.78f,.89f,-pan);
                Glide(.0,.137,128,943,.208f,pan,true);
                Glide(.077,.161,416,122,.185f,-pan);
                Brush(.088,.159,.69f,.34f);
            }
            void Detent(int pitch)
            {
                // Pitch steps descend over the visible count, not over frames.
                int hz=1290-99*pitch;
                Glide(0,.029,hz,hz-78,.173f);
                Glide(.001,.019,hz*1.85,hz*1.61,.079f);
                Brush(.001,.008,.255f,.78f);
                Glide(.001,.029,348,172,.141f);
            }
        }
    }
}

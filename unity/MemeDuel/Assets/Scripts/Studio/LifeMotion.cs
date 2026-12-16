using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        Material hitInk;
        bool lifeHit,stoppedCounting;
        int lastTick;
        float ImpactTime=>dramatic?touchAt:touchAt*(Direct?ArrivalAt:.5f);
        float Remaining=>Mathf.Max(.04f,bodyLength-ImpactTime);
        public float PointFeedback=>!Busy||Responding||Finale?0:Mathf.Clamp01((Elapsed-ImpactTime)/Remaining);
        public float CounterTime=>Mathf.InverseLerp(ImpactTime+Mathf.Min(.102f,.23f*Remaining),
            ImpactTime+Mathf.Min(.802f,.903f*Remaining),Elapsed);
        public float EdgeIntensity(int seat)
        {
            if(!Busy||Responding||Finale||reduced)return 0;
            int loss=lifeFrom[seat]-lifeTo[seat];
            if(loss<=0)return 0;
            float t=Elapsed-ImpactTime;
            if(t<0)return 0;
            float rise=.6f+.4f*Mathf.Clamp01(loss/2800f);
            float time=Mathf.Min(.98f,Remaining);
            float tail=1-Ease(.14f*time,time,t);
            float pulse=Mathf.Exp(-t*10.4f);
            return Mathf.Clamp01((.6f+.56f*pulse)*rise*tail);
        }
        public int Points(int side,int final)
        {
            if(!Busy||reduced||Finale)return final;
            if(Responding)return lifeFrom[side];
            float t=CounterTime;
            float ease=t*(1.76f-.76f*t);
            return Mathf.RoundToInt(Mathf.Lerp(lifeFrom[side],lifeTo[side],ease));
        }
        void PrepareCounters()
        {
            lifeHit=stoppedCounting=swung=collided=false;lastTick=-1;drive=0;
        }
        void Counters()
        {
            if(Elapsed<ImpactTime||stoppedCounting)return;
            if(reduced){
                if(Connected)DefendAt(StrikeAge);
                if(!lifeHit)ReactToPoints();
                lifeHit=true;
                return;
            }
            int lost=Mathf.Max(lifeFrom[0]-lifeTo[0],lifeFrom[1]-lifeTo[1]);
            if(!lifeHit){
                lifeHit=true;
                ReactToPoints();
                if(lost>0&&!Connected)sound?.Cue("damage");
                if(lifeTo[0]>lifeFrom[0]||lifeTo[1]>lifeFrom[1])sound?.Cue("heal");
                if(lost<=0)stoppedCounting=true;
            }
            if(lost<=0)return;
            float progress=CounterTime;
            if(progress>=1){
                stoppedCounting=true;
                sound?.Cue(lifeTo[0]==0||lifeTo[1]==0?"empty":"stop");
                return;
            }
            if(progress<=0)return;
            // Always derive the tick from simulation time, never from FPS. Drop
            // missed clicks when the player skips ahead instead of stacking them.
            int count=Mathf.Clamp(Mathf.RoundToInt(Remaining*16),3,12);
            int step=Mathf.FloorToInt(count*progress);
            if(step>lastTick){
                sound?.Cue("tick",Mathf.Clamp((int)(progress*6),0,5));
                lastTick=step;
            }
        }
        void DrawLifeFeedback()
        {
            float near=EdgeIntensity(0),far=EdgeIntensity(1);
            bool striking=Striking&&Direct&&Connected;
            if(near+far<.002f&&!striking)return;
            if(!hitInk){
                var effect=Resources.Load<Shader>("Studio/HitInk");
                if(!effect||!effect.isSupported)return;
                hitInk=new Material(effect);
            }
            var a=striking?ToUI(arena.TransformPoint(src)):default;
            var b=striking?ToUI(arena.TransformPoint(dst)):default;
            float p=ActionTime;
            float trail=Ease(.31f,.418f,p)*(1-Ease(ArrivalAt,.637f,p));
            hitInk.SetVector("_Start",new Vector4(a.x,a.y,drive,trail));
            hitInk.SetVector("_End",new Vector4(b.x,b.y,StrikeAge,striking?Power:0));
            hitInk.SetVector("_Damage",new Vector4(near,far,striking?1:0,deadly?1:0));
            hitInk.SetVector("_Ink",hue);
            Composite(hitInk,1);
            DirectNumber();
        }
    }
}

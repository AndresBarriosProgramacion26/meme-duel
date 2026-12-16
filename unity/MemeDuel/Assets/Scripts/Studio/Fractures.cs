using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // Only two immutable meshes are used for all the ground cracks. Lasting
        // damage is derived from visible LP. The momentary crater is independent
        // and cannot carry across a seek, a new match or a skin change.
        Mesh wounds,crater,chips;
        readonly Renderer[] scars=new Renderer[2];
        Renderer spall,blast;
        readonly int[] wearLP={-1,-1};
        readonly MaterialPropertyBlock fractureBlock=new MaterialPropertyBlock();
        static readonly int Extent=Shader.PropertyToID("_Extent");
        static readonly int Burst=Shader.PropertyToID("_Burst");
        static readonly int Placement=Shader.PropertyToID("_Placement");
        static readonly int Energy=Shader.PropertyToID("_Color");
        static readonly int Spin=Shader.PropertyToID("_Spin");
        Vector4 craterOrigin,craterSpin;
        Color shockColor;
        public bool HasCrater=>blast&&blast.enabled;
        public bool HasChips=>spall&&spall.enabled;
        public float Wear(int seat)=>wearLP[seat]<0?0:Mathf.Clamp01(1-wearLP[seat]/8000f);
        void CutSurface()
        {
            if(wounds)return;
            wounds=ImpactGeometry.Wounds();
            var enamel=Paint("Fracture","enamel",Rose);
            for(int side=0;side<2;side++){
                var s=scars[side]=Bind(Node("Wear "+side,dressing,new Vector3(0,.007f,0)),wounds,enamel);
                s.transform.localRotation=Quaternion.Euler(0,side==0?180:0,0);
                s.enabled=false;
            }
            crater=ImpactGeometry.Crater();chips=ImpactGeometry.Chips();
            blast=Bind(Node("Impact",dressing),crater,Paint("Fracture","impact",Sun,1));
            spall=Bind(Node("Spall",dressing),chips,Paint("Spall","chips",Sun,1));
            blast.enabled=spall.enabled=false;
        }
        void DisposeSurface()
        {
            if(wounds)Object.Destroy(wounds);
            if(crater)Object.Destroy(crater);
            if(chips)Object.Destroy(chips);
        }
        void DisplayWear(int side,int life)
        {
            life=Mathf.Clamp(life,0,8000);
            if(wearLP[side]==life)return;
            wearLP[side]=life;
            var s=scars[side];
            s.enabled=life<8000;
            if(!s.enabled)return;
            float sign=side==0?-1:1;
            float lost=Wear(side);
            fractureBlock.Clear();
            fractureBlock.SetColor(Energy,C(0xff5226));
            fractureBlock.SetVector(Placement,new Vector4(0,0,sign,sign));
            fractureBlock.SetVector(Extent,new Vector4(lost,.85f+.15f*lost,0,0));
            s.SetPropertyBlock(fractureBlock);
        }
        void ShowWear(Board b)
        {
            if(b==null)return;
            DisplayWear(0,b.sides[0].lp);
            DisplayWear(1,b.sides[1].lp);
        }
        void RollWear()
        {
            if(!Busy||goalView==null)return;
            for(int side=0;side<2;side++)if(lifeFrom[side]!=lifeTo[side])
                DisplayWear(side,Points(side,lifeTo[side]));
        }
        void CrackAt(Vector3 pos,float power,Color tint,int struck=-1)
        {
            if(reduced||power<.45f)return;
            var centre=new Vector3(pos.x,.0105f,pos.z);
            // A direct strike starts at the dock. Clip only the spreading wave
            // to the defending half of the table. The LP meter stays in the HUD.
            shockColor=Color.Lerp(C(0xff8446),tint,.6f);
            float radius=.24f+.90f*power;
            craterOrigin=new Vector4(centre.x,centre.z,radius,struck<0?0:struck==0?-1:1);
            // Derive orientation from public events. Replays of the same
            // action leave the same mark on both seats, with no RNG draws.
            float angle=Mathf.Repeat((Shot.id+1)*137.508f+Shot.slot*53+Shot.n*.017f,360);
            float rad=angle*Mathf.Deg2Rad;
            craterSpin=new Vector4(Mathf.Cos(rad),Mathf.Sin(rad),0,0);
            var turn=Quaternion.Euler(0,angle,0);
            blast.transform.SetLocalPositionAndRotation(centre,turn);
            blast.transform.localScale=new Vector3(radius,1,radius);
            spall.transform.SetLocalPositionAndRotation(centre,turn);
            blast.enabled=true;
            spall.enabled=Shake>0;
        }
        void Widen(float seconds,float power,float hold=.73f)
        {
            if(!blast.enabled)return;
            float front=EaseOut((seconds+.024f)/.272f);
            float opacity=1-Ease(hold*.52f,hold,seconds);
            float heat=(1-Ease(.065f,.421f,seconds))*Mathf.Min(1,power*1.55f);
            fractureBlock.Clear();
            fractureBlock.SetColor(Energy,shockColor);
            fractureBlock.SetVector(Placement,craterOrigin);
            fractureBlock.SetVector(Spin,craterSpin);
            fractureBlock.SetVector(Extent,new Vector4(front,opacity,heat,seconds));
            blast.SetPropertyBlock(fractureBlock);
            if(spall.enabled){
                fractureBlock.Clear();
                fractureBlock.SetColor(Energy,shockColor);
                fractureBlock.SetVector(Burst,new Vector4(seconds*Mathf.Max(1,.75f/hold),power,power,power));
                spall.SetPropertyBlock(fractureBlock);
            }
            if(seconds>=hold)StopCracking();
        }
        void StopCracking()
        {
            if(blast)blast.enabled=spall.enabled=false;
        }
    }
}

using UnityEngine;
using static MemeDuel.StudioModel;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        readonly DuelFamiliar[] studio=new DuelFamiliar[DuelFamiliar.Count];
        readonly Transform[] stands=new Transform[DuelFamiliar.Count];
        readonly Pedestal[] samples=new Pedestal[DuelFamiliar.Count];
        public bool Outfit {get;private set;}
        public bool CloseMate {get;private set;}
        public bool FieldStand {get;private set;}
        public float spin;
        float elevation=14.3f;
        public float MateElevation=>elevation;
        Headliner exhibit;
        int lookIndex=-1,model;
        float exhibitTime;
        public int studioIndex {
            get=>model;
            set{
                int next=value==-1?-1:DuelFamiliar.Safe(value);
                if(model==next)return;
                bool refresh=CloseMate||Outfit||(model>=DuelFamiliar.Originals)!=(next>=DuelFamiliar.Originals);
                if(IsStudio&&model>=0&&studio[model])studio[model].React("idle");
                if(next<DuelFamiliar.Originals)FieldStand=false;
                model=next;spin=0;
                if(Outfit&&(model<0||model>=DuelFamiliar.Originals))ShowOutfit(false);
                else if(IsStudio&&refresh)RefreshWardrobe();
                else if(IsStudio)LightFloor();
            }
        }
        public int GroupStart=>model>=DuelFamiliar.Originals?DuelFamiliar.Originals:0;
        public int SampleStyle(int i)=>i<DuelFamiliar.Originals||CloseMate&&FieldStand?fieldSkin[0]:i-DuelFamiliar.Originals;
        public int VisibleStand(int i)=>samples[i]?.Style??-1;
        public void MatchStand(bool useField)
        {
            if(!CloseMate||model<DuelFamiliar.Originals||FieldStand==useField)return;
            FieldStand=useField;
            // Switching just the stand must not reset the pet's pose, yaw or cue.
            samples[model].Dress(SampleStyle(model),Swatch.Pet(model));
            BindPropShadow();
        }

        Renderer showFloor;
        readonly MaterialPropertyBlock spot=new MaterialPropertyBlock();
        void BuildStudio()
        {
            showFloor=Plane("Ink floor",room,new Vector3(0,-.023f,0),52,42);
            showFloor.sharedMaterial=Paint("Showroom","Ink",Color.white);
        }
        void LightFloor()
        {
            float x=CloseMate?0:(model-GroupStart-1.5f)*2.01f;
            spot.SetColor("_Color",Swatch.Pet(model));
            spot.SetVector("_Stage",new Vector4(x,CloseMate?0:-.21f,model<0||Outfit?0:1,CloseMate?1.025f:.898f));
            showFloor.SetPropertyBlock(spot);
        }
        void EnsureSample(int i)
        {
            if(studio[i])return;
            var stand=stands[i]=Node("Display "+Names[i],room).transform;
            stand.localScale=new Vector3(.733f,.797f,.733f);
            samples[i]=new Pedestal(stand);
            var holder=Node("Model",stand,new Vector3(0,.285f,0)).transform;
            holder.localScale=new Vector3(1.16f,1.066f,1.16f);
            studio[i]=NewMate(i,holder,Vector3.zero);
            Aura(stand,new Vector3(0,.282f,0),1.64f,1.59f,Swatch.C(0x02051d,.75f),1);
            Aura(stand,new Vector3(0,-.017f,0),3.56f,3.56f,Swatch.Alpha(Swatch.Pet(i),.70f),3);
        }
        void ResetWardrobe()
        {
            FieldStand=CloseMate=Outfit=false;
            spin=0;elevation=14.3f;lookIndex=-1;
            if(exhibit!=null)exhibit.gameObject.SetActive(false);
        }
        void RefreshWardrobe()
        {
            if(Outfit)Look(new Vector3(.24f,.93f,0),10.7f,14.3f,0,23);
            else if(CloseMate)AimMate(spin,elevation);
            else Look(new Vector3(0,.685f,0),12.65f,14.3f,0,23);
            for(int i=0;i<studio.Length;i++){
                bool active=!Outfit&&(CloseMate?i==model:i>=GroupStart&&i<GroupStart+4);
                if(!active){if(stands[i])stands[i].gameObject.SetActive(false);continue;}
                EnsureSample(i);
                var stand=stands[i];
                stand.gameObject.SetActive(true);
                stand.localPosition=CloseMate?Vector3.zero:new Vector3((i-GroupStart-1.5f)*2.01f,0,0);
                stand.localRotation=Quaternion.identity;
                samples[i].Dress(SampleStyle(i),Swatch.Pet(i));
                studio[i].SetLookElevation(CloseMate?elevation:14.3f);
                studio[i].SetReducedMotion(reduced);
            }
            TickWardrobe(0);
            LightFloor();
            BindPropShadow();
        }
        public void ShowOutfit(bool show)
        {
            if(show&&(model<0||model>=DuelFamiliar.Originals))return;
            ResetWardrobe();
            Outfit=show;
            if(show){
                if(!exhibit)exhibit=Node("Wardrobe only",room).AddComponent<Headliner>();
                exhibit.gameObject.SetActive(true);
            }
            if(IsStudio)RefreshWardrobe();
        }
        public void InspectMate(bool show)
        {
            ResetWardrobe();
            CloseMate=show&&model>=0;
            if(IsStudio)RefreshWardrobe();
        }
        public void AimMate(float yaw,float tilt)
        {
            if(!CloseMate)return;
            spin=Mathf.Repeat(yaw,360);
            elevation=Mathf.Clamp(tilt,7,64);
            float rise=Mathf.InverseLerp(13,60,elevation);
            Look(new Vector3(0,.787f-.30f*rise,0),9.77f+.68f*rise,elevation,0,23);
            if(studio[model])studio[model].SetLookElevation(elevation);
        }
        void DressPreview(float delta)
        {
            if(exhibit==null)return;
            if(lookIndex!=model){
                lookIndex=model;
                exhibit.Setup(Swatch.Pet(model),model);
                exhibitTime=0;
            }
            if(!reduced)exhibitTime+=delta;
            exhibit.Animate(.51f+.121f*Mathf.Sin(exhibitTime*1.77f));
            exhibit.transform.localPosition=new Vector3(.24f,.21f,0);
            exhibit.transform.localScale=Vector3.one*.437f;
            exhibit.transform.localRotation=Quaternion.Euler(0,spin,0);
        }
        public void Preview(int index,string cue)
        {
            if(Outfit||!DuelFamiliar.Valid(index)||!studio[index])return;
            studio[index].React(cue);
            samples[index].Tap();
        }
        public void TapSample(int index)=>samples[index].Tap();
        public Vector2 StudioPos(int n)=>ToUI(stands[n].position);
        void TickWardrobe(float dt)
        {
            if(Outfit){DressPreview(dt);return;}
            for(int k=GroupStart;k<GroupStart+4;k++){
                if(CloseMate&&k!=model)continue;
                var stand=stands[k];
                bool focus=k==model;
                if(CloseMate){
                    stand.localRotation=Quaternion.Euler(0,spin,0);
                    studio[k].transform.localRotation=Quaternion.identity;
                }else{
                    var current=stand.localPosition;
                    stand.localPosition=Vector3.Lerp(current,new Vector3(current.x,focus?.046f:0,focus?-.21f:.12f),reduced?1:1-Mathf.Exp(-dt*9));
                    studio[k].transform.localRotation=Quaternion.Euler(0,focus?spin:(k-GroupStart-1.5f)*9,0);
                }
                samples[k].Hover(focus&&!CloseMate);
                samples[k].Tick(dt,reduced);
            }
        }
    }
}

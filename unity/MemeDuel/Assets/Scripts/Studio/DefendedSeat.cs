using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        int defendingSeat=-1;
        Vector3 companionSize,companionPosition;
        public int DefendingSeat=>defendingSeat;
        public Vector2 StrikeDestination=>ToUI(arena.TransformPoint(dst));

        // The line while selecting, the response window, the travelling card,
        // light, impact ring and damage wave use the same point in table space.
        // Aim at the ribcage at rest. The rig can then recoil away from the hit.
        Vector3 DefendedPoint(int seat)
        {
            var actor=pets[seat];
            if(actor && actor.isActiveAndEnabled)
                return arena.InverseTransformPoint(actor.transform.TransformPoint(new Vector3(0,.79f,0)));
            // A skin with no companion still has a player directly behind their hand.
            var hand=new Vector3(.5f,seat==0?.126f:.891f,0);
            var ray=cam.ViewportPointToRay(hand);
            var surface=new UnityEngine.Plane(arena.up,arena.TransformPoint(Vector3.up*.22f));
            return surface.Raycast(ray,out float d)?arena.InverseTransformPoint(ray.GetPoint(d)):
                new Vector3(0,.22f,seat==0?-4.59f:4.59f);
        }
        public Vector2 DefendedUI(int seat)=>ToUI(arena.TransformPoint(DefendedPoint(seat)));
        void DefendAt(float age)
        {
            int seat=Shot.dest;
            var pet=pets[seat];
            if(!pet||!pet.isActiveAndEnabled)return;
            if(defendingSeat!=seat){
                companionSize=pet.transform.localScale;
                companionPosition=pet.transform.localPosition;
                defendingSeat=seat;
            }
            // Ease the subject forward off its base for a readable silhouette.
            // Keep the chest fixed while the animated joints brace for contact.
            if(!reduced){
                float focus=Throb(age,-.47f,-.021f,Mathf.Min(.73f,Remaining));
                float size=(1+.225f*focus);
                pet.transform.localScale=companionSize*size;
                pet.transform.localPosition=companionPosition-pet.transform.localRotation
                    *Vector3.up*(.79f*companionSize.y*(size-1));
            }
            var dir=pet.transform.InverseTransformDirection(arena.TransformDirection(strikeUnit));
            pet.Defend(age,Power,Mathf.Clamp(dir.x,-1,1),lifeTo[seat]<=0);
        }
        void EndContact(bool lethal=false)
        {
            if(defendingSeat<0)return;
            var p=pets[defendingSeat];
            if(p){
                p.transform.SetLocalPositionAndRotation(companionPosition,p.transform.localRotation);
                p.transform.localScale=companionSize;
                if(lethal)p.React("lose");
                p.EndDefense();
            }
            defendingSeat=-1;
        }
        public void ResetCompanions()
        {
            EndContact();
            foreach(var p in pets)if(p)p.React("idle");
        }
        void ReactToPoints()
        {
            for(int i=0;i<2;i++){
                if(!pets[i]||lifeFrom[i]==lifeTo[i]||Connected&&i==Shot.dest)continue;
                pets[i].React(lifeTo[i]<lifeFrom[i]?"damage":"heal");
            }
        }
    }
}
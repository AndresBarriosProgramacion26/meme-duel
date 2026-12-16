using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        readonly Vector3[][] silhouettes=new Vector3[propMeshes.Length][];
        Vector3[] displayedVolume;
        // Solve both vertical frustum limits together. The title ends at 129
        // and the first selector starts at 727 in the 1600 x 900 safe frame.
        // Use the same volume at rest and in motion so the camera never pumps.
        void FitItem(float heading,float pitch)
        {
            const float fov=31;
            float slope=Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
            float above=slope*(450-139)/450,below=slope*(704-450)/450;
            float side=slope*595/450;
            var turn=Quaternion.Euler(pitch,heading,0);
            var inv=Quaternion.Inverse(turn);
            float top=0,bottom=0,wide=0;
            foreach(var point in displayedVolume){
                var p=inv*point;
                top=Mathf.Max(top,p.y-above*p.z);
                bottom=Mathf.Min(bottom,p.y+below*p.z);
                wide=Mathf.Max(wide,Mathf.Abs(p.x)/side-p.z);
            }
            float range=Mathf.Max(wide,(top-bottom)/(above+below))*1.045f;
            float center=(top+bottom+(below-above)*range)*.5f;
            Look(gallery.position+turn*Vector3.up*center,range,pitch,heading,fov);
        }

        // Exercise the extreme camera pitches and azimuths over the whole
        // flight, rather than testing just the default still at rest.
        public bool FramingSafe()
        {
            float initialYaw=ItemYaw,initialPitch=ItemTilt;
            try{
                for(int step=0;step<12;step++)foreach(float pitch in new[]{16,34,60,79}){
                    AimItem(step*30,pitch);
                    var view=cam.transform.worldToLocalMatrix;
                    foreach(var point in displayedVolume){
                        var p=view.MultiplyPoint3x4(point+gallery.position);
                        if(p.z<=0||p.z>=cam.farClipPlane)return false;
                        var zoom=450/(Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad/2)*p.z);
                        float y=450-p.y*zoom;
                        if(y<135||y>710||Mathf.Abs(p.x*zoom)>600)return false;
                    }
                }
            }finally{AimItem(initialYaw,initialPitch);}
            return true;
        }

        sealed partial class Prop
        {
            // Once per mesh in the gallery. Sample the poses through the end
            // of a click. Use local bounds per joint, including the moving
            // claw, the lid and coin and the full flight of the rocket.
            public Vector3[] FlightVolume(float radius)
            {
                const int samples=36;
                var points=new Vector3[samples*8*parts.Length+48];
                int j=0;
                for(int i=0;i<24;i++){
                    float a=i*Mathf.PI/12;
                    var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
                    points[j++]=v;
                    points[j++]=v*.93f-Vector3.up*(.27f*radius);
                }
                for(int s=0;s<samples;s++){
                    Pose(s*.043f,s*1.344f,false);
                    var home=carrier.worldToLocalMatrix;
                    foreach(var part in parts){
                        var local=home*part.transform.localToWorldMatrix;
                        var box=part.localBounds;
                        var min=box.min;var max=box.max;
                        for(int k=0;k<8;k++){
                            var corner=new Vector3((k&1)==0?min.x:max.x,(k&2)==0?min.y:max.y,(k&4)==0?min.z:max.z);
                            points[j++]=local.MultiplyPoint3x4(corner);
                        }
                    }
                }
                Pose(Rest,0,true);
                return points;
            }
        }
    }
}

using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        int viewKey=-1;
        public int ViewKey=>viewKey;
        public bool ViewingItem=>viewKey!=-1;
        Prop featured;
        readonly Prop[,] collection=new Prop[2,propMeshes.Length];
        Transform gallery,disc;
        Renderer backdrop;
        float yaw,tilt;
        public float FieldYaw=>yaw;
        public float FieldTilt=>tilt;
        public float ItemYaw {get;private set;}
        public float ItemTilt {get;private set;}

        void ResetExhibit()
        {
            if(gallery)gallery.gameObject.SetActive(false);
            if(featured!=null)featured.carrier.gameObject.SetActive(false);
            featured=null;viewKey=-1;
            cam.farClipPlane=85;
            yaw=0;tilt=60;
            HighlightProp();
            foreach(var seat in playing)if(seat!=null)foreach(var item in seat.props)item.Reset(reduced);
        }
        public void ViewProp(int key)
        {
            if(key<0||key>=ObjectCount)return;
            if(!gallery){
                gallery=Node("Ornament gallery",root,Vector3.up*36).transform;
                disc=DisplayBase(gallery,Mint);
                backdrop=Plane("Gallery floor",gallery,new Vector3(0,-.47f,0),80,80);
                backdrop.sharedMaterial=Paint("Lightwell","scenery",Color.white);
                Aura(gallery,new Vector3(0,.006f,0),2f,1.94f,C(0x030319,.75f),1);
            }
            if(featured!=null)featured.carrier.gameObject.SetActive(false);
            gallery.gameObject.SetActive(true);
            if(!ViewingItem)foreach(var side in playing)foreach(var prop in side.props)prop.Reset(reduced);
            viewKey=key;
            int id=SceneryCode(key),seat=key/ObjectsPerSeat;
            Color tint=Accent(fieldSkin[seat],seat);
            Tint(backdrop,tint);
            Tint(disc.GetComponent<Renderer>(),tint);
            featured=collection[seat,id]??=new Prop(id,gallery,tint);
            featured.carrier.gameObject.SetActive(true);
            featured.Reset(reduced);
            float size=Mathf.Max(.81f,Mathf.Max(featured.Size.x,Mathf.Max(featured.Size.y,featured.Size.z)));
            float radius=.716f*size;
            disc.localScale=Vector3.one*radius;
            backdrop.transform.localPosition=Vector3.down*(radius*.465f);
            // Place camera and floor in an isolated volume, keeping the real
            // field intact even during selection changes and rapid backtracking.
            displayedVolume=silhouettes[id]??=featured.FlightVolume(radius);
            cam.farClipPlane=24;
            AimItem(-16,34);
            BindPropShadow();
        }
        void TickExhibit(float dt)=>featured.Frame(dt,clock,reduced);
        public void AimItem(float horizontal,float vertical)
        {
            ItemYaw=Mathf.DeltaAngle(0,horizontal);
            ItemTilt=Mathf.Clamp(vertical,16,79);
            FitItem(ItemYaw,ItemTilt);
        }
        public void CloseItem()
        {
            if(!ViewingItem)return;
            gallery.gameObject.SetActive(false);
            featured.carrier.gameObject.SetActive(false);
            featured=null;viewKey=-1;cam.farClipPlane=85;
            AimField(yaw,tilt);
            BindPropShadow();
        }

        // A separate in-match framing fits both streets without disturbing
        // the default projection for card combat and hand placement.
        public void FieldOverview(bool wide)
        {
            if(!IsDuel||ViewingItem||Busy)return;
            if(wide){MateLook(53);Look(new Vector3(0,.05f,-.45f),25.4f,53,0,31);}
            else LookBase();
        }

        // Reframe the entire rectangle for the new azimuth. Include the high
        // roofs and the projecting lower plinths when fitting the safe area.
        public void AimField(float horizontal=0,float vertical=60)
        {
            yaw=Mathf.DeltaAngle(0,horizontal);
            tilt=Mathf.Clamp(vertical,19,73);
            const float fov=31;
            var middle=new Vector3(0,.21f,-.58f);
            var inv=Quaternion.Inverse(Quaternion.Euler(tilt,yaw,0));
            float slope=Mathf.Tan(fov*.5f*Mathf.Deg2Rad),distance=21;
            for(int i=0;i<8;i++){
                var v=inv*(new Vector3((i&1)==0?-9.59f:9.59f,(i&2)==0?-.22f:1.18f,(i&4)==0?-5.97f:5.82f)-middle);
                distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(v.x)/1.674f,Mathf.Abs(v.y)/.802f)/slope-v.z);
            }
            MateLook(tilt);
            Look(middle,distance,tilt,yaw,fov);
        }
    }
}

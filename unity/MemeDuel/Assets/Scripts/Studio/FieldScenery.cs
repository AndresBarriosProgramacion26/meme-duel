using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // Per seat: two smaller mechanical toys, two rail toys, a street
        // and a landmark. The stable sound id can differ from the shelf order.
        public const int ObjectsPerSeat=6;
        public const int ObjectCount=ObjectsPerSeat*2;
        const int StreetSlot=4,CornerSlot=5;
        static readonly string[] propMeshes={
            "ArcadeCabinet","PixelHeart","EmotePod","CursorKey",
            "SilkLantern","LotusLight","MoonPavilion","LotusPool","ArcadeBlock","CanalEaves",
            "SeaPearl","ClawCrab","RubberDuck","TreasureChest",
            "RadarDish","RingPlanet","Saucer","MiniRocket","ReefLine","OrbitStation",
            "PrizeArcade","SilkEaves","WaterMill","StarGate"
        };
        static readonly string[] propLabels={
            "Máy thùng","Tim pixel","Mặt cười","Phím con trỏ",
            "Đèn lụa","Đèn hoa sen","Lầu trăng","Hồ cá chép","Phố điện tử","Dãy đèn ven kênh",
            "Vỏ ngọc","Cua kẹp","Vịt cao su","Rương kho báu",
            "Ăng-ten","Hành tinh","Đĩa bay","Tên lửa","Rạn san hô","Trạm không gian",
            "Máy gắp thú","Hiên đèn lồng","Guồng nước","Cổng sao"
        };
        static int Code(int style,int slot)=>slot==CornerSlot?20+style:10*(style/2)+
            (slot==StreetSlot?8+style%2:(style%2)*4+slot);

        sealed class HalfScene
        {
            public Transform holder;
            public readonly Prop[] props=new Prop[ObjectsPerSeat];
        }
        readonly HalfScene[,] variants=new HalfScene[2,FieldCount];
        readonly HalfScene[] playing=new HalfScene[2];
        readonly Matrix4x4[][] streetPlan=new Matrix4x4[2][];

        void DressScenery(int seat,int style)
        {
            if(playing[seat]!=null&&playing[seat]==variants[seat,style]){
                if(reduced)foreach(var p in playing[seat].props)p.Frame(0,0,true);
                return;
            }
            if(playing[seat]!=null)playing[seat].holder.gameObject.SetActive(false);
            var scene=variants[seat,style]??=BuildScene(seat,style);
            playing[seat]=scene;
            scene.holder.gameObject.SetActive(true);
            foreach(var p in scene.props)p.Reset(reduced);
        }

        HalfScene BuildScene(int seat,int style)
        {
            bool near=seat==0;
            var result=new HalfScene{holder=Node(FieldName(style)+(near?" • 1":" • 2"),dressing).transform};
            float sign=near?-1:1;
            var tint=Accent(style,seat);
            var plan=streetPlan[seat]??=Perimeter(near);
            for(int j=0;j<ObjectsPerSeat;j++){
                int code=Code(style,j);
                var mount=Node("Stage "+propMeshes[code],result.holder).transform;
                var item=result.props[j]=new Prop(code,mount,tint,j==StreetSlot?plan:null,seat);
                if(j==StreetSlot)continue;
                float side=(j%2==0?-1:1);
                float scale=1;
                if(j==CornerSlot){
                    // A whole building lives in the corner opposite the companion.
                    // No painted roofs or scenery are attached to the mat.
                    mount.localPosition=new Vector3(-sign*7.09f,.034f,sign*(near?3.29f:2.92f));
                    mount.localRotation=Quaternion.Euler(0,-sign*16,0);
                    scale=near?.92f:.96f;
                    Aura(mount,new Vector3(.05f,-.009f,-.01f),3.04f,3.29f,C(0x010314,.92f),1);
                }else if(j<2){
                    // Accessory mounts project clear of the playable 5x2 grid.
                    mount.localPosition=new Vector3(side*(near?7.35f:6.45f),.055f,sign*(near?.848f:.71f));
                    mount.localRotation=Quaternion.Euler(0,side*14,0);
                    scale=code==1||code==5?1.32f:code==0||code==4?1.12f:.94f;
                    Aura(mount,new Vector3(.035f,-.04f,-.065f),1.65f,1.55f,C(0x010417,.82f),1);
                }else{
                    mount.localPosition=new Vector3(side*(near?4.73f:5.61f),.19f,sign*(near?5.44f:5.18f));
                    mount.localRotation=Quaternion.Euler(0,side*10,0);
                    scale=near?.91f:1.04f;
                    var baseplate=DisplayBase(mount,tint);
                    baseplate.localScale=new Vector3(.72f,1,.72f);
                    Aura(mount,new Vector3(.02f,.005f,-.018f),1.41f,1.36f,C(0x010417,.86f),1);
                }
                item.carrier.localScale=Vector3.one*scale;
            }
            return result;
        }

        // Every piece in a half is assigned a band index. A click lights up
        // that section first, then spreads through its neighbours, never
        // across the centreline. The 15 modules are batched into two meshes.
        static Matrix4x4[] Perimeter(bool near)
        {
            float sign=near?-1:1;
            var m=new Matrix4x4[15];
            for(int i=0;i<2;i++){
                float z=sign*(1.24f+i*2.34f);
                var scale=new Vector3(1,.91f+.09f*i,.85f);
                m[i]=Matrix4x4.TRS(new Vector3(-9.96f,-.82f,z),Quaternion.Euler(0,-90,0),scale);
                m[m.Length-1-i]=Matrix4x4.TRS(new Vector3(9.96f,-.82f,z),Quaternion.Euler(0,90,0),scale);
            }
            // Short chamfered modules wrap the four corners instead of
            // leaving the long strip and the side streets floating apart.
            for(int i=0;i<2;i++){
                float x=i==0?-1:1;
                m[i==0?2:12]=Matrix4x4.TRS(new Vector3(x*9.57f,-.815f,sign*(near?5.29f:5.5f)),
                    Quaternion.Euler(0,x*sign*(near?54:60),0),new Vector3(near?.53f:.68f,.9f,.82f));
            }
            for(int i=0;i<9;i++){
                float x=(i-4)*2.018f;
                float y=(near?.715f:.84f)+(i%3)*.036f;
                m[i+3]=Matrix4x4.TRS(new Vector3(x,-.79f,near?-5.86f:6.26f),Quaternion.identity,
                    new Vector3(.867f,y,near?.86f:.87f));
            }
            return m;
        }
        public int SceneryCode(int key)=>playing[key/ObjectsPerSeat].props[key%ObjectsPerSeat].id;
        public string SceneryName(int key)=>propLabels[SceneryCode(key)];
        public Vector2 SceneryPoint(int key,int segment=2)
        {
            var item=ViewingItem?featured:playing[key/ObjectsPerSeat].props[key%ObjectsPerSeat];
            return ToUI(item.Target(segment));
        }
        void TickScenery(float dt)
        {
            for(int n=0;n<2;n++){
                var list=playing[n].props;
                for(int j=0;j<list.Length;j++)list[j].Frame(dt,clock+.37f*j+1.61f*n,reduced);
            }
        }
        static readonly Bounds span=new Bounds(new Vector3(0,.555f,0),new Vector3(2.26f,1.115f,1.085f));
        // Test the bounds of each actual moving joint in object space. Nothing
        // joins the physics world or shares a collider with a playable zone.
        public int SceneryAt(Vector2 cursor,out int segment)
        {
            segment=0;
            Ray ray=cam.ViewportPointToRay(new Vector3(cursor.x/1600f,1-cursor.y/900f,0));
            if(ViewingItem)return featured.RayHit(ray,out _)>=0?viewKey:-1;
            int hit=-1;
            float best=float.PositiveInfinity;
            for(int n=0;n<2;n++){
                if(podiums[n].gameObject.activeInHierarchy){
                    float pet=pets[n].SurfaceHit(ray),pad=platforms[n].Distance(ray);
                    float t=Mathf.Min(pet,pad);
                    if(t<best){best=t;segment=0;hit=SeatKey(n,pad<pet);}
                }
                var items=playing[n].props;
                for(int j=0;j<items.Length;j++){
                    var item=items[j];
                    float distance=item.RayHit(ray,out int which);
                    if(distance<0||distance>=best)continue;
                    best=distance;segment=which;hit=n*ObjectsPerSeat+j;
                }
            }
            return hit;
        }
        public void HighlightProp(int key=-1,int segment=0)
        {
            if(ViewingItem){featured.hover=key>=0?0:-1;return;}
            for(int n=0;n<2;n++){
                platforms[n].Hover(key==SeatKey(n,false)||key==SeatKey(n,true));
                if(playing[n]==null)continue;
                for(int j=0;j<ObjectsPerSeat;j++)
                    playing[n].props[j].hover=key==n*ObjectsPerSeat+j?segment:-1;
            }
        }
        // At a strong impact the rail nearest the action carries the echo.
        // Honour Shake and reduced motion and never start a second sound.
        void WakePerimeter(Vector3 origin)
        {
            int seat=origin.z<0?0:1;
            if(playing[seat]==null)return;
            int segment=Mathf.Clamp(7+Mathf.RoundToInt(origin.x/2.018f),3,11);
            playing[seat].props[StreetSlot].Start(segment,false);
        }
        public int TriggerProp(int key,int segment)
        {
            if(key<0||key>=ObjectCount||!IsDuel||ViewingItem&&viewKey!=key)return -1;
            var p=ViewingItem?featured:playing[key/ObjectsPerSeat].props[key%ObjectsPerSeat];
            if(!p.Start(segment,reduced))return -1;
            if(!ViewingItem&&!reduced&&key%ObjectsPerSeat==CornerSlot)
                playing[key/ObjectsPerSeat].props[StreetSlot].Start(key<ObjectsPerSeat?13:1,false);
            return p.id;
        }
    }
}

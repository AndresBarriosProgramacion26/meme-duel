using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.StudioModel;

namespace MemeDuel
{
    internal enum Zone { None, Hand, Unit, Back, Deck, Grave, Extra, Ground, Out, High }
    internal sealed class Station
    {
        public Zone zone;
        public int side,index,id=-2,count;
        public Vector3 at;
        public Transform rim;
        public Renderer pad,face,shadow;
        public Renderer[] stack;
        public bool occupied,guard,concealed,shown,glowing,pointed;
        public int look=-9;
        public float lift,yaw;
    }
    internal static class Swatch
    {
        public static Color C(int rgb,float a=1) => new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
        public static Color Alpha(Color c,float a) { c.a=a;return c; }
        public static readonly Color Ink=C(0x070f2b),Ivory=C(0xfff9ea),Mint=C(0x54ffbd),Rose=C(0xff3978),
            Sun=C(0xffe339),Blue=C(0x3757ff),Pale=C(0xbbcaed),Steel=C(0x536588),Sky=C(0x68dbff),
            Paper=C(0xf5f6ff),Violet=C(0xc696ff),Night=C(0x0c1639),Fade=C(0x08102c,.92f);
        public static Color Team(int n) => n==0 ? Mint : Rose;
        public static Color Pet(int n) => n==0?Mint:n==1?C(0xff82d1):n==2?C(0xffc457):Sky;
    }

    // Camera, visible zones and the two isolated exhibits are expressed in the same metre scale.
    internal sealed partial class DuelStage
    {
        public const float W=1.008f,D=1.622f;
        readonly Transform root,arena,dressing,room;
        readonly Prints prints;
        readonly Library db;
        readonly Renderer[] halfFields=new Renderer[2];
        readonly int[] fieldSkin=new int[2];
        readonly Renderer cove;
        public int FieldSkin(int seat)=>fieldSkin[seat];
        readonly MaterialPropertyBlock coveLight=new MaterialPropertyBlock();
        static readonly int Drift=Shader.PropertyToID("_Drift");
        float covePhase;
        public readonly Camera cam;
        public readonly List<Station> slots=new List<Station>();
        public readonly DuelFamiliar[] pets=new DuelFamiliar[2];
        readonly int[] petKinds=new int[2];
        readonly Transform[] dockMeters=new Transform[2];
        public readonly Transform[] podiums=new Transform[2];
        readonly DuelFamiliar[] studio=new DuelFamiliar[4];
        readonly Transform[] stands=new Transform[4];
        readonly Texture2D[] floors;
        public bool reduced;
        public bool Loading {get;private set;}

        public int studioIndex;
        public Camera Camera => cam;
        public Transform Pet(int s)=>pets[s].transform;
        public bool IsStudio => room.gameObject.activeSelf;
        public bool IsDuel => arena.gameObject.activeSelf;
        public static readonly string[] Names={"Mướp","Bit","Yuzu","Quạc"};
        public static readonly string[] Motions={"summon","extra","attack","damage","heal","trap","win","lose","tap"};
        public static readonly string[] Styles={"Dung hợp","Đồng bộ","Xyz","Nghi lễ","Link","Con lắc","Cao cấp"};
        public static readonly Color[] StylesColor={Swatch.C(0xcb88ff),Swatch.Mint,Swatch.C(0xffbe39),Swatch.Sky,Swatch.C(0x6e9aff),Swatch.C(0xff628f),Swatch.Sun};
        float clock;
        public DuelStage(Transform holder,Library db,Prints prints)
        {
            this.prints=prints; this.db=db;
            root=Node("Meme Duel",holder).transform;
            cam=Node("Camera",root).AddComponent<Camera>();
            cam.gameObject.tag="MainCamera";
            cam.ClearSpec();
            cam.gameObject.AddComponent<AudioListener>();
            arena=Node("Table",root).transform;
            dressing=Node("Deck",arena).transform;
            room=Node("Studio",root).transform;
            floors=new[]{Resources.Load<Texture2D>("GameArt/global-board"),Resources.Load<Texture2D>("GameArt/board")};
            Add("Arena",dressing,Vector3.zero,Swatch.Mint);
            // Two coplanar pieces meet at the world centre. Each seat owns the
            // complete 17.89 x 4.925 half, including its border and slot colours.
            for(int s=0;s<2;s++){
                float sign=s==0?-1f:1f;
                halfFields[s]=Plane(s==0?"Near field":"Far field",dressing,
                    new Vector3(0,0,sign*2.4625f),17.89f,4.925f,false,1);
                SetField(s,0,false);
            }
            var floorShader=Resources.Load<Shader>("Studio/Cove");
            if(floorShader&&floorShader.isSupported){
                cove=Plane("Cove",dressing,new Vector3(0,-1,0),48,28);
                cove.sharedMaterial=Paint("Cove","floor",Color.white);
            }else Aura(dressing,new Vector3(0,-1,0),48,28,Swatch.C(0x374fc5),4);
            for(int side=0;side<2;side++){
                float sign=side==0?1:-1;
                // Keep each dock below its own meter and clear of every playable zone.
                var pos=side==0?new Vector3(-6.94f,.085f,-4.32f):new Vector3(7.59f,.085f,2.08f);
                var dock=podiums[side]=Add("Dock",dressing,pos,Swatch.Team(side));
                dockMeters[side]=dock.Find("Meter");
                Aura(dock,new Vector3(0,.282f,0),1.54f,1.26f,Swatch.C(0x010216,.85f),1);
                pets[side]=Node("Mascot",dock,new Vector3(0,.285f,0)).AddComponent<DuelFamiliar>();
                pets[side].transform.localScale=Vector3.one*(side==0?.98f:1.10f);
                pets[side].transform.localRotation=Quaternion.Euler(0,-sign*21,0);
                pets[side].SetLookElevation(60);
                for(int k=0;k<5;k++){
                    Slot(Zone.Unit,side,k,(k-2)*1.61f,-sign*1.825f);
                    Slot(Zone.Back,side,k,(k-2)*1.61f,-sign*3.655f);
                }
                Slot(Zone.Deck,side,0,4.91f*sign,-3.655f*sign);
                Slot(Zone.Grave,side,0,4.91f*sign,-1.825f*sign);
                Slot(Zone.Extra,side,0,-4.91f*sign,-3.655f*sign);
                Slot(Zone.Ground,side,0,-4.91f*sign,-1.825f*sign);
            }
            Slot(Zone.Unit,0,5,-1.61f,0);
            Slot(Zone.Unit,0,6,1.61f,0);
            CutSurface();
            BuildRig();
            BuildStudio();
            SetMode(false,false);
            LookBase();
        }
        public void Resize(float ratio)
        {
            float desired=16f/9f;
            if(ratio>desired){ float w=desired/ratio;cam.rect=new Rect(.5f-w/2,0,w,1); }
            else {float h=ratio/desired;cam.rect=new Rect(0,.5f-h/2,1,h);}
            cam.aspect=desired;
        }
        void Slot(Zone zone,int side,int index,float x,float z)
        {
            var p=new Vector3(x,.014f,z);
            var s=new Station {zone=zone,side=side,index=index,at=p};
            bool pile=zone==Zone.Deck||zone==Zone.Grave||zone==Zone.Extra;
            bool unit=zone==Zone.Unit;
            s.rim=Add("Slot",dressing,p,Color.white);
            s.pad=Aura(dressing,p,1.144f,1.724f,Swatch.C(0x38559a,.4f),0);
            s.shadow=Aura(dressing,p+new Vector3(.025f,.03f,-.035f),W+.109f,D+.099f,Swatch.C(0x02030a,.97f),0);
            s.face=Plane("Face",dressing,p+Vector3.up*.068f,W,D);
            s.face.enabled=s.shadow.enabled=false;
            s.stack=new Renderer[pile?6:unit?3:0];
            for(int i=0;i<s.stack.Length;i++){
                s.stack[i]=Plane("Stack",dressing,p+new Vector3(i*.002f,.042f+i*.02f,i*-.006f),W,D);
                s.stack[i].enabled=false;
            }
            slots.Add(s);
            Light(s,false,false);
        }
        public void Light(Station s,bool glowing,bool pointed)
        {
            int faceSkin=s.zone==Zone.Unit&&s.index>=5?0:fieldSkin[s.side];
            int mark=(glowing?2:0)+(pointed?1:0)+s.side*4+faceSkin*10;
            if(s.look==mark)return;
            s.look=mark;s.glowing=glowing;s.pointed=pointed;
            Color tone=s.zone==Zone.Unit && s.index>=5?Swatch.Sky:Swatch.Team(s.side);
            Color idle=faceSkin==1?Swatch.C(0xe1bf7a):Swatch.C(0x8ca1cc);
            Color led=pointed?Swatch.Sun:glowing?Swatch.Mint:Color.Lerp(idle,tone,.27f);
            Beam(s.rim,led);
            var quiet=faceSkin==1?Swatch.C(0x05192c,.59f):s.zone==Zone.Unit?Swatch.C(0x739bfd,.134f):Swatch.C(0x131c43,.46f);
            Tint(s.pad,glowing||pointed?Swatch.Alpha(led,.32f):quiet);
        }
        public Vector2 ToUI(Vector3 world)
        {
            var p=cam.WorldToViewportPoint(world);
            return new Vector2(p.x*1600,(1-p.y)*900);
        }
        public Rect Bounds(Station s)
        {
            float h=s.guard?W:D,w=s.guard?D:W;
            var pos=s.occupied?s.face.transform.position:s.at;
            var tl=ToUI(pos+new Vector3(-w*.51f,0,h*.5f));
            var br=ToUI(pos+new Vector3(w*.51f,0,-h*.5f));
            return Rect.MinMaxRect(tl.x-4,tl.y-4,br.x+4,br.y+4);
        }
        public Station Find(Zone z,int side,int index=0) => slots.Find(
            t=>t.zone==z && (z==Zone.Unit&&index>=5||t.side==side) && t.index==index);
        void SetField(int seat,int skin,bool seam)
        {
            fieldSkin[seat]=skin;
            var block=new MaterialPropertyBlock();
            block.SetTexture("_MainTex",floors[skin]);
            block.SetColor("_Color",skin==0?Color.white:Swatch.C(0xe1e1ed));
            block.SetFloat("_Half",seat==0?-1:1);
            block.SetFloat("_Joint",seam?1:0);
            halfFields[seat].SetPropertyBlock(block);
        }
        public void Dress(int skin,int mine,int rival,bool reduce,int otherSkin=-1)
        {
            if(otherSkin<0)otherSkin=skin;
            reduced=reduce;
            if(cove){
                coveLight.SetFloat("_Kind",skin);
                coveLight.SetFloat("_FarKind",otherSkin);
                coveLight.SetColor("_Color",Swatch.C(otherSkin==0?0xff387f:0xff6425));
                coveLight.SetColor("_Near",Swatch.C(skin==0?0x30f7d9:0xffb52c));
                cove.SetPropertyBlock(coveLight);
            }
            SetField(0,skin,skin!=otherSkin);
            SetField(1,otherSkin,skin!=otherSkin);
            for(int i=0;i<2;i++){
                petKinds[i]=i==0?mine:rival;
                pets[i].Setup(petKinds[i]);
                pets[i].SetReducedMotion(reduced);
            }
            foreach(var s in slots)Light(s,s.glowing,s.pointed);
            foreach(var pet in studio)pet.SetReducedMotion(reduced);
        }
        public void SetMode(bool table,bool wardrobe)
        {
            arena.gameObject.SetActive(table);
            room.gameObject.SetActive(wardrobe);
            if(Outfit)ShowOutfit(false);
            cam.backgroundColor=wardrobe?Swatch.C(0x081330):Swatch.C(0x04091e);
            if(table)LookBase();
            else if(wardrobe)Look(new Vector3(.24f,.93f,0),10.7f,14.3f,0,23);
        }
        void Look(Vector3 focus,float dist,float elevation,float azimuth,float fov,float roll=0)
        {
            cam.fieldOfView=fov;
            var q=Quaternion.Euler(elevation,azimuth,roll);
            cam.transform.SetPositionAndRotation(focus-q*Vector3.forward*dist,q);
        }
        void LookBase() => Look(new Vector3(0,0,-.58f),21.15f,60,0,29.85f);

        void BuildStudio()
        {
            Aura(room,new Vector3(0,-.18f,0),40,26,Swatch.C(0x2946aa),4);
            for(int i=0;i<4;i++){
                var p=new Vector3((i-1.5f)*1.77f,0,0);
                var stand=stands[i]=Add("Dock",room,p,Swatch.Pet(i));
                stand.localScale=new Vector3(.733f,.8f,.733f);
                var holder=Node("Model",stand,new Vector3(0,.28f,0)).transform;
                holder.localScale=new Vector3(1.21f,1.11f,1.21f);
                studio[i]=Node(Names[i],holder).AddComponent<DuelFamiliar>();
                studio[i].Setup(i);
                studio[i].SetLookElevation(14);
                Aura(stand,new Vector3(0,.28f,0),1.64f,1.59f,Swatch.C(0x02051d,.75f),1);
                Aura(stand,new Vector3(0,.033f,0),3.71f,3.71f,Swatch.Alpha(Swatch.Pet(i),.8f),3);
            }
        }
        public bool Outfit {get;private set;}
        Headliner exhibit;
        int lookIndex=-1;
        float exhibitTime;
        public void ShowOutfit(bool show)
        {
            Outfit=show;
            foreach(var stand in stands)stand.gameObject.SetActive(!show);
            if(show&&exhibit==null)exhibit=Node("Wardrobe only",room).AddComponent<Headliner>();
            if(exhibit!=null)exhibit.gameObject.SetActive(show);
            lookIndex=-1;
        }
        void DressPreview(float delta)
        {
            if(exhibit==null)return;
            if(lookIndex!=studioIndex){
                lookIndex=studioIndex;
                exhibit.Setup(Swatch.Pet(studioIndex),studioIndex);
                exhibitTime=0;
            }
            if(!reduced)exhibitTime+=delta;
            exhibit.Animate(.51f+.121f*Mathf.Sin(exhibitTime*1.77f));
            exhibit.transform.localPosition=new Vector3(.24f,.21f,0);
            exhibit.transform.localScale=Vector3.one*.437f;
            exhibit.transform.localRotation=Quaternion.Euler(0,spin,0);
        }
        public void Preview(int index,string cue){ if(!Outfit)studio[index].React(cue); }
        public Vector2 StudioPos(int n) => ToUI(stands[n].position);
        public float spin;
        public void State(Board prompt)
        {
            ShowWear(prompt);
            foreach(var s in slots){
                if(s.zone==Zone.Unit&&s.index>=5)
                    s.side=prompt.sides[1].units[s.index].id!=-2?1:0;
                ShowZone(s,prompt.sides[s.side]);
            }
        }
        void ShowZone(Station s,Side p)
        {
            int j=s.index;
            int id=-2,count=0,layers=0;
            s.concealed=s.guard=s.shown=false;
            switch(s.zone){
                case Zone.Unit:
                    var u=p.units[j];id=u.id;s.guard=u.guard;s.concealed=u.hidden;count=u.overlay.Length;
                    layers=Math.Min(count,3);break;
                case Zone.Back:
                    var t=p.supports[j];id=t.id;s.concealed=t.hidden;s.shown=t.exposed;break;
                case Zone.Ground:id=p.ground;break;
                case Zone.Deck:count=p.deck;id=count>0?-1:-2;break;
                case Zone.Grave:count=p.grave.Length;id=count>0?p.grave[count-1]:-2;break;
                case Zone.Extra:count=p.extra.Length+p.high.Length;id=count==0?-2:p.high.Length>0?p.high[p.high.Length-1]:-1;break;
            }
            if(s.zone==Zone.Deck||s.zone==Zone.Extra||s.zone==Zone.Grave)
                layers=Math.Min(6,Math.Max(0,count-1));
            s.id=id;s.count=count;s.occupied=id!=-2;
            s.shadow.enabled=s.face.enabled=s.occupied;
            s.yaw=(s.side==1?180:0)+(s.guard?90:0);
            s.lift=.066f+layers*.022f;
            s.face.transform.localRotation=s.shadow.transform.localRotation=Quaternion.Euler(0,s.yaw,0);
            s.face.transform.localScale=new Vector3(W,1,D);
            s.face.transform.localPosition=s.at+Vector3.up*s.lift;
            for(int n=0;n<s.stack.Length;n++){
                var renderer=s.stack[n];
                renderer.enabled=n<layers;
                if(!renderer.enabled)continue;
                var overlay=s.zone==Zone.Unit;
                renderer.transform.localPosition=s.at+new Vector3(overlay?-.072f*(n+1):.006f*(n-2),
                    .045f+n*.022f,overlay?.03f*(n+1):-.009f*(n-2));
                renderer.transform.localRotation=Quaternion.Euler(0,s.yaw+(overlay?5*(n+1):0),0);
                Tint(renderer,Swatch.C(n%2==0?0x8391b5:0xd7e0eb),prints.Get(overlay?p.units[j].overlay[n]:-1));
            }
            Light(s,false,false);
            if(s.occupied)Tint(s.face,Color.white,prints.Get(s.concealed?-1:id));
        }
        public void Tick(float dt)
        {
            clock+=dt;
            if(IsStudio&&Outfit){DressPreview(dt);return;}
            if(IsStudio){
                for(int k=0;k<4;k++){
                    var stand=stands[k];
                    var current=stand.localPosition;
                    bool focus=k==studioIndex;
                    stand.localPosition=Vector3.Lerp(current,new Vector3(current.x,focus?.045f:0,focus?-.45f:.16f),reduced?1:1-Mathf.Exp(-dt*9));
                    studio[k].transform.localRotation=Quaternion.Euler(0,focus?spin:(k-1.5f)*9,0);
                    if(!reduced)stand.Find("Meter").Rotate(0,dt*(focus?35:8),0);
                }
            }
            if(!IsDuel)return;
            // Freeze the light in place during pause or reduced motion, including a mid-duel toggle.
            if(cove&&!reduced){
                covePhase=Mathf.Repeat(covePhase+dt*.34f,Mathf.PI*2);
                coveLight.SetVector(Drift,new Vector4(Mathf.Sin(covePhase),Mathf.Cos(covePhase)));
                cove.SetPropertyBlock(coveLight);
            }
            foreach(var s in slots)if(s.occupied){
                var tex=prints.Get(s.concealed?-1:s.id);
                var target=s.at+Vector3.up*(s.lift+(s.pointed?.12f:0));
                s.face.transform.localPosition=Vector3.Lerp(s.face.transform.localPosition,target,reduced?1:1-Mathf.Exp(-dt*16));
                Tint(s.face,Color.white,tex,s.glowing&&!reduced?.5f+.49f*Mathf.Sin(clock*3):0);
            }
            if(!reduced)for(int i=0;i<2;i++)dockMeters[i].Rotate(0,(1-2*i)*dt*19,0);
            Motion(dt);
            RollWear();
        }
    }
    internal static class CameraSettings
    {
        public static void ClearSpec(this Camera c)
        {
            c.clearFlags=CameraClearFlags.SolidColor;c.nearClipPlane=.09f;c.farClipPlane=85;
            c.allowHDR=false;c.allowMSAA=true;c.depth=1;
        }
    }
}

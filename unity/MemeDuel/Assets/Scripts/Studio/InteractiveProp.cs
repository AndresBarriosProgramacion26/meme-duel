using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // A local ornamental animation never owns a board action, a replay
        // clock or a network message. It can run while the other seat thinks.
        sealed partial class Prop
        {
            const float Rest=9;
            readonly struct Joint
            {
                public readonly Transform tr;
                public readonly Vector3 home;
                public readonly Renderer surface;
                public Joint(Renderer r){tr=r.transform;home=tr.localPosition;surface=r;}
                public void Set(Vector3 offset=default,float x=0,float y=0,float z=0,float size=1)
                {
                    tr.SetLocalPositionAndRotation(home+offset,Quaternion.Euler(x,y,z));
                    tr.localScale=Vector3.one*size;
                }
                public void Turn(Vector3 v,Quaternion q,float size=1)
                {
                    tr.SetLocalPositionAndRotation(home+v,q);
                    tr.localScale=Vector3.one*size;
                }
            }
            readonly Dictionary<string,Joint> joints=new Dictionary<string,Joint>();
            readonly Renderer[] parts;
            readonly Matrix4x4[] street,inverse;
            readonly MaterialPropertyBlock paint=new MaterialPropertyBlock();
            static readonly int hue=Shader.PropertyToID("_Color"),effect=Shader.PropertyToID("_Response"),
                motion=Shader.PropertyToID("_Street"),flight=Shader.PropertyToID("_Flight");
            readonly Color tint;
            readonly Renderer sparks;
            readonly Transform model;
            readonly Bounds homeBounds;
            public readonly int id;
            public readonly Transform carrier;
            public int hover=-1;
            int source;
            float elapsed=Rest,hotness,wheelOffset;
            Vector4 lastResponse,lastStreet;
            bool hadPaint;

            public Prop(int code,Transform mount,Color accent,Matrix4x4[] modules=null,int seat=0)
            {
                id=code;
                tint=accent;
                carrier=Node("Scale",mount).transform;
                model=Ornament(propMeshes[id],carrier,tint,modules,seat);
                parts=model.GetComponentsInChildren<Renderer>();
                Bounds box=default;
                for(int i=0;i<parts.Length;i++){
                    var joint=new Joint(parts[i]);
                    joints.Add(joint.tr.name,joint);
                    var b=parts[i].localBounds;
                    b.center+=joint.home;
                    if(i==0)box=b;
                    else box.Encapsulate(b);
                }
                homeBounds=box;
                street=modules;
                if(modules!=null){
                    inverse=new Matrix4x4[modules.Length];
                    for(int i=0;i<modules.Length;i++)inverse[i]=modules[i].inverse;
                }else sparks=Sparks(carrier);
            }
            public Vector3 Center=>homeBounds.center;
            public Vector3 Size=>homeBounds.size;
            public Vector3 Target(int section)
            {
                if(street==null)return model.TransformPoint(homeBounds.center);
                return model.TransformPoint(street[section].MultiplyPoint3x4(span.center));
            }
            static float Depth(Ray ray,Matrix4x4 worldToLocal,Bounds box)
            {
                Vector3 d=worldToLocal.MultiplyVector(ray.direction);
                var test=new Ray(worldToLocal.MultiplyPoint3x4(ray.origin),d);
                return box.IntersectRay(test,out float at)?at/Mathf.Max(.000001f,d.magnitude):float.PositiveInfinity;
            }
            public float RayHit(Ray ray,out int which)
            {
                which=0;
                float best=float.PositiveInfinity;
                if(inverse!=null){
                    var local=model.worldToLocalMatrix;
                    for(int i=0;i<inverse.Length;i++){
                        float d=Depth(ray,inverse[i]*local,span);
                        if(d<best){best=d;which=i;}
                    }
                }else foreach(var r in parts){
                    var b=r.localBounds;
                    b.Expand(.045f);
                    best=Mathf.Min(best,Depth(ray,r.transform.worldToLocalMatrix,b));
                }
                return float.IsPositiveInfinity(best)?-1:best;
            }
            public void Reset(bool reduced)
            {
                elapsed=Rest;hotness=0;hover=-1;hadPaint=false;
                Frame(0,0,reduced);
            }
            public bool Start(int segment,bool reduced)
            {
                if(elapsed<.17f)return false;
                source=street==null?0:Mathf.Clamp(segment,0,street.Length-1);
                if(id==22)wheelOffset=Mathf.Repeat(wheelOffset+180*Ease(elapsed,0,1.23f),360);
                elapsed=0;
                Frame(0,0,reduced);
                return true;
            }
            public void Frame(float dt,float clock,bool reduced)
            {
                if(elapsed<Rest)elapsed+=dt;
                if(elapsed>(reduced?.32f:1.62f))elapsed=Rest;
                bool active=elapsed<Rest;
                float glow=active?(reduced?.73f:Mathf.Clamp01(1-elapsed*1.65f)):0;
                hotness=reduced?(hover>=0?1:0):Mathf.MoveTowards(hotness,hover>=0?1:0,dt*8);
                bool border=street!=null;
                float sway=!reduced&&border&&(id==9||id==18)?.13f*Mathf.Sin(clock*2.3f):0;
                var data=new Vector4(hotness,border&&!reduced?0:glow,!reduced&&active?elapsed:-1,source);
                var lamp=new Vector4(sway,hover,0,0);
                if(!hadPaint||data!=lastResponse||lamp!=lastStreet){
                    paint.Clear();paint.SetColor(hue,tint);
                    paint.SetVector(effect,data);paint.SetVector(motion,lamp);
                    foreach(var r in parts)r.SetPropertyBlock(paint);
                    lastResponse=data;lastStreet=lamp;hadPaint=true;
                }
                if(!border){
                    Pose(reduced?Rest:elapsed,reduced?0:clock,reduced);
                    Scatter(reduced?Rest:elapsed);
                }
            }
            void Scatter(float t)
            {
                float launch=id switch {7=>.755f,10=>.14f,12=>.15f,13=>.24f,16 or 17=>.1f,20=>.78f,21=>.14f,23=>.27f,_=>.055f};
                t-=launch;
                if(t<0||t>.76f){
                    if(sparks.enabled)sparks.enabled=false;
                    return;
                }
                bool sea=id==7||id==10||id==12||id==18||id==22;
                Color light=sea?C(0x39dfff):id==1?C(0xff5080):id==13||id==4||id==21||id==20?C(0xffbd3b):tint;
                float start=id>=20?.66f:id==7?.175f:id==17?.055f:.28f;
                paint.Clear();
                paint.SetColor(hue,light);
                paint.SetVector(flight,new Vector4(t,id>=20?1.08f:.68f,id==7?.49f:id>=20?.87f:.73f,start));
                sparks.SetPropertyBlock(paint);
                sparks.enabled=true;
            }
        }
    }
}

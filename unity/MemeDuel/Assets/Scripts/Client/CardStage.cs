using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace MemeDuel
{
    // A real rounded card in a small offscreen perspective view. No GUI matrix
    // approximates the tilt. Front, curved bevel, cut edge and back form one
    // rigid mesh. One view is reused across the collection and the duel.
    internal sealed class CardStage
    {
        const float Height=1062f/660f,Depth=.0105f,Pad=.1f,Width=1+2*Pad,Frame=Height+2*Pad;
        const float Focal=2.36f;
        const int Segments=10,Loop=4*(Segments+1);
        Mesh card;
        Material stock;
        RenderTexture target;
        CommandBuffer commands;
        internal RenderTexture AuditImage=>target;
        public bool Ready=>target&&target.IsCreated()&&card&&stock;
        public float VanishingRatio {get;private set;}
        public float ExtentX {get;private set;}
        public float ExtentY {get;private set;}
        static Mesh CardBody()
        {
            var points=new List<Vector3>();
            var norms=new List<Vector3>();
            var coords=new List<Vector2>();
            var tags=new List<Vector2>();
            var front=new List<int>();
            var sides=new List<int>();
            void Ring(float inset,float depth,float normalZ,bool wall){
                const float radius=.052f;
                for(int part=0;part<4;part++){
                    Vector2 pivot=new Vector2((part==0||part==3?1:-1)*(.5f-radius),
                        (part<2?1:-1)*(Height*.5f-radius));
                    for(int n=0;n<=Segments;n++){
                        float angle=(part+n/(float)Segments)*Mathf.PI*.5f;
                        var outward=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                        var p=pivot+outward*(radius-inset);
                        points.Add(new Vector3(p.x,p.y,-depth*Depth));
                        float lateral=Mathf.Sqrt(Mathf.Max(0,1-normalZ*normalZ));
                        norms.Add(new Vector3(outward.x*lateral,outward.y*lateral,normalZ));
                        coords.Add(new Vector2(p.x+.5f,p.y/Height+.5f));
                        tags.Add(new Vector2(wall?1:0,depth));
                    }
                }
            }
            Ring(.0018f,0,1,false);
            Ring(.0018f,0,1,true);
            Ring(.00038f,.077f,.63f,true);
            Ring(0,.184f,0,true);
            Ring(0,.816f,0,true);
            Ring(.00038f,.923f,-.63f,true);
            Ring(.0018f,1,-1,true);
            for(int k=1;k<Loop-1;k++){
                front.Add(0);front.Add(k);front.Add(k+1);
                sides.Add(6*Loop);sides.Add(6*Loop+k+1);sides.Add(6*Loop+k);
            }
            for(int j=1;j<6;j++)for(int n=0;n<Loop;n++){
                int a=j*Loop+n,b=j*Loop+(n+1)%Loop;
                sides.Add(a);sides.Add(a+Loop);sides.Add(b);
                sides.Add(b);sides.Add(a+Loop);sides.Add(b+Loop);
            }
            var mesh=new Mesh{name="Meme Duel • 0.66 mm stock"};
            mesh.SetVertices(points);mesh.SetNormals(norms);mesh.SetUVs(0,coords);mesh.SetUVs(1,tags);
            mesh.subMeshCount=2;
            mesh.SetTriangles(front,0);mesh.SetTriangles(sides,1);
            mesh.UploadMeshData(true);
            return mesh;
        }

        bool Ensure()
        {
            if(!stock){
                var shader=Resources.Load<Shader>("Studio/CollectorView");
                if(!shader||!shader.isSupported)return false;
                stock=new Material(shader);
            }
            if(!card)card=CardBody();
            if(commands==null)commands=new CommandBuffer{name="Meme Duel • inspect"};
            if(!target){
                target=new RenderTexture(792,1194,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                    name="Meme Duel • collector camera",filterMode=FilterMode.Bilinear,
                    wrapMode=TextureWrapMode.Clamp,antiAliasing=2};
                target.antiAliasing=SystemInfo.GetRenderTextureSupportedMSAASampleCount(target.descriptor);
            }
            return target.IsCreated()||target.Create();
        }
        Matrix4x4 Projection(Quaternion turn)
        {
            // Frame the projected corners. Optical centring keeps the whole
            // silhouette clear of the action bar, including when pitching up.
            float loX=10,hiX=-10,loY=10,hiY=-10,near=10,far=0;
            for(int k=0;k<4;k++){
                var corner=turn*new Vector3((k&1)==0?-.5f:.5f,(k&2)==0?-Height*.5f:Height*.5f,0);
                float w=Focal-corner.z;
                float x=Focal*corner.x/w,y=Focal*corner.y/w;
                loX=Mathf.Min(loX,x);hiX=Mathf.Max(hiX,x);
                loY=Mathf.Min(loY,y);hiY=Mathf.Max(hiY,y);
                near=Mathf.Min(near,w);far=Mathf.Max(far,w);
            }
            VanishingRatio=far/near;
            float zoom=1/Mathf.Max(1,Mathf.Max((hiX-loX)/1.074f,(hiY-loY)/(Height*1.012f)));
            ExtentX=(hiX-loX)*zoom;ExtentY=(hiY-loY)*zoom/Height;
            float fov=2*Mathf.Atan(Frame/(2*Focal*zoom))*Mathf.Rad2Deg;
            var p=Matrix4x4.Perspective(fov,Width/Frame,.05f,8);
            p.m02=(loX+hiX)*zoom/Width;
            p.m12=(loY+hiY)*zoom/Frame;
            return GL.GetGPUProjectionMatrix(p,true);
        }
        public bool Draw(Rect box,Texture face,Texture mask,int tier,Vector2 tilt,float time)
        {
            if(!Ensure())return false;
            var view=Quaternion.Euler(-tilt.y*30f,tilt.x*42f,-tilt.x*1.25f);
            var center=new Vector3(0,0,-Focal);
            stock.SetTexture("_MainTex",face);
            stock.SetTexture("_Subject",mask);
            stock.SetFloat("_HasSubject",mask?1f:0f);
            stock.SetVector("_FoilView",new Vector4(tier,tilt.x,tilt.y,time));
            stock.SetMatrix("_Lens",Projection(view));
            var previous=RenderTexture.active;
            bool savedWrite=GL.sRGBWrite;
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                commands.Clear();
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true,true,Color.clear);
                var offset=new Vector3(.013f+tilt.x*.018f,-.020f-tilt.y*.015f,-.02f);
                var shadow=Matrix4x4.TRS(center+offset,view,new Vector3(1.113f,1.079f,1));
                var body=Matrix4x4.TRS(center,view,Vector3.one);
                commands.DrawMesh(card,shadow,stock,0,0);
                commands.DrawMesh(card,body,stock,1,1);
                commands.DrawMesh(card,body,stock,0,1);
                Graphics.ExecuteCommandBuffer(commands);
            }finally{RenderTexture.active=previous;GL.sRGBWrite=savedWrite;}
            float dx=box.width*Pad,dy=box.height*Pad/Height;
            G.Picture(new Rect(box.x-dx,box.y-dy,box.width+dx*2,box.height+dy*2),target);
            return true;
        }
        public void Dispose()
        {
            if(commands!=null){commands.Release();commands=null;}
            if(target){target.Release();Object.Destroy(target);}
            if(card)Object.Destroy(card);
            if(stock)Object.Destroy(stock);
        }
    }
}
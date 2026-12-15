using UnityEngine;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using V=UnityEngine.Vector3;
using C=UnityEngine.Color;

namespace MemeDuel
{
    public static class PetStudio
    {
        const float HalfH=1.635f, Span=HalfH*5f;
        const int Width=2240, Height=896;
        static string folder;
        static Camera cam;
        static readonly DuelFamiliar[] actors=new DuelFamiliar[4];
        static readonly string[] titles={"MƯỚP","BIT","YUZU","QUẠC"};
        static readonly float[] offset={.42f,3.2f,1.73f,3.9f};
        static readonly C[] accents={Rgb(0x54ffbd),Rgb(0xff5aa2),Rgb(0xffb73b),Rgb(0x51dfff)};
        static readonly List<Material> decor=new List<Material>();
        static readonly BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
        static readonly Type Type=typeof(DuelFamiliar);
        static readonly FieldInfo Clock=Type.GetField("clock",Flags), Elapsed=Type.GetField("elapsed",Flags);
        static readonly MethodInfo Pose=Type.GetMethod("Pose",Flags);
        static RenderTexture surface;
        static Texture2D frame;
        static C Rgb(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        internal static Mesh Build(bool quad)
        {
            var mesh=new Mesh();
            if(quad)
            {
                mesh.vertices=new V[]{new V(-.5f,-.5f),new V(-.5f,.5f),new V(.5f,.5f),new V(.5f,-.5f)};
                mesh.uv=new Vector2[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};
                mesh.triangles=new int[]{0,1,2,0,2,3};
            }
            else
            {
                var v=new List<V>(){new V(0,1,0)};
                var t=new List<int>();
                for(int k=0;k<=144;k++)
                {
                    float a=k*Mathf.PI/72;
                    V edge=new V(Mathf.Sin(a)*.5f,0,Mathf.Cos(a)*.5f);
                    v.Add(edge+V.up);v.Add(edge-V.up);
                    int n=v.Count-2;
                    if(k>0) t.AddRange(new int[]{0,n-2,n,n-2,n-1,n,n-1,n+1,n});
                }
                mesh.SetVertices(v);mesh.SetTriangles(t,0);
            }
            mesh.RecalculateBounds();
            return mesh;
        }
        static Transform Decor(string name,bool quad, C tint)
        {
            var target=new GameObject(name);
            var mesh=target.AddComponent<MeshFilter>();mesh.sharedMesh=Build(quad);
            var mat=new Material(Resources.Load<Shader>("Studio/Studio"));
            mat.SetColor("_Accent",tint);mat.SetFloat("_Mode",quad?0:1);
            var renderer=target.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            decor.Add(mat);
            return target.transform;
        }
        static TextMesh Write(string value,float x,float y,float height,C tint,string fontName="BeVietnamPro-BlackItalic",TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var g=new GameObject(value);
            var tm=g.AddComponent<TextMesh>();
            tm.font=Resources.Load<Font>("Studio/"+fontName);tm.fontSize=112;
            tm.anchor=anchor;tm.text=value;
            tm.color=tint;
            var r=g.GetComponent<MeshRenderer>();
            r.sharedMaterial=tm.font.material;
            float scale=height/r.bounds.size.y;
            var tr=g.transform;
            tr.SetParent(cam.transform,false);
            tr.localScale=V.one*scale;
            tr.localPosition=new V((x-.5f)*Span,(y-.5f)*HalfH*2,1);
            return tm;
        }
        static void Init()
        {
            folder=FamiliarDiagnostics.Folder;
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            cam=new GameObject("Studio camera").AddComponent<Camera>();
            cam.orthographic=true;
            cam.nearClipPlane=.1f;cam.farClipPlane=40;
            cam.orthographicSize=HalfH;cam.clearFlags=CameraClearFlags.SolidColor;
            cam.transform.rotation=Quaternion.Euler(22f,0,0);
            cam.transform.position=new V(0,.868f,0)-cam.transform.forward*8f;
            cam.allowHDR=false;cam.allowMSAA=true;
            surface=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
            frame=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            surface.Create();cam.targetTexture=surface;
            var backdrop=Decor("Studio cycle",true,C.white);
            backdrop.SetParent(cam.transform,false);backdrop.localPosition=V.forward*16;
            backdrop.localScale=new V(Span,HalfH*2,1);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*Span/4;
                var pod=Decor("Plinth "+i,false,accents[i]);
                pod.position=new V(x,-.065f,0);
                pod.localScale=new V(1.695f,.065f,1.695f);
                var pet=new GameObject(titles[i]).AddComponent<DuelFamiliar>();pet.transform.position=new V(x,0,0);
                pet.Setup(i);pet.SetLookElevation(22f);
                actors[i]=pet;
                Write(titles[i],(i+.5f)/4,.0705f,.233f,accents[i]);
            }
            Write("MEME DUEL",.038f,.927f,.301f,C.white,"BarlowCondensed-BlackItalic",TextAnchor.MiddleLeft);
            Write("LINH THÚ",.188f,.925f,.214f,accents[0],"BeVietnamPro-BlackItalic",TextAnchor.MiddleLeft);
            Write("MÔ HÌNH 3D",.962f,.924f,.124f,Rgb(0xb6c8ea),"BeVietnamPro-ExtraBold",TextAnchor.MiddleRight);
        }
        static void Prepare(int i,string cue,float age,float t,float rotation)
        {
            var pet=actors[i];
            pet.transform.rotation=Quaternion.Euler(0,rotation,0);
            pet.React(cue);
            Clock.SetValue(pet,t+offset[i]);
            Elapsed.SetValue(pet,age);
            Pose.Invoke(pet,null);
        }
        static void Export(string name,float t)
        {
            foreach(var mat in decor)mat.SetFloat("_Clock",t);
            cam.Render();
            RenderTexture.active=surface;
            frame.ReadPixels(new Rect(0,0,Width,Height),0,0);
            frame.Apply();
            RenderTexture.active=null;
            if(name!=null)File.WriteAllBytes(Path.Combine(folder,name+".png"),frame.EncodeToPNG());
        }
        static void Done()
        {
            foreach(var actor in actors) UnityEngine.Object.DestroyImmediate(actor.gameObject);
            cam.targetTexture=null;surface.Release();UnityEngine.Object.DestroyImmediate(surface);
            UnityEngine.Object.DestroyImmediate(frame);
            foreach(var mat in decor)UnityEngine.Object.DestroyImmediate(mat);
            decor.Clear();
        }
        public static void Movie()
        {
            Init();
            string output=Path.Combine(folder,"MemeDuel-4-linh-thu.mp4");
            using(var stream=new FamiliarMovie(output,Width,Height))
            {
                for(int n=0;n<300;n++)
                {
                    float t=n/30f;
                    for(int i=0;i<4;i++)
                    {
                        float s=t-.135f*i;
                        float hover=Mathf.Sin(1.91f*t+.5f*i)*5;
                        float yaw=(i-1.5f)*10-360*Mathf.SmoothStep(0,1,Mathf.Clamp01((s-1.78f)/3.48f))+hover;
                        string cue="tap";float age=s+.12f;
                        if (s>1.38f){cue="idle";age=s-.31f;}
                        if (s>5.42f){cue="attack";age=s-5.42f;}
                        if (s>6.03f){cue="damage";age=s-6.03f;}
                        if (s>6.82f){cue="extra";age=s-6.82f;}
                        if (s>8.03f){cue="win";age=s-8.03f;}
                        if (age<0){cue="idle";age=1.31f;}
                        Prepare(i,cue,age,t,yaw);
                    }
                    Export(null,t);
                    stream.Write(frame);
                }
            }
            Done();
        }
        public static void Cover()
        {
            Init();
            Prepare(0,"tap",.43f,0,-13f);
            Prepare(1,"idle",1.4f,1.42f,8f);
            Prepare(2,"idle",1.2f,1.4f,9f);
            Prepare(3,"tap",.53f,1.6f,15f);
            Export("MemeDuel-4-linh-thu",.52f);
            Done();
        }
    }
}

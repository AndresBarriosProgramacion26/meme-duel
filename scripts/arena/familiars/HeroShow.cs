using UnityEngine;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using C=UnityEngine.Color;
namespace MemeDuel
{
    public static class HeroShow
    {
        const int Width=1920,Height=1080;
        const float Aspect=(float)Width/Height;
        static readonly string[] Titles={"MƯỚP ATLAS","BIT NOVA","YUZU ZEN","QUẠC NITRO"};
        static readonly string[] Codes={"MuopAtlas","BitNova","YuzuZen","QuacNitro"};
        static readonly C[] Tints={Rgb(0x54ffbd),Rgb(0xff4897),Rgb(0xffbc35),Rgb(0x46d9ff)};
        static Camera cam;
        static Headliner hero;
        static Transform sky;
        static Material ceiling,platform;
        static RenderTexture target;
        static Texture2D frame;
        static TextMesh label, count;
        static string folder;
        static C Rgb(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static Material Surface(bool quad,out Transform transform)
        {
            var item=new GameObject(quad?"Cycle":"Stone");
            transform=item.transform;
            item.AddComponent<MeshFilter>().sharedMesh=PetStudio.Build(quad);
            var m=new Material(Resources.Load<Shader>("Studio/AtlasShow"));
            m.SetFloat("_Mode",quad?0:1);
            item.AddComponent<MeshRenderer>().sharedMaterial=m;
            return m;
        }
        static TextMesh Write(string text,string font,float x,float y,float height,C color,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var g=new GameObject(text);
            var tm=g.AddComponent<TextMesh>();
            tm.font=Resources.Load<Font>("Studio/"+font);tm.fontSize=124;
            tm.anchor=anchor;tm.text=text;tm.color=color;
            var r=g.GetComponent<MeshRenderer>();
            r.sharedMaterial=tm.font.material;
            float scale=height/r.bounds.size.y;
            var tr=g.transform;
            tr.SetParent(cam.transform,false);
            tr.localScale=V.one*scale;
            tr.localPosition=new V((x-.5f)*Aspect,y-.5f,2f);
            return tm;
        }
        static void Init()
        {
            folder=FamiliarDiagnostics.Folder;
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            cam=new GameObject("Showroom").AddComponent<Camera>();
            cam.fieldOfView=2*Mathf.Atan(.25f)*Mathf.Rad2Deg;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.nearClipPlane=.05f;cam.farClipPlane=50;
            cam.allowMSAA=true;cam.allowHDR=false;
            target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=4};
            target.Create();cam.targetTexture=target;
            frame=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            ceiling=Surface(true,out sky);
            sky.SetParent(cam.transform,false);
            sky.localScale=new V(13*Aspect,13,1);
            sky.localPosition=V.forward*26;
            platform=Surface(false,out Transform deck);
            deck.position=new V(0,-.062f,0);
            deck.localScale=new V(5.32f,.062f,5.32f);
            hero=new GameObject("Headliner").AddComponent<Headliner>();
            Write("MEME DUEL","BarlowCondensed-BlackItalic",.034f,.926f,.089f,C.white);
            Write("TRANG PHỤC LINH THÚ 3D","BeVietnamPro-ExtraBold",.035f,.1725f,.042f,Rgb(0xcdd6fa));
            label=Write(Titles[0],"BeVietnamPro-BlackItalic",.033f,.082f,.114f,Tints[0]);
            count=Write("01 / 04","BarlowCondensed-ExtraBold",.963f,.076f,.061f,C.white,TextAnchor.MiddleRight);
        }
        static void Model(int model)
        {
            hero.Setup(Tints[model],model);
            if(hero.transform.GetChild(0).name!=Codes[model])throw new Exception("Wrong model");
            label.text=Titles[model];
            label.color=Tints[model];
            count.text="0"+(model+1)+" / 04";
        }
        static void Draw(int model,float t,float age,float yaw,float pitch,float halfH)
        {
            hero.Animate(t);
            float adjust=model==3?.15f:model==1?.09f:0;
            Vector3 center=new V(0,1.757f,.11f);
            cam.transform.rotation=Q.Euler(pitch,yaw,0);
            cam.transform.position=center-cam.transform.forward*((halfH+adjust*.31f)*4f);
            foreach(var material in new[]{ceiling,platform})
            {
                material.SetFloat("_Clock",age);
                material.SetFloat("_Arrival",1f);
                material.SetFloat("_Pulse",0f);
            }
            cam.Render();
            RenderTexture.active=target;
            frame.ReadPixels(new Rect(0,0,Width,Height),0,0);frame.Apply();
            RenderTexture.active=null;
        }
        static void Save(string filename)=>File.WriteAllBytes(Path.Combine(folder,filename+".png"),frame.EncodeToPNG());
        static void End()
        {
            UnityEngine.Object.DestroyImmediate(hero.gameObject);
            cam.targetTexture=null;target.Release();
            foreach(var o in new UnityEngine.Object[]{frame,target,ceiling,platform})
                UnityEngine.Object.DestroyImmediate(o);

        }
        public static void Movie()
        {
            Init();
            string output=Path.Combine(folder,"Bo-suu-tap-linh-thu.mp4");
            using(var stream=new FamiliarMovie(output,Width,Height))
            {
                for(int i=0;i<4;i++)
                {
                    Model(i);
                    for(int n=0;n<96;n++)
                    {
                        // The outfit is already on display when we cut to it.
                        float phase=n/95f;
                        float t=Mathf.Lerp(.49f,.71f,phase);
                        float d=i%2==0?1f:-1f;
                        float yaw=d*Mathf.Lerp(30,-30,Ease(n,0,95));
                        float pitch=24f-6f*Mathf.Sin(Mathf.PI*phase);
                        float wide=(i==1||i==3)?.102f:0;
                        float halfH=2.55f+wide+.09f*Mathf.Cos(phase*2f*Mathf.PI);
                        Draw(i,t,n/30f+3.2f*i,yaw,pitch,halfH);
                        stream.Write(frame);
                    }
                }
            }
            End();
        }
        public static void Sheet()
        {
            Init();
            var all=new Texture2D(Width*2,Height*2,TextureFormat.RGB24,false);
            float[] yaw={-11,9,11,10};
            float[] when={.55f,.554f,.55f,.556f};
            for(int i=0;i<4;i++)
            {
                Model(i);
                Draw(i,when[i],.875f+i*.325f,yaw[i],22,2.56f);
                Save(Codes[i]);
                RenderTexture.active=target;
                all.ReadPixels(new Rect(0,0,Width,Height),Width*(i%2),Height*(1-i/2));
                RenderTexture.active=null;
            }
            all.Apply();
            File.WriteAllBytes(Path.Combine(folder,"Bo-suu-tap-linh-thu.png"),all.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(all);
            End();
        }
    }
}

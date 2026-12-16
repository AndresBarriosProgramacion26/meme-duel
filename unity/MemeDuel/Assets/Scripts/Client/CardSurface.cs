using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // The outline and paper stock are independent. Up to three small
        // swatches are reused by every card in hand, plus one inspection pass.
        readonly RenderTexture[] foilMaps=new RenderTexture[4];
        readonly float[] foilPhases={-1,-1,-1,-1};
        Material coating;
        int inspectionTier,inspected=-1,lastFaceFrame=-5;
        Vector2 inspectedView;
        bool heldToInspect,dragToInspect,reduceFoil;
        Vector2 grabbedAt,view,viewTarget;
        float phase;
        static readonly int FoilProperty=Shader.PropertyToID("_FoilView");
        static readonly int LightProperty=Shader.PropertyToID("_DuelLightPhase");
        public bool HeldToInspect=>heldToInspect;
        public int Stock(int id)
        {
            if(id<0||id>=library.cards.Length||Pending(id))return 0;
            switch(library.cards[id].original.rarity){
                case "R":return 1;
                case "SR":return 2;
                case "UR":return 3;
                default:return 0;
            }
        }
        public void LightTick(float clock,float dt,bool reduced)
        {
            reduceFoil=reduced;
            phase=reduced?.72f:clock;
            Shader.SetGlobalFloat(LightProperty,phase);
            if(Time.frameCount>lastFaceFrame+2)ReleaseInspection();
            float response=1-Mathf.Exp(-dt*(heldToInspect?22f:12f));
            view=reduceFoil?viewTarget:Vector2.Lerp(view,viewTarget,response);
            if(!heldToInspect&&view.sqrMagnitude<.00001f)view=Vector2.zero;
        }
        public void ReleaseInspection()
        {
            heldToInspect=dragToInspect=false;
            view=viewTarget=Vector2.zero;
            inspected=-1;
        }
        internal EventType inspectProbe=EventType.Ignore;
        bool WatchFace(Rect rect,bool canFlip)
        {
            var e=Event.current;
            // A scripted pointer owns the whole gesture. Desktop mouse events
            // arriving between its frames cannot inject a second release.
            if(Probe.HasValue&&e.type!=EventType.Repaint)return false;
            bool test=Probe.HasValue&&inspectProbe!=EventType.Ignore;
            EventType kind=test?inspectProbe:e.type;
            if(canFlip&&Probe.HasValue&&kind==EventType.Repaint&&Hit(rect,"Lật lá"))return true;
            if(Block||Consumed)return false;
            bool flip=false;
            if(kind==EventType.MouseDown&&(test||e.button==0)&&!heldToInspect&&Hot(rect)){
                grabbedAt=Mouse;heldToInspect=true;dragToInspect=false;
                GUI.FocusControl(null);
            }else if(heldToInspect){
                if(kind==EventType.MouseLeaveWindow||kind==EventType.Ignore||kind==EventType.MouseDown&&e.button!=0){
                    ReleaseInspection();
                }else if(kind==EventType.MouseDrag||kind==EventType.MouseUp){
                    Vector2 delta=Mouse-grabbedAt;
                    if(delta.sqrMagnitude>49)dragToInspect=true;
                    if(dragToInspect)viewTarget=Vector2.ClampMagnitude(delta/(rect.width*.49f),1);
                    if(kind==EventType.MouseUp){
                        flip=canFlip&&!dragToInspect&&Hot(rect);
                        heldToInspect=dragToInspect=false;viewTarget=Vector2.zero;
                        if(flip)G.Touch?.Invoke();
                    }
                }else return false;
            }else return false;
            ConsumePointer();
            if(test)inspectProbe=EventType.Ignore;
            else if(kind!=EventType.Ignore)e.Use();
            return flip;
        }
        readonly CardStage stage=new CardStage();
        RenderTexture translation;
        Texture translatedFace;
        int translatedCode=-1;
        Texture PrintInLanguage(int id)
        {
            Texture print=Get(id);
            if(DuelLanguage.Native)return print;
            if(translation&&translation.IsCreated()&&translatedFace==print&&translatedCode==DuelLanguage.Current)return translation;
            if(!translation)translation=new RenderTexture(FaceW,FaceH,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                name="Meme Duel • typeset face",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            var old=RenderTexture.active;
            var saved=GUI.matrix;
            var srgb=GL.sRGBWrite;
            GL.PushMatrix();
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(print,translation);
                RenderTexture.active=translation;
                GL.LoadPixelMatrix(0,FaceW,FaceH,0);
                GUI.matrix=Matrix4x4.identity;
                DrawCardLanguage(new Rect(0,0,FaceW,FaceH),id);
                translatedCode=DuelLanguage.Current;
                translatedFace=print;
            }finally{
                GUI.matrix=saved;
                GL.PopMatrix();
                GL.sRGBWrite=srgb;
                RenderTexture.active=old;
            }
            return translation;
        }
        public bool InspectFace(Rect rect,int id,bool canFlip)
        {
            if(inspected!=id){ReleaseInspection();inspected=id;}
            lastFaceFrame=Time.frameCount;
            bool flip=WatchFace(rect,canFlip);
            if(Event.current.type!=EventType.Repaint)return flip;
            int grade=Stock(id);
            Texture image=PrintInLanguage(id);
            Texture mask=grade>1?Subject(id):null;
            if(!stage.Draw(rect,image,mask,grade,view,phase))
                DrawFace(rect,id,rect.width*.052f);
            return flip;
        }
        readonly Texture[] foilFaces=new Texture[4];
        RenderTexture Surface(int grade,int id,bool large,Vector2 angle,bool raised=true)
        {
            if(grade<=0)return null;
            int slot=large?3:grade-1;
            if(!coating){
                var shader=Resources.Load<Shader>("Studio/Print");
                if(!shader||!shader.isSupported)return null;
                coating=new Material(shader);
                coating.SetFloat("_Mode",4);
            }
            var rt=foilMaps[slot];
            bool fresh=!rt||!rt.IsCreated();
            if(fresh){
                if(!rt)foilMaps[slot]=rt=new RenderTexture(large?660:220,large?1062:354,0,
                    RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                    useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear,
                    wrapMode=TextureWrapMode.Clamp,name="Meme Duel • Paper "+slot};
                if(!rt.Create())return null;
            }
            float t=large?phase:Mathf.Floor(phase*24)/24;
            Texture image=Get(id);
            if(!fresh&&foilFaces[slot]==image&&t==foilPhases[slot]&&(!large||grade==inspectionTier&&angle==inspectedView))return rt;
            if(large){inspectionTier=grade;inspectedView=angle;}
            foilFaces[slot]=image;
            foilPhases[slot]=t;
            var prev=RenderTexture.active;var srgb=GL.sRGBWrite;
            try{
                Texture mask=grade>1?Subject(id):null;
                coating.SetFloat("_Relief",raised?1:0);
                coating.SetTexture("_Subject",mask);
                coating.SetFloat("_HasSubject",mask?1:0);
                coating.SetVector(FoilProperty,new Vector4(grade,angle.x,angle.y,t));
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(image,rt,coating);
            }finally{RenderTexture.active=prev;GL.sRGBWrite=srgb;}
            return rt;
        }
        void DrawPaper(Rect rect,int id,float opacity,Vector2 angle)
        {
            if(id<0||rect.width<58||opacity<=.42f)return;
            int grade=Stock(id);
            if(grade<=0)return;
            var texture=Surface(grade,id,rect.width>=205,angle);
            float amount=opacity*Mathf.Lerp(.55f,1,Mathf.InverseLerp(80,240,rect.width));
            Picture(rect,texture,Alpha(Color.white,amount));
        }
        void ReleasePaper()
        {
            stage.Dispose();
            FreeSubjects();
            if(translation){translation.Release();Object.Destroy(translation);}
            if(coating)Object.Destroy(coating);
            foreach(var map in foilMaps)if(map){map.Release();Object.Destroy(map);}
        }
    }
}

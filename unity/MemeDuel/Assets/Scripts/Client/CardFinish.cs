using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        readonly RenderTexture[] trims=new RenderTexture[2];

        // Pass the id that is actually visible. A common back never reveals the grade.
        public int Finish(int id)
        {
            if(id<0||id>=library.cards.Length)return 0;
            switch(library.cards[id].original.rarity){
                case "SR":return 1;
                case "UR":return 2;
                default:return 0;
            }
        }
        public void TintFace(Renderer face,int visibleId)
        {
            int grade=Stock(visibleId);
            StudioModel.Tint(face,Color.white,Get(visibleId),Finish(visibleId),grade,grade>1?Subject(visibleId):null);
        }
        public void DrawFace(Rect bounds,int visibleId,float radius,float opacity=1,Vector2 tilt=default)
        {
            if(Event.current.type!=EventType.Repaint||opacity<=0)return;
            var tint=Swatch.Alpha(Color.white,opacity);
            G.Picture(bounds,Get(visibleId),tint,radius);
            DrawCardLanguage(bounds,visibleId,opacity);
            int grade=Finish(visibleId);
            // The two layers overlap. Fade the metal first so it cannot linger over the portrait.
            if(grade>0&&opacity>.56f){
                tint.a*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,1,opacity));
                G.Picture(bounds,Trim(grade),tint,radius);
            }
            DrawPaper(bounds,visibleId,opacity,tilt);
        }
        // Share two small, mipmapped textures across the entire library. Never bake into a print.
        RenderTexture Trim(int grade)
        {
            var trim=trims[grade-1];
            if(trim&&trim.IsCreated())return trim;
            var shader=Resources.Load<Shader>("Studio/Print");
            if(!shader||!shader.isSupported)return null;
            if(!trim){
                trim=new RenderTexture(384,618,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
                    name=grade==1?"SR trim":"UR trim",filterMode=FilterMode.Trilinear,
                    wrapMode=TextureWrapMode.Clamp,useMipMap=true,autoGenerateMips=true
                };
                trims[grade-1]=trim;
            }
            var material=new Material(shader);
            var target=RenderTexture.active;
            var srgb=GL.sRGBWrite;
            try{
                material.SetFloat("_Mode",3);
                material.SetFloat("_Finish",grade);
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(Texture2D.whiteTexture,trim,material);
            }finally{
                RenderTexture.active=target;
                GL.sRGBWrite=srgb;
                Object.Destroy(material);
            }
            return trim;
        }
        public void ReleaseFinishes()
        {
            ReleasePaper();
            foreach(var trim in trims)if(trim){
                trim.Release();
                Object.Destroy(trim);
            }
        }
    }
}

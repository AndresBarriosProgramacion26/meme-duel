using UnityEngine;
using UnityEngine.Rendering;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // A single orthographic depth map for the interactive pieces. Only
        // these meshes cast, only the mat, plinth and dioramas receive. No
        // duplicate scene camera, card shadows or post processing are needed.
        readonly int sunMapID=Shader.PropertyToID("_OrnamentMap");
        readonly int sunMatrixID=Shader.PropertyToID("_OrnamentToLight");
        readonly int sunOffsetID=Shader.PropertyToID("_OrnamentTexel");
        CommandBuffer shade;
        RenderTexture sunMap;
        Material caster;
        int detail=2;

        public void SetPropDetail(int quality)
        {
            if(quality==detail)return;
            detail=quality;
            FreePropShadow();
            BindPropShadow();
        }
        void FreePropShadow()
        {
            if(shade!=null){
                if(cam)cam.RemoveCommandBuffer(CameraEvent.BeforeForwardOpaque,shade);
                shade.Release();shade=null;
            }
            Shader.SetGlobalFloat(sunOffsetID,0);
            if(sunMap){
                Shader.SetGlobalTexture(sunMapID,Texture2D.whiteTexture);
                sunMap.Release();
                Object.Destroy(sunMap);
                sunMap=null;
            }
        }
        void BindPropShadow()
        {
            if(IsStudio&&Outfit){FreePropShadow();return;}
            if((!IsStudio&&(!IsDuel||playing[0]==null||playing[1]==null))||detail==0||
               !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf))return;
            if(!caster){
                var asset=Resources.Load<Shader>("Studio/PropDepth");
                if(!asset||!asset.isSupported)return;
                caster=StudioModel.Paint("PropDepth","Sun",Color.white);
            }
            if(!sunMap){
                int dim=detail==1?512:1024;
                sunMap=new RenderTexture(dim,dim,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear){
                    name="Meme Duel • ornaments",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    useMipMap=false,autoGenerateMips=false};
                if(!sunMap.Create()){FreePropShadow();return;}
                shade=new CommandBuffer{name="Meme Duel • roof and toy shadows"};
                cam.AddCommandBuffer(CameraEvent.BeforeForwardOpaque,shade);
            }
            Vector3 center=IsStudio?room.position+Vector3.up*.62f:ViewingItem?gallery.position+Vector3.up*(featured.Size.y*.4f):arena.position;
            float scale=IsStudio?(CloseMate?1.98f:4.84f):ViewingItem?Mathf.Max(.8f,Mathf.Max(featured.Size.x,Mathf.Max(featured.Size.y,featured.Size.z)))*1.12f:12.4f;
            var rotation=Quaternion.LookRotation(new Vector3(.48f,-.79f,.38f),Vector3.up);
            var basis=Matrix4x4.TRS(center,rotation,Vector3.one*scale).inverse;
            shade.Clear();
            shade.SetGlobalMatrix(sunMatrixID,basis);
            shade.SetGlobalFloat(sunOffsetID,1f/sunMap.width);
            shade.SetRenderTarget(sunMap);
            shade.ClearRenderTarget(false,true,Color.white);
            if(IsStudio){
                for(int k=GroupStart;k<GroupStart+4;k++){
                    if(!stands[k]||!stands[k].gameObject.activeInHierarchy)continue;
                    samples[k].Cast(shade,caster);
                    studio[k].CastShadow(shade,caster);
                }
            }else if(ViewingItem)featured.Cast(shade,caster);
            else{
                foreach(var half in playing)foreach(var item in half.props)item.Cast(shade,caster);
                foreach(var dock in platforms)dock.Cast(shade,caster);
                foreach(var pet in pets)if(pet)pet.CastShadow(shade,caster);
            }
            shade.SetGlobalTexture(sunMapID,sunMap);
            shade.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        }

        sealed partial class Prop
        {
            public void Cast(CommandBuffer buffer,Material depth)
            {
                if(street!=null)return;
                foreach(var renderer in parts)buffer.DrawRenderer(renderer,depth,0,0);
            }
        }
    }
}

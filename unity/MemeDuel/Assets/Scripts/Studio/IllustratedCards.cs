using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // The mask coordinates are authored against the shipped print. A personalised
        // photograph must always remain the exact face selected by this player.
        sealed class Portrait:IDisposable
        {
            readonly Texture2D square;
            public readonly SpotlightArt cut;
            public Portrait(string code,string path)
            {
                square=ImageFile.Open(ImageFile.Read(path));
                try{cut=new SpotlightArt(code,square);}
                catch{Object.Destroy(square);throw;}
            }
            public void Dispose(){cut.Dispose();if(square)Object.Destroy(square);}
        }
        readonly Dictionary<string,Portrait> portraits=new Dictionary<string,Portrait>();
        Portrait active;
        public bool CanShowPortrait=>active!=null;
        void ReadyPortrait()
        {
            active=null;
            var code=SummonedCode;
            if(!SpotlightArt.Supports(code)||prints.Pending(Shot.id)||prints.Customized(Shot.id))return;
            if(!portraits.TryGetValue(code,out active)){
                try{
                    active=new Portrait(code,prints.BuiltIn(Shot.id,false));
                    portraits.Add(code,active);
                }catch(Exception){Debug.LogWarning("Dùng mặt bài 2D cho "+code+" vì thiếu lớp tranh tách nền.");}
            }
        }
        partial void ShowPortrait(Rect bounds,float u,float opacity,ref bool shown)
        {
            if(active==null)return;
            // The original Atlas print stops halfway up the earth. Place the cut on
            // the upper edge of the frame, keeping the figure and its plinth in view.
            if(SummonedCode=="TG-11"){
                float scale=1.138f;
                bounds=new Rect(bounds.center.x-bounds.width*scale*.5f,-48+Mathf.Sin(u*Mathf.PI)*4,
                    bounds.width*scale,bounds.height*scale);
            }
            active.cut.Draw(bounds,u,opacity);shown=true;
        }
        partial void ClearPortrait()
        {
            foreach(var item in portraits.Values)item.Dispose();
            portraits.Clear();active=null;
        }
    }
}

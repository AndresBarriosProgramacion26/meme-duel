using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

namespace MemeDuel
{
    // One original presentation sample for a variable-rate clip. Reuse the
    // staging buffer while scrubbing, then hand it to the approved cue.
    internal sealed class ClipStill
    {
        readonly int width,height;
        readonly byte[] rgba;
        public readonly double Seconds;

        [DllImport("meme_duel_clip",CallingConvention=CallingConvention.Cdecl)]
        static extern int md_clip_frame(SafeMemoryMappedViewHandle data,UIntPtr size,long us,
            int width,int height,[Out]byte[] pixels,UIntPtr capacity);

        ClipStill(int w,int h,double seconds,byte[] staging)
        {
            width=w;height=h;Seconds=seconds;
            int size=checked(w*h*4);
            rgba=staging!=null&&staging.Length==size?staging:new byte[size];
        }
        public static ClipStill Read(SealSource source,int w,int h,double at,ClipStill previous=null)
        {
            if(source.Times==null||w<1||h<1||Math.Max(w,h)>1920||w*h>1920*1080)return null;
            double t=source.Times.Time(source.Times.Closest(at));
            var picture=new ClipStill(w,h,t,previous?.rgba);
            bool ok=false;
            // Recheck the local path before opening. The OS decoder gets
            // only an in-memory stream, never a path provided by a peer.
            var file=SealSource.Read(source.FileName,preview:false,index:false,inspect:input=>{
                using(var map=MemoryMappedFile.CreateFromFile(input,null,0,MemoryMappedFileAccess.Read,HandleInheritability.None,true))
                using(var view=map.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
                    if(view.PointerOffset!=0||view.Capacity<input.Length)return;
                    ok=md_clip_frame(view.SafeMemoryMappedViewHandle,(UIntPtr)(ulong)input.Length,
                        (long)Math.Round(t*1000000),w,h,picture.rgba,(UIntPtr)picture.rgba.Length)==1;
                }
            });
            return file!=null&&ok?picture:null;
        }
        public Texture2D Upload(Texture2D reuse=null,bool final=false)
        {
            var target=reuse?reuse:new Texture2D(width,height,TextureFormat.RGBA32,false);
            target.LoadRawTextureData(rgba);
            target.Apply(false,final);
            return target;
        }
    }
}

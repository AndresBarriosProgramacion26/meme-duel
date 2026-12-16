using System;
using System.Buffers;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MemeDuel
{
    // A phone recording can show three different cadences within a single
    // clip. Its average FPS is not the distance between adjacent pictures.
    internal sealed class ClipTimes
    {
        const int Capacity=108000;
        readonly long[] start;
        public readonly double Duration;
        ClipTimes(long[] frames,long end){start=frames;Duration=end/1000000.0;}

        [DllImport("meme_duel_clip",CallingConvention=CallingConvention.Cdecl)]
        static extern int md_frame_pts(SafeMemoryMappedViewHandle data,UIntPtr length,[Out]long[] frames,UIntPtr count);

        [DllImport("meme_duel_clip",CallingConvention=CallingConvention.Cdecl)]
        static extern int md_clip_rotation(SafeMemoryMappedViewHandle data,UIntPtr length);

        public static ClipTimes Probe(FileStream input,out int rotation)
        {
            // Map the same validated file handle at byte zero. Avoid a second
            // managed copy of a 64 MiB film or sending any path across the ABI.
            rotation=-2;
            long[] temp=null;
            try{
                using(var map=MemoryMappedFile.CreateFromFile(input,null,0,MemoryMappedFileAccess.Read,HandleInheritability.None,true))
                using(var view=map.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){
                    if(view.PointerOffset!=0||view.Capacity<input.Length)return null;
                    var size=(UIntPtr)(ulong)input.Length;
                    // Constant-rate files also need their display matrix. A
                    // missing timeline never implies an upright orientation.
                    rotation=md_clip_rotation(view.SafeMemoryMappedViewHandle,size);
                    if(rotation<0)return null;
                    temp=ArrayPool<long>.Shared.Rent(Capacity+1);
                    int n=md_frame_pts(view.SafeMemoryMappedViewHandle,size,temp,(UIntPtr)(Capacity+1));
                    if(n<2||n>Capacity||temp[0]!=0||temp[n]<=temp[n-1])return null;
                    var times=new long[n];
                    Array.Copy(temp,times,n);
                    return new ClipTimes(times,temp[n]);
                }
            }catch(Exception){
                // Time seeking is still available if the matrix was readable.
                return null;
            }finally{if(temp!=null)ArrayPool<long>.Shared.Return(temp);}
        }

        public int Count=>start.Length;
        public double Time(int frame)=>start[Math.Max(0,Math.Min(frame,Count-1))]/1000000.0;
        public double Last=>Time(Count-1);
        public int Closest(double seconds)
        {
            long us=(long)Math.Round(seconds*1000000);
            int i=Array.BinarySearch(start,us);
            if(i>=0)return i;
            i=~i;
            if(i<=0)return 0;
            if(i>=Count)return Count-1;
            return us-start[i-1]<=start[i]-us?i-1:i;
        }
        public double Inside(double seconds,double duration)
        {
            int index=Closest(seconds);
            double at=Time(index);
            double next=index==Count-1?duration:Time(index+1);
            return Math.Min(duration-.00001,at+Math.Max(.00001,(next-at)*.35));
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Local, private editing data. The catalogue, replay tape and the user's input file are immutable.
    [Serializable]
    internal sealed class Crop
    {
        public string id, source, output;
        // Crops written by v2 have no fill or cover fields. Unity reads zero
        // as the original shader and the original free positioning rules.
        public const int Legacy=0, Auto=1, Plain=2;
        public int fill;
        public bool light,cover;
        public float scale=1, x, y;
        public Crop Copy()=>(Crop)MemberwiseClone();
        public bool IsSaved=>!string.IsNullOrEmpty(output);
        public bool IsPrivate=>source!=null&&source!="print"&&source!="full";
        public bool Valid => fill>=Legacy && fill<=Plain && (!cover || fill!=Legacy)
            && scale>=.5f&&scale<=16 && Mathf.Abs(x)<=8 && Mathf.Abs(y)<=8
            && ImageFile.Digest(output) && (source=="print"||source=="full"||ImageFile.Digest(source));
    }

    internal static class ImageFile
    {
        [DllImport("meme_duel_image",CallingConvention=CallingConvention.Cdecl)]
        static extern int md_decode([In]byte[] bytes,UIntPtr length,out uint width,out uint height,out IntPtr data);
        [DllImport("meme_duel_image",CallingConvention=CallingConvention.Cdecl)]
        static extern void md_pixels_release(IntPtr data,uint width,uint height);

        const int Limit=32*1024*1024;
        public static byte[] Read(string file)
        {
            using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(stream.Length<8||stream.Length>Limit)throw new IOException("Cần ảnh từ 8 byte đến 32 MB.");
                var bytes=new byte[(int)stream.Length];
                int offset=0;
                while(offset<bytes.Length){
                    int n=stream.Read(bytes,offset,bytes.Length-offset);
                    if(n==0)throw new EndOfStreamException("Không đọc đủ tệp ảnh.");
                    offset+=n;
                }
                return bytes;
            }
        }
        // The editing shader samples premultiplied RGB. Mips made from straight RGB
        // contain the arbitrary colour of transparent pixels, visible as a coloured fringe.
        static readonly Lazy<byte[]> Premult=new Lazy<byte[]>(()=>{
            var lut=new byte[65536];
            for(int rgb=0;rgb<256;rgb++){
                float linear=Mathf.GammaToLinearSpace(rgb/255f);
                for(int a=1;a<256;a++)
                    lut[(a<<8)+rgb]=(byte)Mathf.Clamp(Mathf.RoundToInt(255f*Mathf.LinearToGammaSpace(linear*(a/255f))),0,255);
            }
            return lut;
        });
        // One palette per source, never per frame. Count the edge colours facing
        // the blank space. Nearby shades share a bin so JPEG noise or an isolated
        // caption does not turn a white background into a grey one.
        struct Bin
        {
            public int count,r,g,b;
            public void Add(byte red,byte green,byte blue){count++;r+=red;g+=green;b+=blue;}
        }
        internal static Vector4 EdgeTone(byte[] rgba,int w,int h)
        {
            var bins=new Bin[512];
            var sum=new Bin();
            int best=0;
            void Sample(int x,int y)
            {
                int at=4*(x+y*w);
                if(rgba[at+3]<240)return;
                byte r=rgba[at],g=rgba[at+1],b=rgba[at+2];
                int i=((r>>5)<<6)|((g>>5)<<3)|(b>>5);
                bins[i].Add(r,g,b);sum.Add(r,g,b);
                if(bins[i].count>bins[best].count)best=i;
            }
            int steps=Math.Min(256,Math.Max(w,h));
            for(int i=0;i<steps;i++){
                int x=i*w/steps,y=i*h/steps;
                if(w>=h){Sample(x,0);Sample(x,h-1);}
                if(h>=w){Sample(0,y);Sample(w-1,y);}
            }
            if(sum.count==0)return Vector4.zero;
            var main=bins[best];
            bool varied=main.count*5<sum.count*3;
            float Tone(int dominant,int all)
            {
                float c=dominant/(float)main.count;
                if(varied)c=Mathf.Lerp(c,all/(float)sum.count,.52f);
                return Mathf.GammaToLinearSpace(c/255f);
            }
            return new Vector4(Tone(main.r,sum.r),Tone(main.g,sum.g),Tone(main.b,sum.b),varied?1:0);
        }
        public struct Palette
        {
            public bool transparent,light;
            public Vector4 tone;
        }
        // Prefer contrast for dark text on clear PNG/WebP. Transparent RGB must
        // never influence the decision. This hint applies only to a new import.
        static bool PreferLight(byte[] rgba)
        {
            int count=0,total=0,step=(1+rgba.Length/16384)*4;
            for(int i=3;i<rgba.Length;i+=step){
                if(rgba[i]<224)continue;
                count++;
                total+=3*rgba[i-3]+6*rgba[i-2]+rgba[i-1];
            }
            return total<1280*count;
        }
        public static Texture2D Open(byte[] bytes,bool readable=false)=>Decode(bytes,readable,false,out _);
        public static Texture2D Editing(byte[] bytes,out Palette palette)=>Decode(bytes,false,true,out palette);
        static Texture2D Decode(byte[] bytes,bool readable,bool editing,out Palette palette)
        {
            palette=default;
            int status=md_decode(bytes,(UIntPtr)bytes.Length,out uint w,out uint h,out IntPtr pixels);
            if(status!=0)throw new InvalidDataException(status==3?"Ảnh quá lớn. Dùng tệp tối đa 32 triệu điểm ảnh.":
                "Cần một tệp PNG, JPG hoặc WebP hợp lệ, tối đa 32 MB và 12.000 px mỗi cạnh.");
            Texture2D tex=null;
            try{
                tex=new Texture2D((int)w,(int)h,TextureFormat.RGBA32,!readable,false)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                // Rust supplies only mip 0. LoadRawTextureData would require bytes for
                // every mip level too. Unity builds the rest in Apply.
                var level=new byte[checked((int)(w*h*4))];
                Marshal.Copy(pixels,level,0,level.Length);
                if(editing){
                    byte[] lut=null;
                    for(int i=3;i<level.Length;i+=4){
                        if(level[i]==255)continue;
                        if(lut==null)lut=Premult.Value;
                        int off=level[i]<<8;
                        level[i-3]=lut[off+level[i-3]];
                        level[i-2]=lut[off+level[i-2]];
                        level[i-1]=lut[off+level[i-1]];
                    }
                    palette.transparent=lut!=null;
                    if(palette.transparent)palette.light=PreferLight(level);
                    else palette.tone=EdgeTone(level,(int)w,(int)h);
                }
                tex.SetPixelData(level,0);
                tex.Apply(!readable,!readable);
                return tex;
            }catch{if(tex)Object.Destroy(tex);throw;}
            finally{md_pixels_release(pixels,w,h);}
        }
        public static string Hash(byte[] data)
        {
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
        }
        public static bool Digest(string s)
        {
            if(s==null||s.Length!=64)return false;
            foreach(var c in s)if(!(c>='a'&&c<='f'||c>='0'&&c<='9'))return false;
            return true;
        }
        public static string Local(string key,bool source)
        {
            if(!Digest(key))throw new InvalidDataException("Mã tệp ảnh không hợp lệ.");
            return Path.Combine(Journal.Root,"photos",key+(source?".source":".png"));
        }
        public static string WriteBlob(byte[] data,bool source)
        {
            string key=Hash(data),file=Local(key,source);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if(File.Exists(file)){
                long size=new FileInfo(file).Length;
                if(size>=8&&size<=Limit&&Hash(Read(file))==key)return key;
            }
            Journal.Write(file,data,file+".damaged");
            return key;
        }
        public static byte[] LoadBlob(string key,bool source)
        {
            var bytes=Read(Local(key,source));
            if(Hash(bytes)!=key)throw new InvalidDataException("Tệp ảnh đã lưu bị thay đổi.");
            return bytes;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        sealed class Picker
        {
            public int size;
            public IntPtr owner,instance;
            public IntPtr filter;
            public IntPtr customFilter;
            public int customMax,filterIndex=1;
            public IntPtr file;
            public int maxFile;
            public IntPtr titleBuffer;
            public int maxTitle;
            public IntPtr start;
            public string caption;
            public uint flags;
            public ushort fileOffset,extensionOffset;
            public IntPtr defExt,custom,hook,template,reserved;
            public uint reserveSize,flagsEx;
        }
        [DllImport("comdlg32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
        [return:MarshalAs(UnmanagedType.Bool)]
        static extern bool GetOpenFileNameW([In,Out]Picker dialog);
        [DllImport("comdlg32.dll")]static extern uint CommDlgExtendedError();
        [DllImport("user32.dll")]static extern IntPtr GetActiveWindow();
#endif
        public static string Choose(string code,bool movie=false)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            const int cap=32768;
            IntPtr filter=IntPtr.Zero,path=IntPtr.Zero;
            try{
                var extensions=Encoding.Unicode.GetBytes(movie?"Video MP4\0*.mp4\0\0":"Ảnh PNG, JPEG, WebP\0*.png;*.jpg;*.jpeg;*.webp\0\0");
                filter=Marshal.AllocHGlobal(extensions.Length);
                Marshal.Copy(extensions,0,filter,extensions.Length);
                path=Marshal.AllocHGlobal(cap*2);Marshal.WriteInt16(path,0);
                var dlg=new Picker{
                    size=Marshal.SizeOf(typeof(Picker)),owner=GetActiveWindow(),
                    filter=filter,maxFile=cap,file=path,
                    caption=movie?"Chọn clip gốc cho X1":"Chọn ảnh cho "+code, flags=0x80000u|0x1000u|0x800u|8u|4u|0x02000000u
                };
                if(GetOpenFileNameW(dlg))return Marshal.PtrToStringUni(path);
                if(CommDlgExtendedError()!=0)throw new IOException("Không mở được hộp chọn tệp. Dùng nút Dán đường dẫn.");
                return null;
            }finally{
                if(path!=IntPtr.Zero)Marshal.FreeHGlobal(path);
                if(filter!=IntPtr.Zero)Marshal.FreeHGlobal(filter);
            }
#else
            throw new PlatformNotSupportedException("Dùng nút Dán đường dẫn để chọn tệp cục bộ.");
#endif
        }
    }

    internal sealed partial class Prints
    {
        [Serializable] sealed class CropIndex {public Crop[] frames=Array.Empty<Crop>();}
        readonly Dictionary<int,Crop> frames=new Dictionary<int,Crop>();
        public const int Edge=600, OffsetX=30, OffsetY=340, FaceW=660, FaceH=1062;
        readonly HashSet<int> unavailableCrops=new HashSet<int>();
        public bool NeedsRepair(int id)=>unavailableCrops.Contains(id);
        public bool Customized(int id)=>id>=0&&frames.ContainsKey(id)&&!NeedsRepair(id);
        public bool IsPrivate(int id)=>frames.TryGetValue(id,out var item)&&item.IsPrivate;
        // Source review belongs to the shipped picture. Framing the same
        // picture is fine, importing a private file cannot inherit approval.
        public bool PrivateArt(int id)=>IsPrivate(id)&&!NeedsRepair(id);
        public bool Matched(int id)=>id>=0&&library.Evidence(id).Verified&&!PrivateArt(id);
        public int ArtRevision{get;private set;}
        public bool Unavailable(int id)=>pending.Contains(id);
        public Crop Frame(int id)=>frames.TryGetValue(id,out var item)?item.Copy():new Crop{id=library.cards[id].original.id,source="print",fill=Crop.Auto};
        public string BuiltIn(int id,bool full)
        {
            var o=library.cards[id].original;
            return Path.Combine(Application.streamingAssetsPath,full?"Source":"Art",full?o.code+".webp":(string.IsNullOrEmpty(o.art)?o.id:o.art)+".jpg");
        }
        public byte[] SourceBytes(int id,Crop crop)
        {
            if(crop.IsPrivate)return ImageFile.LoadBlob(crop.source,true);
            if(Unavailable(id))return null;
            return ImageFile.Read(BuiltIn(id,crop.source=="full"));
        }
        void ReadFrames()
        {
            try{
                var records=Journal.Read<CropIndex>("framing",v=>v.frames!=null);
                if(records?.frames==null)return;
                foreach(var f in records.frames){
                    int id=library.Id(f?.id);
                    if(id<0||!f.Valid||frames.ContainsKey(id)){Journal.Protect("framing");continue;}
                    frames[id]=f;
                    if(!File.Exists(ImageFile.Local(f.output,false)))unavailableCrops.Add(id);
                }
            }catch(Exception){Debug.LogWarning("Không đọc được bố cục riêng, dùng ảnh đi kèm.");}
        }
        public void Commit(int id,Crop user,byte[] original,byte[] png)
        {
            var next=new Dictionary<int,Crop>(frames);
            if(user==null)next.Remove(id);
            else{
                var f=user.Copy();
                if(f.id!=library.cards[id].original.id)throw new InvalidDataException("Ảnh thuộc lá khác.");
                if(f.IsPrivate)f.source=ImageFile.WriteBlob(original,true);
                f.output=ImageFile.WriteBlob(png,false);
                if(!f.Valid)throw new InvalidDataException("Bố cục không hợp lệ.");
                next[id]=f;
            }
            var values=new Crop[next.Count];next.Values.CopyTo(values,0);
            Array.Sort(values,(a,b)=>string.CompareOrdinal(a.id,b.id));
            Journal.Store("framing",new CropIndex{frames=values});
            if(user==null)frames.Remove(id);else frames[id]=next[id];
            unavailableCrops.Remove(id);
            ArtRevision++;
            FreeSubject(id);
            if(cache.TryGetValue(id,out var current)){cache.Remove(id);Object.Destroy(current);}
            touched.Remove(id);
        }
        public Texture2D SavedSquare(int id)
        {
            if(!Customized(id))return null;
            Texture2D saved=null;
            try{
                saved=ImageFile.Open(ImageFile.LoadBlob(frames[id].output,false));
                if(saved.width!=Edge||saved.height!=Edge)throw new InvalidDataException("Sai kích thước ảnh đã lưu.");
                return saved;
            }catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException){
                if(saved)Object.Destroy(saved);
                if(unavailableCrops.Add(id))ArtRevision++;
                return null;
            }
        }
        Texture2D Personalize(int id,Texture2D face)
        {
            Texture2D square=null,reprint=null;
            try{
                square=ImageFile.Open(ImageFile.LoadBlob(frames[id].output,false),true);
                if(face.width!=FaceW||face.height!=FaceH||square.width!=Edge||square.height!=Edge)
                    throw new InvalidDataException("Sai kích thước tranh hoặc mặt bài.");
                var dest=face.GetPixels32();var source=square.GetPixels32();
                for(int row=0;row<Edge;row++)Array.Copy(source,row*Edge,dest,(row+OffsetY)*FaceW+OffsetX,Edge);
                reprint=new Texture2D(FaceW,FaceH,TextureFormat.RGBA32,true,false)
                    {name=face.name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
                reprint.SetPixels32(dest);reprint.Apply(true,true);
                Object.Destroy(face);return reprint;
            }catch(Exception){
                if(unavailableCrops.Add(id))ArtRevision++;
                if(reprint!=null)Object.Destroy(reprint);
                Debug.LogWarning("Ảnh đã lưu không hợp lệ, dùng lại bản đi kèm cho "+face.name);
                face.Apply(true,true);
                return face;
            }finally{if(square!=null)Object.Destroy(square);}
        }
    }
}

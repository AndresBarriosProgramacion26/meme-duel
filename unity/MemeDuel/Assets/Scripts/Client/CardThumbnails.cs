using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // Always resolve the current framing first, including edits made while
        // the gallery is open. Private images never enter the shared pack.
        readonly CardThumbnails thumbnails=new CardThumbnails();

        // Empty picture slots already have a ticket and a code. Keep their text
        // crisp at any scale and avoid decoding a 660 x 1062 print for a grid cell.
        // A private crop immediately switches to the user's actual picture.
        int[] ticketFrames;
        void DrawTicket(Rect r,int id)
        {
            var source=library.Evidence(id);
            var entry=library.cards[id].original;
            float w=r.width,h=r.height;
            Rect Part(float x,float y,float width,float height)=>
                G.R(r.x+w*x,r.y+h*y,w*width,h*height);
            int Small(float f)=>Mathf.Max(9,Mathf.RoundToInt(w*f));
            Color accent=entry.kind=="trap"?Swatch.Rose:entry.kind=="spell"?Swatch.Mint:Swatch.Sun;
            G.Box(r,Swatch.C(0x131f44));
            G.Border(Part(.06f,.06f,.88f,.88f),Swatch.Night,Swatch.C(0x30406b),6,1);
            if(!string.IsNullOrEmpty(source.ticket)){
                var badge=Part(.14f,.19f,.72f,.17f);
                G.Box(badge,accent,4);
                G.Mid(badge,source.ticket,Small(.099f),Swatch.Ink,Face.Bold,8);
            }
            G.Mid(Part(.07f,.36f,.86f,.29f),entry.code,Small(.19f),Swatch.Ivory,Face.Smash,10);
            G.Text(Part(.08f,.625f,.84f,.29f),"Chờ ảnh gốc",Small(.10f),Swatch.Pale,Face.Plain,TextAnchor.MiddleCenter,true,8);
            if(ticketFrames==null)ticketFrames=new int[library.cards.Length];
            ticketFrames[id]=Time.frameCount;
        }

        // Read the square illustration window from the full print for personalized
        // or high-DPI cards, matching the crop in card_thumbnails.rs.
        internal static readonly Rect ArtWindow=new Rect((float)OffsetX/FaceW,(float)OffsetY/FaceH,
            (float)Edge/FaceW,(float)Edge/FaceH);
        internal void Artwork(Rect r,int id)
        {
            if(Event.current.type!=EventType.Repaint||id<0)return;
            if(Pending(id)&&!library.cards[id].original.held){
                DrawTicket(r,id);
                return;
            }
            if(TryThumbnail(id,r.width*G.Scale,out var tile))
                GUI.DrawTexture(r,tile,ScaleMode.StretchToFill,true);
            else
                GUI.DrawTextureWithTexCoords(r,Get(id),ArtWindow,true);
        }
        // The source strip identifies the shipped meme, including when a
        // different fragment is selected or the user supplied a local photo.
        internal void ReferenceArt(Rect r,int id)
        {
            if(Event.current.type!=EventType.Repaint||id<0)return;
            if(r.width*G.Scale<=224&&thumbnails.TryGet(library,id,out var tile,false))
                GUI.DrawTexture(r,tile,ScaleMode.StretchToFill,true);
            else
                GUI.DrawTextureWithTexCoords(r,Reference(id),ArtWindow,true);
        }
        internal bool TryThumbnail(int id,float pixels,out Texture2D tile,bool prepare=false)
        {
            tile=null;
            if(pixels>224 || pending.Contains(id) || Customized(id) || NeedsRepair(id))return false;
            return thumbnails.TryGet(library,id,out tile,prepare);
        }

        // This is the same bounded image decoder the framing room uses.
        // Only read bundled public Print JPEGs, one per worker. There is
        // no Unity API or path to a user's art on the worker thread.
        [DllImport("meme_duel_image",CallingConvention=CallingConvention.Cdecl)]
        static extern int md_decode([In]byte[] data,UIntPtr size,out uint w,out uint h,out IntPtr pixels);
        [DllImport("meme_duel_image",CallingConvention=CallingConvention.Cdecl)]
        static extern void md_pixels_release(IntPtr pixels,uint w,uint h);

        byte[] previewBytes;
        int previewId;
        Task<bool> previewJob;
        int uploadedAt=-1;
        internal bool Preparing=>previewJob!=null;
        internal bool PreviewUploaded=>uploadedAt==Time.frameCount;

        static bool ReadPreview(string file,byte[] target)
        {
            try{
                var data=ImageFile.Read(file);
                int status=md_decode(data,(UIntPtr)data.Length,out uint w,out uint h,out IntPtr pixels);
                if(status!=0||pixels==IntPtr.Zero)return false;
                try{
                    if(w!=FaceW||h!=FaceH)return false;
                    Marshal.Copy(pixels,target,0,target.Length);
                    return true;
                }finally{md_pixels_release(pixels,w,h);}
            }catch(Exception){
                // Optional read. If the file or plug-in is unavailable, the
                // ordinary full-resolution path still runs on demand.
                return false;
            }
        }

        internal bool PrepareFace(int id)
        {
            if(Preparing||thumbnails.Count==0||cache.ContainsKey(id)||Customized(id)||NeedsRepair(id))return false;
            var tag=library.cards[id].original.code;
            string file=Path.Combine(Application.streamingAssetsPath,"Print",tag+".jpg");
            var bytes=previewBytes??(previewBytes=new byte[FaceW*FaceH*4]);
            previewId=id;
            // The worker captures immutable file metadata and its own buffer,
            // not this client. No Unity callback, wait or join on shutdown.
            previewJob=Task.Run(()=>ReadPreview(file,bytes));
            return true;
        }

        void CompletePreview(bool gallery)
        {
            if(previewJob==null){
                if(!gallery)previewBytes=null;
                return;
            }
            if(!previewJob.IsCompleted)return;
            int id=previewId;
            bool valid=previewJob.Status==TaskStatus.RanToCompletion&&previewJob.Result;
            previewJob=null;
            if(!valid||!gallery||cache.ContainsKey(id)||Customized(id)||NeedsRepair(id))return;
            Texture2D tex=null;
            try{
                // md_decode returns bottom-up sRGB bytes with opaque alpha.
                // Match the full card's mip chain and filtering exactly.
                tex=new Texture2D(FaceW,FaceH,TextureFormat.RGBA32,true,false);
                tex.name=library.cards[id].original.code;
                tex.wrapMode=TextureWrapMode.Clamp;
                tex.filterMode=FilterMode.Trilinear;
                tex.anisoLevel=4;
                tex.SetPixelData(previewBytes,0);
                tex.Apply(true,true);
                cache[id]=tex;
                touched[id]=Time.frameCount-1; // prepared, never an actual draw pin
                uploadedAt=Time.frameCount;
            }catch(Exception e)when(e is UnityException||e is ArgumentException){
                if(tex!=null)UnityEngine.Object.Destroy(tex);
            }
        }
    }

    // Companion to arena/examples/card_thumbnails.rs. Open only when a grid
    // is actually painted. One read buffer, no JPEG decode and no CPU copy
    // retained after the three prefiltered mip levels have been uploaded.
    internal sealed class CardThumbnails:IDisposable
    {
        const int Header=16,EntrySize=20,Side=192,Bytes=(192*192+96*96+48*48)/2;
        const int High=144,Low=108;
        const ulong Magic=0x3130424d4854444dUL; // MDTHMB01, little endian

        struct Slot
        {
            internal long offset;
            internal uint checksum;
            internal int last;
            internal Texture2D texture;
        }

        FileStream stream;
        Slot[] slots;
        byte[] buffer;
        List<int> resident;
        int lastUse;
        bool disabled;
        internal int Uploads{get;private set;}
        internal int Count=>resident?.Count??0;
        internal bool Displayed(int id,int frame)=>slots!=null && slots[id].last==frame && slots[id].texture!=null;

        static uint Key(PrintInfo card)
        {
            // Codes and stems are ASCII. A catalogue reordering must never
            // display another card, even with an older install's pack.
            uint h=2166136261;
            unchecked {
                foreach(char ch in card.code)h=(h^ch)*16777619;
                h*=16777619;
                foreach(char ch in string.IsNullOrEmpty(card.art)?card.id:card.art)h=(h^ch)*16777619;
            }
            return h;
        }

        void Open(Library library)
        {
            string path=Path.Combine(Application.streamingAssetsPath,"CardThumbs.bin");
            stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
            using(var reader=new BinaryReader(stream,Encoding.UTF8,true)){
                if(reader.ReadUInt64()!=Magic)throw new InvalidDataException();
                int count=reader.ReadInt32();
                if(count<1 || count>library.cards.Length || reader.ReadInt32()!=Bytes ||
                   stream.Length!=Header+(long)count*(EntrySize+Bytes))throw new InvalidDataException();
                slots=new Slot[library.cards.Length];
                int previous=-1;
                for(int i=0;i<count;i++){
                    int id=reader.ReadInt32();
                    if(id<=previous || id>=slots.Length)throw new InvalidDataException();
                    previous=id;
                    uint key=reader.ReadUInt32();
                    reader.ReadUInt64(); // source JPEG fingerprint for incremental builds
                    uint checksum=reader.ReadUInt32();
                    if(key!=Key(library.cards[id].original))continue;
                    slots[id].offset=Header+(long)count*EntrySize+(long)i*Bytes;
                    slots[id].checksum=checksum;
                }
            }
            buffer=new byte[Bytes];
            resident=new List<int>(High+32);
            Application.quitting+=Dispose;
        }

        bool Read(ref Slot item)
        {
            if(stream.Position!=item.offset)stream.Position=item.offset;
            for(int n=0;n<Bytes;){
                int got=stream.Read(buffer,n,Bytes-n);
                if(got==0)throw new EndOfStreamException();
                n+=got;
            }
            uint sum=2166136261;
            foreach(byte b in buffer)sum=unchecked((sum^b)*16777619);
            if(sum==item.checksum)return true;
            item.offset=0; // damaged tile only, keep the remaining index usable
            return false;
        }

        internal bool TryGet(Library library,int id,out Texture2D tile,bool prepare)
        {
            tile=null;
            if(disabled)return false;
            Texture2D fresh=null;
            try{
                if(stream==null){
                    if(!SystemInfo.SupportsTextureFormat(TextureFormat.DXT1)){disabled=true;return false;}
                    Open(library);
                }
                lastUse=Time.frameCount;
                ref Slot item=ref slots[id];
                if(item.offset==0)return false;
                if(prepare && item.texture!=null)return false;
                if(item.texture==null){
                    if(!Read(ref item))return false;
                    fresh=new Texture2D(Side,Side,TextureFormat.DXT1,3,false,true);
                    fresh.name=library.cards[id].original.code;
                    fresh.filterMode=FilterMode.Trilinear;
                    fresh.wrapMode=TextureWrapMode.Clamp;
                    fresh.mipMapBias=-.35f;
                    fresh.LoadRawTextureData(buffer);
                    fresh.Apply(false,true);
                    resident.Add(id);
                    item.texture=fresh;
                    Uploads++;
                }
                item.last=prepare?lastUse-1:lastUse;
                tile=item.texture;
                return true;
            }catch(Exception e)when(e is IOException || e is InvalidDataException || e is UnauthorizedAccessException ||
                                   e is NotSupportedException || e is ArgumentException || e is UnityException){
                if(fresh!=null)UnityEngine.Object.Destroy(fresh);
                disabled=true;
                Dispose();
                Debug.LogWarning("Không đọc được ảnh thu nhỏ, dùng mặt bài đầy đủ. "+e.Message);
                return false;
            }
        }

        void Release(int id)
        {
            UnityEngine.Object.Destroy(slots[id].texture);
            slots[id].texture=null;
        }

        // LateUpdate precedes the next repaint. Keep recently painted tiles
        // pinned and release the entire pack when the user leaves the gallery.
        internal bool Trim()
        {
            if(stream==null)return false;
            int frame=Time.frameCount;
            if(frame-lastUse>8){Dispose();return false;}
            if(Count>High){
                resident.Sort((a,b)=>slots[a].last.CompareTo(slots[b].last));
                int n=0;
                while(Count-n>Low && slots[resident[n]].last<frame-2)Release(resident[n++]);
                resident.RemoveRange(0,n);
            }
            return frame-lastUse<=2;
        }

        public void Dispose()
        {
            Application.quitting-=Dispose;
            stream?.Dispose();
            stream=null;
            if(resident!=null)foreach(int id in resident)Release(id);
            resident=null;
            slots=null;
            buffer=null;
        }
    }
}

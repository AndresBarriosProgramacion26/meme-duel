using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // Always resolve the current framing first, including edits made while
        // the gallery is open. Private images never enter the shared pack.
        readonly CardThumbnails thumbnails=new CardThumbnails();

        internal bool TryThumbnail(int id,float pixels,out Texture2D tile,bool prepare=false)
        {
            tile=null;
            if(pixels>224 || pending.Contains(id) || Customized(id) || NeedsRepair(id))return false;
            return thumbnails.TryGet(library,id,out tile,prepare);
        }

        internal bool PrepareFace(int id)
        {
            if(cache.ContainsKey(id) || Customized(id) || NeedsRepair(id))return false;
            try{
                Get(id);
                // Prepared textures must never count as a displayed card.
                touched[id]=Time.frameCount-1;
            }catch(Exception e)when(e is IOException || e is UnauthorizedAccessException || e is UnityException){
                // Optional read. The visible path reports missing artwork when requested.
                touched.Remove(id);
            }
            return true;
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

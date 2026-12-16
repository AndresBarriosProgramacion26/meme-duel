using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using System.IO;

namespace MemeDuel
{
    // These names are the on-the-wire contract of arena/core/src/{bridge,view,catalog}.rs.
    // Indices only apply to one observation. Persistent decks and replay tapes use stable IDs.
#pragma warning disable CS0649
    [Serializable] internal sealed class PrintInfo
    {
        public string id, code, name, family, kind, art, rarity, style, reference;
        public int level, atk, def, limit;
        public bool held;
        public string[] arrows, tags;
    }
    [Serializable] internal sealed class Entry
    {
        public PrintInfo original;
        public string skill, family_name, kind, aim, style, route, theme, role, recipe, title, text;
        public int atk, def, level, speed, scale;
        public bool extra, tuner;
        public string[] labels;
        public string GroupNames => labels!=null&&labels.Length>0?string.Join(" · ",labels):family_name;

        // Keep the same three alternatives, including the neutral exception, as Card::related.
        public string Connection(Entry other)
        {
            if(theme==other.theme)return "Chủ đề " + theme;
            if(original.family!="trung-lap"&&original.family==other.original.family)return "Hệ " + family_name;
            if(original.tags==null||other.original.tags==null)return null;
            for(int i=0;i<original.tags.Length;i++){
                var tag=original.tags[i];
                if(tag!="trung-lap"&&Array.IndexOf(other.original.tags,tag)>=0)
                    return "Nhóm "+(labels!=null&&i<labels.Length?labels[i]:tag);
            }
            return null;
        }
        public string Name => original.name;
        public string Kind => kind=="monster" ? "Quái" : kind=="trap" ? "Bẫy" : "Phép";
    }
    [Serializable] internal sealed class Deck
    {
        public string id, name;
        public string[] main, extra;
        public Deck Copy() => new Deck { id=id, name=name, main=(string[])main.Clone(), extra=(string[])extra.Clone() };
    }
    [Serializable] internal sealed class Plan { public string id, theme, plan, backup; }
    [Serializable] internal sealed class Curated { public Deck deck; public Plan plan; public string face; }
    [Serializable] internal sealed class Library
    {
        public int version;
        public Entry[] cards;
        public int Playable { get; private set; }
        public Deck[] decks;
        public Plan[] plans;
        public Curated[] curated;
        // Only free matches and LAN use the combined list. Story, deck editor and
        // practice still store positions in the original ordered list.
        public int PlayCount=>decks.Length+curated.Length;
        public bool IsCurated(int index)=>index>=decks.Length&&index<PlayCount;
        public Deck PlayDeck(int index)=>IsCurated(index)?curated[index-decks.Length].deck:decks[index];
        public Plan PlayPlan(int index)=>IsCurated(index)?curated[index-decks.Length].plan:plans[index];
        public int PlayIndex(string id)
        {
            for(int i=0;i<PlayCount;i++)if(PlayDeck(i).id==id)return i;
            return -1;
        }
        Dictionary<string,int> ids;
        MemeSource[] evidence;
        public MemeSource Evidence(int index)
        {
            if(evidence==null)evidence=MemeSource.Read(this);
            return evidence[index];
        }
        public void Index()
        {
            ids=new Dictionary<string,int>(StringComparer.Ordinal);
            if(curated==null||curated.Length==0)throw new InvalidOperationException("Thiếu bộ chọn lọc. Hãy kiểm tra bản cài đặt.");
            Playable=0;
            for (int n=0;n<cards.Length;n++) {
                if(!cards[n].original.held)Playable++;
                ids[cards[n].original.id]=n;
                ids[cards[n].original.code]=n;
            }
        }
        public int Id(string id) => !string.IsNullOrEmpty(id) && ids.TryGetValue(id,out var n) ? n : -2;
        public int Preset(string id) => Mathf.Max(0,Array.FindIndex(decks,x=>x.id==id));
        public string Name(int id) => id>=0 && id<cards.Length ? cards[id].Name : id==-1 ? "Lá úp" : "Ô trống";
    }
    [Serializable] internal struct Move
    {
        public string verb;
        public int from, to, side, a, b, via;
        public bool guard, reserve;
        public ulong material;
    }
    [Serializable] internal sealed class Tape
    {
        public int version, first;
        public ulong seed;
        public Deck[] decks;
        public Move[] moves;
    }
    [Serializable] internal sealed class Moment { public string key,label,tip; public string[] hints,codes,shown; public int step,level; public Tape tape; }
    [Serializable] internal sealed class Highlights { public Moment[] clips; }
    [Serializable] internal sealed class Episode
    {
        public string title,away,card,scene,prize,motif,pitch,a,ar,b,br,lose;
        public int seed;
        public string[] intro,win,echo;
    }
    [Serializable] internal sealed class Season { public Episode[] episodes; }
    [Serializable] internal struct Offering { public int id,slot; }
    [Serializable] internal struct Cue
    {
        public string kind,text,entry;
        public Offering[] paid;
        public int side,slot,id,n,dest,target;
    }
    [Serializable] internal struct StatMod { public int id,atk,def; }
    [Serializable] internal struct Fighter
    {
        public int id,atk,def;
        public bool guard,hidden,used,spent,shield,muted,frozen,pierce;
        public StatMod[] mods;
        public int[] overlay;
    }
    [Serializable] internal struct Support { public int id,bound; public bool hidden,exposed; }
    [Serializable] internal sealed class Side
    {
        public int lp,deck,normal,ground;
        public int[] hand,extra,grave,@out,high;
        public bool locked;
        public Fighter[] units;
        public Support[] supports;
    }
    [Serializable] internal struct ChainLink { public int side,id,from,to,target; public string verb; }
    [Serializable] internal struct ResolvedLink { public ChainLink link; public string outcome; public int cause; }
    [Serializable] internal sealed class Board
    {
        public int rev,turn,active,actor,winner;
        public string phase,reason;
        public bool pendulum;
        public Side[] sides;
        public ChainLink[] chain;
        public ResolvedLink[] resolution;
        public Move[] actions;
        public Cue[] cues;
        public bool Over => winner!=-2;
    }
    [Serializable] internal sealed class Packet
    {
        public Board state;
        public int hint;
        public int[] source,via;
    }
    [Serializable] internal class Failure { public string error; }
#pragma warning restore CS0649

    internal static class Engine
    {
        [DllImport("meme_duel_core", CallingConvention=CallingConvention.Cdecl)]
        static extern IntPtr md_request([In] byte[] request);
        [DllImport("meme_duel_core", CallingConvention=CallingConvention.Cdecl)]
        static extern void md_release(IntPtr result);

        static string Send(string request)
        {
            var pointer=md_request(Encoding.UTF8.GetBytes(request+'\0'));
            if(pointer==IntPtr.Zero)throw new InvalidOperationException("Lõi trận đấu không gửi được dữ liệu.");
            string response;
            try { response=Marshal.PtrToStringUTF8(pointer); }
            finally { md_release(pointer); }
            if(response==null)throw new InvalidDataException("Không đọc được phản hồi.");
            if(response.StartsWith("{\"error\"",StringComparison.Ordinal))
                throw new InvalidOperationException(JsonUtility.FromJson<Failure>(response).error);
            return response;
        }
        static Packet Run(string data) => JsonUtility.FromJson<Packet>(Send(data));
        internal static string LibraryJson()=>Send("{\"op\":\"library\"}");
        public static Library Load()
        {
            var db=JsonUtility.FromJson<Library>(LibraryJson());
            db.Index();
            return db;
        }
        public static void Validate(Deck deck) => Send("{\"op\":\"validate\",\"deck\":"+JsonUtility.ToJson(deck)+"}");
        public static Packet Start(Library db, int home, int away, uint seed, int first, Deck custom)
        {
            var payload="{\"op\":\"start\",\"home\":\""+db.PlayDeck(home).id+"\",\"away\":\""+db.PlayDeck(away).id+
                "\",\"seed\":"+seed+",\"first\":"+first;
            if(custom!=null)payload+=",\"custom\":"+JsonUtility.ToJson(custom);
            return Run(payload+"}");
        }
        public static Packet Play(int rev,int index) => Run("{\"op\":\"play\",\"rev\":"+rev+",\"index\":"+index+"}");
        public static Packet Bot(int rev,int level) => Run("{\"op\":\"bot\",\"rev\":"+rev+",\"level\":"+level+"}");
        public static string Save() => Send("{\"op\":\"save\"}");
        public static Packet Resume(Tape tape) => Run("{\"op\":\"resume\",\"tape\":"+JsonUtility.ToJson(tape)+"}");
        public static Packet Review(Tape tape,int step) => Run("{\"op\":\"review\",\"step\":"+step+",\"tape\":"+JsonUtility.ToJson(tape)+"}");
    }

    // Hand and catalogue textures are streamed on demand. Give visible 3D meshes a pin for
    // the current frame and trim on page transitions so studying all 933 never loads an atlas.
    internal sealed partial class Prints
    {
        readonly Library library;
        readonly Dictionary<int,Texture2D> cache=new Dictionary<int,Texture2D>();
        readonly Dictionary<int,int> touched=new Dictionary<int,int>();
        readonly List<int> victims=new List<int>();
        [Serializable] sealed class Pictures
        {
            public string[] pending=Array.Empty<string>(), expanded=Array.Empty<string>(), light=Array.Empty<string>();
        }
        readonly HashSet<int> pending=new HashSet<int>(), expanded=new HashSet<int>(), light=new HashSet<int>();
        public Prints(Library db)
        {
            library=db;
            var art=Resources.Load<TextAsset>("GameArt/illustrations");
            if(art!=null){
                var index=JsonUtility.FromJson<Pictures>(art.text);
                foreach(string code in index.pending??Array.Empty<string>())pending.Add(db.Id(code));
                foreach(string code in index.expanded??Array.Empty<string>())expanded.Add(db.Id(code));
                foreach(string code in index.light??Array.Empty<string>())light.Add(db.Id(code));
            }
            ReadFrames();
        }
        public bool LightBackground(int id)=>light.Contains(id);
        public bool Pending(int id)=>id>=0&&pending.Contains(id)&&!Customized(id);
        public bool Expanded(int id)=>id>=0&&expanded.Contains(id);
        // Keep the reference print separate only when the player actually
        // changed that face. Both versions share the same eviction budget.
        // -1 is the common back. The second range holds bundled originals.
        internal int PrintSlots=>library.cards.Length*2+1;
        public Texture2D Get(int id)=>ReadPrint(id,false);
        public Texture2D Reference(int id)=>ReadPrint(id,Customized(id));
        Texture2D ReadPrint(int id,bool reference)
        {
            if(id<0)id=-1;
            int slot=reference?id+library.cards.Length:id;
            touched[slot]=Time.frameCount;
            if(cache.TryGetValue(slot,out var tex))return tex;
            bool personalize=!reference&&Customized(id);
            var tag=id<0?"back":library.cards[id].original.code;
            var file=Path.Combine(Application.streamingAssetsPath,"Print",tag+".jpg");
            var bytes=File.Exists(file)?File.ReadAllBytes(file):null;
            tex=new Texture2D(4,4,TextureFormat.RGB24,true,false) {
                name=tag,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            try{
                if(bytes==null || !tex.LoadImage(bytes,!personalize))
                    throw new FileNotFoundException("Thiếu mặt bài "+tag+". Hãy chạy scripts/arena/build.ps1.");
            }catch{
                UnityEngine.Object.Destroy(tex);
                throw;
            }
            if(personalize)tex=Personalize(id,tex);
            cache[slot]=tex;
            return tex;
        }
        public void Trim()
        {
            // The grid has its own small textures. Keep fewer full inspector
            // faces while paging, preserving the board's existing budget.
            bool gallery=thumbnails.Trim();
            CompletePreview(gallery);
            if(cache.Count<(gallery?16:82))return;
            victims.Clear();
            foreach(var entry in touched)
                if(entry.Value<Time.frameCount-2)victims.Add(entry.Key);
            victims.Sort((a,b)=>touched[a].CompareTo(touched[b]));
            foreach(int id in victims){
                if(cache.Count<(gallery?9:56))break;
                FreeSubject(id);
                UnityEngine.Object.Destroy(cache[id]);
                cache.Remove(id);
                touched.Remove(id);
            }
        }
    }
}

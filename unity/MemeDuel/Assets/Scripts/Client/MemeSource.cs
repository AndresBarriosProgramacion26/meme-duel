using System;
using System.IO;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // The optional source guide is bundled next to the player. Never follow
    // a URL from a save, a card, a local replacement or a network packet.
#pragma warning disable CS0649
    [Serializable] internal sealed class MemeSource
    {
        public string code,status,art,meme,note,ticket,need,domains,alias;
        public int refs;
        public bool Verified=>status=="confirmed"&&art=="match";
        public string Label=>status=="held"?"Tạm rút":status=="unresolved"?"Chưa nhận diện":
            status=="partial"?"Cần thêm căn cứ":art=="pending"?"Đã nhận diện  /  Chờ ảnh":
            Verified?"Đã đối chiếu meme và ảnh":"Đã nhận diện  /  Cần xem lại ảnh";

        [Serializable] sealed class FileData { public MemeSource[] items; }

        public static MemeSource[] Read(Library db)
        {
            var asset=Resources.Load<TextAsset>("GameArt/memes");
            if(!asset)throw new InvalidDataException("Thiếu chỉ mục đối chiếu meme.");
            var data=JsonUtility.FromJson<FileData>(asset.text);
            Resources.UnloadAsset(asset);
            var result=new MemeSource[db.cards.Length];
            foreach(var line in data.items){
                int id=db.Id(line.code);
                if(id<0||db.cards[id].original.code!=line.code||result[id]!=null)
                    throw new InvalidDataException("Sai mã meme "+line.code);
                result[id]=line;
            }
            if(Array.IndexOf(result,null)>=0)throw new InvalidDataException("Chỉ mục đối chiếu chưa đủ lá.");
            return result;
        }

        static string LocalGuide=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","Doi-chieu-meme.html"));
        internal string Page=>new Uri(LocalGuide).AbsoluteUri+"#"+Uri.EscapeDataString(code);
        static readonly string[] fragments={"X1","X2","X3","X4","X5","X6"};
        internal bool SealPiece=>Array.IndexOf(fragments,code)>=0;
        internal static int FragmentId(Library db,int index)=>db.Id(fragments[index]);
        static bool? hasGuide;

        // Only the six printed designs are linked. This is a public reference
        // strip and cannot reveal whether an opponent owns a piece.
        public int Draw(float x,float y,float w,float h,Library db,Prints prints,int id)
        {
            bool personal=prints.PrivateArt(id);
            var tint=Verified&&!personal?Mint:Sun;
            var state=string.IsNullOrEmpty(ticket)?Label:Label+"    ·    "+ticket;
            Text(R(x,y,w,38),personal?"Đang xem bản đi kèm  /  Trong trận dùng ảnh riêng":state,17,tint,Face.Bold,TextAnchor.MiddleLeft,false,13);
            bool renamed=!string.IsNullOrEmpty(alias);
            Text(R(x,y+42,w,renamed?41:79),string.IsNullOrWhiteSpace(meme)?code:meme,29,Ivory,Face.Smash,TextAnchor.MiddleLeft,true,16);
            if(renamed)Text(R(x,y+85,w,35),"Tên cũ · "+alias,17,Pale,Face.Bold,TextAnchor.MiddleLeft,false,12);
            bool task=!string.IsNullOrEmpty(need);
            float edge=y+h-98;
            float area=edge-(y+132);
            bool combined=SealPiece;
            float split=task||combined?area*.50f:area;
            Para(R(x,y+131,w,split-3),note,20,Ivory,Face.Plain,14);
            if(task){
                float top=y+131+split;
                Border(R(x,top,w,area-split),Night,Thin,10);
                Para(R(x+13,top+9,w-26,area-split-18),need,17,Pale,Face.Plain,13);
            }
            else if(combined){
                float top=edge-164;
                Text(R(x,top,w,30),"SÁU MẢNH PHONG ẤN    /    BẢN ĐI KÈM",15,Mint,Face.Bold);
                for(int i=0;i<fragments.Length;i++){
                    var key=fragments[i];
                    float width=(w-5*9)/6;
                    var box=R(x+(width+9)*i,top+35,width,width+27);
                    bool chosen=key==code;
                    Border(box,chosen?Mint:Card,Hot(box)?Sun:chosen?Mint:Thin,6,2);
                    prints.ReferenceArt(R(box.x+3,box.y+3,width-6,width-6),db.Id(key));
                    Mid(R(box.x,box.y+width,width,26),key,14,chosen?Ink:Ivory);
                    if(!chosen&&Hit(box,"Mảnh "+key))return db.Id(key);
                }
            }
            Text(R(x,edge+7,w,32),personal?"Ảnh riêng của bạn chưa được đối chiếu.":
                refs+" nguồn    /    "+(string.IsNullOrEmpty(domains)?code:domains),15,Pale,Face.Bold,TextAnchor.MiddleLeft,false,13);
            if(!hasGuide.HasValue)hasGuide=File.Exists(LocalGuide);
            if(Button(R(x,edge+47,w,45),"Mở sổ đối chiếu trong trình duyệt",null,hasGuide.Value,16,true))
                Application.OpenURL(Page);
            return id;
        }
    }
#pragma warning restore CS0649
}

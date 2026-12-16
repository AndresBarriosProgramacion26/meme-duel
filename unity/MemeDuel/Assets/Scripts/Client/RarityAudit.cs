using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // The same print under four different dies, for comparisons only.
        internal void ProofWindow(Rect window,int id,int tier,bool raised,Vector2 optical)
        {
            if(Event.current.type!=EventType.Repaint)return;
            float unit=window.width/Edge;
            var full=new Rect(-OffsetX*unit,-(FaceH-OffsetY-Edge)*unit,FaceW*unit,FaceH*unit);
            GUI.BeginGroup(window);
            try{
                Picture(full,Get(id));
                if(tier>0){
                    foilPhases[3]=-1;
                    Picture(full,Surface(tier,id,true,optical,raised));
                }
            }finally{GUI.EndGroup();}
        }
        public void CompareStock(Rect r,int id,int tier)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Picture(r,Get(id),null,r.width*.052f);
            if(tier>1)Picture(r,Trim(tier-1));
            if(tier>0)Picture(r,Surface(tier,id,true,Vector2.zero));
        }
    }
    // Explicit QA view only. Keep labels outside the cards and use the actual
    // production print shader. This mode never starts a duel or writes a save.
    internal sealed partial class DuelClient
    {
        static readonly string[] printGrades={"N","R","SR","UR"};
        static readonly string[] gradeNames={"Normal","Rare","Super Rare","Ultra Rare"};
        static readonly string[] printSamples={"CE1-MM4","MM-05","MM-01","MM-E1"};
        static readonly string[] treatments={"Giấy lì","Tên bạc • Gờ ngọc trai","Tranh khắc nhũ lam","Cầu vồng • Kim tuyến"};
        static readonly int[] gradeColors={0xb5c1de,0x62e9bb,0x94d9ff,0xffdb52};
        int[] printIndex,printTotals;
        int printView=-1;
        bool matchingPrint;
        void RaritySamples()
        {
            matchingPrint=false;
            printView=-1;
            printIndex=new int[4];printTotals=new int[4];
            for(int i=0;i<4;i++){
                int id=db.Id(printSamples[i]);
                printIndex[i]=id;
                Verify(id>=0&&db.cards[id].original.rarity==printGrades[i]&&!db.cards[id].original.held,"sample "+printGrades[i]);
                Verify(prints.Finish(id)==Mathf.Max(0,i-1),"finish "+printGrades[i]);
            }
            foreach(var entry in db.cards){
                if(entry.original.held)continue;
                int i=Array.IndexOf(printGrades,entry.original.rarity);
                Verify(i>=0,"unknown rarity "+entry.original.code);
                printTotals[i]++;
            }
        }
        IEnumerator RarityTest()
        {
            RaritySamples();
            yield return Frames(4);
            Snap("rarities");
            matchingPrint=true;
            yield return Frames(4);
            Snap("same-art");
            printView=-2;yield return Frames(2);Snap("relief-SR");
            printView=-3;yield return Frames(2);Snap("relief-UR");
            printView=-1;
            matchingPrint=false;
            for(int i=0;i<4;i++){
                printView=i;
                yield return Frames(2);
                Snap(printGrades[i]+"-"+printSamples[i]);
                var b=SampleSize();
                var texture=new Texture2D((int)b.width,(int)b.height,TextureFormat.RGBA32,false);
                try{
                    texture.ReadPixels(new Rect((Screen.width-b.width)*.5f,(Screen.height-b.height)*.5f,b.width,b.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(audit,printGrades[i]+".png"),texture.EncodeToPNG());
                }finally{Destroy(texture);}
            }
        }
        static Rect SampleSize()
        {
            float h=Mathf.Min(1062,Screen.height-2);
            int w=Mathf.RoundToInt(h*330/1062)*2;
            return new Rect((1600-w/Scale)*.5f,(900-h/Scale)*.5f,w,h);
        }
        void ProofRelief(int level)
        {
            int id=printIndex[level];
            Picture(R(55,50,250,42),Tile("meme-duel"));
            Box(R(338,37,2,64),C(0x334268));
            Text(R(372,30,760,77),"ÁNH SÁNG TRÊN TRANH",47,Ivory,Face.Smash);
            Text(R(1066,35,473,41),db.Name(id),28,Sun,Face.Smash,TextAnchor.MiddleRight);
            Text(R(1066,76,473,26),printGrades[level]+"    /    "+printSamples[level],17,Pale,Face.Bold,TextAnchor.MiddleRight);
            var v=new Vector2(.27f*Mathf.Sin(.93f*uiTime),.23f*Mathf.Cos(.77f*uiTime));
            for(int i=0;i<3;i++){
                float x=47+505*i;
                Color accent=i==2?Sun:i==1?Mint:Pale;
                Box(R(x,161,492,635),C(0x111c3a),20);
                Box(R(x+22,161,84,4),accent,2);
                Text(R(x+20,178,455,53),i==0?"Ảnh gốc":i==1?"Chỉ phủ nền":"Nền và nhân vật",30,accent,Face.Smash);
                prints.ProofWindow(R(x+18,245,460,460),id,i==0?0:level,i==2,v);
                Text(R(x+18,719,456,59),i==0?"Bản in trong kho":i==1?"Ánh nền dừng ở đường cắt":"Bắt sáng trên thân và bóng đổ sát mép",18,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,15);
            }
            Racing(54,853,14,Mint);
            Text(R(110,835,1404,40),"So trên cùng một ảnh, cùng góc sáng. Chữ và chỉ số nằm ngoài vùng phủ nhũ.",18,Pale);
        }
        void RarityProof()
        {
            Box(R(0,0,1600,900),C(0x080e23));
            if(printView<-1){ProofRelief(-printView);return;}
            if(printView>=0){
                var r=SampleSize();r.width/=Scale;r.height/=Scale;
                prints.DrawFace(r,printIndex[printView],0);
                return;
            }
            for(int i=0;i<4;i++){
                float x=48+380*i;
                Color accent=C(gradeColors[i]);
                Box(R(x,142,364,691),C(0x111c3a),18);
                Box(R(x+22,142,75,4),accent,2);
                Text(R(x+21,152,86,68),printGrades[i],47,accent,Face.Smash);
                Text(R(x+109,159,231,29),gradeNames[i],21,Ivory,Face.Bold,TextAnchor.MiddleRight);
                Text(R(x+107,188,233,26),printTotals[i]+" lá",16,Pale,Face.Bold,TextAnchor.MiddleRight);
                var face=R(x+17,225,330,531);
                Box(R(face.x,face.y+8,face.width,face.height),C(0x040719,.77f),15);
                if(matchingPrint)prints.CompareStock(face,printIndex[3],i);
                else prints.DrawFace(face,printIndex[i],face.width*.052f);
                Mid(R(x+8,771,348,42),treatments[i],19,accent);
            }
            Picture(R(55,49,250,42),Tile("meme-duel"));
            Box(R(338,37,2,64),C(0x334268));
            Text(R(375,29,820,77),matchingPrint?"BỐN CHẤT LIỆU":"ĐỘ HIẾM THẺ BÀI",51,Ivory,Face.Smash);
            Text(R(1112,30,438,43),matchingPrint?"HOÀNG THƯỢNG":"MÈO MEME",25,Mint,Face.Smash,TextAnchor.MiddleRight);
            Text(R(1112,73,438,26),matchingPrint?"So trên cùng một hình   /   Lá thật thuộc UR":"4 mẫu cùng hệ   /   Bản Windows",16,Pale,Face.Bold,TextAnchor.MiddleRight);
            int total=0;foreach(var n in printTotals)total+=n;
            Racing(54,866,14,Mint);
            Text(R(110,847,1109,41),"Phóng to trong Kho bài. Giữ và kéo để nghiêng lá, thả tay để đưa lá về giữa.",17,Pale);
            Text(R(1200,848,350,41),total+" lá đang chơi",17,Ivory,Face.Bold,TextAnchor.MiddleRight);
        }
    }
}

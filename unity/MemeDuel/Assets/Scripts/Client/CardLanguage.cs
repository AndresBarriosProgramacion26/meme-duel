using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // Use the print's native coordinates. The JPEG, edited square,
        // monster name, foil, ATK/DEF and Link arrows stay untouched.
        static string TypeLabel(Entry e)
        {
            switch(e.style){
                case "normal":return e.kind=="monster"?"Quái thường":e.kind=="trap"?"Bẫy thường":"Phép thường";
                case "quickplay":return "Phép nhanh";
                case "continuous":return e.kind=="trap"?"Bẫy liên tục":"Phép liên tục";
                case "field":return "Phép sân";
                case "equip":return "Phép trang bị";
                case "counter":return "Bẫy phản công";
                case "fusion":return "Quái dung hợp";
                case "synchro":return "Quái đồng bộ";
                case "link":return "Quái Link";
                case "xyz":return "Quái Xyz";
                case "ritual":return e.kind=="monster"?"Quái nghi lễ":"Phép nghi lễ";
                default:return "Quái hiệu ứng";
            }
        }
        static int BandColor(Entry e)
        {
            if(e.kind=="spell")return 0x63f4c5;
            if(e.kind=="trap")return 0xff71aa;
            switch(e.style){
                case "synchro":return 0xc5f8ff;
                case "link":return 0x67caff;
                case "xyz":return 0xe5ec58;
                case "ritual":return 0x77aaff;
                case "fusion":return 0xbfadff;
                default:return 0xffdc45;
            }
        }
        public void DrawCardLanguage(Rect bounds,int id,float opacity=1f)
        {
            if(DuelLanguage.Native||id<0||id>=library.cards.Length||bounds.width<90||opacity<.95f||
               Event.current.type!=EventType.Repaint)return;
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(bounds.position,Quaternion.identity,new Vector3(bounds.width/FaceW,bounds.height/FaceH,1));
            try{
                Entry e=library.cards[id];
                var ink=C(0x080d26,opacity);
                var band=C(BandColor(e),opacity);
                if(e.style=="xyz"){
                    Box(R(556,31,62,36),band);
                    Text(R(557,32,61,34),DuelLanguage.Exact("Hạng").ToUpperInvariant(),15,ink,Face.Bold,TextAnchor.MiddleCenter,false,9,true);
                }
                if(Pending(id)&&!e.original.held){
                    Box(R(128,476,404,61),C(0x101b39,opacity),8);
                    Text(R(143,476,374,61),"Chờ ảnh gốc",28,Alpha(Ivory,opacity),Face.Bold,TextAnchor.MiddleCenter,false,18);
                }
                Box(R(30,726,600,49),band);
                string title=DuelLanguage.Exact(e.title);
                string type=DuelLanguage.Exact(TypeLabel(e));
                if(e.tuner)type+=" • "+DuelLanguage.Exact("Tuner");
                if(e.scale>0)type+=" • "+DuelLanguage.Exact("Thang")+" "+e.scale;
                int left=e.tuner||e.scale>0?239:291;
                Text(R(46,725,left-7,50),title,25,ink,Face.Smash,TextAnchor.MiddleLeft,false,14,true);
                Text(R(47+left,725,568-left,50),type.ToUpperInvariant(),18,ink,Face.Bold,TextAnchor.MiddleRight,false,11,true);
                Box(R(30,781,600,186),C(0xfff9eb,opacity));
                bool recipe=!string.IsNullOrWhiteSpace(e.recipe);
                Text(R(50,793,560,recipe?106:161),DuelLanguage.Exact(e.text),25,ink,Face.Plain,TextAnchor.UpperLeft,true,12,true);
                if(recipe)Text(R(50,903,560,57),DuelLanguage.Exact(e.recipe),17,ink,Face.Bold,TextAnchor.UpperLeft,true,11,true);
                if(e.kind!="monster"){
                    Box(R(390,981,229,51),ink);
                    Text(R(391,980,225,51),DuelLanguage.Exact("Tốc độ").ToUpperInvariant()+" "+e.speed,
                         20,Alpha(Ivory,opacity),Face.Bold,TextAnchor.MiddleRight,false,13,true);
                }
            }finally{GUI.matrix=old;}
        }
    }
}

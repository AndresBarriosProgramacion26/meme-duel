using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int logFocus=-1,materialPage;
        int chainFocus=-1,chainHistoryPage;
        void OpenLog()
        {
            logFocus=-1;logPage=0;
            chainFocus=-1;chainHistoryPage=0;
            Pop(Overlay.Log);
        }
        void LogPanel()
        {
            if(chainFocus>=0)
            {
                if(chainFocus<history.Count&&history[chainFocus].side==ChainEvent&&history[chainFocus].resolution?.Length>0)
                {
                    var item=history[chainFocus];
                    ChainHistoryPanel(item.resolution,item.label,item.turn);
                    return;
                }
                chainFocus=-1;chainHistoryPage=0;
            }
            if(logFocus>=0&&logFocus<history.Count){LogMaterials();return;}
            Sheet(R(229,65,1142,770),"NHẬT KÝ TRẬN ĐẤU");
            if(overlay!=Overlay.Log)return;
            const int rows=8;
            int pages=Math.Max(1,(history.Count+rows-1)/rows);
            logPage=Scroll(R(262,166,1076,566),logPage,pages);
            for(int n=0;n<rows;n++){
                int k=history.Count-1-logPage*rows-n;
                if(k<0)break;
                var entry=history[k];
                float y=170+n*70;
                var r=R(262,y,1076,64);
                bool chain=entry.side==ChainEvent;
                bool hasChain=chain&&entry.resolution?.Length>0;
                bool hasMaterials=!chain&&entry.paid?.Length>0;
                bool inspectable=!chain&&entry.id>=0;
                var tone=chain?Sky:entry.side<0?Sun:Team(entry.side);
                Box(r,(inspectable||hasChain)&&Hot(r)?C(0x203760):n%2==0?Card:Night,8);
                Box(R(r.x,y+6,4,52),tone,2);
                Text(R(280,y+3,155,29),chain?"Chuỗi":entry.side==LinkEvent?"LAN":entry.side==TieEvent?"Hòa":entry.side==0?"Bạn":"Đối thủ",17,tone,Face.Bold,TextAnchor.MiddleLeft,false,12);
                if(entry.turn>0)Text(R(280,y+32,155,27),"Lượt "+entry.turn,15,Pale,Face.Plain,TextAnchor.MiddleLeft,false,12);
                if(hasChain){
                    // The public opening card distinguishes chains resolved on the same turn.
                    int root=entry.resolution[0].link.id;
                    bool visible=(uint)root<(uint)db.cards.Length;
                    prints.DrawFace(R(440,y+5,34,54),visible?root:-1,3);
                    Text(R(491,y+1,600,26),entry.label,16,Pale,Face.Plain,TextAnchor.MiddleLeft,false,12);
                    Text(R(491,y+27,600,35),visible?db.Name(root):"Lá úp",18,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,12,visible);
                    if(Button(R(1103,y+9,220,44),"Xem chuỗi",null,true,16)||Hit(r,"resolved-log/"+k)){
                        chainFocus=k;chainHistoryPage=0;return;
                    }
                    continue;
                }
                if(inspectable)prints.DrawFace(R(440,y+5,34,54),entry.id,3);
                float x=inspectable?491:440;
                Text(R(x,y+1,(hasMaterials?1097:1311)-x,62),entry.label,18,Ivory,Face.Plain,TextAnchor.MiddleLeft,true,13);
                if(hasMaterials&&Button(R(1103,y+9,220,44),"Xem nguyên liệu",null,true,16)){
                    logFocus=k;materialPage=0;return;
                }
                if(inspectable&&Hit(r,"log-card/"+k)){Inspect(entry.id);return;}
            }
            if(pages>1)logPage=G.Page(R(268,755,264,45),logPage,pages);
            if(Button(R(1055,753,279,48),"Quay lại",Mint))ClosePopup();
        }
        void LogMaterials()
        {
            var entry=history[logFocus];
            var costs=entry.paid;
            Sheet(R(227,92,1146,716),"Nguyên liệu đã dùng");
            if(overlay!=Overlay.Log||logFocus<0)return;
            var tone=OwnerInk(entry.side);
            var r=R(277,209,226,362);
            prints.DrawFace(r,entry.id,11);
            if(Hit(r,"log-summon")){Inspect(entry.id);return;}
            Mid(R(266,584,247,35),entry.side==0?"Bạn":"Đối thủ",17,tone,Face.Bold,13);
            Text(R(249,624,281,72),db.Name(entry.id),19,Ivory,Face.Bold,TextAnchor.UpperCenter,true,14);
            Box(R(545,207,1,490),Thin);
            int pages=Math.Max(1,(costs.Length+5)/6);
            materialPage=Scroll(R(566,205,768,496),materialPage,pages);
            for(int n=0;n<6;n++){
                int k=materialPage*6+n;
                if(k>=costs.Length)break;
                var cost=costs[k];
                if((uint)cost.id>=db.cards.Length)continue;
                var row=R(568,210+n*81,760,75);
                Box(row,Hot(row)?Card:Night,8);
                prints.DrawFace(R(row.x+12,row.y+5,40,64),cost.id,4);
                Text(R(row.x+69,row.y+4,405,67),db.Name(cost.id),18,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
                Text(R(row.x+479,row.y+4,237,67),cost.slot>=0?UnitLabel(cost.slot):"Từ tay",17,tone,Face.Bold,TextAnchor.MiddleRight,true,12);
                Chevron(new Vector2(row.xMax-20,row.center.y),1,Pale,6);
                if(Hit(row,"log-material/"+k)){Inspect(cost.id);return;}
            }
            if(pages>1)materialPage=G.Page(R(570,724,230,47),materialPage,pages);
            if(Button(R(1005,722,319,49),"Trở lại nhật ký",Mint,true,17))logFocus=-1;
        }
    }
}

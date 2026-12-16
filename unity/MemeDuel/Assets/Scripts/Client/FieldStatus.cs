using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // This panel describes the current public field. It has no access to
        // the draw order, unplayed hand, hidden monsters or predicted moves.
        readonly List<int> statusUnits=new List<int>(7);
        readonly List<(int id,string name,string detail,Color tone)> activeRules=
            new List<(int,string,string,Color)>(12);
        Board statusSnapshot;
        int statusSeat,statusIndex,statusPage,statusLanguage;
        static bool PublicUnit(Fighter unit)=>!unit.hidden&&unit.id>=0;
        void OpenStatus()
        {
            int seat=selectedZone==Zone.Unit&&(uint)selectedSide<2?selectedSide:0;
            if(!Array.Exists(Board.sides[seat].units,PublicUnit)&&Array.Exists(Board.sides[1-seat].units,PublicUnit))seat=1-seat;
            RebuildStatus(seat,selectedZone==Zone.Unit&&selectedSide==seat?selectedIndex:-1);
            Pop(Overlay.Status);
        }
        void RebuildStatus(int side,int prefer=-1)
        {
            statusSnapshot=Board;statusSeat=side;statusLanguage=DuelLanguage.Current;
            var units=Board.sides[side].units;
            int best=-1,score=-1;
            statusUnits.Clear();
            for(int j=0;j<units.Length;j++){
                var u=units[j];
                if(!PublicUnit(u))continue;
                statusUnits.Add(j);
                int points=j==prefer?10:u.mods?.Length>0?4:u.muted||u.frozen||u.shield||u.spent?3:u.used?2:1;
                if(points>score){score=points;best=j;}
            }
            FocusStatus(best);
        }
        static string SignedStat(int delta)=>delta>0?"+"+delta:delta.ToString();
        void FocusStatus(int location)
        {
            statusIndex=location;statusPage=0;activeRules.Clear();
            if(location<0)return;
            var u=Board.sides[statusSeat].units[location];
            if(!PublicUnit(u))return;
            var card=db.cards[u.id];
            void State(string name,string detail,Color tone)=>activeRules.Add((-1,name,detail,tone));
            if(u.muted)State("Hiệu ứng bị vô hiệu","KHÓA",Rose);
            if(u.frozen)State("Không thể tấn công","GIỮ",Rose);
            if(u.pierce)State("Đánh quái thủ vẫn gây sát thương chênh lệch.","Xuyên thủ",Mint);
            if(u.shield)State("Chặn lần bị phá kế tiếp, vẫn nhận sát thương.","KHIÊN",Sky);
            if(!u.muted&&card.skill=="Guard")State("Chỉ được tấn công quái bảo vệ.","",Sun);
            if(u.spent)State("Đã dùng hiệu ứng","Xyz",Sun);
            if(u.used&&Board.active==statusSeat)State("Đã hết lần tấn công","ĐÃ ĐÁNH",Sun);
            if(u.mods!=null)foreach(var mod in u.mods){
                // All attribution and math come from Rust. Never infer a buff
                // by comparing the names or tags on two different prints.
                if(mod.atk==0&&mod.def==0)continue;
                var source=(uint)mod.id<db.cards.Length?mod.id:-1;
                string delta=mod.atk!=0?"ATK "+SignedStat(mod.atk):"";
                if(mod.def!=0)delta+=(delta.Length>0?"    ":"")+"DEF "+SignedStat(mod.def);
                activeRules.Add((source,source<0?"Thay đổi tích lũy":db.Name(source),delta,
                    mod.atk<0||mod.def<0?Rose:Mint));
            }
            if(u.overlay!=null)foreach(int material in u.overlay)
                if((uint)material<db.cards.Length)activeRules.Add((material,db.Name(material),"Dưới lá Xyz",Sky));
        }
        static string StatText(int atk,int def,bool link)=>"ATK "+atk+(link?"":"     DEF "+def);
        void FieldStatus()
        {
            if(Board!=statusSnapshot||statusLanguage!=DuelLanguage.Current)RebuildStatus(statusSeat);
            var frame=R(136,54,1328,792);
            Sheet(frame,"Trạng thái sân",titleWidth:604);
            if(overlay!=Overlay.Status)return;
            if(Tab(R(861,75,241,47),"BẠN",statusSeat==0))RebuildStatus(0);
            if(Tab(R(1114,75,237,47),"ĐỐI THỦ",statusSeat==1))RebuildStatus(1);
            var side=Board.sides[statusSeat];
            var tone=OwnerInk(statusSeat);
            Box(R(170,158,1260,56),C(0x101e3d),9);
            string context=DuelLanguage.Exact(OwnerLabel(Board.active))+"    /    "+Board.turn+"    ·    "+DuelLanguage.Display(Phase(Board.phase));
            Text(R(189,160,448,50),context,18,OwnerInk(Board.active),Face.Bold,TextAnchor.MiddleLeft,true,13,true);
            if(Board.active==statusSeat){
                string cap=side.normal>0?"Còn "+side.normal+" lần gọi thường":"Không còn lượt gọi thường";
                Text(R(655,160,419,50),cap,16,side.normal>0?Mint:Pale,Face.Bold,TextAnchor.MiddleRight,true,12);
            }
            if(side.locked)Text(R(1090,159,321,51),"Bẫy đang bị khóa",17,Rose,Face.Bold,TextAnchor.MiddleRight,true,13);
            else Right(R(1090,159,321,51),side.lp+" LP",21,tone,Face.Bold,14);
            if(statusUnits.Count==0){
                Mid(R(230,409,1140,65),"Chưa có quái ngửa ở phía này.",26,Pale,Face.Bold,16);
            }else{
                for(int n=0;n<statusUnits.Count;n++){
                    int slot=statusUnits[n],id=side.units[slot].id;
                    var r=R(170,232+n*75,403,68);
                    bool chosen=slot==statusIndex;
                    Border(r,chosen?C(0x183259):Hot(r)?Card:Night,chosen?tone:Hot(r)?Ivory:Thin,8,chosen?2:1);
                    prints.DrawFace(R(r.x+10,r.y+7,34,54),id,4);
                    Text(R(r.x+56,r.y+3,301,25),UnitLabel(slot),15,tone,Face.Bold,TextAnchor.MiddleLeft,false,12);
                    Text(R(r.x+56,r.y+26,305,39),db.Name(id),18,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
                    Chevron(new Vector2(r.xMax-19,r.center.y),1,chosen?tone:Pale,6);
                    if(Hit(r,"status/"+slot))FocusStatus(slot);
                }
                StatusCard(side.units[statusIndex]);
                if(overlay!=Overlay.Status)return;
            }
            Text(R(174,770,892,51),"Hiệu ứng và giới hạn đang tác động lên các lá ngửa.",16,Pale,Face.Plain,TextAnchor.MiddleLeft,true,12);
            if(Button(R(1138,770,292,49),"Về bàn đấu",Mint,true,17))ClosePopup();
        }
        void StatusCard(Fighter u)
        {
            var card=db.cards[u.id];bool link=card.style=="link";
            var tone=OwnerInk(statusSeat);
            Border(R(594,232,836,518),C(0x0d1c38),Thin,11);
            var icon=R(615,250,114,182);
            prints.DrawFace(icon,u.id,6);
            Text(R(755,246,423,58),db.Name(u.id),24,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,15);
            if(Button(R(1191,251,216,46),"Đọc toàn bộ",null,true,16)||Hit(icon,"Xem lá")){Inspect(u.id);return;}
            Box(R(755,308,652,1),Thin);
            Text(R(755,315,214,51),"Gốc",17,Pale,Face.Bold,TextAnchor.MiddleLeft,false,13);
            Text(R(973,315,434,51),StatText(card.atk,card.def,link),20,Pale,Face.Bold);
            Text(R(755,370,214,52),"Hiện tại",17,tone,Face.Bold,TextAnchor.MiddleLeft,false,13);
            Text(R(973,370,434,52),StatText(u.atk,u.def,link),22,Ivory,Face.Bold);
            Box(R(615,449,792,1),Thin);
            Text(R(617,456,577,45),"Giới hạn và hiệu ứng",17,tone,Face.Bold,TextAnchor.MiddleLeft,false,13);
            int pages=Math.Max(1,(activeRules.Count+3)/4);
            if(pages>1){
                statusPage=Scroll(R(614,452,793,283),statusPage,pages);
                statusPage=G.Page(R(1222,456,185,40),statusPage,pages);
            }
            if(activeRules.Count==0)Mid(R(614,548,793,84),"Chưa ghi nhận thay đổi chỉ số hay trạng thái.",19,Pale,Face.Plain,14);
            for(int n=0;n<4;n++){
                int index=statusPage*4+n;
                if(index>=activeRules.Count)break;
                var item=activeRules[index];
                var r=R(615,503+n*58,792,53);
                Box(r,item.id>=0&&Hot(r)?Card:Night,7);
                if(item.id>=0){
                    prints.DrawFace(R(r.x+8,r.y+4,28,45),item.id,3);
                    Chevron(new Vector2(r.xMax-17,r.center.y),1,Pale,5);
                    if(Hit(r,"status-source/"+index)){Inspect(item.id);return;}
                }else Diamond(r.x+20,r.center.y,7,item.tone);
                Text(R(r.x+47,r.y+1,456,51),item.name,17,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
                Text(R(r.x+507,r.y+1,250,51),item.detail,17,item.tone,Face.Bold,TextAnchor.MiddleRight,true,12);
            }
        }
    }
}

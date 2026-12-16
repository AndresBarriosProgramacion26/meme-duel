using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Use only the public links recorded at resolution. A card occupying
        // the same slot now may be different, or still face down.
        static bool HasChainCause(ResolvedLink item,int number,int count)=>
            (item.outcome=="negated"||item.outcome=="lost")&&
            item.cause>0&&item.cause<=count&&item.cause!=number;

        void ChainHistoryPanel(ResolvedLink[] links,string title,int turn)
        {
            const int perPage=5;
            int count=links.Length;
            bool causes=false;
            for(int i=0;i<count;i++)
                if(HasChainCause(links[i],i+1,count)){causes=true;break;}

            float width=causes?1408:1146,rowsHeight=Math.Min(count,perPage)*104;
            float height=254+rowsHeight;
            var panel=R((1600-width)/2,(900-height)/2,width,height);
            Sheet(panel,title,titleWidth:width*.46f);
            if(overlay!=Overlay.Log||chainFocus<0)return;
            if(count>1)Text(R(panel.center.x+56,panel.y+15,width/2-153,63),
                "Mắt xích cuối được xử lý trước",17,Pale,Face.Plain,TextAnchor.MiddleRight,true,13);

            float left=panel.x+31,top=panel.y+145;
            float reasonWidth=causes?526:0,resultWidth=causes?268:338;
            float cardWidth=width-62-reasonWidth-resultWidth;
            float resultX=left+cardWidth,reasonX=resultX+resultWidth;
            Text(R(left+12,top-52,cardWidth-211,46),"Mắt xích",17,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);
            if(turn>0)Right(R(resultX-189,top-52,169,46),"Lượt "+turn,16,Pale,Face.Bold,12);
            Mid(R(resultX,top-52,resultWidth,46),"Kết quả",17,Ivory,Face.Bold,13);
            if(causes)Text(R(reasonX+58,top-52,reasonWidth-76,46),"Nguyên nhân",17,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);

            int pages=(count+perPage-1)/perPage;
            chainHistoryPage=Scroll(R(left,top,width-62,rowsHeight),Mathf.Clamp(chainHistoryPage,0,pages-1),pages);
            for(int row=0;row<perPage;row++)
            {
                // Resolution runs last to first, but the original link number
                // remains the same on every page and in cross-references.
                int number=count-chainHistoryPage*perPage-row;
                if(number<=0)break;
                var item=links[number-1];
                float y=top+row*104;
                var line=R(left,y,width-62,96);
                Box(line,row%2==0?Card:Night,10);
                if(HistoryCard(R(left,y,cardWidth,96),item.link,number,"resolved/"+number))return;
                var tint=HistoryResult(R(resultX+5,y+17,resultWidth-10,62),item.outcome);
                if(!causes)continue;
                if(!HasChainCause(item,number,count))
                {
                    // The engine gave no source. Don't guess from the last card played.
                    Box(R(reasonX+reasonWidth/2-10,y+47,20,2),Thin);
                    continue;
                }
                Line(reasonX+12,y+48,reasonX+39,y+48,tint,3);
                Chevron(new Vector2(reasonX+15,y+48),-1,tint,8);
                var source=links[item.cause-1].link;
                if(HistoryCard(R(reasonX+46,y,reasonWidth-46,96),source,item.cause,"resolved-source/"+number))return;
            }

            float bottom=panel.yMax-80;
            if(pages>1)chainHistoryPage=G.Page(R(left,bottom,207,46),chainHistoryPage,pages);
            float hint=left+(pages>1?227:5);
            Text(R(hint,bottom,panel.xMax-370-hint,48),"Bấm lá để đọc chi tiết",16,Pale,Face.Plain,TextAnchor.MiddleLeft,true,12);
            if(Button(R(panel.xMax-345,bottom,314,48),"Trở lại nhật ký",Mint,true,17))
            {
                chainFocus=-1;
                chainHistoryPage=0;
            }
        }

        bool HistoryCard(Rect area,ChainLink link,int number,string control)
        {
            bool visible=(uint)link.id<(uint)db.cards.Length;
            Color accent=OwnerInk(link.side);
            if(visible&&Hot(area))Box(Inset(area,2),C(0x203760),8);
            var badge=R(area.x+12,area.y+27,48,42);
            Border(badge,Ink,accent,8);
            Mid(badge,"#"+number,18,accent,Face.Bold,13);
            prints.DrawFace(R(area.x+74,area.y+8,50,80),visible?link.id:-1,4);
            Text(R(area.x+139,area.y+7,area.width-173,25),link.side==0?"Bạn":"Đối thủ",
                15,accent,Face.Bold,TextAnchor.MiddleLeft,false,12);
            Text(R(area.x+139,area.y+31,area.width-173,58),visible?db.Name(link.id):"Lá úp",
                18,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,12,visible);
            if(!visible)return false;
            Chevron(new Vector2(area.xMax-18,area.center.y),1,Pale,6);
            if(!Hit(area,control))return false;
            Inspect(link.id);
            return true;
        }

        static Color HistoryResult(Rect area,string outcome)
        {
            string label;
            Color tint;
            switch(outcome)
            {
                case "applied":label="Đã áp dụng";tint=Mint;break;
                case "negated":label="Bị chặn";tint=Rose;break;
                case "lost":label="Mất mục tiêu";tint=Sun;break;
                case "ended":label="Ván đấu đã kết thúc";tint=Pale;break;
                default:label="—";tint=Pale;break;
            }
            Border(area,Ink,Alpha(tint,.65f),10);
            Text(Inset(area,6),label,18,tint,Face.Bold,TextAnchor.MiddleCenter,true,13);
            return tint;
        }
    }
}

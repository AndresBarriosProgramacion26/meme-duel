using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int returningId=-1,returningSlot=-1;
        Board returningBoard;
        Rect returnFrom,returnToCard;
        float returnStart;
        const float ReturnSeconds=.21f;
        readonly HashSet<Rect> paintedDrops=new HashSet<Rect>();

        bool Returning=>returningId>=0&&returningBoard==Board&&uiTime-returnStart<ReturnSeconds&&overlay==Overlay.None;
        bool HiddenByDrag(int handIndex)=>
            Carrying&&carry.zone==Zone.Hand&&carry.index==handIndex||Returning&&returningSlot==handIndex;
        static Rect FlyingCard(Vector2 point)
        {
            const float w=106;
            float h=w*Prints.FaceH/Prints.FaceW;
            return R(Mathf.Clamp(point.x-w*.5f,14,1586-w),Mathf.Clamp(point.y-h*.64f,14,886-h),w,h);
        }
        void DrawReturningCard()
        {
            if(!Returning||Event.current.type!=EventType.Repaint||Carrying)return;
            float t=Mathf.Clamp01((uiTime-returnStart)/ReturnSeconds);
            float ease=1-(1-t)*(1-t)*(1-t);
            var point=Vector2.Lerp(returnFrom.center,returnToCard.center,ease);
            point.y=Mathf.Max(98,point.y-22*Mathf.Sin(t*Mathf.PI));
            var dims=Vector2.Lerp(returnFrom.size,returnToCard.size,ease);
            var rect=new Rect(point-dims*.5f,dims);
            Box(Inset(rect,-3),Ink,7);
            prints.DrawFace(rect,returningId,6);
        }
        static void DrawDropRing(Rect r,Color ink,bool hot)
        {
            float fat=hot?5:3;
            Box(r,Alpha(ink,hot?.24f:.12f),7);
            for(int j=0;j<4;j++){
                float dx=(j&1)==0?1:-1,dy=j<2?1:-1;
                float x=dx>0?r.x:r.xMax,y=dy>0?r.y:r.yMax;
                Line(x,y,x+dx*22,y,ink,fat);
                Line(x,y,x,y+dy*22,ink,fat);
            }
        }
        void CarryBoard()
        {
            // Keep the two docks clear of the board. Temporarily hide actions
            // that would take a second input while a pointer owns this card.
            if(page==Place.Guided){
                if(carry.zone==Zone.Hand)StudyCards(true);
                StudyField(true);
            }else{
                raisedIndex=-1;Zones();Hands(-1);
            }
            Life(0);Life(1);
            if(Event.current.type!=EventType.Repaint)return;
            var c=carry;
            int hit=DropAt(Mouse);
            int action=hit>=0?hit:c.modes[c.mode][0];
            var m=Board.actions[action];
            var color=hit>=0?Sun:Mint;
            paintedDrops.Clear();
            foreach(var group in c.modes){
                foreach(int i in group){
                    Rect region=DropBounds(i);
                    if(region.width<1||!paintedDrops.Add(region))continue;
                    bool lit=hit>=0&&region==DropBounds(hit);
                    var tone=lit?Sun:Mint;
                    DrawDropRing(region,tone,lit);
                    if(Aim(i)==Target.None&&Board.actions[i].verb!="discard"){
                        Border(region,Fade,tone,10,2);
                        Mid(Inset(region,6),"THẢ ĐỂ KÍCH HOẠT",17,tone,Face.Bold,12);
                    }else if(Aim(i)==Target.Direct)MarkDirect(region.center,lit);
                    else if(Aim(i)==Target.Empty||Aim(i)==Target.Support){
                        var badge=R(region.center.x-17,region.center.y-17,34,34);
                        Box(badge,Ink,7);
                        Mid(badge,(Board.actions[i].to+1).ToString(),22,tone,Face.Count);
                    }
                }
            }
            Border(R(24,151,276,335),Panel,Thin,13);
            Text(R(43,166,237,29),"ĐANG KÉO",15,Mint,Face.Bold);
            prints.DrawFace(R(43,202,45,72.4f),c.id,4);
            Text(R(101,201,178,70),db.Name(c.id),20,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,14);
            Box(R(43,281,237,1),Thin);
            Para(R(43,302,237,111),page==Place.Guided?Exercise.goal:
                m.verb=="attack"?"Kéo từ quái của bạn đến quái đối thủ hoặc linh thú khi được đánh thẳng.":
                "Thả vào vùng sáng. Thả ra ngoài để đưa lá về chỗ cũ.",18,Pale,Face.Plain,14);
            Text(R(43,429,237,32),"Esc hoặc chuột phải để hủy",15,Pale,Face.Bold,TextAnchor.MiddleLeft,false,12);
            bool costs=m.via>=0||m.material!=0||m.a>=0||m.b>=0;
            float panelHeight=c.modes.Count>1?318:costs?242:190;
            Border(R(1300,398,276,panelHeight),Panel,color,13,2);
            Text(R(1319,414,238,27),hit>=0?"THẢ TẠI ĐÂY":"CÁCH RA BÀI",15,color,Face.Bold);
            Text(R(1319,453,238,57),VerbLabel(action),23,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,16);
            string target=hit<0?"Chọn một vùng sáng":Aim(action)==Target.Grave?"Mở mộ để chọn lá":TargetText(action);
            Para(R(1319,525,238,60),target,18,Pale,Face.Bold,14);
            if(costs)Text(R(1319,588,238,35),"Chọn nguyên liệu sau khi thả",15,Sun,Face.Bold,TextAnchor.MiddleLeft,true,12);
            if(c.modes.Count>1){
                Box(R(1319,634,238,1),Thin);
                Text(R(1319,643,238,25),"Lăn chuột hoặc R để đổi",15,Sky,Face.Bold);
                Text(R(1319,673,238,27),VerbLabel(c.modes[(c.mode+1)%c.modes.Count][0]),16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,12);
            }
            if(m.verb=="attack"){
                var end=hit<0?Mouse:DropBounds(hit).center;
                var origin=c.source.center;
                var dir=(end-origin).normalized;
                var side=new Vector2(dir.y,-dir.x);
                var k=end-dir*26;
                Line(origin.x,origin.y,k.x,k.y,Ink,10);
                Line(origin.x,origin.y,k.x,k.y,color,5);
                Line(end.x,end.y,k.x+side.x*13,k.y+side.y*13,color,6);
                Line(end.x,end.y,k.x-side.x*13,k.y-side.y*13,color,6);
                return;
            }
            var flying=FlyingCard(Mouse);
            if(hit>=0&&Aim(action)==Target.Empty){
                var dest=DropBounds(hit);
                float w=Math.Min(dest.width-6,(dest.height-6)*Prints.FaceW/Prints.FaceH);
                float h=w*Prints.FaceH/Prints.FaceW;
                flying=R(dest.center.x-w/2,dest.center.y-h/2,w,h);
            }
            var old=GUI.matrix;
            float lean=hit<0?c.lean*Mathf.Clamp01(1-(uiTime-c.lastMotion)*7):0;
            if(hit>=0&&Aim(action)!=Target.Empty){
                // A spell should never cover its recipient while it is being aimed.
                var region=DropBounds(hit);
                float w=58,h=w*Prints.FaceH/Prints.FaceW;
                float x=region.center.x>800?region.x-w-13:region.xMax+13;
                flying=R(x,Mathf.Clamp(region.center.y-h*.5f,16,884-h),w,h);
            }
            if(m.guard){
                flying.x=Mathf.Clamp(flying.x,48,1552-flying.width);
                G.Rotate(90+lean,flying.center);
            }else if(lean!=0)G.Rotate(lean,flying.center);
            Box(R(flying.x+4,flying.y+8,flying.width,flying.height),C(0x020518,.52f),9);
            Box(Inset(flying,-2),color,8);
            prints.DrawFace(flying,m.verb=="set"||m.verb=="summon"&&m.guard?-1:c.id,7);
            GUI.matrix=old;
        }
    }
}

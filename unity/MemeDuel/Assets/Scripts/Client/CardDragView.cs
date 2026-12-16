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
            (Carrying||pendingDrop!=null)&&(carry??pendingDrop.owner).zone==Zone.Hand&&
            (carry??pendingDrop.owner).index==handIndex||Returning&&returningSlot==handIndex;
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
        static void RimCorner(Vector2 corner,Vector2 across,Vector2 along,Color tone,bool hot)
        {
            var a=Vector2.Lerp(corner,across,.072f);
            var b=Vector2.Lerp(corner,along,.048f);
            var aa=Vector2.Lerp(corner,across,.244f);
            var bb=Vector2.Lerp(corner,along,.169f);
            float px=hot?5:3;
            Line(aa.x,aa.y,a.x,a.y,tone,px);
            Line(a.x,a.y,b.x,b.y,tone,px);
            Line(b.x,b.y,bb.x,bb.y,tone,px);
        }
        void PaintSlot(Station s,Color tone,bool active)
        {
            stage.Light(s,true,active);
            stage.SlotCorners(s,out var tl,out var tr,out var br,out var bl);
            RimCorner(tl,tr,bl,tone,active);RimCorner(tr,tl,br,tone,active);
            RimCorner(br,bl,tr,tone,active);RimCorner(bl,br,tl,tone,active);
        }
        void CarryBoard()
        {
            // Keep the two docks clear of the board. Temporarily hide actions
            // that would take a second input while a pointer owns this card.
            var d=pendingDrop;
            var c=d?.owner??carry;
            int hit=d==null?DropAt(Mouse):d.anchor;
            int action=d?.action??(hit>=0?hit:c.modes[c.mode][0]);
            var m=Board.actions[action];
            bool place=hit>=0&&Placement(hit);
            bool anchorPreview=place&&SameDrop(hit,action);
            if(anchorPreview){
                var cell=DropStation(hit);
                int id=m.verb=="set"||m.verb=="summon"&&m.guard?-1:packet.source[action];
                stage.PreviewAt(cell,id,m.guard);
            }else stage.ClearPreview();
            if(page==Place.Guided){
                if(d!=null)StudyBanner(false);
                if(c.zone==Zone.Hand)StudyCards(true);
                StudyField(true);
            }else{
                raisedIndex=-1;TurnPointer();Zones();Hands(-1);TurnFlag();
            }
            Life(0);Life(1);
            if(Event.current.type!=EventType.Repaint)return;
            var color=hit>=0?Sun:Mint;
            paintedDrops.Clear();
            foreach(var group in c.modes){
                foreach(int i in group){
                    Rect region=DropBounds(i);
                    if(region.width<1||!paintedDrops.Add(region))continue;
                    bool lit=hit>=0&&region==DropBounds(hit);
                    var tone=lit?Sun:Mint;
                    if(d!=null&&!lit&&(!Placement(i)||!Placement(hit)))continue;
                    var station=DropStation(i);
                    if(station!=null)PaintSlot(station,tone,lit);
                    else DrawDropRing(region,tone,lit);
                    if(lit&&place&&anchorPreview)continue;
                    if(Aim(i)==Target.None&&Board.actions[i].verb!="discard"){
                        Border(region,Fade,tone,10,2);
                        Mid(Inset(region,6),"THẢ ĐỂ KÍCH HOẠT",17,tone,Face.Bold,12);
                    }else if(Aim(i)==Target.Direct)MarkDirect(region.center,lit);
                    else if(Aim(i)==Target.Empty||Aim(i)==Target.Support){
                        if(Aim(i)==Target.Empty&&Board.actions[i].to>=5){
                            Diamond(region.center.x,region.center.y,16,tone);
                            Diamond(region.center.x,region.center.y,8,Ink);
                            continue;
                        }
                        var badge=R(region.center.x-17,region.center.y-17,34,34);
                        Box(badge,Ink,7);
                        Mid(badge,(Board.actions[i].to+1).ToString(),22,tone,Face.Count);
                    }
                }
            }
            bool choosing=d!=null;
            bool reserve=NeedsPayment(m);
            bool landing=choosing||!c.command&&place;
            if(!choosing){
                Border(R(19,167,281,265),Panel,Thin,13);
                Text(R(36,185,247,26),"ĐANG KÉO",16,Mint,Face.Bold);
                prints.DrawFace(R(36,224,48,77),c.id,5);
                Text(R(98,224,184,77),db.Name(c.id),21,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,14);
                Box(R(36,317,245,1),Thin);
                string hint=page==Place.Guided?StudyDropTip():m.verb=="attack"?
                    "Kéo từ quái của bạn đến quái đối thủ hoặc linh thú khi được đánh thẳng.":
                    c.command?"Thả vào vùng sáng. Thả ra ngoài để đưa lá về chỗ cũ.":"Thả vào ô rồi chọn cách ra bài.";
                Para(R(36,330,248,83),hint,17,Pale,Face.Plain,13);
            }
            const float right=1296;
            Border(R(right,408,285,212),Panel,color,13,2);
            string heading=choosing?"Đã chọn":hit<0?"CÁCH RA BÀI":landing?"Thả để chọn":"THẢ TẠI ĐÂY";
            Text(R(right+16,423,254,26),heading,16,color,Face.Bold,TextAnchor.MiddleLeft,false,12);
            string title=landing?TargetText(hit):VerbLabel(action);
            Text(R(right+16,454,254,55),title,23,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,15);
            string note=hit<0?"Chọn một vùng sáng":landing?
                reserve?(choosing?"Chọn cách gọi, rồi chọn nguyên liệu.":"Chọn nguyên liệu sau khi thả"):page==Place.Guided?VerbLabel(action):"Bấm vào ô sáng khác để đổi vị trí.":
                Aim(action)==Target.Grave?"Mở mộ để chọn lá":TargetText(action);
            if(!choosing&&landing&&!reserve)note="Chọn cách ra bài";
            string fee=LifeCost(action);
            if(fee.Length>0)note=DuelLanguage.Display(fee)+" · "+DuelLanguage.Display(note);
            Text(R(right+16,507,254,57),note,17,fee.Length>0||reserve?Sun:Pale,Face.Bold,TextAnchor.MiddleLeft,true,12);
            Box(R(right+16,569,253,1),Thin);
            Text(R(right+16,576,253,31),"Esc hoặc chuột phải để hủy",15,Pale,Face.Bold,TextAnchor.MiddleLeft,false,12);
            if(choosing||anchorPreview)return;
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

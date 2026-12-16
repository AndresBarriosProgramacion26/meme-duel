using UnityEngine;
using System;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.DuelStage;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int cardUnderPointer=-2;
        bool clickableBoard=>!stage.Spotlight&&!showResult;
        static string Phase(string p)=>p=="battle"?"Giao tranh":p=="encore"?"Chính 2":p=="discard"?"Dọn tay":"Chính 1";
        void Hud()
        {
            if(dealing){Opening();return;}
            if(stage.FullOverlay){stage.DrawPrints();CutsceneKeys(stage.Responding?Sky:Sun);return;}
            if(stage.Spotlight){stage.DrawPrints();SummonCaption();return;}
            if(showResult){ResultView();return;}
            PointAtCard(-2);
            RefreshChoices();
            bool was=Block;
            var snapshot=Board;
            // The travelling print, spell and phase banners intercept the play area.
            // The player may still pause, skip or scrub a replay via the outer controls.
            if(!WithoutPanels)Overview(false);
            bool covered=stage.CoversPlayArea(Mouse)||InsideCommands||!WithoutPanels&&OverEffectReader;
            Block=was||covered;
            try{
                // Keep the counters and clickable hand in front of a landing wave.
                if(stage.Impacting)stage.DrawPrints();
                raisedIndex=HoverHand();
                if(raisedIndex>=0)Block=true;
                TurnPointer();
                Zones();
                if(Board!=snapshot)return;
                Block=was||covered;
                Hands(raisedIndex);
                if(Board!=snapshot)return;
            }finally{Block=was;}
            if(!stage.Impacting)stage.DrawPrints();
            if(!WithoutPanels)SharedMenu();
            TurnFlag();
            if(page!=Place.Arena)return;
            Life(0);Life(1);
            if(stage.Striking&&!profile.reduced){
                if(isReview){
                    if(Button(R(25,151,157,44),playingReplay?"Tạm dừng":"Phát",Mint,true,15))ToggleReview();
                    if(Button(R(193,151,88,44),RateLabel(),null,true,15))NextRate();
                }else if(Button(R(25,151,256,42),"Bỏ qua   [Space]",null,true,15))stage.CancelScene();
                return;
            }
            if(isReview){ReplayControls();if(page!=Place.Arena||Board!=snapshot)return;}
            else if(!WithoutPanels){
                PhaseButtons();
                if(Board!=snapshot||page!=Place.Arena)return;
                ShowBoardRules();
                ActionMenu();
                if(Board!=snapshot||page!=Place.Arena)return;
            }
            if((!isReview||ChainStudyActive)&&Board.chain.Length>0)ChainCounter();
            if(!isReview)FieldDuringDuel(was||covered);
            if(!was&&!covered&&overlay==Overlay.None&&!isReview&&hasChoice&&Inside&&!Consumed&&
               Event.current.type==EventType.MouseDown&&Event.current.button==0){
                if(choosingTarget)StopTargeting();else GUIReset();
                Event.current.Use();
            }
            if(!was && !covered && Inside && Event.current.type==EventType.MouseDown && Event.current.button==1 && overlay==Overlay.None){
                if(cardUnderPointer>=0)Inspect(cardUnderPointer);else if(choosingTarget)StopTargeting();else GUIReset();
                Event.current.Use();
            }
        }
        // The change belongs inside its LP meter. The previous floating callout
        // could hide an entire back row card or the extra deck during an attack.
        readonly int[] pointDelta=new int[2];
        readonly float[] pointUntil=new float[2];
        Board pointSource;
        void TrackLife()
        {
            if(pointSource!=Board){
                pointSource=Board;pointDelta[0]=pointDelta[1]=0;
            }
            if(stage.PointFeedback<=.002f)return;
            for(int i=0;i<2;i++){
                var amount=stage.LifeChange(i);
                if(amount==0)continue;
                pointDelta[i]=amount;
                pointUntil[i]=uiTime+.66f;
            }
        }
        const float LifeWidth=278,LifeHeight=98;
        Rect LifeFrame(int seat,float shown=1)
        {
            // Keep the wider camera clear of both the near mascot and the radar above it.
            if(seat==0&&WithoutPanels)return R(16,434,LifeWidth-24,LifeHeight);
            var x=seat==0?22:1257;
            return R(x+(seat==0?-322:370)*(1-shown),seat==0?509:26,LifeWidth,LifeHeight);
        }
        void Life(int seat,float shown=1)
        {
            var p=Board.sides[seat];
            int points=stage.Points(seat,p.lp);
            Color team=Team(seat);
            int change=pointSource==Board?pointDelta[seat]:0;
            float beat=profile.reduced?1:Mathf.Clamp01((pointUntil[seat]-uiTime)*3);
            bool lit=change!=0&&uiTime<pointUntil[seat];
            var light=change<0?C(0xff4f51):Mint;
            var frame=LifeFrame(seat,shown);
            if(stage.Striking&&stage.Direct&&stage.DefendingSeat==seat&&!profile.reduced){
                float approach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.34f,stage.ActionTime));
                float exit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,.99f,stage.ActionTime));
                frame.y-=(seat==0?48:19)*(approach-exit);
            }
            float x=frame.x,y=frame.y,trim=(LifeWidth-frame.width)*.5f;
            var line=lit?Color.Lerp(light,team,1-beat):team;
            var ink=lit?Color.Lerp(C(0x060c27),light,.17f*beat):C(0x060c27,.97f);
            bool active=!Board.Over&&Board.active==seat;
            Border(frame,ink,lit?line:active?OwnerInk(seat):Color.Lerp(C(0x273963),line,.35f),12,lit?3:active?2:1);
            if(active)Box(R(frame.center.x-43,frame.y-2,86,5),OwnerInk(seat),2);
            // The notch and gauge stay fixed during recoil. The impact never lands on text.
            float cx=frame.center.x;
            Diamond(cx,frame.yMax,11,line);
            Box(R(cx-16,frame.yMax-8,32,7),ink);
            if(seat==0&&profile.badge>0&&Won(profile.badge-1))Picture(R(x+9,y+4,31,31),Award(profile.badge-1));
            else Picture(R(x+13,y+9,23,23),Tile("mark"));
            Text(R(x+42,y+6,112-trim,28),seat==0?(isReview?"BÊN BẠN":"BẠN"):"ĐỐI THỦ",14,team,Face.Bold);
            if(lit){
                string text=(change>0?"+":"−")+Math.Abs(change);
                Box(R(x+12,y+34,117-trim,34),Alpha(light,.15f*beat),7);
                Mid(R(x+13,y+32,115-trim,35),text+" LP",25,Color.Lerp(Ivory,light,beat),Face.Count,17);
            }else Text(R(x+15,y+33,118-trim,35),seat==0?match.home:match.away,17,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
            Right(R(x+133-trim,y+6,110-trim,62),points.ToString(),48,lit?Color.Lerp(light,Ivory,beat):Ivory,Face.Number,22);
            Right(R(x+241-2*trim,y+29,23,30),"LP",13,team,Face.Bold);
            float track=frame.width-28;
            int was=p.lp-stage.LifeChange(seat);
            Box(R(x+14,y+74,track,9),C(0x23325c),3);
            if(was>points)Box(R(x+14,y+74,track*Mathf.Clamp01(was/8000f),9),C(0xffcd6a),3);
            Box(R(x+14,y+74,track*Mathf.Clamp01(points/8000f),9),line,3);
            for(int i=1;i<8;i++)Box(R(x+14+i*track/8,y+74,2,9),Ink);
        }
        void SharedMenu()
        {
            if(isReview)Picture(R(26,27,255,43),Tile("meme-duel"));
            float navY=isReview?93:20;
            if(Button(R(18,navY,138,46),isReview?"Trở về":NetworkMatch?"Phòng LAN":"Tạm dừng",null,true,15)){
                if(isReview)ExitReview();else Pop(Overlay.Pause);
                return;
            }
            if(Button(R(165,navY,137,46),"Nhật ký",null,true,15)){OpenLog();return;}
            if(!isReview&&Button(R(311,navY,186,46),"Trạng thái sân",null,true,15)){OpenStatus();return;}
            RecentEvent();
        }
        int raisedIndex=-1;
        int HoverHand()
        {
            if(Block||!Inside||Mouse.y<HandLayout.Top(isReview)-HandLayout.Lift(profile.reduced)-6)return -1;
            int n=Board.sides[0].hand.Length;
            float best=float.PositiveInfinity;
            int pick=-1;
            // Prefer the nearest centre when prints overlap. Keep an already lifted
            // print active all the way to its top edge, even with a very full hand.
            for(int i=0;i<n;i++){
                if(stage.HideDraw(0,i))continue;
                bool raised=raisedIndex==i||selectedZone==Zone.Hand&&selectedIndex==i;
                var r=HandLayout.Bounds(0,n,i,isReview,raised,profile.reduced);
                var delta=Mouse-r.center;float dx=Mathf.Abs(delta.x);
                if(dx>r.width*.5f+3||dx>best)continue;
                if(!raised&&!profile.reduced){
                    float angle=-Mathf.Deg2Rad*HandLayout.Angle(0,n,i);
                    delta.y=Mathf.Sin(angle)*delta.x+Mathf.Cos(angle)*delta.y;
                }
                if(Mathf.Abs(delta.y)>r.height*.5f+4)continue;
                best=dx;pick=i;
            }
            return pick;
        }
        void Hands(int hover)
        {
            int n=Board.sides[1].hand.Length;
            float gap=HandLayout.Spacing(1,n);
            var saved=GUI.matrix;
            for(int i=0;i<n;i++){
                if(stage.HideDraw(1,i))continue;
                Rect card=HandLayout.Bounds(1,n,i,isReview);
                G.Rotate(HandLayout.Angle(1,n,i),card.center);
                prints.DrawFace(card,-1,4);GUI.matrix=saved;
            }
            if(n>0){
                Box(R(812+gap*.5f*n,16,40,33),Ink,7);
                Mid(R(812+gap*.5f*n,16,40,33),n.ToString(),22,Ivory,Face.Count);
            }
            var hand=Board.sides[0].hand;
            n=hand.Length;
            if(hover>=0)PointAtCard(hand[hover]);
            for(int k=0;k<=n;k++){
                int i=k==n?hover:k;
                if(i<0||k<n&&i==hover||stage.HideDraw(0,i)||HiddenByDrag(i))continue;
                bool selected=selectedZone==Zone.Hand&&selectedIndex==i;
                bool cost=picked>=0&&Paying(Board.actions[picked],Zone.Hand,i);
                bool aim=ShowDestinations&&AimAt(Zone.Hand,0,i)>=0||cost;
                bool legal=!choosingTarget&&Usable(Zone.Hand,i);
                bool raised=i==hover||selected;
                var r=HandLayout.Bounds(0,n,i,isReview,raised,profile.reduced);
                float turn=profile.reduced||raised?0:HandLayout.Angle(0,n,i);
                G.Rotate(turn,r.center);
                Box(R(r.x-3,r.y+2,r.width+11,r.height+5),C(0x03050a,.8f),9);
                bool active=legal&&HasEffect(Zone.Hand,i);
                if(legal||aim||i==hover||selected)
                    Box(Inset(r,selected||aim||active?-4:-2),selected||aim?Sun:i==hover?Ivory:active?Mint:Sky,8);
                prints.DrawFace(r,hand[i],6);
                if((legal||aim)&&!isReview){
                    if(active&&!selected&&!aim)ReadyMark(r.center.x,r.y-4);
                    else Box(R(r.center.x-13.5f,r.y-6,27,7),selected||aim?Sun:Sky,4);
                    if(aim){
                        float width=i<9?22:27;
                        var badge=R(r.x-1,r.y+32,width,23);
                        Box(badge,cost?Sun:Ink,4);
                        Mid(badge,(i+1).ToString(),16,cost?Ink:Ivory,Face.Count,12);
                        if(cost){
                            // Keep the marker in the exposed left strip even in a large hand.
                            var mark=badge.center+new Vector2(0,24);
                            Diamond(mark.x,mark.y,15,Ink);
                            Diamond(mark.x,mark.y,10,Sun);
                        }
                    }
                }
                GUI.matrix=saved;
                if(i==hover&&HoldCard(Inset(r,-4),Zone.Hand,0,i,hand[i]))return;
                if(i==hover&&Hit(R(r.x-3,r.y-8,r.width+6,r.height+15),"hand "+i)){
                    SelectOrUse(Zone.Hand,0,i);return;
                }
            }
        }
        bool DirectChoice(out int action)
        {
            action=-1;
            if(!canPlay||picked<0||methods.Count==0||selectedZone!=Zone.Unit||selectedSide!=0)return false;
            foreach(int k in Targets()){
                if(Aim(k)!=Target.Direct)continue;
                action=k;
                return true;
            }
            return false;
        }
        void MarkDirect(Vector2 p,bool hover)
        {
            float r=hover?70:80;
            var color=hover?Ivory:Sun;
            for(int j=0;j<4;j++){
                var d=new Vector2(j%2==0?1:-1,j<2?1:-1);
                var end=p+d*r;
                Line(end.x,end.y,end.x-d.x*24,end.y,color,4);
                Line(end.x,end.y,end.x,end.y-d.y*24,color,4);
            }
            var box=R(p.x-106,p.y+87,212,34);
            Box(box,Ink,8);
            Mid(box,"Đánh trực tiếp",16,color,Face.Bold);
        }
        void Zones()
        {
            foreach(var s in stage.slots){
                if(stage.Acting(s))continue;
                Rect hit=stage.Bounds(s),r=stage.SlotBounds(s);
                var p=Board.sides[s.side];
                bool home=s.side==0;
                int guide=ShowDestinations?AimAt(s.zone,s.side,s.zone==Zone.Grave?-1:s.index):-1;
                if(isHint&&!choosingTarget&&guide!=picked)guide=-1;
                bool paying=picked>=0&&home&&Paying(Board.actions[picked],s.zone,s.index);
                bool can=guide>=0||!choosingTarget&&home&&Usable(s.zone,s.index);
                bool over=!stage.PileMoving(s)&&Hot(hit)&&(!hasChoice||Mouse.x>289);
                bool chosen=selectedZone==s.zone&&selectedIndex==s.index&&selectedSide==s.side;
                stage.Light(s,can,chosen||over||guide>=0&&picked==guide);
                if(stage.HasPreview(s))continue;
                if(s.occupied&&!s.face.enabled)continue;
                if(paying&&s.occupied){
                    Box(R(r.x,r.y,r.width,4),Sun,2);
                    Diamond(r.center.x,r.y+3,15,Sun);
                }
                if(guide>=0&&s.occupied){
                    var led=guide==picked?Sun:Mint;
                    stage.SlotCorners(s,out var tl,out var tr,out var br,out var bl);
                    Line(tl.x,tl.y,tr.x,tr.y,led,4);Line(tr.x,tr.y,br.x,br.y,led,4);
                    Line(br.x,br.y,bl.x,bl.y,led,4);Line(bl.x,bl.y,tl.x,tl.y,led,4);
                }else if(can&&s.occupied){
                    if(HasEffect(s.zone,s.index))ReadyMark(r.xMax-8,r.y+4);
                    else Diamond(r.center.x,r.y-1,10,Sky);
                }
                if(s.zone==Zone.Unit && s.occupied){
                    var u=p.units[s.index];
                    var bar=R(r.center.x-50,r.yMax-15,100,24);
                    Box(bar,Ink,5);
                    if(u.id>=0&&!u.hidden){
                        string def=db.cards[u.id].style=="link"?"L"+db.cards[u.id].level:u.def.ToString();
                        Mid(R(bar.x,bar.y,46,24),u.atk.ToString(),18,u.guard?Pale:Sun,Face.Count,12);
                        Box(R(bar.x+49,bar.y+5,1,14),Thin);
                        Mid(R(bar.x+51,bar.y,48,24),def,18,u.guard?Sky:Pale,Face.Count,12);
                    }else Mid(bar,"THỦ  •  ÚP",12,Pale);
                    var tag=u.muted?"KHÓA":u.frozen?"GIỮ":u.shield?"KHIÊN":s.count>0?"X "+s.count:u.used?"ĐÃ ĐÁNH":"";
                    if(tag!=""){
                        Box(R(r.center.x-31,r.y-8,62,20),Ink,4);
                        Mid(R(r.center.x-31,r.y-8,62,20),tag,11,u.muted?Rose:Ivory);
                    }
                }else if(s.zone==Zone.Back&&s.occupied&&!s.concealed&&s.id>=0&&db.cards[s.id].scale>0){
                    int scale=db.cards[s.id].scale;
                    var badge=R(r.center.x-42,r.yMax-26,84,24);
                    var color=s.index==0?Rose:Sky;
                    Border(badge,Ink,color,5);
                    Mid(badge,"THANG "+scale,14,Color.Lerp(color,Ivory,.43f));
                }else if(s.zone==Zone.Back&&s.occupied && s.shown){
                    Mid(R(r.x,r.yMax-27,r.width,27),"ĐÃ LỘ",12,Sun);
                }else if((s.zone==Zone.Unit||s.zone==Zone.Back)&&!s.occupied){
                    Color tone=can?Mint:C(0xb4ceff,.46f);
                    if(guide>=0)tone=guide==picked?Sun:Mint;
                    if(guide>=0&&s.index<5){
                        Box(R(r.center.x-14,r.center.y-14,28,28),Ink,7);
                        Mid(R(r.center.x-14,r.center.y-14,28,28),(s.index+1).ToString(),19,tone);
                    }else if(s.index>=5){
                        Diamond(r.center.x,r.center.y,14,guide>=0?tone:C(0x8ad9f2,.43f));
                        Diamond(r.center.x,r.center.y,8,Ink);
                        Mid(R(r.x-5,r.center.y+12,r.width+10,24),"Ô CHUNG",11,Pale);
                    }else if(s.zone==Zone.Unit){
                        var t=r.center;
                        Line(t.x-10,t.y+8,t.x,t.y-8,tone);
                        Line(t.x,t.y-8,t.x+10,t.y+8,tone);
                        Line(t.x-10,t.y+7,t.x+10,t.y+7,tone);
                    }else{
                        var t=r.center;
                        Line(t.x-6,t.y+1,t.x+3,t.y-10,tone,3);
                        Line(t.x-6,t.y+1,t.x+7,t.y-1,tone,3);
                        Line(t.x+7,t.y-1,t.x-3,t.y+11,tone,3);
                    }
                }else if(s.zone!=Zone.Unit&&s.zone!=Zone.Back){
                    string name=s.zone==Zone.Extra?"PHỤ":s.zone==Zone.Grave?"MỘ":s.zone==Zone.Ground?"PHÉP SÂN":"BỘ";
                    var plate=R(r.center.x-39,s.occupied?r.yMax-15:r.center.y-13,78,25);
                    Box(plate,Ink,5);
                    Mid(plate,name+(s.zone==Zone.Ground?"":"  "+s.count),12,can?Mint:Pale);
                }
                if(over){
                    if(s.occupied)PointAtStation(s);
                    if((s.zone==Zone.Unit||s.zone==Zone.Back)&&s.occupied&&HoldCard(hit,s.zone,s.side,s.index,s.id))return;
                    if(Hit(hit,s.zone+" "+s.side+" "+s.index)){
                        if(s.zone==Zone.Grave||s.zone==Zone.Extra||s.zone==Zone.Deck)OpenPile(s.side,s.zone);
                        else SelectOrUse(s.zone,s.side,s.index);
                        return;
                    }
                }
            }
            // A direct attack always wins. Otherwise the visible joints
            // and pedestal are picked together after all game controls.
            if(DirectChoice(out int action)){
                var p=stage.DefendedUI(1);
                var area=R(p.x-77,p.y-79,154,161);
                if(Event.current.type==EventType.Repaint)MarkDirect(p,Hot(area));
                if(Hit(area,"Đánh vào linh thú"))Do(action);
            }
        }
    }
}

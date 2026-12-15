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
            cardUnderPointer=-2;
            bool was=Block;
            var snapshot=Board;
            // The travelling print, spell and phase banners intercept the play area.
            // The player may still pause, skip or scrub a replay via the outer controls.
            bool covered=stage.CoversPlayArea(Mouse);
            Block=was||covered;
            try{
                // Keep the counters and clickable hand in front of a landing wave.
                if(stage.Impacting)stage.DrawPrints();
                raisedIndex=HoverHand();
                if(raisedIndex>=0)Block=true;
                Zones();
                if(Board!=snapshot)return;
                Block=was||covered;
                Hands(raisedIndex);
                if(Board!=snapshot)return;
            }finally{Block=was;}
            if(!stage.Impacting)stage.DrawPrints();
            SharedMenu();
            if(page!=Place.Arena)return;
            Life(0,23,742);Life(1,1250,23);
            if(isReview){ReplayControls();if(page!=Place.Arena||Board!=snapshot)return;}
            else{
                PhaseButtons();
                if(Board!=snapshot||page!=Place.Arena)return;
                if(!hasChoice&&cardUnderPointer>=0)HoverCard(cardUnderPointer);
                else if(hasChoice)CommandPanel();
                else if(Board.chain.Length>0)ResponseInfo();
                else ContextTips();
            }
            if(!isReview&&Board.chain.Length>0)ChainCounter();
            if(stage.Busy&&!profile.reduced&&!isReview)
                Mid(R(1304,638,268,27),"PHÍM CÁCH ĐỂ BỎ QUA",12,Pale);
            if(!was && !covered && Inside && Event.current.type==EventType.MouseDown && Event.current.button==1 && overlay==Overlay.None){
                if(cardUnderPointer>=0)Inspect(cardUnderPointer);else GUIReset();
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
        void Life(int seat,float x,float y)
        {
            var p=Board.sides[seat];
            int points=stage.Points(seat,p.lp);
            Color team=Team(seat);
            int change=pointSource==Board?pointDelta[seat]:0;
            float beat=profile.reduced?1:Mathf.Clamp01((pointUntil[seat]-uiTime)*3);
            bool lit=change!=0&&uiTime<pointUntil[seat];
            var light=change<0?C(0xff5477):Mint;
            Border(R(x,y,325,127),C(0x060f2d,.971f),lit?Color.Lerp(light,C(0x3c527e),beat):C(0x3c527e),14,lit?4:1);
            Box(R(x+2,y+9,5,109),team,3);
            if(seat==0&&profile.badge>0&&Won(profile.badge-1))Picture(R(x+14,y+7,43,43),Award(profile.badge-1));
            else Picture(R(x+18,y+13,32,32),Tile("mark"));
            Text(R(x+57,y+10,130,37),seat==0?(isReview?"BÊN BẠN":"BẠN"):"ĐỐI THỦ",15,team,Face.Bold);
            if(lit){
                string text=(change>0?"+":"−")+Math.Abs(change);
                Box(R(x+16,y+51,130,38),Alpha(light,.15f*beat),7);
                Mid(R(x+17,y+49,126,40),text+" LP",28,Color.Lerp(Ivory,light,beat),Face.Count,19);
            }else Text(R(x+20,y+42,142,44),seat==0?match.home:match.away,19,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
            Right(R(x+154,y+13,146,67),points.ToString(),58,lit?Color.Lerp(light,Ivory,beat):Ivory,Face.Number,28);
            Right(R(x+196,y+72,104,24),"LP",14,team,Face.Bold);
            Box(R(x+20,y+99,281,10),C(0x23325c),3);
            int was=p.lp-stage.LifeChange(seat);
            if(was>points)Box(R(x+20,y+99,281*Mathf.Clamp01(was/8000f),10),C(0xffcd6a),3);
            Box(R(x+20,y+99,281*Mathf.Clamp01(points/8000f),10),team,3);
            for(int i=1;i<8;i++)Box(R(x+20+i*35.125f,y+99,2,10),Ink);
        }
        void SharedMenu()
        {
            Picture(R(26,27,255,43),Tile("meme-duel"));
            if(Button(R(25,93,123,44),isReview?"Trở về":NetworkMatch?"Phòng LAN":"Tạm dừng",null,true,15)){
                if(isReview)ExitReview();else Pop(Overlay.Pause);
                return;
            }
            if(Button(R(159,93,122,44),"Nhật ký",null,true,15)){logPage=0;Pop(Overlay.Log);}
            if(!stage.Busy&&toastEnd<=Time.unscaledTime&&Board.rev>0&&history.Count>0 && Board.chain.Length==0){
                int end=history.Count-1;
                var info=history[end];
                if(!string.IsNullOrEmpty(info)){
                    float width=Mathf.Clamp(Width(info,14,Face.Bold)+69,154,504);
                    var r=R(800-width*.5f,77,width,37);
                    Box(r,C(0x040924,.91f),13);
                    Diamond(r.x+19,r.center.y,8,Team(historyTeam[end]));
                    Text(R(r.x+37,r.y,r.width-48,r.height),info,14,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
                }
            }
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
                if(delta.y < -r.height*.5f-3)continue;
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
                Picture(card,prints.Get(-1),null,4);GUI.matrix=saved;
            }
            if(n>0){
                Box(R(812+gap*.5f*n,16,40,33),Ink,7);
                Mid(R(812+gap*.5f*n,16,40,33),n.ToString(),22,Ivory,Face.Count);
            }
            var hand=Board.sides[0].hand;
            n=hand.Length;
            if(hover>=0)cardUnderPointer=hand[hover];
            for(int k=0;k<=n;k++){
                int i=k==n?hover:k;
                if(i<0||k<n&&i==hover||stage.HideDraw(0,i))continue;
                bool selected=selectedZone==Zone.Hand&&selectedIndex==i;
                bool cost=picked>=0&&Paying(Board.actions[picked],Zone.Hand,i);
                bool aim=AimAt(Zone.Hand,0,i)>=0||cost;
                bool legal=Usable(Zone.Hand,i);
                bool raised=i==hover||selected;
                var r=HandLayout.Bounds(0,n,i,isReview,raised,profile.reduced);
                float turn=profile.reduced||raised?0:HandLayout.Angle(0,n,i);
                G.Rotate(turn,r.center);
                Box(R(r.x-3,r.y+2,r.width+11,r.height+5),C(0x03050a,.8f),9);
                if(legal||aim||i==hover||selected)
                    Box(Inset(r,selected||aim?-4:-2),selected||aim?Sun:i==hover?Ivory:Mint,8);
                Picture(r,prints.Get(hand[i]),null,6);
                if((legal||aim)&&!isReview){
                    Box(R(r.x+43,r.y-6,27,7),selected||aim?Sun:Mint,4);
                    if(aim||profile.coach){
                        float width=i<9?22:27;
                        var badge=R(r.x-1,r.y+39,width,25);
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
                if(i==hover&&Hit(R(r.x-3,r.y-8,r.width+6,r.height+15),"hand "+i)){
                    SelectOrUse(Zone.Hand,0,i);return;
                }
            }
        }
        void Zones()
        {
            foreach(var s in stage.slots){
                if(stage.Acting(s))continue;
                Rect r=stage.Bounds(s);
                var p=Board.sides[s.side];
                bool home=s.side==0;
                int guide=AimAt(s.zone,s.side,s.zone==Zone.Grave?-1:s.index);
                bool paying=picked>=0&&home&&Paying(Board.actions[picked],s.zone,s.index);
                bool can=guide>=0||home&&Usable(s.zone,s.index);
                bool over=!stage.PileMoving(s)&&Hot(r)&&(!hasChoice||Mouse.x>289);
                bool chosen=selectedZone==s.zone&&selectedIndex==s.index&&selectedSide==s.side;
                stage.Light(s,can,chosen||over||guide>=0&&picked==guide);
                if(s.occupied&&!s.face.enabled)continue;
                if(paying&&s.occupied){
                    Box(R(r.x,r.y,r.width,4),Sun,2);
                    Diamond(r.center.x,r.y+3,15,Sun);
                }
                if(guide>=0&&s.occupied){
                    var led=guide==picked?Sun:Mint;
                    Box(R(r.x,r.y,r.width,4),led,1);Box(R(r.x,r.yMax-4,r.width,4),led,1);
                    Box(R(r.x,r.y,4,r.height),led,1);Box(R(r.xMax-4,r.y,4,r.height),led,1);
                }else if(can&&s.occupied)Diamond(r.center.x,r.y-1,10,Mint);
                if(s.zone==Zone.Unit && s.occupied){
                    var u=p.units[s.index];
                    float off=s.guard?4:0;
                    var bar=R(r.center.x-50,r.yMax-15+off,100,24);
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
                    if(guide>=0){
                        Box(R(r.center.x-14,r.center.y-14,28,28),Ink,7);
                        Mid(R(r.center.x-14,r.center.y-14,28,28),(s.index+1).ToString(),19,tone);
                    }else if(s.index>=5){
                        Diamond(r.center.x,r.center.y,14,C(0x8ad9f2,.43f));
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
                    if(s.occupied&&s.id>=0)cardUnderPointer=s.id;
                    if(Hit(r,s.zone+" "+s.side+" "+s.index)){
                        if(s.zone==Zone.Grave||s.zone==Zone.Extra||s.zone==Zone.Deck)OpenPile(s.side,s.zone);
                        else SelectOrUse(s.zone,s.side,s.index);
                        return;
                    }
                }
            }
            for(int i=0;i<2;i++){
                var p=stage.ToUI(stage.Pet(i).position+Vector3.up*.5f);
                if(!hasChoice&&Hit(R(p.x-58,p.y-66,116,127),"Linh thú "+i))stage.pets[i].React("tap");
            }
        }
    }
}

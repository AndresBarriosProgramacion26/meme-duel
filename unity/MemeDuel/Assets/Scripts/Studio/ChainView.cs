using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // The printed number always refers to activation order. During resolution
        // the cursor travels back across the cards without reversing their slots.
        const int WindowLinks=5;
        const float LinkY=389;
        // MouseDown precedes the next Repaint. Use the exact visible rectangles
        // from the last painted frame; never infer a card from its board slot.
        readonly Rect[] chainRects=new Rect[WindowLinks];
        int paintedStart,paintedCount;
        internal int PickChainPrint()
        {
            if(!Responding||paintedCount==0)return -1;
            for(int j=0;j<paintedCount;j++){
                int index=paintedStart+j;
                if(index>=VisibleLinks)continue;
                int id=replies[index].id;
                if((uint)id>=(uint)db.cards.Length)continue;
                var area=chainRects[j];
                if(area.width<=0)continue;
                if(Hot(area))Box(Inset(area,-3),C(0xe0fffb,.12f),10);
                if(Hit(area,"read-link/"+(index+1)))return id;
            }
            return -1;
        }

        static string Activation(ChainLink link)
        {
            switch(link.verb){
                case "hand":return "Đáp trả từ tay";
                case "trigger":return "Đáp trả";
                case "attack":return "Tuyên bố tấn công";
                case "cast":case "open":case "ritual":case "merge":return "Kích hoạt phép";
                case "summon":return "Triệu hồi thường";
                case "special":case "fuse":case "pendulum":return "Triệu hồi đặc biệt";
                default:return "Kích hoạt";
            }
        }
        static string LinkResult(ChainLink link,string status)
        {
            switch(status){
                case "negated":
                    switch(link.verb){
                        case "attack":return "Đòn đánh bị chặn";
                        case "summon":case "special":case "fuse":case "pendulum":return "Lần gọi bị chặn";
                        default:return "Hiệu ứng bị vô hiệu";
                    }
                case "lost":return "Mất mục tiêu";
                case "ended":return "Ván đấu đã kết thúc";
                case "applied":return "Đã áp dụng";
                default:return "Đang xử lý";
            }
        }
        static Color ChainTone(string status,Color accent)
        {
            switch(status){
                case "negated":return C(0xff617e);
                case "lost":return C(0xffc253);
                case "applied":return Mint;
                case "ended":return Pale;
                default:return accent;
            }
        }

        void DrawResponse()
        {
            if(Event.current.type!=EventType.Repaint||VisibleLinks==0)return;
            float t=LinkProgress;
            float opacity=Ease(0,.095f,replyTime)*(1-Ease(replyLength-.118f,replyLength,replyTime));
            Color accent=Attaching?Sky:Sealing?Violet:Sun;
            // The live board beneath this layer still shows the public decision.
            Box(R(0,0,1600,900),C(0x04091b,(wasReply?.79f:.76f)*opacity));
            Box(R(0,215,1600,396),Alpha(accent,.028f*opacity));
            Box(R(0,216,1600,1),Alpha(accent,.14f*opacity));
            Box(R(0,611,1600,1),Alpha(accent,.14f*opacity));
            string title=Attaching?"LẬP CHUỖI":Sealing?"CHỐT CHUỖI":"GIẢI QUYẾT";
            float h=Sealing?1+.1f*Sin(Mathf.PI*t):1;
            Mid(R(357,33,886,79),title,Mathf.RoundToInt(56*h),Alpha(accent,opacity),Face.Smash,27);
            for(int j=0;j<3;j++){
                float a=opacity*(.75f-.23f*j);
                float dx=256+24*j+(Sealing?32*Ease(.16f,.86f,t):0);
                float dir=Resolving?-1:1;
                Chevron(new Vector2(800-dx,75),dir,Alpha(accent,a),13);
                Chevron(new Vector2(800+dx,75),Sealing?-1:dir,Alpha(accent,a),13);
            }
            DrawLinkOrder(accent,opacity);
            int n=VisibleLinks;
            int count=Mathf.Min(WindowLinks,n);
            int start=Mathf.Clamp(currentLink-2,0,n-count);
            paintedStart=start;paintedCount=count;
            float advance=Resolving?Mathf.Clamp(currentLink+1-2,0,n-count)-start:0;
            float spacing=count<=3?354:count==4?306:270;
            // Slide only within the safe edge. The incoming card fades in once
            // its badge and caption no longer overlap the hidden-link counter.
            float slide=advance*(1-Ease(0,.24f,t));
            float left=800-spacing*(count-1)*.5f;
            float leading=1-Ease(0,.17f,slide);
            // The active card and the one that changed its result are separate.
            // A link can leave play as a cost even if its own effect is negated.
            int source=ResultSource-1;
            var result=OutcomeAt(currentLink);
            for(int k=0;k<count-1;k++){
                int j=k+start;
                bool cause=source>j&&currentLink<=j;
                bool motion=Attaching?j+1==currentLink:Resolving&&j==currentLink;
                var color=cause?ChainTone(result,Rose):accent;
                DrawCord(left+(k-slide)*spacing,spacing,color,k==0?opacity*leading:opacity,cause,motion,t);
            }
            for(int k=0;k<count;k++){
                int j=k+start;
                if(k==0&&leading<=.001f){chainRects[0]=default;continue;}
                DrawLinkCard(j,left+spacing*(k-slide),t,k==0?opacity*leading:opacity,j==source);
            }
            if(start>0)Mid(R(18,351,80,68),"+"+start,24,Alpha(Pale,opacity),Face.Bold);
            if(start+count<n)Mid(R(1502,351,80,68),"+"+(n-start-count),24,Alpha(Pale,opacity),Face.Bold);
            DrawExplanation(result,accent,opacity);
            Mid(R(360,816,880,44),"Chọn một lá để đọc kỹ hiệu ứng.",17,Alpha(Pale,opacity),Face.Bold,13);
        }
        void DrawLinkOrder(Color accent,float alpha)
        {
            // Keep the complete order legible above the five-card window. A very
            // long chain has a second, wider index window rather than tiny type.
            int n=VisibleLinks,shown=Mathf.Min(n,15);
            int offset=Mathf.Clamp(currentLink-shown/2,0,n-shown);
            float gap=Mathf.Min(108,1240f/Mathf.Max(1,shown-1)),x0=800-(shown-1)*gap*.5f;
            float sweep=Sealing?Ease(.02f,.81f,LinkProgress)*shown:0;
            for(int i=0;i<shown;i++){
                int j=offset+i;
                float x=x0+gap*i;
                bool focus=j==currentLink;
                var color=Sealing&&sweep>=i?Violet:ChainTone(OutcomeAt(j),focus?accent:Pale);
                if(i>0){
                    float dir=Resolving?-1:1;
                    var c=Alpha(accent,(focus||Resolving&&j-1==currentLink?.98f:.52f)*alpha);
                    float a=x-gap*.5f;
                    Line(a-11,158,a+11,158,c,2);
                    Chevron(new Vector2(a+dir*8,158),dir,c,6);
                }
                var r=R(x-26,137,52,42);
                Border(r,Alpha(focus?color:Ink,alpha),Alpha(color,(focus?1:.45f)*alpha),10,2);
                Mid(r,(j+1).ToString(),23,Alpha(focus?Ink:color,alpha),Face.Number,14);
            }
            if(offset>0)Mid(R(x0-108,136,67,43),"…",24,Alpha(Pale,alpha));
            if(offset+shown<n)Mid(R(1600-x0+41,136,67,43),"…",24,Alpha(Pale,alpha));
        }

        void DrawCord(float x,float spacing,Color color,float alpha,bool cause,bool motion,float t)
        {
            float flow=Attaching?Ease(.03f,.43f,t):1-Ease(0,.31f,t);
            float span=motion&&Attaching?flow:1;
            float a=alpha*(cause?1:motion?.98f:.59f);
            float len=spacing*span;
            if(len<1)return;
            Box(R(x,LinkY-13,len,26),Alpha(color,.115f*a),6);
            Box(R(x,LinkY-2,len,4),Alpha(color,.85f*a),2);
            // Interlocking loops, drawn only in the gaps between the faces.
            for(float d=75;d<len-68;d+=30){
                Border(R(x+d,LinkY-8,39,16),Alpha(Ink,a),Alpha(color,.96f*a),8,3);
                Box(R(x+d-7,LinkY-2,22,4),Alpha(color,a),2);
            }
            float mid=x+spacing*.5f;
            if(motion){
                float px=x+flow*spacing;
                Diamond(px,LinkY,19,Alpha(color,.52f*a));
                Diamond(px,LinkY,10,Alpha(Ivory,a));
            }
            if(span>.64f){
                Diamond(mid,LinkY,33,Alpha(color,a));
                Diamond(mid,LinkY,28,Alpha(Ink,.96f*alpha));
                Chevron(new Vector2(mid,LinkY),Resolving?-1:1,Alpha(color,alpha),8);
            }
        }

        void DrawLinkCard(int index,float x,float t,float alpha,bool cause)
        {
            var link=replies[index];
            bool active=index==currentLink;
            bool select=active&&!Sealing;
            bool done=Resolving&&index>currentLink;
            string status=OutcomeAt(index);
            Color owner=Team(link.side);
            Color tone=ChainTone(status,owner);
            float enter=active&&Attaching?EaseOut(t/.36f):1;
            float pulse=select&&Resolving?Sin(Mathf.PI*Ease(0,.56f,t)):0;
            float height=Sealing?289:select?335+10*pulse:cause?291:done?246:268;
            float y=LinkY+(1-enter)*51f+(done&&!cause?14:0);
            var face=FaceRect(new Vector2(x,y),height*(.82f+.18f*enter));
            chainRects[index-paintedStart]=face;
            var color=cause?ChainTone(OutcomeAt(currentLink),Sun):tone;
            float a=alpha*(done&&!cause?.60f:1);
            if(active||cause){
                Box(R(face.xMin-22,y-height*.25f,3,height*.50f),Alpha(color,.52f*a),1);
                Box(R(face.xMax+19,y-height*.25f,3,height*.50f),Alpha(color,.52f*a),1);
            }
            FlatPrint(link.id,face,(1-enter)*(link.side==0?-9:9),a,color,select||cause?.93f:.12f);
            if(status=="negated"||status=="lost"||status=="ended"){
                var shade=Alpha(Ink,.56f*alpha);
                Box(face,shade,9);
                if(status=="negated"){
                    float cross=active?Ease(.19f,.31f,t):1;
                    float dx=face.width*.45f,dy=face.height*.21f;
                    for(int dir=-1;dir<=1;dir+=2){
                        var from=new Vector2(x-dx,y-dir*dy);
                        var to=Vector2.Lerp(from,new Vector2(x+dx,y+dir*dy),cross);
                        Stroke(from,to,Alpha(Ink,a),18);
                        Stroke(from,to,Alpha(tone,a),10);
                    }
                }else{
                    var label=R(x-92,y-25,184,50);
                    Border(label,Alpha(Ink,a),Alpha(tone,a),8,2);
                    Mid(Inset(label,6),status=="lost"?"Mất mục tiêu":"Chưa xử lý",18,Alpha(tone,a),Face.Bold,12);
                }
            }
            // The numbered tab sits on the same corner throughout both phases.
            var badge=R(face.xMin-17,face.yMax-42,60,52);
            Border(badge,Alpha(owner,alpha),Alpha(Ink,alpha),12,4);
            Mid(badge,(index+1).ToString(),30,Alpha(Ink,alpha),Face.Number,18);
            var tag=R(x-115,570,230,36);
            if(status!=null)Box(tag,Alpha(tone,.11f*alpha),9);
            string labelText=status=="negated"?"Bị chặn":status=="applied"?"Đã áp dụng":
                 status=="ended"?"Chưa xử lý":link.side==0?"BẠN":"ĐỐI THỦ";
            Mid(tag,labelText,18,Alpha(status=="lost"?owner:status=="ended"?Pale:tone,alpha),Face.Bold,12);
        }

        void DrawExplanation(string outcome,Color accent,float alpha)
        {
            var link=replies[currentLink];
            int source=ResultSource;
            var color=ChainTone(outcome,accent);
            var panel=R(213,646,1174,145);
            Border(panel,Alpha(Night,alpha),Alpha(color,.48f*alpha),17,2);
            Box(R(213,669,6,99),Alpha(color,alpha),3);
            if(Sealing){
                Mid(R(258,665,1084,47),VisibleLinks==1?"Không đáp trả":"Mắt xích cuối được xử lý trước",30,
                    Alpha(Ivory,alpha),Face.Bold,18);
                Mid(R(262,718,1076,45),"#"+VisibleLinks+"   "+db.Name(link.id),24,Alpha(accent,alpha),Face.Bold,15);
                return;
            }
            var owner=Team(link.side);
            Border(R(249,681,83,75),Alpha(Ink,alpha),Alpha(owner,alpha),13,2);
            Mid(R(249,681,83,75),"#"+(currentLink+1),30,Alpha(owner,alpha),Face.Bold,18);
            Text(R(355,661,442,30),link.side==0?"Bạn":"Đối thủ",17,Alpha(owner,alpha),Face.Bold);
            Text(R(355,688,447,56),db.Name(link.id),28,Alpha(Ivory,alpha),Face.Bold,TextAnchor.MiddleLeft,true,16,true);
            string phrase=Resolving?LinkResult(link,outcome):Activation(link);
            Text(R(355,748,447,31),phrase,20,Alpha(color,alpha),Face.Bold,TextAnchor.MiddleLeft,false,13);
            Box(R(826,667,2,104),Alpha(color,.28f*alpha),1);
            if(source>0){
                var reason=replies[source-1];
                Chevron(new Vector2(827,719),-1,Alpha(color,alpha),14);
                Text(R(867,668,262,35),"Nguyên nhân",18,Alpha(color,alpha),Face.Bold);
                Text(R(1134,668,214,35),reason.side==0?"Bạn":"Đối thủ",17,Alpha(Team(reason.side),alpha),
                    Face.Bold,TextAnchor.MiddleRight,false,12);
                Text(R(867,707,481,65),"#"+source+"   "+db.Name(reason.id),25,Alpha(Ivory,alpha),
                    Face.Bold,TextAnchor.MiddleLeft,true,15,true);
                return;
            }
            string detail;
            if(outcome=="lost")detail="Mục tiêu không còn hợp lệ.";
            else if(outcome=="ended")detail="Ván đã kết thúc.";
            else if(outcome=="negated")detail="Bị chặn";
            else if((link.verb=="trigger"||link.verb=="hand"||link.verb=="open"||link.verb=="cast")&&
                    (uint)link.id<(uint)db.cards.Length)detail=db.cards[link.id].text;
            else detail=Attaching?"Chờ đáp trả":Activation(link);
            Text(R(866,660,481,116),detail,20,Alpha(Ivory,alpha),Face.Plain,TextAnchor.MiddleLeft,true,13);
        }
    }
}

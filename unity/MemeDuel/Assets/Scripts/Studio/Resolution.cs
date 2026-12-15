using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        void DrawResponse()
        {
            if(replies.Count==0)return;
            float t=replyTime;
            float opacity=Ease(0,.11f,t)*(1-Ease(replyLength-.157f,replyLength,t));
            var current=replies[currentLink];
            var accent=Team(current.side);
            Box(R(0,0,1600,900),C(0x04091f,.86f*opacity));
            float distance=Mathf.Min(245,1100f/Mathf.Max(1,replies.Count-1));
            float height=Mathf.Min(294,1.67f*distance);
            bool resolve=wasReply&&t>=.65f;
            var heading=resolve?"GIẢI CHUỖI":replies.Count==1?"MỞ CHUỖI":"ĐÁP TRẢ";
            Mid(R(331,114,938,75),heading,51,Alpha(Ivory,opacity),Face.Smash);
            var tagline=resolve?"Từ mắt xích cuối về đầu":(current.side==0?"Bên bạn":"Đối thủ")+" thêm mắt xích "+(currentLink+1);
            Mid(R(344,188,912,37),tagline,18,Alpha(accent,opacity));
            float beat=resolve?Mathf.Repeat((t-.65f)/.39f,1):Ease(.06f,.24f,t);
            float left=800-distance*(replies.Count-1)*.5f;
            // The direction of the trace changes when the order of resolution reverses.
            for(int j=0;j<replies.Count-1;j++){
                float x=left+j*distance;
                bool applied=resolve&&j>=currentLink;
                var light=applied?Sun:Team(replies[j+1].side);
                float progress=resolve?1-beat:Mathf.Repeat(t*2.5f,1);
                Box(R(x,410,distance,14),Alpha(light,.19f*opacity),5);
                Box(R(x,415,distance,4),Alpha(light,.76f*opacity),1);
                Diamond(x+distance*progress,417,13,Alpha(Ivory,opacity));
            }
            for(int j=0;j<replies.Count;j++){
                var e=replies[j];
                var c=Team(e.side);
                float x=left+j*distance;
                bool selected=j==currentLink;
                bool off=resolve&&j>currentLink;
                bool cancel=resolve && j>=currentLink && stopped.Contains(j);
                float zoom=selected?1.085f+(resolve?.065f*Sin(beat*Mathf.PI):0):.84f;
                float v=(j==replies.Count-1?Ease(0,.18f,t):1);
                float y=416+(1-v)*78+(off?34:selected?-8:16);
                var face=FaceRect(new Vector2(x,y),height*zoom*(.8f+.2f*v));
                float a=opacity*(off?.44f:1);
                FlatPrint(e.id,face,(1-v)*13,a,c,selected?1:.15f);
                // Place the chain index just outside the upper corner of each print.
                float side=Mathf.Clamp(face.width*.27f,18,39);
                var chip=new Vector2(face.xMin+side*.15f,face.yMin-side*.36f);
                Diamond(chip.x,chip.y,side+6,Alpha(Ink,a));
                Diamond(chip.x,chip.y,side,Alpha(c,a));
                Mid(Central(chip,side*1.17f,side*1.2f),(j+1).ToString(),Mathf.CeilToInt(side*.73f),Alpha(Ink,a),Face.Number,10);
                if(cancel){
                    Stroke(new Vector2(face.xMin-6,y-38),new Vector2(face.xMax+6,y+38),Alpha(Ink,a),18);
                    Stroke(new Vector2(face.xMin-6,y+38),new Vector2(face.xMax+6,y-38),Alpha(Ink,a),18);
                    Stroke(new Vector2(face.xMin-6,y-38),new Vector2(face.xMax+6,y+38),Alpha(Rose,a),10);
                    Stroke(new Vector2(face.xMin-6,y+38),new Vector2(face.xMax+6,y-38),Alpha(Rose,a),10);
                }
                if(visibleTag(replies.Count)){
                    var tag=cancel?"BỊ CHẶN":off?"ĐÃ XỬ LÝ":e.side==0?"BẠN":"ĐỐI THỦ";
                    Mid(R(x-distance*.48f,591,distance*.96f,32),tag,15,Alpha(cancel?Rose:c,opacity),Face.Bold,11);
                }
            }
            var banner=R(382,652,836,105);
            Box(banner,Alpha(Ink,opacity),13);
            Box(R(398,652,804,3),Alpha(accent,opacity),1);
            Mid(R(411,666,778,47),db.Name(current.id),33,Alpha(Ivory,opacity),Face.Smash,18);
            string state=resolve?(stopped.Contains(currentLink)?"Bị chặn":"Đang xử lý"):
                current.verb=="hand"?"Đáp trả từ tay":current.verb=="attack"?"Tuyên bố tấn công":"Kích hoạt";
            Mid(R(411,717,778,28),"Mắt xích "+(currentLink+1)+"   /   "+state,17,Alpha(accent,opacity));
        }
        static bool visibleTag(int count)=>count<11;

        void DrawEnding()
        {
            float t=OutroTime;
            float opacity=Ease(0,.21f,t)*(1-Ease(endingLength-.31f,endingLength,t));
            var accent=goalView.winner==0?Mint:Rose;
            if(sealVictory){DrawSeal(t,opacity,accent);return;}
            Box(R(0,0,1600,900),C(0x04081f,.62f*opacity));
            {
                var saved=GUI.matrix;
                var center=new Vector2(800,425);
                G.Rotate(-3,center);
                float x=800+(1-opacity)*(t<.26f?350:-350);
                Box(R(x-600,334,1200,184),Alpha(Ink,.97f*opacity),14);
                Box(R(x-600,334,853,5),Alpha(accent,opacity),3);
                Box(R(x-252,513,852,5),Alpha(accent,opacity),3);
                Racing(x-498,395,59,Alpha(accent,opacity));
                Racing(x+379,395,59,Alpha(accent,opacity));
                Mid(R(x-320,349,640,104),Shot.kind=="attack"?"ĐÒN QUYẾT ĐỊNH":"HẾT ĐIỂM GỐC",59,Alpha(Ivory,opacity),Face.Smash,35);
                int defeated=1-goalView.winner;
                Mid(R(x-370,449,740,54),(defeated==0?"BẠN":"ĐỐI THỦ")+"    /    0 LP",27,Alpha(accent,opacity),Face.Bold);
                GUI.matrix=saved;
                Stardust(center,Mathf.Clamp01(t/endingLength),.85f,665,false);
            }
        }
    }
}

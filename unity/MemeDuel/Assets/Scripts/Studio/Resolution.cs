using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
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

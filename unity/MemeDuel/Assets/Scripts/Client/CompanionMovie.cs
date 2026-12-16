using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Record the player itself. Orbit uses the same threshold, clamping
        // and input scale as dragging in Xem gần, with no cuts to a render.
        IEnumerator TurnSample(float yaw,float tilt,int duration)
        {
            mateStart=new Vector2(800-yaw/.92f,426);
            mateDragged=false;mateAngles=new Vector2(stage.spin,stage.MateElevation);
            for(int k=0;k<=duration;k++){
                float t=Mathf.SmoothStep(0,1,k/(float)duration);
                tip=mateStart+new Vector2(yaw*t/.46f,-(tilt-mateAngles.y)*t/.21f);
                cursorOpacity=Mathf.Clamp01(Mathf.Min(1f+k,duration-k)*.18f);
                G.Probe=tip;DragMate(tip);yield return Drawn;
            }
            cursorOpacity=0;G.Probe=noPointer;
        }
        IEnumerator CompanionMovie()
        {
            Mark("Mướp, Bit, Yuzu và Quạc");
            Change(Place.Mascots);yield return Frames(31);
            foreach(int i in new[]{0,1,2,3}){
                yield return ShowControl("Thử "+DuelStage.Names[i],-1,9,3);
                yield return Frames(28);
            }
            Mark("Bốn bộ sân");
            yield return ShowControl("Bộ sân");yield return Frames(42);
            for(int i=0;i<4;i++){
                int id=DuelStage.PackPet(i);
                Mark(DuelStage.Names[id]+" · "+DuelStage.StandName(i));
                if(i!=0)yield return ShowControl("Thử "+DuelStage.Names[id]);
                yield return ShowControl("Xem gần");
                yield return Follow(new Vector2(798,392),"chào",10,2);
                yield return Frames(20);
                yield return TurnSample(i%2==0?62:-56,38,34);
                yield return ShowControl("Thử bệ",-1,9,2);
                yield return Frames(18);
                yield return TurnSample(i%2==0?-73:67,17,37);
                yield return Frames(14);
                if(i==2){
                    Mark("Thử bệ trên sân của mình");
                    yield return ShowControl("Sân của bạn");yield return Frames(17);
                    yield return ShowControl("Thử bệ");yield return Frames(17);
                    yield return ShowControl("Theo bộ");yield return Frames(24);
                }
                yield return ShowControl("Về danh sách",-1,10,2);
                yield return Frames(13);
            }
            Mark("Luna · Dùng trọn bộ Trạm quỹ đạo");
            yield return ShowControl("Dùng trọn bộ");yield return Frames(54);
            Verify(profile.familiar==7&&profile.skin==3,"choose Luna pack");
            yield return ShowControl("Thử Mực");
            yield return ShowControl("CHỌN MỰC");yield return Frames(44);
            Verify(profile.familiar==6&&profile.skin==3,"mix and match");
            Mark("Mực ở Trạm quỹ đạo, Lân ở Phố đèn lồng");
            yield return ShowControl("Xem thử sân");
            yield return TrialStyle(FieldName(1),false);
            yield return Frames(23);
            yield return TapSeatTest(0,false,16);
            yield return TapSeatTest(0,true,15);
            yield return TapSeatTest(1,false,22);
            yield return ShowControl("Góc thấp");
            yield return PreviewPan(187,-79,58);
            yield return ShowControl("Quay lại");
            yield return Frames(19);
            Mark("Đang đấu · Chạm bệ và linh thú");
            yield return DragSetup("duo",0);
            match.mine=6;match.rival=5;Apply();
            yield return SettleTable();yield return Frames(29);
            yield return TapSeatTest(0,false,25);
            yield return TapSeatTest(1,true,18);
            yield return TapSeatTest(1,false,25);
            yield return ShowDrag(CardPoint(0),stage.SlotBounds(stage.Find(Zone.Unit,0,1)).center);
            int action=Offered("summon");
            yield return Frames(18);
            yield return ShowControl("drop/"+action);
            yield return SettleTable();yield return Frames(25);
            Verify(Board.rev==1,"one duel action");
            profile.familiar=7;profile.skin=3;
            yield return RecordProbe("hit-heavy","Luna đỡ đòn trực tiếp");
            profile.familiar=5;profile.skin=1;
            yield return RecordProbe("hit-final","Lân · Đòn quyết định");
            yield return Frames(32);
        }
    }
}

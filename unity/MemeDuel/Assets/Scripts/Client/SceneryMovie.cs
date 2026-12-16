using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Every scene and sound is captured from the playable build. Use a
        // normal gesture to orbit and the real pointers for every activation.
        IEnumerator SceneryMovie()
        {
            Mark("Bốn sân đấu • Hai nửa sân độc lập");
            Change(Place.Mascots);yield return Frames(17);
            yield return ShowControl("Xem thử sân");
            yield return Frames(34);
            Mark("Mái ngói, hiên đèn và góc nhìn thấp");
            yield return TryOrnament(11,28);
            yield return ShowControl("Góc thấp");
            yield return Frames(19);
            yield return TryOrnament(11,21);
            yield return PreviewPan(164,12,53);
            yield return ShowControl("Xem gần");
            yield return Frames(22);
            yield return TryOrnament(11,8);
            yield return PreviewPan(205,47,56);
            yield return ShowControl("Phát lại");
            yield return PreviewPan(-235,-62,51);
            Mark("Phố đèn lồng • Cá chép và đèn hoa sen");
            yield return ShowControl("gallery/9");
            yield return TryOrnament(9,35);
            yield return PreviewPan(120,69,27);
            yield return TryOrnament(9,32);
            yield return ShowControl("Trở về sân");
            yield return ShowControl("Góc mặc định");
            foreach(int i in new[]{6,7,8,10})yield return TryOrnament(i,16);

            Mark("Toàn cầu • Máy gắp thú và bốn món đồ chơi");
            yield return TryOrnament(5,31);
            yield return ShowControl("Xem gần");
            yield return Frames(16);
            yield return TryOrnament(5,38);
            yield return PreviewPan(121,68,32);
            yield return ShowControl("Phát lại");
            yield return Frames(42);
            yield return ShowControl("Trở về sân");
            foreach(int i in new[]{0,1,2,3,4})yield return TryOrnament(i,16);

            Mark("Vịnh san hô • Guồng nước, vịt và rương báu");
            yield return TrialStyle(FieldName(2),true);
            yield return Frames(21);
            yield return TrialStyle(FieldName(3),false);
            yield return Frames(27);
            yield return TryOrnament(5,20);
            yield return ShowControl("Xem gần");
            yield return TryOrnament(5,11);
            yield return PreviewPan(167,28,38);
            yield return ShowControl("gallery/2");
            yield return TryOrnament(2,25);
            yield return ShowControl("gallery/3");
            yield return TryOrnament(3,39);
            yield return ShowControl("Trở về sân");
            foreach(int i in new[]{0,1,4})yield return TryOrnament(i,16);

            Mark("Trạm quỹ đạo • Cổng sao và bệ phóng");
            foreach(int i in new[]{10,6,7,11})yield return TryOrnament(i,18);
            yield return ShowControl("Xem gần");
            yield return TryOrnament(11,9);
            yield return PreviewPan(-129,43,39);
            yield return ShowControl("gallery/8");
            yield return TryOrnament(8,34);
            yield return ShowControl("gallery/9");
            yield return TryOrnament(9,35);
            yield return ShowControl("Trở về sân");
            yield return ShowControl("Góc thấp");
            yield return PreviewPan(156,-37,49);
            yield return ShowControl("Dùng sân này");
            Verify(profile.skin==2,"preview saves the player's half only");

            Mark("Trong ván đấu • Chạm vào góc sân rồi kéo bài");
            yield return DragSetup("duo",0);
            yield return SettleTable();
            yield return Frames(27);
            yield return TryOrnament(2,25);
            yield return ShowControl("Góc toàn sân");
            yield return TryOrnament(11,26);
            yield return TryOrnament(5,24);
            yield return ShowControl("Trở về sân");
            yield return ShowDrag(CardPoint(0),stage.SlotBounds(stage.Find(Zone.Unit,0,1)).center);
            var action=Offered("summon");
            yield return Frames(22);
            yield return ShowControl("drop/"+action);
            yield return SettleTable();
            Verify(Board.rev==1,"movie carried out exactly one game action");
            yield return Frames(43);
        }
    }
}

using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool RoomInterrupted=>NetworkMatch&&LinkDown&&frames.Count==0&&!Board.Over;
        void NetworkBanner()
        {
            if(!NetworkMatch||RoomInterrupted||stage.FullOverlay||stage.Spotlight||showResult||dealing)return;
            var text=orderSent?"ĐANG GỬI…":roomPing>=0?"LAN  ·  "+(roomPing==0?"<1":roomPing.ToString())+" ms":"LAN  ·  ĐÃ NỐI";
            Border(R(26,842,254,37),Ink,Thin,8);
            Diamond(46,860,5,orderSent?Sun:Mint);
            Text(R(59,842,132,37),text,14,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,11);
            Right(R(188,842,80,37),"VÁN "+roomRound,13,Mint);
        }
        void BrokenLink()
        {
            Box(R(0,0,1600,900),C(0x03071d,.76f));
            Border(R(413,269,774,359),Panel,recovering?Sun:Thin,19,2);
            int left=Mathf.Max(0,Mathf.CeilToInt(rejoinUntil-Time.realtimeSinceStartup));
            Mid(R(456,305,688,68),recovering?"ĐANG NỐI LẠI   ·   "+left+" s":"ĐÃ NGẮT KẾT NỐI",34,recovering?Sun:Ivory,Face.Smash);
            Text(R(473,399,654,85),recovering
                ?"Giữ trò chơi mở trên cả hai máy. Khi mạng trở lại, hai bên sẽ tiếp tục từ nước đã xác nhận."
                :roomProblem??"Phòng đã đóng.",20,Pale,Face.Plain,TextAnchor.MiddleCenter,true,16);
            if(Button(R(562,515,476,63),recovering?"Rời phòng":"Về sảnh",null,true,18)){
                if(recovering)Pop(Overlay.LeaveRoom);else Home();
            }
        }
        void RoomMenu()
        {
            Sheet(R(501,133,598,640),"PHÒNG LAN    /    VÁN "+roomRound);
            if(Button(R(548,250,503,58),"TRỞ LẠI BÀN",Mint,true,20,true))ClosePopup();
            if(Button(R(548,326,244,53),"Cách chơi"))Pop(Overlay.Help);
            if(Button(R(808,326,243,53),"Tùy chọn"))Pop(Overlay.Options);
            if(Button(R(548,399,503,53),"Nhật ký trận đấu")){logPage=0;Pop(Overlay.Log);}
            if(Button(R(548,472,503,53),"Xem khu loại đối thủ"))OpenPile(1,Zone.Out);
            if(Button(R(548,547,503,53),"Xin thua ván này",Sun,RoomInput&&!Board.Over,18))Pop(Overlay.Surrender);
            if(Button(R(548,619,503,53),"Rời phòng"))Pop(Overlay.LeaveRoom);
            Mid(R(545,694,510,46),"Người kia vẫn có thể chơi khi bạn mở menu.",16,Pale);
        }
        void NextRoundPanel()
        {
            if(lan==null){
                Mid(R(449,511,703,70),roomProblem??"Người kia đã rời phòng.",18,Pale);
                if(Button(R(452,617,696,57),"Về sảnh"))Home();
                return;
            }
            bool canChange=!myReady&&RoomInput;
            if(Arrow(R(452,515,54,53),-1,canChange))roomDeck=(roomDeck+db.PlayCount-1)%db.PlayCount;
            if(Arrow(R(1094,515,54,53),1,canChange))roomDeck=(roomDeck+1)%db.PlayCount;
            Mid(R(516,511,568,55),db.PlayDeck(roomDeck).name+(db.IsCurated(roomDeck)?"   /   Đủ ảnh":"   /   Bộ mẫu"),23,Ivory,Face.Smash,15);
            string label=recovering?"Đang nối lại…":theirReady?"Người kia đã sẵn sàng":
                myReady?"Đã chọn bộ. Đợi bạn đấu…":"Tái đấu sẽ đổi người đi trước";
            Mid(R(456,566,689,40),label,16,theirReady?Mint:Pale);
            if(Button(R(452,621,391,61),myReady?"Đã sẵn sàng":"TÁI ĐẤU",Mint,canChange,21,true))RequestRematch();
            if(Button(R(861,621,287,61),"Rời phòng"))Home();
        }
    }
}

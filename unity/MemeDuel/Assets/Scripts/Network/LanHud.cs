using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool RoomInterrupted=>NetworkMatch&&LinkDown&&frames.Count==0&&!Board.Over;
        int RejoinSeconds=>Mathf.Max(0,Mathf.CeilToInt(rejoinUntil-Time.realtimeSinceStartup));
        string RejoinLabel=>"ĐANG NỐI LẠI   ·   "+RejoinSeconds+" s";
        const string PendingResultWarning="Chưa có xác nhận từ máy đối thủ. Nếu bạn rời ngay, người kia có thể bỏ lỡ kết quả cuối ván.";
        bool RoomStarting=>page==Place.Rooms&&(recovering||frames.Count>0);
        bool UnseenRoomResult=>ResultKnown&&(!NetworkMatch||!showResult&&!stage.FullOverlay);
        const string ConfirmingMove="Đang xác nhận nước đi…";
        string RoomWait=>recovering?"Đang nối lại…":lan==null?"Đã ngắt kết nối":
            frames.Count>0?"Đang cập nhật bàn…":orderSent?ConfirmingMove:"Đối thủ đang chọn…";
        string RoomNotice(){
            bool modal=overlay!=Overlay.None&&overlay!=Overlay.Surrender;
            bool result=(modal||overlay==Overlay.Surrender&&LinkDown)&&UnseenRoomResult;
            if(recovering||lan==null)return (result?"ĐÃ CÓ KẾT QUẢ   ·   ":"")+
                (recovering?RejoinLabel:"ĐÃ NGẮT KẾT NỐI");
            if(result)return "ĐÃ CÓ KẾT QUẢ   ·   TRỞ LẠI BÀN ĐỂ XEM";
            if(RoomStarting)return "ĐÃ GHÉP PHÒNG   ·   VÁN ĐẤU ĐÃ BẮT ĐẦU";
            return modal&&frames.Count>0?"BÀN ĐẤU VỪA CẬP NHẬT":null;
        }
        void RoomNoticeStrip()
        {
            if(!NetworkMatch&&!RoomStarting)return;
            string label=RoomNotice();
            if(label==null)return;
            // Keep status visible above a modal, a cut-in or the initial deal.
            Border(R(505,5,590,31),Ink,LinkDown?Sun:Mint,8);
            Mid(R(517,5,566,31),label,15,LinkDown?Sun:Mint,Face.Bold,12);
        }
        void NetworkBanner()
        {
            if(!NetworkMatch||RoomInterrupted||showResult)return;
            if(LinkDown){RoomNoticeStrip();return;}
            if(stage.FullOverlay||stage.Spotlight||dealing)return;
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
            Mid(R(456,305,688,68),recovering?RejoinLabel:"ĐÃ NGẮT KẾT NỐI",34,recovering?Sun:Ivory,Face.Smash);
            Text(R(473,399,654,85),recovering
                ?"Giữ trò chơi mở trên cả hai máy. Khi mạng trở lại, hai bên sẽ tiếp tục từ nước đã xác nhận."
                :roomProblem??"Phòng đã đóng.",20,Pale,Face.Plain,TextAnchor.MiddleCenter,true,16);
            if(Button(R(562,515,476,63),recovering?"Rời phòng":"Về sảnh",null,true,18)){
                if(recovering)Pop(Overlay.LeaveRoom);else Home();
            }
        }
        string RoomDeckLabel(int index)=>db.IsCurated(index)?"Đủ ảnh":"Bộ mẫu";
        string RoomDeckLabels(bool host,int home,int away)=>
            "Bạn  ·  "+RoomDeckLabel(host?home:away)+"        /        Đối thủ  ·  "+RoomDeckLabel(host?away:home);
        void RoomMenu()
        {
            Sheet(R(501,133,598,665),"PHÒNG LAN    /    VÁN "+roomRound);
            Mid(R(531,222,538,32),roomDeckLabels,16,Pale,Face.Bold);
            if(Button(R(548,259,503,55),"TRỞ LẠI BÀN",Mint,true,20,true))ClosePopup();
            if(Button(R(548,326,244,53),"Cách chơi"))Pop(Overlay.Help);
            if(Button(R(808,326,243,53),"Cài đặt"))Pop(Overlay.Options);
            if(Button(R(548,399,247,53),"Nhật ký trận đấu",null,true,16))OpenLog();
            if(Button(R(805,399,246,53),"Xem bộ của bạn",null,StartingList!=null,16))ViewStartingList();
            if(Button(R(548,472,503,53),"Xem khu loại đối thủ"))OpenPile(1,Zone.Out);
            if(Button(R(548,547,503,53),"Xin thua ván này",Sun,RoomInput&&!Board.Over,18))Pop(Overlay.Surrender);
            if(Button(R(548,619,503,53),"Rời phòng"))Pop(Overlay.LeaveRoom);
            string status=recovering?"Giữ phòng mở trên cả hai máy để nối lại.":
                lan==null?(UnseenRoomResult?"Đã ngắt kết nối. Trở lại bàn để xem kết quả.":"Kết nối với người kia đã đóng."):
                AwaitingReceipt?"Đang chờ xác nhận từ máy đối thủ.":
                UnseenRoomResult?"Trở lại bàn để xem kết quả ván này.":
                frames.Count>0?"Trở lại bàn để xem cập nhật mới nhất.":
                Board.Over?"Trở lại bàn để xem kết quả.":"Người kia vẫn có thể chơi khi bạn mở menu.";
            Mid(R(538,683,524,43),status,16,LinkDown||AwaitingReceipt?Sun:Pale);
            Border(R(548,735,503,42),Ink,Thin,9);
            Mid(R(558,735,483,42),roomCheck,18,Mint,Face.Bold);
        }
        void SurrenderPrompt()
        {
            if(RoomInput&&!Board.Over&&!ResultKnown){
                Confirm("Xin thua ván này?","Đối thủ thắng ván này. Hai người vẫn có thể đổi bộ bài và tái đấu.","Xin thua",Concede);
                return;
            }
            // A confirmation is tied to the position that was visible when
            // the player opened it. Never submit a surrender on a newer one.
            bool ended=ResultKnown||Board.Over;
            Sheet(R(449,269,702,354),ended?"Ván đấu đã kết thúc":LinkDown?"Kết nối gián đoạn":"Bàn vừa thay đổi");
            string message=ended?"Đã có kết quả trong lúc bạn mở menu. Yêu cầu xin thua chưa được gửi.":
                LinkDown?"Yêu cầu xin thua chưa được gửi. Hãy xem lại bàn khi kết nối trở lại.":
                "Đã có nước mới. Hãy xem lại bàn rồi chọn Xin thua nếu bạn vẫn muốn nhường ván.";
            Para(R(496,389,606,117),message,21,Pale,Face.Plain,17);
            if(Button(R(493,519,609,58),ended?"Xem kết quả":"Trở lại bàn",Mint,true,19))
                overlay=returnTo=Overlay.None;
        }
        void RematchDeck(bool canChange)
        {
            // Arrows stay inside the chosen list, even at the first/last deck.
            // Only the group button can take a player out of the verified set.
            bool full=db.IsCurated(roomDeck);
            int start=full?db.decks.Length:0;
            int count=full?db.curated.Length:db.decks.Length;
            int index=roomDeck-start;
            if(Arrow(R(452,513,52,52),-1,canChange))PickRoomDeck(start+(index+count-1)%count);
            if(Arrow(R(882,513,52,52),1,canChange))PickRoomDeck(start+(index+1)%count);
            Mid(R(510,504,366,36),db.PlayDeck(roomDeck).name,22,Ivory,Face.Smash,15);
            Mid(R(510,540,366,26),RoomDeckLabel(roomDeck)+"   ·   "+(roomDeck-start+1)+" / "+count,16,full?Mint:Pale);
            if(Button(R(950,513,198,52),"Sang "+(full?StockLabel:FullArtLabel),null,canChange,16))
                PickRoomDeck(LastRoomDeck(!full));
        }
        void NextRoundPanel()
        {
            if(lan==null){
                string message=roomProblem??"Người kia đã rời phòng.";
                if(ReceiptMissing)message+=" Chưa rõ người kia đã nhận kết quả chưa.";
                Text(R(449,511,703,80),message,18,Pale,Face.Plain,TextAnchor.MiddleCenter,true,14);
                if(Button(R(452,617,696,57),"Về sảnh"))Home();
                return;
            }
            bool canChange=CanPickAgain;
            RematchDeck(canChange);
            string label=recovering?RejoinLabel:AwaitingReceipt?"Đang gửi kết quả. Hãy giữ phòng mở.":
                orderSent?"Đang xác nhận bộ bài…":retryVote?VoteAgain:theirReady?"Người kia đã sẵn sàng":
                myReady?"Đã chọn bộ. Đợi bạn đấu…":roomSeat==0?"Bạn đấu đã nhận kết quả. Ván sau đổi người đi trước.":"Tái đấu sẽ đổi người đi trước";
            Mid(R(456,566,689,40),label,16,recovering||AwaitingReceipt||retryVote?Sun:theirReady?Mint:Pale);
            if(Button(R(452,621,391,61),myReady?"Đã sẵn sàng":orderSent?"Đang gửi…":"TÁI ĐẤU",Mint,canChange,21,true))RequestRematch();
            if(Button(R(861,621,287,61),"Rời phòng")){
                if(AwaitingReceipt||recovering||myReady||orderSent||frames.Count>0)Pop(Overlay.LeaveRoom);
                else Home();
            }
        }
    }
}

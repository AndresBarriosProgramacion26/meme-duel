using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using RoomEvent=MemeDuel.LanTransport.Event;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        LanTransport lan;
        readonly Queue<RoomEvent> frames=new Queue<RoomEvent>();
        int roomRound,roomSeat,roomFirst=2,roomHomeSkin,roomAwaySkin,roomPing=-1;
        string roomDeckLabels,roomDigest,roomCheck;
        int catchUpFrames;
        enum RoomOrder { None, Play, Surrender, Rematch }
        RoomOrder roomOrder;
        // An outage can happen after submission and before the authoritative echo.
        // Keep only public coordinates. Never cache an action to retry on the wire.
        (RoomOrder order,int round,int rev) interrupted;
        bool retryVote;
        const string ChooseAgain="Đã nối lại. Nước vừa rồi chưa được ghi nhận. Hãy chọn lại.";
        const string CheckMoves="Đã nối lại. Bàn đã đổi. Xem Nhật ký trước khi đi tiếp.";
        const string ConcedeAgain="Đã nối lại. Ván vẫn tiếp tục. Bạn chưa xin thua.";
        const string VoteAgain="Chưa nhận yêu cầu tái đấu. Bấm TÁI ĐẤU để gửi lại.";
        static string RejoinAdvice((RoomOrder order,int round,int rev) pending,int round,int rev,bool over,bool ready)
        {
            if(pending.order==RoomOrder.None||round!=pending.round)return null;
            if(pending.order==RoomOrder.Rematch)return over&&!ready?VoteAgain:null;
            if(over)return null;
            if(pending.order==RoomOrder.Surrender)return ConcedeAgain;
            return rev==pending.rev?ChooseAgain:CheckMoves;
        }
        bool myReady,theirReady,recovering;
        bool orderSent=>roomOrder!=RoomOrder.None;
        // The last result may reach the transport many frames before the
        // board catches up, for example during a summon or a confirmation.
        (int round,int rev,int winner) roomResult,roomReceipt;
        bool ResultKnown=>roomResult.round>0;
        bool ReceiptMissing=>roomSeat==0&&ResultKnown&&roomReceipt!=roomResult;
        bool AwaitingReceipt=>lan!=null&&ReceiptMissing;
        bool CanPickAgain=>NetworkMatch&&Board.Over&&!myReady&&RoomInput;
        float pendingSince,rejoinUntil;
        string roomProblem;
        Move? sentMove;
        bool NetworkMatch=>roomRound>0;
        bool RoomLocked=>lan!=null||NetworkMatch||frames.Count!=0;
        bool RoomInput=>!NetworkMatch||lan!=null&&!orderSent&&!recovering&&frames.Count==0;
        bool LinkDown=>NetworkMatch&&(lan==null||recovering);

        void OpenRoom(bool host,string address,string invite,int port=0)
        {
            if(RoomLocked)return;
            roomProblem=null;
            roomSeat=host?0:1;roomHost=host;
            if(!host){
                roomProblem=LanAddress.InviteError(invite);
                if(roomProblem!=null)return;
            }
            try {
                RoomPerspective.Configure(db.cards);
                string deck=db.PlayDeck(roomDeck).id;
                lan=host?LanTransport.Listen(address,port,deck,roomFirst,profile.skin,profile.familiar)
                        :LanTransport.Connect(invite,deck,profile.skin,profile.familiar);
            }
            catch(DllNotFoundException){RoomFailed("Thiếu thư viện LAN. Hãy giải nén toàn bộ gói Windows.");}
            catch(EntryPointNotFoundException){RoomFailed("Thư viện LAN khác phiên bản. Hãy giải nén lại trò chơi.");}
            catch(Exception){RoomFailed("Không mở được kết nối. Kiểm tra địa chỉ và lời mời.");}
        }
        void ClearRoomOrder()
        {
            roomOrder=RoomOrder.None;sentMove=null;
        }
        void StopRoom(bool keepInvite=false)
        {
            lan?.Dispose();lan=null;frames.Clear();catchUpFrames=0;
            ConcealRoomCodes();
            roomInvite=roomIP=roomCode=null;
            if(!keepInvite)inviteField="";
            roomPing=-1;roomPort=0;roomRound=0;roomDeckLabels=roomDigest=roomCheck=null;
            roomResult=roomReceipt=default;
            recovering=myReady=theirReady=retryVote=false;interrupted=default;
            ClearRoomOrder();roomProblem=null;
        }
        void RoomFailed(string message)
        {
            if(!NetworkMatch&&frames.Count==0){
                if(page==Place.Rooms&&overlay==Overlay.LeaveRoom)ClosePopup();
                StopRoom(!roomHost&&page==Place.Rooms);roomProblem=message;return;
            }
            roomProblem=message;
            lan?.Dispose();lan=null;
            recovering=false;ClearRoomOrder();
            // The result of a completed round remains visible after the other person leaves.
            // Any final state already in the queue must still reach the table.
        }
        void BeginRoomRecovery(int remainingMs,int seconds)
        {
            recovering=true;
            // Older libraries only supply the whole-second field.
            float left=remainingMs>0?remainingMs*.001f:seconds;
            rejoinUntil=Time.realtimeSinceStartup+Mathf.Clamp(left,0,45);
            if(orderSent&&NetworkMatch)interrupted=(roomOrder,roomRound,Board.rev);
            roomPing=-1;ClearRoomOrder();
            ConcealRoomCodes();roomInvite=roomCode=roomIP=null;inviteField="";
        }
        void PollRoom()
        {
            try {
                if(isAudit&&holdRoomInbox)return;
                for(int i=0;i<12&&lan!=null;i++){
                    var e=lan.Poll();
                    if(e==null)break;
                    switch(e.kind){
                        case "hosting":
                            if(roomSeat!=0||NetworkMatch)throw new InvalidDataException();
                            roomInvite=e.invite;roomIP=e.ip;roomPort=e.port;roomCode=e.code;
                            invitationUntil=Time.realtimeSinceStartupAsDouble+Math.Max(0,e.remainingMs)*.001;
                            break;
                        case "state":
                            if(e.seat!=roomSeat||e.round<1||e.packet?.state==null||frames.Count>=64)throw new InvalidDataException();
                            if(e.round!=roomResult.round)roomResult=default;
                            var raw=e.packet.state;
                            if(raw.Over)roomResult=(e.round,raw.rev,raw.winner);
                            inviteField="";roomInvite=roomCode=roomIP=null;showCode=false;
                            // If the first ticket never reached the host, a retry joins
                            // a fresh room. Its first state legitimately has resumed=false.
                            if(e.resumed||recovering&&!NetworkMatch){
                                // Keep the decisions already received while a menu or a
                                // summon was open. Read them in order, without replaying
                                // old animations before the authoritative snapshot.
                                if(e.round==roomRound)catchUpFrames=frames.Count;
                                recovering=false;ClearRoomOrder();
                            }
                            frames.Enqueue(e);
                            break;
                        case "resultAck":
                            if(roomSeat!=0||!ResultKnown||roomResult!=(e.round,e.rev,e.winner))throw new InvalidDataException();
                            roomReceipt=roomResult;
                            break;
                        case "ping":roomPing=Math.Max(0,e.ms);break;
                        case "reconnecting":
                            BeginRoomRecovery(e.remainingMs,e.seconds);
                            break;
                        case "error":
                            ClearRoomOrder();
                            string explanation=e.error=="timeout"&&!NetworkMatch
                                ?"Đã hết thời gian chờ. Hãy tạo phòng mới hoặc xin lời mời mới."
                                :LanAddress.Explain(e.error);
                            if(e.fatal)RoomFailed(explanation);
                            else if(NetworkMatch){
                                if(e.error=="round"||e.error=="index"||e.error=="rev"||e.error=="turn")lan.Sync();
                                Tell(explanation);
                            }else roomProblem=explanation;
                            break;
                        default:throw new InvalidDataException();
                    }
                }
                if(frames.Count>0&&!dealing&&!stage.Busy&&overlay==Overlay.None){
                    bool catchUp=catchUpFrames>0;
                    if(catchUp)catchUpFrames--;
                    ApplyFrame(frames.Dequeue(),catchUp);
                }
                if(lan!=null&&orderSent&&frames.Count==0&&Time.realtimeSinceStartup-pendingSince>4){
                    pendingSince=Time.realtimeSinceStartup;
                    lan.Sync(); // An unanswered action is never replayed automatically.
                }
            }catch(Exception){
                frames.Clear();catchUpFrames=0;RoomFailed(LanAddress.Explain("protocol"));
                if(isAudit)throw;
            }
        }
        static bool RoomSurrender(Board view)=>view.Over&&view.reason=="Đầu hàng";
        void NoteRoomGap(int previousRev,Board view)
        {
            // A surrender clears the last command's cues and does not advance the revision.
            int missed=view.rev-previousRev-(RoomSurrender(view)?0:1);
            if(missed>0)AddHistory("Mất kết nối. Nhật ký thiếu "+missed+" nước đi.",LinkEvent);
        }
        void ConfirmRoomFrame(RoomEvent e,string digest)
        {
            // Packets queued behind a menu or animation must not advance the
            // code. Both the displayed revision and the code refer to Board.
            if(roomDigest!=digest){
                roomDigest=digest;
                roomCheck="Nước "+Board.rev+"     /     Mã bàn  "+PublicPosition.Short(digest);
            }
            if(isAudit)CheckRoomFrame(e,digest);
        }
        void ApplyFrame(RoomEvent e,bool catchUp)
        {
            if(e.first<0||e.first>1||e.round<roomRound||e.round>roomRound+1||
               (uint)e.homeSkin>=DuelStage.FieldCount||(uint)e.awaySkin>=DuelStage.FieldCount||
               !DuelFamiliar.Valid(e.homeFamiliar)||!DuelFamiliar.Valid(e.awayFamiliar))
                throw new InvalidDataException();
            int home=db.PlayIndex(e.home),away=db.PlayIndex(e.away);
            if(home<0||away<0)throw new InvalidDataException();
            bool mine=roomSeat==0;
            string digest=PublicPosition.Digest(e);
            var next=RoomPerspective.ForTable(e.packet,roomSeat);
            var view=next.state;
            var action=sentMove;
            myReady=mine?e.homeReady:e.awayReady;theirReady=mine?e.awayReady:e.homeReady;
            // Their vote can arrive after we sent ours, before the server has
            // seen it. Only clear our pending order when its own effect arrives.
            if(e.round!=roomRound||e.resumed||view.Over&&roomOrder!=RoomOrder.Rematch||
               roomOrder==RoomOrder.Rematch&&myReady||
               roomOrder==RoomOrder.Play&&view.rev!=Board.rev)ClearRoomOrder();
            if(e.round!=roomRound||myReady)retryVote=false;
            var advice=e.resumed?RejoinAdvice(interrupted,e.round,view.rev,view.Over,myReady):null;
            if(e.resumed)interrupted=default;
            if(e.round!=roomRound){
                if((NetworkMatch&&!Board.Over)||(view.rev!=0&&!e.resumed))throw new InvalidDataException();
                roomRound=e.round;
                roomHomeSkin=mine?e.homeSkin:e.awaySkin;
                roomAwaySkin=mine?e.awaySkin:e.homeSkin;
                roomDeck=mine?home:away;
                currentRoomRecipe=db.PlayDeck(roomDeck);
                roomDeckLabels=RoomDeckLabels(mine,home,away);
                roomInvite=roomIP=roomCode=null;inviteField="";roomPort=0;
                episode=-1;playingReplay=false;runAt=exampleId=-1;toastEnd=0;
                match=new MatchFile{
                    home=db.PlayDeck(roomDeck).name,away=db.PlayDeck(mine?away:home).name,
                    mine=mine?e.homeFamiliar:e.awayFamiliar,rival=mine?e.awayFamiliar:e.homeFamiliar,
                    first=mine?e.first:1-e.first
                };
                OpenMatch(next,false);
                ConfirmRoomFrame(e,digest);
                if(view.Over&&view.rev!=0)QueueSeal();
                if(view.rev==0)BeginDeal();
                audioBus.Cue("start");
                return;
            }
            if(view.rev<Board.rev||Board.Over&&!view.Over)throw new InvalidDataException();
            NoteRoomGap(Board.rev,view);
            if(!catchUp&&!RoomSurrender(view)&&view.rev==Board.rev+1){
                Observe(next,Board.actor==0?action:null);
            }else if(view.rev!=Board.rev||view.Over!=Board.Over||roomDigest!=digest){
                // A refreshed state without a new decision adds no duplicate cue.
                stage.CancelScene();packet=next;raisedIndex=-1;
                GUIReset();stage.ResetCompanions();stage.State(view);wait=.18f;Record(view);
                if(view.Over)QueueSeal();
            }
            ConfirmRoomFrame(e,digest);
            if(advice==VoteAgain)retryVote=true;
            else if(advice!=null){
                AddHistory(advice,LinkEvent);
                Tell(advice,5.5f);
            }else if(e.resumed&&!view.Over)Tell("Đã nối lại phòng. Tiếp tục từ lượt "+view.turn+".",2.6f);
        }
        bool MarkSent(bool sent,RoomOrder order)
        {
            if(!sent){Tell("Chưa gửi được. Đợi kết nối rồi thử lại.");return false;}
            if(order==RoomOrder.Rematch)retryVote=false;
            roomOrder=order;pendingSince=Time.realtimeSinceStartup;
            return true;
        }
        void PlayOnline(int index)
        {
            if(!RoomInput)return;
            if(MarkSent(lan.Play(roomRound,Board.rev,index),RoomOrder.Play)){
                sentMove=Board.actions[index];GUIReset();
            }
        }
        void RequestRematch()
        {
            if(!CanPickAgain)return;
            MarkSent(lan.Rematch(roomRound,db.PlayDeck(roomDeck).id),RoomOrder.Rematch);
        }
        void Concede()
        {
            if(!NetworkMatch||!RoomInput||Board.Over||ResultKnown){
                Tell("Bàn đấu vừa thay đổi. Kiểm tra lại trước khi xin thua.");return;
            }
            MarkSent(lan.Surrender(roomRound,Board.rev),RoomOrder.Surrender);
        }
    }
}

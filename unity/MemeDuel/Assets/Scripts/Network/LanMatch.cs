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
        int roomRound,roomSeat,roomFirst,roomHomeSkin,roomAwaySkin,roomPing=-1;
        bool myReady,theirReady,orderSent,recovering;
        float pendingSince,rejoinUntil;
        string roomProblem;
        Move? sentMove;
        bool NetworkMatch=>roomRound>0;
        bool RoomLocked=>lan!=null||NetworkMatch;
        bool RoomInput=>!NetworkMatch||lan!=null&&!orderSent&&!recovering&&frames.Count==0;
        bool LinkDown=>NetworkMatch&&(lan==null||recovering);

        void OpenRoom(bool host,string address,string invite,int port=0)
        {
            if(RoomLocked)return;
            roomProblem=null;
            roomSeat=host?0:1;roomHost=host;
            try {
                RoomPerspective.Configure(db.cards);
                string deck=db.decks[roomDeck].id;
                lan=host?LanTransport.Listen(address,port,deck,roomFirst,profile.skin,profile.familiar)
                        :LanTransport.Connect(invite,deck,profile.skin,profile.familiar);
            }
            catch(DllNotFoundException){RoomFailed("Thiếu thư viện LAN. Hãy giải nén toàn bộ gói Windows.");}
            catch(EntryPointNotFoundException){RoomFailed("Thư viện LAN khác phiên bản. Hãy giải nén lại trò chơi.");}
            catch(Exception){RoomFailed("Không mở được kết nối. Kiểm tra địa chỉ và lời mời.");}
        }
        void StopRoom()
        {
            lan?.Dispose();lan=null;frames.Clear();
            roomInvite=roomIP=roomCode=null;inviteField="";
            roomPing=-1;roomPort=0;roomRound=0;
            recovering=myReady=theirReady=orderSent=false;
            sentMove=null;showCode=false;roomProblem=null;
        }
        void RoomFailed(string message)
        {
            roomProblem=message;
            if(!NetworkMatch){StopRoom();roomProblem=message;return;}
            lan?.Dispose();lan=null;
            orderSent=recovering=false;sentMove=null;
            // The result of a completed round remains visible after the other person leaves.
            // Any final state already in the queue must still reach the table.
        }
        void PollRoom()
        {
            try {
                for(int i=0;i<12&&lan!=null;i++){
                    var e=lan.Poll();
                    if(e==null)break;
                    switch(e.kind){
                        case "hosting":
                            if(roomSeat!=0||NetworkMatch)throw new InvalidDataException();
                            roomInvite=e.invite;roomIP=e.ip;roomPort=e.port;roomCode=e.code;
                            break;
                        case "state":
                            if(e.seat!=roomSeat||e.round<1||frames.Count>=64)throw new InvalidDataException();
                            if(e.resumed){
                                if(e.round==roomRound)frames.Clear();
                                recovering=false;orderSent=false;sentMove=null;
                            }
                            frames.Enqueue(e);
                            break;
                        case "ping":roomPing=Math.Max(0,e.ms);break;
                        case "reconnecting":
                            recovering=true;rejoinUntil=Time.realtimeSinceStartup+Mathf.Clamp(e.seconds,1,90);
                            roomPing=-1;orderSent=false;sentMove=null;
                            break;
                        case "error":
                            orderSent=false;sentMove=null;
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
                if(frames.Count>0&&!dealing&&!stage.Busy&&overlay==Overlay.None)
                    ApplyFrame(frames.Dequeue());
                if(lan!=null&&orderSent&&frames.Count==0&&Time.realtimeSinceStartup-pendingSince>4){
                    pendingSince=Time.realtimeSinceStartup;
                    lan.Sync(); // An unanswered action is never replayed automatically.
                }
            }catch(Exception){
                frames.Clear();RoomFailed(LanAddress.Explain("protocol"));
                if(isAudit)throw;
            }
        }
        void ApplyFrame(RoomEvent e)
        {
            if(e.first<0||e.first>1||e.round<roomRound||e.round>roomRound+1||
               (uint)e.homeSkin>1||(uint)e.awaySkin>1||(uint)e.homeFamiliar>3||(uint)e.awayFamiliar>3)
                throw new InvalidDataException();
            int home=db.Preset(e.home),away=db.Preset(e.away);
            if(db.decks[home].id!=e.home||db.decks[away].id!=e.away)throw new InvalidDataException();
            bool mine=roomSeat==0;
            var next=RoomPerspective.ForTable(e.packet,roomSeat);
            CheckRoomFrame(e);
            var view=next.state;
            var action=sentMove;
            sentMove=null;orderSent=false;
            myReady=mine?e.homeReady:e.awayReady;theirReady=mine?e.awayReady:e.homeReady;
            if(e.round!=roomRound){
                if((NetworkMatch&&!Board.Over)||(view.rev!=0&&!e.resumed))throw new InvalidDataException();
                roomRound=e.round;
                roomHomeSkin=mine?e.homeSkin:e.awaySkin;
                roomAwaySkin=mine?e.awaySkin:e.homeSkin;
                roomDeck=mine?home:away;
                roomInvite=roomIP=roomCode=null;inviteField="";roomPort=0;
                episode=-1;playingReplay=false;runAt=exampleId=-1;toastEnd=0;
                match=new MatchFile{
                    home=db.decks[roomDeck].name,away=db.decks[mine?away:home].name,
                    mine=mine?e.homeFamiliar:e.awayFamiliar,rival=mine?e.awayFamiliar:e.homeFamiliar,
                    first=mine?e.first:1-e.first
                };
                OpenMatch(next,false);
                if(view.Over&&view.rev!=0)QueueSeal();
                if(view.rev==0)BeginDeal();
                audioBus.Cue("start");
                return;
            }
            if(view.rev<Board.rev||Board.Over&&!view.Over)throw new InvalidDataException();
            if(view.rev==Board.rev+1){
                Observe(next,Board.actor==0?action:null);
            }else if(view.rev!=Board.rev||view.Over!=Board.Over){
                // A reconnect can jump over unseen decisions. Do not invent moves, hidden
                // cards or replay data. Surrender also ends a match without advancing rev.
                stage.CancelScene();packet=next;raisedIndex=-1;
                GUIReset();stage.ResetCompanions();stage.State(view);wait=.18f;Record(view);
                if(view.Over)QueueSeal();
            }
            if(e.resumed)Tell("Đã nối lại phòng. Tiếp tục từ lượt "+view.turn+".",2.6f);
        }
        bool MarkSent(bool sent)
        {
            if(!sent){Tell("Chưa gửi được. Đợi kết nối rồi thử lại.");return false;}
            orderSent=true;pendingSince=Time.realtimeSinceStartup;
            return true;
        }
        void PlayOnline(int index)
        {
            if(!RoomInput)return;
            if(MarkSent(lan.Play(roomRound,Board.rev,index))){
                sentMove=Board.actions[index];GUIReset();
            }
        }
        void RequestRematch()
        {
            if(!NetworkMatch||!RoomInput||!Board.Over||myReady)return;
            MarkSent(lan.Rematch(roomRound,db.decks[roomDeck].id));
        }
        void Concede()
        {
            if(!NetworkMatch||!RoomInput||Board.Over)return;
            MarkSent(lan.Surrender(roomRound,Board.rev));
        }
    }
}

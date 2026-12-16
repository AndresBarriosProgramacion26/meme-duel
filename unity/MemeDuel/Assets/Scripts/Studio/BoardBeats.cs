using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using static MemeDuel.StudioModel;

namespace MemeDuel
{
    // One command is still one authoritative Rust revision. These short visual beats use
    // only successive public projections. A skip, seek or reload discards all transient state.
    internal sealed partial class DuelStage
    {
        readonly int[] lifeFrom=new int[2],lifeTo=new int[2];
        readonly List<ChainLink> replies=new List<ChainLink>(6);
        readonly HashSet<int> stopped=new HashSet<int>();
        readonly List<Removal> exits=new List<Removal>(10);
        Board goalView,previousView;
        float replyTime,replyLength,bodyLength,endingLength;
        int currentLink,lastLink;
        string deferredSound;
        bool drawPhase,turnBanner,phaseBanner,sealVictory,deadly,beganOutro,wasReply;
        readonly int[] gaining=new int[2];
        public bool Responding => Busy && replyTime<replyLength;
        public float BeatProgress=>Responding?replyTime/replyLength:Finale?OutroTime/endingLength:Mathf.Clamp01(Elapsed/Mathf.Max(.01f,touchAt));
        public int LinkNow=>Responding?currentLink+1:0;
        public int ReplyCount=>replies.Count;
        public bool Resolving=>Responding && wasReply;
        public bool Finale=>Busy&&!Responding&&beganOutro;
        public bool SealShown=>Finale&&sealVictory;
        // Show the selected frame once even if a slow update crosses the
        // whole contact window. The scene clock and the score keep running.
        bool sealContactFrame;
        public float OutroTime=>!Finale?0:sealVictory&&sealContactFrame?(float)SealSource.Hit:Elapsed-bodyLength;
        public float ActionTime=>Busy&&!Responding&&touchAt>0?Mathf.Clamp01(Elapsed/touchAt):0;
        public bool Striking=>Busy&&!Responding&&!Finale&&Shot.kind=="attack";
        public bool PhaseStroke=>Busy&&!Responding&&!Finale&&(phaseBanner||turnBanner);
        public bool CoversPlayArea(Vector2 point)
        {
            if(!Busy||reduced)return false;
            if(FullOverlay||Spotlight||Striking)return true;
            if(PhaseStroke&&R(240,310,1120,194).Contains(point))return true;
            return Shot.id>=0&&replyLength==0&&(Shot.kind=="spell"||Shot.kind=="trap"||Shot.kind=="cancel")&&
                R(509,196,582,552).Contains(point);
        }
        public bool FullOverlay=>Responding||Finale;
        public int LifeChange(int side)=>!Busy||Responding?0:lifeTo[side]-lifeFrom[side];
        public bool HideDraw(int side,int index)
        {
            if(!Busy||reduced||Finale||gaining[side]<=0)return false;
            int rank=goalView.sides[side].hand.Length-index;
            if(rank>gaining[side])return false;
            if(Responding)return true;
            if(Spotlight||dramatic)return false;
            return DrawProgress(gaining[side]-rank)<1;
        }
        void ClearBeats()
        {
            EndContact();
            CloseSeal();
            ShowWear(goalView);
            if(goalView!=null&&(attacker!=null||exits.Count!=0))State(goalView);
            previousView=goalView=null;
            attacker=defender=null;
            heldPiles=0;
            exits.Clear();
            replies.Clear();
            stopped.Clear();
            replyTime=replyLength=bodyLength=endingLength=0;
            deferredSound=null;beganOutro=sealVictory=deadly=turnBanner=phaseBanner=false;
            gaining[0]=gaining[1]=0;
        }
        // The final response can resolve in the same revision that announces it.
        // Include that public card. Never infer an unpublished response from an AI move.
        void PrepareBeats(Board before,Board next,bool full)
        {
            PrepareCounters();
            previousView=before;goalView=next;
            for(int side=0;side<2;side++){
                lifeTo[side]=next.sides[side].lp;
                lifeFrom[side]=before==null?lifeTo[side]:before.sides[side].lp;
            }
            if(reduced||before==null)return;
            ShowWear(before);
            drawPhase=false;
            foreach(var e in next.cues){
                if(e.kind=="draw"){gaining[e.side]++;drawPhase=true;}
                if(e.kind=="break"||e.kind=="exile"||e.kind=="return")QueueRemoval(e);
            }
            for(int i=0;i<2;i++){
                gaining[i]=Math.Min(gaining[i],Math.Min(5,next.sides[i].hand.Length));
            }
            // Search effects can draw and immediately use the card. Never assign
            // a flight to a card that was already on the player's hand.
            int fresh=0;
            var oldHand=before.sides[0].hand;
            var newHand=next.sides[0].hand;
            for(int i=newHand.Length-1;i>=0&&fresh<gaining[0];i--){
                int known=0,seen=0;
                for(int j=0;j<oldHand.Length;j++)if(oldHand[j]==newHand[i])known++;
                for(int j=0;j<=i;j++)if(newHand[j]==newHand[i])seen++;
                if(seen<=known)break;
                fresh++;
            }
            gaining[0]=fresh;
            turnBanner=before.turn!=next.turn;
            phaseBanner=!turnBanner&&before.phase!=next.phase;
            bool closes=before.chain.Length>0&&next.chain.Length==0;
            wasReply=closes;
            if(full && closes){
                replies.AddRange(before.chain);
                foreach(var e in next.cues){
                    if(e.kind=="trap" && e.id>=0){
                        replies.Add(new ChainLink{side=e.side,id=e.id,from=e.slot,verb=e.slot<0?"hand":"trigger"});
                        break;
                    }
                }
                if(replies.Count>1){
                    // Associate a cancellation with a specific occurrence, including mirror matches.
                    int top=replies.Count-1;
                    foreach(var e in next.cues){
                        if(e.kind!="cancel"||e.id<0)continue;
                        for(int j=top;j>=0;j--){
                            if(replies[j].id!=e.id||replies[j].side!=e.side)continue;
                            stopped.Add(j);top=j-1;break;
                        }
                    }
                    replyLength=.65f+replies.Count*.39f+.18f;
                }
            }else if(full && next.chain.Length>before.chain.Length){
                replies.AddRange(next.chain);
                replyLength=.57f;
            }
            lastLink=-1;
            currentLink=replies.Count-1;
            if(replyLength>0)sound?.Cue(closes?"trap":"chain");
            sealVictory=full&&Sealed(next);
            deadly=full&&next.Over&&!sealVictory&&next.winner>=0&&next.sides[1-next.winner].lp==0;
            endingLength=sealVictory?SealLength:deadly?1.30f:0;
        }
        void ScheduleSound(string kind)
        {
            if(replyLength>0)deferredSound=kind;
            else sound?.Cue(kind,kind=="charge"?Channel:0);
        }
        void TimeBeats(bool full)
        {
            if(!reduced){
                if(Shot.kind=="attack")Duration=Direct?(full?(deadly?1.91f:1.54f):.79f):full?(deadly?1.53f:1.12f):.63f;
                else if(turnBanner)Duration=full?1.24f:.49f;
                else if(phaseBanner&&!dramatic)Duration=Mathf.Max(Duration,full?.78f:.28f);
                else if(replyLength>0&&!wasReply)Duration=.10f;
                else if(Shot.kind=="spell"||Shot.kind=="trap"||Shot.kind=="cancel")Duration=full?.92f:.43f;
                else if(exits.Count>0)Duration=Mathf.Max(Duration,full?.78f:.4f);
                else if(drawPhase&&!dramatic)Duration=Mathf.Max(Duration,full?.71f:.34f);
                if((lifeFrom[0]!=lifeTo[0]||lifeFrom[1]!=lifeTo[1])&&full)
                    Duration=Mathf.Max(Duration,.86f);
                if(Shot.kind=="attack")StartStrike();
                if(exits.Count>0&&!dramatic)HoldGraves();
            }
        }
        void FinishTiming(){bodyLength=Duration;Duration+=endingLength;}
        bool PlayReply(ref float dt)
        {
            if(!Responding)return false;
            replyTime+=dt;
            int index=wasReply?Mathf.Clamp(replies.Count-1-(int)(Mathf.Max(0,replyTime-.65f)/.39f),0,replies.Count-1):replies.Count-1;
            if(wasReply&&replyTime>=.65f&&lastLink!=index){
                lastLink=index;
                sound?.Cue(stopped.Contains(index)?"trap":"flip");
            }
            currentLink=index;
            if(replyTime<replyLength)return true;
            dt=replyTime-replyLength;
            if(deferredSound!=null)ScheduleAfterReply();
            return false;
        }
        void ScheduleAfterReply()
        {
            if(deferredSound!="trap" && deferredSound!="chain")
                sound?.Cue(deferredSound,deferredSound=="charge"?Channel:0);
            deferredSound=null;
        }
        // Winning on the initial draw has no preceding command, including in LAN.
        // Use the adjudicated finish reason, never the number of cards in a hand.
        public static bool Sealed(Board b)=>b!=null&&b.Over&&(uint)b.winner<2&&b.reason=="Đủ 6 mảnh Phong Ấn";
        public static string VictoryLabel(Board b)=>Sealed(b)?"Vũ Công Người Brazil   /   "+b.reason:b.reason;
        public void PlaySeal(Board b)
        {
            if(reduced||!Sealed(b))return;
            CancelScene();
            State(b);
            Shot=default;Damage=0;hit=dramatic=simpleFly=false;
            previousView=null;goalView=b;sealVictory=true;
            for(int i=0;i<2;i++)lifeFrom[i]=lifeTo[i]=b.sides[i].lp;
            bodyLength=Elapsed=touchAt=0;
            endingLength=Duration=SealLength;
            EnterEnding();
        }
        void EnterEnding()
        {
            if(beganOutro)return;
            beganOutro=true;
            EndContact(deadly);
            RestoreTable();
            ResetObjects();
            if(goalView!=null)State(goalView);
            if(sealVictory)OpenSeal();else sound?.Cue("slam");
        }

        float DrawProgress(int i)=>Ease(turnBanner?.25f+.046f*i:.14f+.063f*i,.73f+.056f*i,ActionTime);
        void DrawNewCards()
        {
            for(int seat=0;seat<2;seat++){
                int shown=gaining[seat];
                if(shown<1)continue;
                var hand=goalView.sides[seat].hand;
                var start=Bounds(Find(Zone.Deck,seat)).center;
                for(int i=0;i<shown;i++){
                    float v=DrawProgress(i);
                    if(v>=1||v<=0)continue;
                    int k=hand.Length-shown+i;
                    float arc=Sin(Mathf.PI*v);
                    var pos=HandLayout.Center(seat,hand.Length,k,reviewHand);
                    var point=Vector2.Lerp(start,pos,v)+new Vector2(seat==0?60:-60,seat==0?-62:32)*arc;
                    float angle=Mathf.Lerp(seat*180,HandLayout.Angle(seat,hand.Length,k),v);
                    var rect=FaceRect(point,Mathf.Lerp(111,HandLayout.Height(seat),v)+31*arc);
                    bool open=seat==0&&v>=.5f;
                    if(seat==0)rect=Central(point,rect.width*Mathf.Max(.034f,Mathf.Abs(Cos(v*Mathf.PI))),rect.height);
                    FlatPrint(open?hand[k]:-1,rect,angle+(seat==0?-13:14)*arc,1,Team(seat),.56f*arc);
                }
            }
        }
        void DrawBeat()
        {
            if(!Busy||Event.current.type!=EventType.Repaint||reduced)return;
            if(Responding){DrawResponse();return;}
            if(Finale){DrawEnding();return;}
            if(Spotlight)return;
            if(Striking){if(Direct)DirectGuide();else DrawStrike();}
            if(drawPhase&&!dramatic)DrawNewCards();
            if(!dramatic && !Striking){
                if(turnBanner||phaseBanner)AnnouncePhase();
                if(Shot.kind=="spell"||Shot.kind=="trap"||Shot.kind=="cancel")ShowActivation();
            }
        }
        void AnnouncePhase()
        {
            float p=ActionTime;
            var c=Team(goalView.active);
            var title=turnBanner?(goalView.active==0?"LƯỢT CỦA BẠN":"LƯỢT ĐỐI THỦ"):
                goalView.phase=="encore"?"CHÍNH 2":goalView.phase=="battle"?"GIAO TRANH":
                goalView.phase=="discard"?"DỌN TAY":"CHÍNH 1";
            float a=Ease(0,.17f,p)*(1-Ease(.72f,1,p));
            float x=800-(1-a)*125*(p<.4f?1:-1);
            float y=407;
            var saved=GUI.matrix;
            G.Rotate(-2,new Vector2(x,y));
            float width=840*a;
            Box(R(x-width*.5f,y-66,width,134),C(0x050a24,.95f*a),6);
            Box(R(x-width*.5f,y-66,width*.7f,3),Alpha(c,a));
            Box(R(x-width*.5f+.30f*width,y+65,width*.70f,3),Alpha(c,a));
            if(a>.28f){
                Racing(x-332,y-12,24,Alpha(c,a));
                Racing(x+282,y-12,24,Alpha(c,a));
                Mid(R(x-297,y-53,594,32),"LƯỢT "+goalView.turn+"     /     "+(turnBanner?"RÚT BÀI":goalView.active==0?"BẠN":"ĐỐI THỦ"),17,Alpha(c,a));
                Mid(R(x-295,y-25,590,79),title,47,Alpha(Ivory,a),Face.Smash);
            }
            GUI.matrix=saved;
        }
        void ShowActivation()
        {
            if(Shot.id<0||replyLength>0)return;
            float p=ActionTime;
            float a=Ease(.02f,.23f,p)*(1-Ease(.67f,1,p));
            if(a<.005f)return;
            string kind=Shot.kind=="trap"?"BẬT BẪY":Shot.kind=="cancel"?"BỊ CHẶN":"KÍCH HOẠT PHÉP";
            var c=Shot.kind=="spell"?Mint:Rose;
            float y=401+(1-a)*65;
            Box(R(0,0,1600,900),C(0x040721,.53f*a));
            FlatPrint(Shot.id,FaceRect(new Vector2(800,y),329+57*a),6*(1-a),a,c,.9f*a,p);
            Box(R(531,y+215,538,60),Alpha(Ink,.97f*a),9);
            Mid(R(547,y+217,506,53),kind+"    /    "+db.Name(Shot.id),20,Alpha(c,a),Face.Bold,13);
        }
    }
}

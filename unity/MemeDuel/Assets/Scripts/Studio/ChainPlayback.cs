using System.Collections.Generic;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // Rust can append the last response and resolve the whole chain in one
        // revision. The player still sees that response settle before reversal.
        enum LinkPhase { Attach, Seal, Resolve }
        readonly struct ChainBeat
        {
            internal readonly LinkPhase phase;
            internal readonly int index;
            internal readonly float start, end;
            internal ChainBeat(LinkPhase phase,int index,float start,float length)
            {
                this.phase=phase;this.index=index;this.start=start;end=start+length;
            }
        }
        readonly List<ChainBeat> chainBeats=new List<ChainBeat>(12);
        int chainCursor;
        bool resultSound,chainTableHeld;
        LinkPhase linkPhase;
        internal bool Attaching=>Responding&&linkPhase==LinkPhase.Attach;
        internal bool Sealing=>Responding&&linkPhase==LinkPhase.Seal;
        internal float LinkProgress
        {
            get{
                if(!Responding)return 0;
                var beat=chainBeats[chainCursor];
                return Mathf.InverseLerp(beat.start,beat.end,replyTime);
            }
        }
        internal bool ShowsOutcome=>Resolving&&LinkProgress>=.19f;
        internal int VisibleLinks=>Attaching?currentLink+1:replies.Count;
        internal string OutcomeAt(int index)
        {
            if(!Resolving||index<currentLink||index>=replies.Count||
               (index==currentLink&&!ShowsOutcome))return null;
            return goalView.resolution[index].outcome;
        }
        internal int ResultSource
        {
            get{
                if(!ShowsOutcome)return 0;
                var item=goalView.resolution[currentLink];
                return (item.outcome=="negated"||item.outcome=="lost")&&item.cause>currentLink+1&&
                    item.cause<=replies.Count?item.cause:0;
            }
        }

        void ClearChainPlayback()
        {
            chainBeats.Clear();
            chainCursor=currentLink=paintedCount=0;
            resultSound=wasReply=chainTableHeld=false;
        }
        void QueueLink(LinkPhase phase,int index,float length)
        {
            var beat=new ChainBeat(phase,index,replyLength,length);
            chainBeats.Add(beat);
            replyLength=beat.end;
        }
        void BeginChainPresentation(Board before,Board next,bool full)
        {
            wasReply=next.resolution?.Length>0;
            if(wasReply){
                foreach(var result in next.resolution)replies.Add(result.link);
            }else if(next.chain.Length>before.chain.Length){
                replies.AddRange(next.chain);
            }else return;

            // A normal pass adds no card. A reconnect may miss a whole revision.
            // Only display public links actually present in this snapshot.
            int known=next.rev==before.rev+1?Mathf.Min(before.chain.Length,replies.Count):0;
            for(int i=0;i<known;i++){
                var a=before.chain[i];var b=replies[i];
                if(a.side!=b.side||a.id!=b.id||a.verb!=b.verb||a.from!=b.from){
                    known=0;break;
                }
            }
            for(int i=known;i<replies.Count;i++)
                QueueLink(LinkPhase.Attach,i,full?(i<5?.95f:.71f):.46f);
            if(wasReply){
                bool single=replies.Count==1;
                QueueLink(LinkPhase.Seal,replies.Count-1,full?(single?.36f:.86f):.32f);
                for(int i=replies.Count-1;i>=0;i--){
                    var outcome=next.resolution[i].outcome;
                    bool explain=outcome=="negated"||outcome=="lost";
                    float length=explain?1.62f:single?.66f:1.09f;
                    if(replies.Count>5)length*=.84f;
                    QueueLink(LinkPhase.Resolve,i,full?length:explain?.85f:.51f);
                }
            }
            if(chainBeats.Count>0)StartChainBeat(0);
        }
        void StartChainBeat(int cursor)
        {
            chainCursor=cursor;
            var beat=chainBeats[cursor];
            currentLink=beat.index;
            linkPhase=beat.phase;
            resultSound=false;
            if(beat.phase==LinkPhase.Attach)sound?.Cue("linkup",currentLink);
            else if(beat.phase==LinkPhase.Seal)sound?.Cue("resolve");
        }
        void RevealChainTable()
        {
            if(!chainTableHeld)return;
            chainTableHeld=false;
            State(goalView);
            ShowWear(previousView);
            // Preserve the landing and removal animation's delayed faces.
            if(heldPiles!=0){
                heldPiles=0;
                HoldGraves();
            }
            if(destination!=null&&(simpleFly||dramatic))
                destination.face.enabled=destination.shadow.enabled=false;
            foreach(var slot in secondary)slot.face.enabled=slot.shadow.enabled=false;
            foreach(var e in goalView.cues)
                if(e.kind=="trap"||e.kind=="cancel")pets[e.side].React("trap");
            if(Shot.kind=="attack"||Shot.kind=="summon"||Shot.kind=="extra")
                pets[Shot.side].React(Shot.kind);
        }
        bool PlayReply(ref float dt)
        {
            if(!Responding)return false;
            replyTime+=dt;
            if(replyTime>=replyLength){
                dt=replyTime-replyLength;
                RevealChainTable();
                if(deferredSound!=null)ScheduleAfterReply();
                return false;
            }
            while(replyTime>=chainBeats[chainCursor].end)StartChainBeat(chainCursor+1);
            if(ShowsOutcome&&!resultSound){
                resultSound=true;
                string outcome=OutcomeAt(currentLink);
                if(outcome=="applied")sound?.Cue("succeed");
                else if(outcome=="negated")sound?.Cue("negated");
                else if(outcome=="lost")sound?.Cue("lost");
            }
            return true;
        }
    }
}

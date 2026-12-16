using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // The hand, field and Extra Deck all use the same press / move / release
    // contract. Destinations carry indices into one immutable legal move list.
    internal sealed partial class DuelClient
    {
        enum CardPointer { None, Press, Move, Release, Cancel, Next, Previous }
        sealed class Carry
        {
            public Board board;
            public Place page;
            public Zone zone;
            public int index,id;
            public Rect source;
            public bool pile,moving,command;
            public float lean,lastMotion;
            public Vector2 start;
            public int mode,commandIndex;
            public readonly List<List<int>> modes=new List<List<int>>();
        }
        Carry carry;
        Board payBoard;
        int payDestination=-1;
        // QA sends the same pointer transitions through IMGUI as a mouse.
        CardPointer cardProbe;
        bool Carrying=>carry!=null&&carry.moving;
        bool WaitingForPayment=>payBoard!=null&&Board==payBoard&&payDestination>=0;
        static readonly Rect ActivateHere=R(705,366,190,79);
        CardPointer CardEvent
        {
            get{
                var e=Event.current;
                if(isAudit&&Probe.HasValue)return e.type==EventType.Repaint?cardProbe:CardPointer.None;
                if(e.type==EventType.MouseDown)return e.button==0?CardPointer.Press:CardPointer.Cancel;
                if(e.type==EventType.MouseDrag&&e.button==0)return CardPointer.Move;
                if(e.type==EventType.MouseUp&&e.button==0)return CardPointer.Release;
                if(e.type==EventType.ScrollWheel&&e.delta.y!=0)return e.delta.y>0?CardPointer.Next:CardPointer.Previous;
                if(e.type==EventType.Ignore||e.type==EventType.MouseLeaveWindow)return CardPointer.Cancel;
                return CardPointer.None;
            }
        }
        void ConsumeCardEvent()
        {
            ConsumePointer();
            if(isAudit&&cardProbe!=CardPointer.None){cardProbe=CardPointer.None;return;}
            var e=Event.current;
            if(e.type!=EventType.Ignore&&e.type!=EventType.Repaint)e.Use();
        }
        bool HoldCard(Rect rect,Zone zone,int side,int index,int id,bool pile=false,bool command=false,int method=-1)
        {
            if(carry!=null||pendingDrop!=null||side!=0||id<0||Consumed||!Hot(rect)||CardEvent!=CardPointer.Press||
                !human||stage.Busy||dealing||RoomInterrupted||showResult)return false;
            if(page==Place.Arena&&choosingTarget)return false;
            if(page==Place.Guided){
                bool reselect=studyPart==StudyPart.Method&&Source(Intended)==zone&&Intended.from==index;
                if(!reselect&&(studyPart!=StudyPart.Card||!StudyWants(zone,side,index)))return false;
            }else if(page!=Place.Arena||(!canPlay&&!pile))return false;
            if(method<0)method=moveGroup;
            var c=new Carry{commandIndex=method,source=rect,start=Mouse,zone=zone,index=index,id=id,pile=pile,command=command,board=Board,page=page};
            if(page==Place.Guided)c.modes.Add(new List<int>{studyAction});
            else {
                var groups=new Dictionary<(string,bool,int,bool),List<int>>();
                for(int i=0;i<Board.actions.Length;i++){
                    var m=Board.actions[i];
                    if(!Matches(m,zone,index)||command&&!methods[method].choices.Contains(i))continue;
                    // Changing stance is a click. Only an actual movement can start a drag.
                    if(m.verb=="turn"||m.verb=="flip"||m.verb=="detach")continue;
                    var k=ActionKind(m);
                    if(!groups.TryGetValue(k,out var g)){
                        g=new List<int>();groups.Add(k,g);c.modes.Add(g);
                    }
                    // Multiple costs can reach the same slot. Keep that slot
                    // once here. The cost sheet still lists the complete set.
                    int existing=g.FindIndex(other=>SameDrop(i,other));
                    if(existing<0)g.Add(i);
                    else if(i==picked)g[existing]=i;
                }
                if(c.modes.Count==0)return false;
                c.modes.Sort((x,y)=>{
                    int order=CarryPriority(x[0]).CompareTo(CarryPriority(y[0]));
                    return order!=0?order:Board.actions[x[0]].from.CompareTo(Board.actions[y[0]].from);
                });
                if(picked>=0&&selectedZone==zone&&selectedIndex==index){
                    int pref=c.modes.FindIndex(v=>v.Contains(picked));
                    if(pref>=0)c.mode=pref;
                }
            }
            returningId=-1;
            GUI.FocusControl(null);
            carry=c;
            ConsumeCardEvent();
            return true;
        }
        int CarryPriority(int i)
        {
            var m=Board.actions[i];
            // Default to an upright monster. Never spend tribute or another
            // resource here. Those moves open a separate cost selection.
            int rank=m.verb switch{
                "attack"=>0,"summon"=>1,"special"=>2,"ritual"=>3,"fuse"=>4,"merge"=>5,
                "pendulum"=>6,"cast"=>7,"open"=>8,"trigger"=>9,"scale"=>10,"set"=>11,_=>12
            };
            return rank*2+(m.guard?1:0);
        }
        void CancelCarry(bool animate=false)
        {
            var c=carry;
            carry=null;pendingDrop=null;stage?.ClearPreview();
            if(!animate) {returningId=-1;return;}
            toastEnd=0;
            if(c==null||!c.moving||Board!=c.board||page!=c.page||overlay!=Overlay.None)return;
            if(c.pile){Pop(Overlay.Pile);return;}
            if(c.command)return;
            if(profile.reduced)return;
            returningId=c.id;returningSlot=c.zone==Zone.Hand?c.index:-1;
            returningBoard=Board;returnStart=uiTime;returnFrom=FlyingCard(Mouse);
            returnToCard=page==Place.Guided&&c.zone==Zone.Hand?
                StudyHandRect(Board.sides[0].hand.Length,c.index,true):c.source;
        }
        void EndDragPayment(){payBoard=null;payDestination=-1;}
        bool SameDrop(int action,int other)
        {
            var a=Board.actions[action];var b=Board.actions[other];
            return a.to==b.to&&a.side==b.side&&Aim(action)==Aim(other);
        }
        bool CarryKeys()
        {
            if(ChoiceKeys())return true;
            if(carry==null)return false;
            if(Input.GetKeyDown(KeyCode.Escape))CancelCarry(true);
            return true;
        }
        // Input coordinates have already been transformed to the 1600 x 900
        // layout by G.Begin. MouseUp is checked even outside the letterbox.
        void TrackCarry()
        {
            if(returningId>=0&&(!Returning||CardEvent==CardPointer.Press))returningId=-1;
            if(pendingDrop!=null){TrackChoice();return;}
            if(carry==null)return;
            var c=carry;var kind=CardEvent;
            if(c.board!=Board||c.page!=page||!human||stage.Busy||RoomInterrupted||
                overlay!=(c.pile&&!c.moving?Overlay.Pile:Overlay.None)){
                CancelCarry();return;
            }
            if(kind==CardPointer.None)return;
            if(kind==CardPointer.Cancel){
                ConsumeCardEvent();CancelCarry(true);return;
            }
            if(kind==CardPointer.Next||kind==CardPointer.Previous){
                ConsumeCardEvent();return;
            }
            if(kind!=CardPointer.Release&&kind!=CardPointer.Move)return;
            ConsumeCardEvent();
            if(!c.moving&&(Mouse-c.start).sqrMagnitude>=DragThresholdSq){
                c.moving=true;
                if(c.pile)ClosePopup();
                toastEnd=0;
                audioBus.Cue("tap");
            }
            if(kind==CardPointer.Move&&c.moving&&!profile.reduced){
                c.lean=Mathf.Clamp(-Event.current.delta.x*.23f,-7,7);c.lastMotion=uiTime;
            }
            if(kind!=CardPointer.Release)return;
            if(!c.moving){
                carry=null;
                if(!Inside||!Inset(c.source,-8).Contains(Mouse))return;
                audioBus.Cue("tap");
                if(c.command){
                    if(page==Place.Guided)PickStudyMethod();
                    else ChooseAction(c.commandIndex);
                }
                else if(c.pile){ClosePopup();Select(c.zone,0,c.index);}
                else if(page==Place.Guided)StudyTap(c.zone,0,c.index);
                else SelectOrUse(c.zone,0,c.index);
                return;
            }
            int action=Inside?DropAt(Mouse):-1;
            if(action<0){
                CancelCarry(true);
                if(page==Place.Guided)studyMistake="Thả vào vùng được đánh dấu. Bạn có thể kéo lại ngay.";
                return;
            }
            carry=null;raisedIndex=-1;
            if(!c.command&&(Placement(action)||LifeCost(action).Length>0)){
                AskDrop(c,action);return;
            }
            ResolveDrop(c,action);
        }
        void ResolveDrop(Carry c,int action)
        {
            stage.ClearPreview();
            if(c.board!=Board||c.page!=page||RoomInterrupted)return;
            if(page==Place.Guided){
                studyExtra=false;studyMistake=null;
                studyPlaced=true;
                PickStudyMethod();
                return;
            }
            if(!canPlay||c.board!=Board)return;
            var m=Board.actions[action];
            if(Aim(action)==Target.Grave){
                Select(c.zone,0,c.index,action);choosingTarget=true;OpenPile(m.side,Zone.Grave);return;
            }
            if(NeedsPayment(m)){
                Select(c.zone,0,c.index,action);
                if(picked!=action)return;
                payBoard=Board;payDestination=action;
                OpenPayments();return;
            }
            Do(action);
        }
        Station DropStation(int i)
        {
            var m=Board.actions[i];
            Station s;
            switch(Aim(i)){
                case Target.Empty:s=stage.Find(Zone.Unit,0,m.to);break;
                case Target.Unit:s=stage.Find(Zone.Unit,m.side,m.to);break;
                case Target.Support:s=stage.Find(Zone.Back,m.side,m.to);break;
                case Target.Ground:s=stage.Find(Zone.Ground,m.side);break;
                case Target.Grave:s=stage.Find(Zone.Grave,m.side);break;
                default:s=m.verb=="discard"?stage.Find(Zone.Grave,0):null;break;
            }
            return s;
        }
        Rect DropBounds(int i)
        {
            var s=DropStation(i);
            if(s!=null)return stage.SlotBounds(s);
            switch(Aim(i)){
                case Target.Hand:return HandLayout.Bounds(0,Board.sides[0].hand.Length,Board.actions[i].to,false);
                case Target.Direct:
                    var p=stage.DefendedUI(1);
                    return R(p.x-101,p.y-89,202,175);
                default:return ActivateHere;
            }
        }
        int DropAt(Vector2 pos)=>DropAt(pos,carry);
        int DropAt(Vector2 pos,Carry current)
        {
            if(current==null||!current.moving||!Inside)return -1;
            int best=-1;
            float distance=float.PositiveInfinity;
            // Resolve the physical cell before picking any particular command.
            // A generous catch area must never steal the centre of a neighbour.
            for(int pass=0;pass<current.modes.Count;pass++){
                var mode=current.modes[(current.mode+pass)%current.modes.Count];
                foreach(int i in mode){
                    Rect r=DropBounds(i);
                    if(r.width<1||!Inset(r,-4).Contains(pos))continue;
                    float d=(r.center-pos).sqrMagnitude;
                    if(d<distance){best=i;distance=d;}
                }
            }
            return best;
        }
    }
}

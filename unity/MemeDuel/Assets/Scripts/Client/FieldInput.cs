using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Do not pass a cosmetic press through the rules engine or its log.
        // Dragging belongs to the camera only in the field preview.
        // Cards and scenery share the same 1600 × 900 pointer space.
        const float DragThresholdSq=9f*9f;
        bool fieldHeld,spinningField;
        Vector2 fieldStart,fieldStartAngles;
        int heldProp=-1,heldBand,propClicks,lastSound=-1;
        Board clearView,pressBoard;
        Vector2 pressPoint;
        int pressObject=-1,pressIndex;
        void BeginFieldTap(int key,int band,Vector2 location)
        {
            pressBoard=Board;pressPoint=location;
            pressObject=key;pressIndex=band;
        }
        void TrackFieldTap()
        {
            if(pressBoard==null)return;
            var type=Event.current.rawType;
            if(pressBoard!=Board||!CanSeeField||!Inside||type==EventType.Ignore||
               type==EventType.MouseLeaveWindow||type==EventType.MouseDown||
               (Mouse-pressPoint).sqrMagnitude>=DragThresholdSq)pressBoard=null;
        }
        void ReleaseFieldTap(int key,int band,Vector2 location)
        {
            if(pressBoard!=null&&pressBoard==Board&&CanSeeField&&
               (location-pressPoint).sqrMagnitude<DragThresholdSq&&key==pressObject&&band==pressIndex)
                StrikeProp(key,band);
            pressBoard=null;
        }
        bool CanSeeField=>!isReview&&page==Place.Arena&&Board!=null&&!Board.Over&&
            !dealing&&RoomInput&&!RoomInterrupted&&!stage.Busy&&!hasChoice&&!choosingTarget&&
            !WaitingForPayment&&carry==null&&pendingDrop==null&&!ChainOpen&&overlay==Overlay.None;
        bool WithoutPanels=>clearView!=null&&clearView==Board&&CanSeeField;
        void Overview(bool show)
        {
            if((clearView!=null)==show)return;
            clearView=show?Board:null;
            stage.FieldOverview(show);
        }
        int seatClicks,lastSeatKey=-1;
        void StrikeProp(int key,int band)
        {
            if(key>=DuelStage.ObjectCount){
                int offset=key-DuelStage.ObjectCount;
                if((uint)offset>=4||stage.ViewingItem)return;
                int seat=offset/2;
                bool stand=offset%2!=0;
                stage.TapSeat(seat,stand);
                float pan=(Mouse.x-800)/800f;
                if(stand)audioBus.StandCue(stage.PodiumStyle(seat),pan);
                else audioBus.MateCue(stage.pets[seat].Model,pan);
                seatClicks++;lastSeatKey=key;
                return;
            }
            int id=stage.TriggerProp(key,band);
            if(id<0)return;
            lastSound=id;propClicks++;
            if(page==Place.Field)lastProp=key;
            audioBus.SceneryCue(id,stage.ViewingItem?0:(Mouse.x-800)/800f);
        }
        void StopFieldDrag()
        {
            fieldHeld=spinningField=false;heldProp=-1;pressBoard=null;
        }
        void BeginRotation(Vector2 cursor,int key,int section)
        {
            fieldHeld=true;spinningField=false;
            heldProp=key;heldBand=section;fieldStart=cursor;
            fieldStartAngles=stage.ViewingItem?new Vector2(stage.ItemYaw,stage.ItemTilt):
                new Vector2(stage.FieldYaw,stage.FieldTilt);
        }
        void MoveCamera(Vector2 cursor)
        {
            var d=cursor-fieldStart;
            if(!spinningField&&d.sqrMagnitude<DragThresholdSq)return;
            spinningField=true;
            if(stage.ViewingItem)stage.AimItem(fieldStartAngles.x+d.x*.37f,fieldStartAngles.y-d.y*.19f);
            else stage.AimField(fieldStartAngles.x+d.x*.20f,fieldStartAngles.y-d.y*.14f);
        }
        void EndRotation(Vector2 cursor,bool cancelled,int key,int band)
        {
            MoveCamera(cursor);
            if(!spinningField&&!cancelled&&key>=0&&heldProp==key&&heldBand==band)StrikeProp(heldProp,heldBand);
            StopFieldDrag();
        }
        void PreviewGesture(bool reserved)
        {
            var e=Event.current;
            bool repaint=e.type==EventType.Repaint;
            if(fieldHeld&&!Probe.HasValue){
                if(e.type==EventType.MouseDrag&&e.button==0){MoveCamera(Mouse);e.Use();return;}
                if(e.rawType==EventType.MouseUp&&e.button==0){
                    int sectionUp=-1;
                    int up=Inside&&!reserved?stage.SceneryAt(Mouse,out sectionUp):-1;
                    EndRotation(Mouse,Block||Consumed,up,sectionUp);
                    if(e.type!=EventType.Used)e.Use();
                    return;
                }
                if(e.type==EventType.MouseDown||e.type==EventType.Ignore||e.type==EventType.MouseLeaveWindow)
                    StopFieldDrag();
            }
            if(reserved||Block||Consumed||!Inside||spinningField||
                !repaint&&e.type!=EventType.MouseDown)return;
            int key=stage.SceneryAt(Mouse,out int section);
            if(repaint)stage.HighlightProp(key,section);
            if(Probe.HasValue){
                if(key>=0&&Hit(R(Mouse.x-3,Mouse.y-3,6,6),quiet:true))StrikeProp(key,section);
            }else if(e.type==EventType.MouseDown&&e.button==0){
                BeginRotation(Mouse,key,section);e.Use();ConsumePointer();
            }
        }
        bool RailCoversScenery()
        {
            if(Mouse.x<RailX||Mouse.x>RailX+RailW)return false;
            if(Mouse.y>=367&&Mouse.y<446||Mouse.y>=768&&Mouse.y<879)return true;
            if(Mouse.y>=452&&Mouse.y<455+(!canPlay?60:activations.Count>1?188:activations.Count==1?122:
                Board.phase=="discard"?183:62))return true;
            if(human&&Mouse.y>=650&&Mouse.y<758){
                int end=Verb("end");
                bool go=Verb("battle")>=0||Verb("encore")>=0||Verb("pass")>=0||Verb("stoppendulum")>=0;
                return Mouse.y<707?go&&end>=0:go||end>=0;
            }
            return false;
        }
        void FieldDuringDuel(bool covered)
        {
            if(!CanSeeField||Block){Overview(false);return;}
            bool full=WithoutPanels;
            var toggle=NetworkMatch?R(26,791,254,43):R(24,827,235,46);
            if(Button(toggle,full?"Trở về sân":"Góc toàn sân",full?(Color?)Mint:null,true,16)){
                Overview(!full);
                return;
            }
            if(!Inside||covered||Consumed||raisedIndex>=0||cardUnderPointer!=-2||
                toggle.Contains(Mouse)||NetworkMatch&&R(26,842,254,37).Contains(Mouse)||OwnerArea.Contains(Mouse)||
                LifeFrame(0).Contains(Mouse)||LifeFrame(1).Contains(Mouse))return;
            if(!full){
                if(R(18,18,480,50).Contains(Mouse)||RailCoversScenery()||
                   Board.rev>0&&R(310,76,284,46).Contains(Mouse)||
                   (profile.coach||Board.pendulum||Board.phase=="discard")&&R(18,82,284,CoachHeight).Contains(Mouse))return;
            }
            if(Mouse.y<=73&&Mouse.x>505&&Mouse.x<1094||HasToast&&R(1000,70,265,58).Contains(Mouse))return;
            var e=Event.current;
            if(e.type!=EventType.MouseDown&&e.type!=EventType.MouseUp&&e.type!=EventType.Repaint)return;
            int key=stage.SceneryAt(Mouse,out int segment);
            if(key<0)return;
            foreach(var slot in stage.slots)if(stage.SlotBounds(slot).Contains(Mouse))return;
            if(e.type==EventType.Repaint)stage.HighlightProp(key,segment);
            if(e.type==EventType.MouseUp&&e.button==0&&pressBoard!=null){
                ReleaseFieldTap(key,segment,Mouse);
                e.Use();ConsumePointer();
            }else if(Hit(R(Mouse.x-3,Mouse.y-3,6,6),quiet:true)){
                BeginFieldTap(key,segment,Mouse);
                if(Probe.HasValue)ReleaseFieldTap(key,segment,Mouse);
            }
        }
    }
}

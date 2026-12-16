using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // This is a local intent, never a Move. It expires with the exact snapshot
        // whose action indices it references. Costs stay in the usual payment UI.
        sealed class DropChoice
        {
            public Carry owner;
            public int anchor,action,cursor;
            public bool pairByMonster;
            public readonly List<int> options=new List<int>();
        }
        DropChoice pendingDrop;
        readonly RulesPages dropRules=new RulesPages();
        const int DropPageSize=2;
        bool Placement(int i)
        {
            var m=Board.actions[i];
            return Aim(i)==Target.Empty||m.verb=="set"||m.verb=="scale";
        }
        bool IsHandSpell(Carry c,Move m)=>c.zone==Zone.Hand&&
            (m.verb=="cast"||m.via==c.index&&!m.reserve);

        // A spell dropped onto our back row can be set there OR activated
        // from hand. The latter can have its own target, unrelated to the cell.
        // Never reinterpret a direct drag onto an actual opponent as a Set.
        void AskDrop(Carry c,int anchor)
        {
            var d=new DropChoice{owner=c,anchor=anchor,action=anchor};
            bool back=Board.actions[anchor].verb=="set";
            foreach(var group in c.modes){
                int k=group.FindIndex(i=>SameDrop(i,anchor));
                if(k>=0)d.options.Add(group[k]);
                else if(back&&IsHandSpell(c,Board.actions[group[0]]))d.options.Add(group[0]);
            }
            if(d.options.Count==0)return;
            // A fusion spell can reach several different monsters at the
            // exact same position. Keep each monster's two poses together.
            if(!back&&Aim(anchor)==Target.Empty&&Board.actions[anchor].via>=0){
                d.options.Sort((left,right)=>{
                    var a=Board.actions[left];var b=Board.actions[right];
                    int order=a.from.CompareTo(b.from);
                    return order!=0?order:a.guard.CompareTo(b.guard);
                });
                d.pairByMonster=d.options.Count%2==0;
                for(int n=0;d.pairByMonster&&n<d.options.Count;n+=2){
                    var x=Board.actions[d.options[n]];var y=Board.actions[d.options[n+1]];
                    d.pairByMonster=x.verb==y.verb&&x.from==y.from&&!x.guard&&y.guard;
                }
            }
            int preferred=anchor;
            if(pendingDrop!=null&&pendingDrop.owner==c){
                var method=ActionKind(Board.actions[pendingDrop.action]);
                int at=d.options.FindIndex(i=>ActionKind(Board.actions[i])==method&&SameDrop(i,anchor));
                if(at>=0)preferred=d.options[at];
            }
            d.action=preferred;
            d.cursor=Math.Max(0,d.options.IndexOf(preferred));
            if(pendingDrop==null)dropRules.at=0;
            pendingDrop=d;
            toastEnd=0;
            audioBus.Cue("tap");
        }
        void CancelChoice(bool animate)
        {
            if(pendingDrop==null)return;
            carry=pendingDrop.owner;pendingDrop=null;
            CancelCarry(animate);
        }
        bool DropValid(DropChoice d)=>d.owner.board==Board&&d.owner.page==page&&
            human&&!stage.Busy&&!dealing&&(overlay==Overlay.None||overlay==Overlay.Inspect)&&
            !RoomInterrupted&&!showResult;

        void CommitChoice(int index)
        {
            var d=pendingDrop;
            if(d==null||!DropValid(d)||(uint)index>=(uint)d.options.Count){
                CancelChoice(false);return;
            }
            var c=d.owner;
            int i=d.options[index];
            pendingDrop=null;
            if(!SameDrop(i,d.anchor)){
                // The player chose to activate instead. Use the same sequence
                // of target/material choices as the button for that spell.
                if(SelectCommand(c.zone,c.index,i))ChooseAction(moveGroup);
                return;
            }
            ResolveDrop(c,i);
        }
        void DropCursor(int next)
        {
            var d=pendingDrop;
            d.cursor=(next+d.options.Count)%d.options.Count;
            d.action=d.options[d.cursor];
        }
        bool ChoiceKeys()
        {
            var d=pendingDrop;
            if(d==null||overlay==Overlay.Inspect)return false;
            if(!DropValid(d))CancelChoice(false);
            else if(Input.GetKeyDown(KeyCode.Escape))CancelChoice(true);
            else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))CommitChoice(d.cursor);
            else if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.UpArrow))DropCursor(d.cursor-1);
            else if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Tab))DropCursor(d.cursor+1);
            return true;
        }
        void TrackChoice()
        {
            var d=pendingDrop;
            if(!DropValid(d)){CancelChoice(false);return;}
            if(overlay==Overlay.Inspect)return;
            if(CardEvent==CardPointer.Cancel){
                ConsumeCardEvent();CancelChoice(true);return;
            }
            if(CardEvent==CardPointer.Next||CardEvent==CardPointer.Previous){
                if(ReaderFrame.Contains(Mouse))return;
                if(d.options.Count>DropPageSize)DropCursor(d.cursor+(CardEvent==CardPointer.Next?1:-1));
                ConsumeCardEvent();
            }
        }
        Rect DropPanel(DropChoice d)
        {
            var slot=DropBounds(d.anchor);
            float width=d.options.Count>1?538:348;
            const float height=139;
            float y=slot.y-height-18;
            if(y<137)y=slot.yMax+18;
            // Live zones are between the two player panels. Leave the chosen
            // cell and hand unobstructed, including both shared cells.
            return R(Mathf.Clamp(slot.center.x-width*.5f,312,1288-width),Mathf.Clamp(y,133,748-height),width,height);
        }
        Rect DropButton(Rect r,int j,int visible)
        {
            float step=(r.width-12)/visible;
            return R(r.x+10+j*step,r.y+51,step-8,77);
        }
        string DropDetail(DropChoice d,int index)
        {
            var a=Board.actions[index];
            if(!d.pairByMonster&&a.via>=0&&IsHandSpell(d.owner,a))
                return db.Name(packet.source[index])+"  #"+(a.from+1);
            if(Aim(index)==Target.Empty){
                var source=db.cards[packet.source[index]];
                string side=a.guard?(a.verb=="summon"?"Úp • Thủ":"Ngửa • Thủ"):"Ngửa • Công";
                return DuelLanguage.Display(side)+(a.guard?"   DEF "+source.def:"   ATK "+source.atk);
            }
            if(a.verb=="set"||a.verb=="scale")return DuelLanguage.Display(TargetText(index));
            return DuelLanguage.Display(CommandNote(index));
        }
        void DropMenu()
        {
            var d=pendingDrop;
            // Keep reading available until confirmation. Viewing the card
            // must neither spend a resource nor dismiss a chosen cell.
            ReadOnBoard(d.pairByMonster?packet.source[d.action]:d.owner.id,false,-1,0,dropRules);
            if(overlay!=Overlay.None)return;
            var panel=DropPanel(d);
            int pageStart=d.cursor/DropPageSize*DropPageSize;
            int visible=Math.Min(DropPageSize,d.options.Count-pageStart);
            bool pages=d.options.Count>DropPageSize;
            float x=Mathf.Clamp(DropBounds(d.anchor).center.x,panel.x+22,panel.xMax-22);
            bool above=panel.center.y<DropBounds(d.anchor).center.y;
            Box(Inset(panel,-5),C(0x02081c,.7f),16);
            Diamond(x,above?panel.yMax:panel.y,17,Sun);
            Border(panel,C(0x08122c),Sun,13,2);
            string heading=d.pairByMonster?db.Name(packet.source[d.action]):
                Board.actions[d.anchor].verb=="set"&&d.options.Count>1?"Chọn cách dùng phép":"Chọn cách ra bài";
            Text(R(panel.x+15,panel.y+5,panel.width-(pages?237:76),42),heading,
                20,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,14);
            if(pages){
                int current=pageStart/DropPageSize;
                int total=(d.options.Count+DropPageSize-1)/DropPageSize;
                int next=G.Page(R(panel.xMax-211,panel.y+7,150,36),current,total);
                if(next!=current){
                    DropCursor(next*DropPageSize+(d.pairByMonster?d.cursor%DropPageSize:0));return;
                }
            }
            if(Button(R(panel.xMax-49,panel.y+7,38,36),"×",null,true,21)){CancelChoice(true);return;}
            for(int j=0;j<visible;j++){
                int at=pageStart+j,i=d.options[at];
                var r=DropButton(panel,j,visible);
                bool hot=Hot(r);
                if(hot&&Event.current.type!=EventType.Layout)d.cursor=at;
                bool focus=at==d.cursor;
                var a=Board.actions[i];
                var accent=a.guard||a.verb=="set"?Sky:Mint;
                var ink=focus?Ink:Ivory;
                Border(r,focus?accent:C(0x142849),hot?Ivory:focus?accent:C(0x475d84),9,2);
                float pad=Placement(i)?46:12;
                if(Placement(i)){
                    bool hidden=a.verb=="set"||a.verb=="summon"&&a.guard;
                    var symbol=R(r.x+14,r.center.y-16,20,32);
                    var old=GUI.matrix;
                    if(a.guard)G.Rotate(90,symbol.center);
                    Box(Inset(symbol,-2),focus?Ink:accent,4);
                    prints.DrawFace(symbol,hidden?-1:packet.source[i],3);
                    GUI.matrix=old;
                }
                Text(R(r.x+pad,r.y+4,r.width-pad-9,36),VerbLabel(i),19,ink,
                     Face.Bold,TextAnchor.MiddleCenter,true,13);
                Text(R(r.x+pad,r.y+40,r.width-pad-9,31),DropDetail(d,i),15,focus?Ink:accent,
                     Face.Bold,TextAnchor.MiddleCenter,true,11,true);
                if(Hit(r,"drop/"+i)){CommitChoice(at);return;}
            }
            d.action=d.options[d.cursor];
            // The backdrop swallows clicks so a cancellation cannot also click
            // End Turn, another card, or the board behind the menu.
            if(!Consumed&&(CardEvent==CardPointer.Press||Probe.HasValue&&ProbeClick)){
                bool insidePanel=panel.Contains(Mouse);
                int candidate=Inside&&!insidePanel?DropAt(Mouse,d.owner):-1;
                if(CardEvent==CardPointer.Press)ConsumeCardEvent();
                else {ConsumePointer();ProbeClick=false;}
                if(insidePanel||ReaderFrame.Contains(Mouse))return;
                if(candidate>=0&&Placement(candidate)&&Placement(d.anchor)){
                    if(candidate!=d.anchor)AskDrop(d.owner,candidate);
                }else CancelChoice(true);
            }
        }
    }
}

using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        bool choosingTarget,paymentCommand;
        int targetPage;
        static readonly int[] centerFirst={2,1,3,0,4};
        static bool NeedsPayment(Move a)=>a.material!=0||a.via>=0||a.a>=0||a.b>=0;
        // Never choose an opponent's card, Link arrow, scale or material on behalf
        // of the player. Rust remains the sole source of legal move indices.
        bool RoutinePosition(int index)
        {
            var a=Board.actions[index];
            if(a.side!=0||(uint)a.to>=5)return false;
            if(a.verb=="set")return true;
            if(a.verb!="summon"&&a.verb!="special"&&a.verb!="ritual")return false;
            var units=Board.sides[0].units;
            for(int j=0;j<units.Length;j++){
                if((a.material&(1UL<<j))!=0)continue;
                if(units[j].id>=0&&db.cards[units[j].id].style=="link")return false;
            }
            return true;
        }
        bool NeedsPosition(int index,int count)=>count>1&&!RoutinePosition(index)&&
            (Aim(index)==Target.Empty||Board.actions[index].verb=="scale");
        void ChooseAction(int group)
        {
            if(!canPlay||picked<0||choosingTarget)return;
            if(methods.Count==0){if(isHint)Do(picked);return;}
            if(group<0||group>=methods.Count)return;
            if(group!=moveGroup)SetMethod(group);
            if(NeedsPayment(Board.actions[picked])){
                OpenPayments();paymentCommand=overlay==Overlay.Materials;return;
            }
            FinishCommand();
        }
        void FinishCommand()
        {
            if(!canPlay||picked<0)return;
            var goal=Aim(picked);
            var a=Board.actions[picked];
            // A hint proposes one exact move, including its target. Paying for a
            // different group clears the hint and resumes ordinary targeting.
            if(!isHint&&(NeedsPosition(picked,Targets().Count)||goal==Target.Unit||
                goal==Target.Hand||goal==Target.Ground||goal==Target.Grave||
                goal==Target.Support&&a.verb!="set"&&a.verb!="scale"||
                goal==Target.Overlay&&Targets().Count>1)){
                choosingTarget=true;targetPage=Math.Max(0,Targets().IndexOf(picked))/3;
                if(goal==Target.Grave)OpenPile(a.side,Zone.Grave);
                return;
            }
            Do(picked);
        }
        void StopTargeting(){choosingTarget=false;targetPage=0;toastEnd=0;}
        string TargetInstruction()
        {
            if(picked<0)return "";
            var a=Board.actions[picked];
            if(a.verb=="scale")return "Chọn mép trái hoặc phải để đặt thang.";
            return Aim(picked) switch{
                Target.Empty=>"Chọn một trong các ô sáng. Vị trí có thể ảnh hưởng đến đồng đội.",
                Target.Support or Target.Ground=>"Chọn lá hỗ trợ hoặc phép sân của đối thủ.",
                Target.Grave=>"Chọn lá trong mộ",
                Target.Hand=>"Chọn một lá trên tay để bỏ.",
                Target.Overlay=>"Chọn nguyên liệu Xyz",
                _=>"Chọn quái cần tác động trên bàn."
            };
        }
        string LifeCost(int i)
        {
            var a=Board.actions[i];
            if(a.verb!="cast"&&a.verb!="open"&&a.verb!="trigger"&&a.verb!="hand")return "";
            if(packet.source[i]<0)return "";
            return db.cards[packet.source[i]].skill switch{
                "Deny" or "Revenge"=>"Trả 600 LP","Silence" or "Exile"=>"Trả 800 LP",_=>""
            };
        }
        string CommandNote(int index)
        {
            var a=Board.actions[index];
            string lp=LifeCost(index);
            if(lp.Length>0)return lp;
            if(a.via>=0){
                if(ViaSelected(a))return db.Name(packet.source[index])+"  #"+(a.from+1);
                return "Chọn nguyên liệu";
            }
            if(NeedsPayment(a))return "Chọn nguyên liệu";
            if(a.verb=="scale")return "Chọn thang";
            if(RoutinePosition(index)){
                int source=packet.source[index];
                if(source>=0&&db.cards[source].kind=="monster")
                    return a.guard?"DEF "+db.cards[source].def:"ATK "+db.cards[source].atk;
                return "Tự xếp";
            }
            if(Aim(index)==Target.Direct)return TargetText(index);
            if(a.verb=="turn"||a.verb=="flip")return a.guard?"Ngửa • Thủ":"Ngửa • Công";
            if(Aim(index)==Target.Grave)return "Chọn lá trong mộ";
            if(Aim(index)==Target.Hand)return "Bỏ 1 lá";
            if(Aim(index)==Target.Overlay)return DuelLanguage.Exact("Tháo 1 nguyên liệu")+" · +500 ATK";
            if(Aim(index)!=Target.None)return "Chọn mục tiêu";
            return "";
        }

        // Several monsters can be summoned by the same spell. Keep them distinct
        // in both the UI and pointer probes, even if they have the same stance.
        bool ViaSelected(Move a)=>a.via>=0&&selectedZone==(a.reserve?Zone.Back:Zone.Hand)&&selectedIndex==a.via;
        string CommandKey(int index){
            var a=Board.actions[index];
            return ViaSelected(a)?VerbLabel(index)+" / "+db.Name(packet.source[index])+" #"+(a.from+1):VerbLabel(index);
        }
        int CommandsPerPage=>methods.Count>2&&selectedId>=0&&db.cards[selectedId].kind=="spell"?2:3;
        Board layoutBoard;
        Rect menuRect;
        float pointerX,commandSlot;
        int firstCommand,visibleCommands;
        bool dockCommands;
        // Cache the resting geometry for this selection. Re-evaluating while
        // a face lifts on hover can otherwise move a button under the cursor.
        void LocateCommands()
        {
            if(!HasCommands||layoutBoard==Board)return;
            layoutBoard=Board;
            menuRect=CommandBounds(out pointerX,out firstCommand,out visibleCommands,out commandSlot);
            dockCommands=false;
            if(!CoversCard(menuRect))return;
            // Slide along the same row first. If all nearby gaps are occupied,
            // use the reserved instruction column and leave every card clickable.
            for(int j=1;j<=12;j++){
                var trial=menuRect;
                trial.x+=((j&1)==0?-1:1)*((j+1)/2)*24f;
                if(trial.x<312||trial.xMax>1288||CoversCard(trial))continue;
                menuRect=trial;
                pointerX=Mathf.Clamp(pointerX,trial.x+16,trial.xMax-16);
                return;
            }
            dockCommands=true;
            menuRect=R(RailX,454,RailW,189);
        }
        bool CoversCard(Rect area)
        {
            var test=Inset(area,-7);
            if(test.Overlaps(R(772,381,56,58)))return true;
            foreach(var s in stage.slots){
                if(s.occupied&&test.Overlaps(stage.Bounds(s)))return true;
            }
            return false;
        }
        bool HasCommands=>canPlay&&picked>=0&&methods.Count>0&&!choosingTarget&&!isHint;
        Rect CommandBounds(out float stem,out int first,out int count,out float slot)
        {
            first=moveGroup/CommandsPerPage*CommandsPerPage;
            count=Math.Min(CommandsPerPage,methods.Count-first);
            slot=count==1?249:count==2?212:202;
            var anchor=R(742,719,116,128);
            if(selectedZone==Zone.Hand){
                anchor=HandLayout.Bounds(0,Board.sides[0].hand.Length,selectedIndex,false,true,profile.reduced);
            }else if(selectedZone!=Zone.None){
                var z=selectedZone==Zone.High?Zone.Extra:selectedZone;
                var s=z==Zone.Extra?stage.Find(Zone.Extra,0):stage.Find(z,0,selectedIndex);
                if(s!=null)anchor=stage.Bounds(s);
            }
            float w=count*slot+65+(methods.Count>CommandsPerPage?77:0);
            float x=Mathf.Clamp(anchor.center.x-count*slot*.5f-9,313,1286-w);
            stem=Mathf.Clamp(anchor.center.x,x+18,x+w-18);
            return R(x,Mathf.Clamp(anchor.y-98,156,652),w,76);
        }
        // The popover occludes board hit boxes, not just their pixels.
        bool InsideCommands{
            get{if(!HasCommands)return false;LocateCommands();return Inset(menuRect,-4).Contains(Mouse);}
        }
        bool CommandsInRail{
            get{if(!HasCommands)return false;LocateCommands();return dockCommands;}
        }

        void ActionMenu()
        {
            if(!HasCommands)return;
            LocateCommands();
            var box=menuRect;
            int first=firstCommand,count=visibleCommands;
            float slot=commandSlot;
            bool dock=dockCommands;
            Box(R(box.x-3,box.y+2,box.width+6,box.height+6),C(0x02051c,.72f),15);
            if(!dock)Diamond(pointerX,box.yMax+6,16,Sun);
            Border(box,C(0x070e28),C(0x696f91),12,1);
            if(dock){
                Text(R(box.x+13,box.y+4,box.width-124,41),"Hành động",16,Mint,Face.Bold,TextAnchor.MiddleLeft,false,13);
            }
            for(int k=0;k<count;k++){
                int j=first+k;
                int action=j==moveGroup?picked:methods[j].choices[0];
                var r=dock?R(box.x+10,box.y+51+k*(count==3?45:65),box.width-20,count==3?39:57):
                    R(box.x+9+slot*k,box.y+8,slot-8,59);
                string name=VerbLabel(action);
                string info=CommandNote(action);
                bool main=j==moveGroup;
                bool hot=Hot(r);
                Color fill=main?Sun:hot?C(0x263d68):C(0x15274d);
                Color fg=main?Ink:Ivory;
                if(hot&&main)fill=Color.Lerp(Sun,Ivory,.33f);
                Border(r,fill,hot?Ivory:main?Sun:C(0x5673a9),8,hot?2:1);
                bool second=info.Length>0&&r.height>=50;
                var label=R(r.x+8,r.y+(second?2:0),r.width-16,second?31:r.height);
                Mid(label,name,18,fg,Face.Bold,13);
                if(second)Mid(R(r.x+8,r.y+30,r.width-16,25),info,15,main?C(0x403209):Mint,Face.Bold,11);
                if(HoldCard(r,selectedZone,selectedSide,selectedIndex,selectedId,false,true,j))return;
                if(Hit(r,CommandKey(action))){ChooseAction(j);return;}
            }
            float headerY=box.y+(dock?5:13),headerH=dock?40:49;
            if(methods.Count>CommandsPerPage){
                int current=first/CommandsPerPage+1,pages=(methods.Count+CommandsPerPage-1)/CommandsPerPage;
                if(Button(R(box.xMax-126,headerY,66,headerH),current+"/"+pages+"  ›",null,true,16)){
                    SetMethod(first+count>=methods.Count?0:first+count);return;
                }
            }
            if(Button(R(box.xMax-53,headerY,44,headerH),"×",null,true,21))GUIReset();
        }
    }
}

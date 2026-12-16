using System;
using System.Collections;
using UnityEngine;
using static MemeDuel.G;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Shared by the short automated test and the narrated-by-actions take.
        // Replays establish repeatable decision points, then all choices are
        // made through the same on-screen controls as the Windows player.
        void CheckSlotGeometry()
        {
            for(int seat=0;seat<2;seat++){
                foreach(var row in new[]{Zone.Unit,Zone.Back}){
                    var first=stage.SlotBounds(stage.Find(row,seat,0));
                    float previous=0;
                    for(int i=0;i<5;i++){
                        var slot=stage.Find(row,seat,i);
                        var r=stage.SlotBounds(slot);
                        Verify(Mathf.Abs(first.width-r.width)<.02f&&Mathf.Abs(first.height-r.height)<.02f&&
                            Mathf.Abs(first.y-r.y)<.02f&&r.x>previous,"five separate aligned "+row+" cells");
                        previous=r.xMax;
                    }
                }
            }
            foreach(var cell in stage.slots){
                if(cell.zone!=Zone.Unit&&cell.zone!=Zone.Back)continue;
                var r=stage.SlotBounds(cell);
                foreach(bool guard in new[]{false,true}){
                    var paper=stage.PrintBounds(cell,guard);
                    Verify(r.x+1<paper.x&&r.xMax-1>paper.xMax&&r.y+1<paper.y&&r.yMax-1>paper.yMax,
                        "card fully inside slot "+cell.zone+" "+cell.side+" "+cell.index+" "+guard);
                    Verify((paper.center-r.center).sqrMagnitude<16,"card centred");
                }
            }
        }
        IEnumerator Demonstrate(string key,int column=-1)
        {
            if(recording)yield return ShowControl(key,column,15,8);
            else yield return Press(key,column);
        }
        IEnumerator Observe(string key,int duration=36)
        {
            if(recording)yield return Frames(duration);
            else{yield return Frames(3);Snap(key);}
        }
        IEnumerator TrialStyle(string label,bool local)
        {
            int index=controls.FindIndex(v=>v.label==label&&(v.rect.y>450)==local);
            Verify(index>=0,"field picker control "+label);
            var target=controls[index].rect.center;
            if(recording)yield return Follow(target,label,16,8);
            else yield return HitPoint(target,label);
        }
        IEnumerator ShowDrag(Vector2 from,Vector2 to)
        {
            if(recording){tip=from;cursorOpacity=1;Probe=from;yield return Frames(12);tapFrame=frame;tapAt=from;}
            yield return DragEvent(CardPointer.Press,from);
            if(recording){
                for(int step=1;step<24;step++){
                    float t=Mathf.SmoothStep(0,1,step/24f);
                    tip=Vector2.Lerp(from,to,t);
                    Probe=tip;cardProbe=CardPointer.Move;
                    yield return Drawn;
                }
                tip=to;
            }
            yield return DragEvent(CardPointer.Move,to);
            yield return Frames(recording?16:2);
            yield return DragEvent(CardPointer.Release,to);
        }
        IEnumerator SettleTable()
        {
            for(int i=0;i<750&&stage.Busy;i++)yield return Drawn;
            Verify(!stage.Busy,"input available after resolution");
            yield return Frames(3);
        }
        IEnumerator ShowReadbacks()
        {
            if(recording)Mark("Xem bộ ban đầu và nguồn thay đổi");
            yield return Demonstrate("Tạm dừng");
            yield return Demonstrate("Xem bộ của bạn");
            Verify(overlay==Overlay.Roster&&roster.main.Length==40&&!seeExtra&&members.Count>0,"deck at match start");
            int total=0,last=-1;
            foreach(var member in members){
                Verify(member.id>last,"initial roster groups prints, no draw order");
                last=member.id;total+=member.count;
            }
            Verify(total==40,"all copies in the starting list");
            yield return Observe("initial-list",54);
            if(!recording){
                int first=members[0].id;
                yield return Press("Đọc "+db.cards[first].original.code);
                Verify(overlay==Overlay.Inspect&&inspectId==first,"read an entry from the submitted list");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Roster&&members.Count>0,"return to list after card detail");
            }
            yield return Demonstrate("Quay lại");
            Verify(overlay==Overlay.Pause,"return to pause after starting list");
            yield return Demonstrate("TIẾP TỤC");
            Verify(overlay==Overlay.None&&Board.rev==1,"no card played while reading deck");

            yield return DragSetup("chapter1",1);
            int id=db.Id("MM-E1");
            yield return Demonstrate("Bộ phụ");
            var source=Control(db.Name(id));
            var target=stage.Bounds(stage.Find(Zone.Unit,0,2)).center;
            yield return ShowDrag(source,target);
            yield return Observe("extra-drop",23);
            yield return Demonstrate("drop/"+pendingDrop.anchor);
            Verify(overlay==Overlay.Materials&&Board.rev==1,"materials pending");
            yield return Observe("extra-price",41);
            yield return Demonstrate("DÙNG NHÓM NÀY");
            yield return SettleTable();
            Verify(Board.rev==2&&Board.sides[0].units[2].id==id,"summoned from reserve");
            yield return Demonstrate("Nhật ký");
            yield return Observe("journal",41);
            yield return Demonstrate("Xem nguyên liệu");
            Verify(overlay==Overlay.Log&&logFocus>=0&&history[logFocus].id==id&&
                history[logFocus].paid?.Length==2,"two public materials attached to the right summon");
            yield return Observe("journal-paid",63);
            if(!recording){
                yield return Press("log-material/0");
                Verify(overlay==Overlay.Inspect&&inspectId==history[logFocus].paid[0].id,"material card detail");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Log&&logFocus>=0,"material list retained");
            }
            yield return Demonstrate("Trở lại nhật ký");
            yield return Demonstrate("Quay lại");
            yield return ShowDrag(CardPoint(1),target);
            yield return SettleTable();
            Verify(Board.rev==3,"spell confirmed");
            yield return Demonstrate("Trạng thái sân");
            Verify(overlay==Overlay.Status&&statusSeat==0&&statusUnits.Contains(2),"visible affected unit");
            var unit=Board.sides[0].units[2];
            Verify(unit.mods?.Length>0,"public stat breakdown from Rust");
            int atk=db.cards[id].atk,def=db.cards[id].def;
            foreach(var mod in unit.mods){atk+=mod.atk;def+=mod.def;}
            Verify(atk==unit.atk&&def==unit.def,"base plus modifiers gives current ATK and DEF");
            yield return Observe("status-home",72);
            if(!recording){
                int sourceIndex=activeRules.FindIndex(item=>item.id>=0&&item.detail.Contains("+300"));
                Verify(sourceIndex>=0,"named source of 300 ATK");
                yield return Press("status-source/"+sourceIndex);
                Verify(overlay==Overlay.Inspect&&inspectId==activeRules[sourceIndex].id,"read the modifier source");
                yield return Press("Quay lại");
                Verify(overlay==Overlay.Status&&statusIndex==2&&Board.rev==3,"modifier detail is read-only");
            }
            yield return Demonstrate("Đọc toàn bộ");
            Verify(overlay==Overlay.Inspect&&inspectId==id,"inspect unit from status");
            yield return Observe("status-card",33);
            yield return Demonstrate("Quay lại");
            Verify(overlay==Overlay.Status&&statusIndex==2,"selected unit preserved");
            yield return Demonstrate("Về bàn đấu");
            Verify(overlay==Overlay.None&&Board.rev==3,"read-only panels preserve state");
        }

        IEnumerator ShowSharedSummon()
        {
            if(recording)Mark("Dung hợp ở ô chung, đổi quái và chọn tư thế");
            yield return Scenario("brainrot","ai-hoi",2466,1,5);
            var shared=stage.SlotBounds(stage.Find(Zone.Unit,0,6)).center;
            yield return ShowDrag(CardPoint(1),shared);
            Verify(pendingDrop!=null&&pendingDrop.pairByMonster&&pendingDrop.options.Count>=4,"fusion choices");
            yield return Observe("fusion-first",38);
            yield return Demonstrate("Sau",1);
            int next=pendingDrop.options[3];
            var wish=Board.actions[next];
            Verify(wish.guard&&wish.to==6&&Board.rev==5,"second monster defense before payment");
            Probe=tip=Control("drop/"+next);
            yield return Observe("fusion-second",47);
            yield return Demonstrate("drop/"+next);
            Verify(overlay==Overlay.Materials&&Board.rev==5,"no charge before materials");
            yield return Observe("fusion-materials",36);
            yield return Demonstrate("DÙNG NHÓM NÀY");
            yield return SettleTable();
            var used=match.tape.moves[5];
            Verify(Board.rev==6&&used.verb==wish.verb&&used.from==wish.from&&used.to==6&&used.guard,
                "confirmed exactly the second fusion monster and its pose in the right shared slot");
            yield return Observe("fusion-result",42);
        }

        IEnumerator InteractionTest()
        {
            if(!recording){
                int historyStart=history.Count;
                Record(new Board{turn=3,winner=-2,cues=new[]{
                    new Cue{kind="discard",side=0,text="drop"},
                    new Cue{kind="turn",side=1,text="new"},
                    new Cue{kind="draw",side=1,text="draw"}}});
                Verify(history[historyStart].turn==2&&history[historyStart+1].turn==3&&history[historyStart+2].turn==3,"last discard belongs to previous turn");
                Record(new Board{turn=60,winner=-1,cues=new[]{new Cue{kind="finish",side=0,text="tie"}}});
                Verify(history[historyStart+3].turn==60&&history[historyStart+3].side==TieEvent,"draw has no winning side");
                history.RemoveRange(historyStart,4);
            }
            if(recording)Mark("Học ngay trên bàn");
            yield return Observe("home",35);
            yield return Demonstrate("HƯỚNG DẪN CHƠI");
            yield return Observe("lesson",55);
            yield return Demonstrate("Chọn Hand 0");
            yield return Observe("lesson-command",27);
            yield return Demonstrate("Triệu hồi thường");
            yield return SettleTable();
            yield return Observe("lesson-first",43);
            yield return Demonstrate("BƯỚC TIẾP THEO");
            yield return Observe("lesson-cheems",51);
            var to=stage.SlotBounds(stage.Find(Zone.Unit,0,Intended.to)).center;
            yield return ShowDrag(Control("Chọn Hand "+Intended.from),to);
            Verify(Offered("special")==studyAction,"guided special from highlighted hand");
            yield return Observe("lesson-confirm",39);
            yield return Demonstrate("drop/"+studyAction);
            yield return SettleTable();
            yield return Observe("lesson-pair",42);
            yield return Demonstrate("Về sảnh");
            if(recording)Mark("Hai người chọn hai nửa sân");
            yield return Demonstrate("Linh thú");
            yield return Observe("wardrobe",24);
            yield return Demonstrate("Xem thử sân");
            CheckSlotGeometry();
            Verify(stage.FieldSkin(0)==0&&stage.FieldSkin(1)==1,"independent previews");
            yield return Observe("field-01",44);
            yield return TrialStyle("Phố đèn lồng",true);
            Verify(nearStyle==1&&farStyle==1&&profile.skin==0,"trying a field never writes the profile");
            yield return Observe("field-11",37);
            yield return TrialStyle("Toàn cầu",false);
            Verify(nearStyle==1&&farStyle==0&&stage.FieldSkin(1)==0,"reverse mixed fields");
            yield return Observe("field-10",44);
            yield return TrialStyle("Toàn cầu",true);
            Verify(nearStyle==0&&farStyle==0,"full arcade field");
            yield return Observe("field-00",35);
            yield return Demonstrate("Dùng sân này");
            Verify(page==Place.Mascots&&profile.skin==0,"applied preview");
            Home();yield return Drawn;
            if(recording)Mark("Thả vào ô rồi chọn cách ra bài");
            yield return DragSetup("duo",0);
            CheckSlotGeometry();
            yield return Observe("before",35);
            var start=CardPoint(0);
            to=stage.SlotBounds(stage.Find(Zone.Unit,0,1)).center;
            yield return ShowDrag(start,to);
            var choice=Offered("summon",true);
            Verify(Board.rev==0&&Board.actions[choice].to==1,"slot 2 reserved");
            yield return Observe("post-drop",30);
            Probe=tip=Control("drop/"+choice);
            yield return Observe("defense",39);
            yield return Demonstrate("drop/"+choice);
            yield return SettleTable();
            Verify(Board.rev==1&&Board.sides[0].units[1].hidden&&Board.sides[0].units[1].guard,"guard confirmed only once");
            yield return Observe("defense-set",47);
            if(recording)Mark("Bấm để tự đặt và đọc toàn bộ");
            yield return DragSetup("duo",0);
            if(recording)yield return Follow(CardPoint(0),"hand",18,8);
            else yield return HitPoint(CardPoint(0),"choose monster");
            yield return Observe("click-menu",46);
            yield return Demonstrate("Đọc toàn bộ",0);
            yield return Observe("read-all",65);
            yield return Demonstrate("Quay lại");
            yield return Demonstrate("Triệu hồi thường");
            yield return SettleTable();
            Verify(Board.rev==1&&Board.sides[0].units[2].id==db.Id("Q15"),"auto placement at centre");
            yield return Observe("centre",44);
            yield return ShowReadbacks();
            yield return ShowSharedSummon();
            if(recording)Mark("Lượt đối thủ và quyền đáp trả");
            yield return Scenario("toang","cs",35,0,14);
            Verify(Board.active==1&&Board.actor==0&&ChainOpen&&Verb("pass")>=0,"defender has priority");
            yield return Observe("reply-prompt",63);
            if(!recording){
                yield return Press("Trạng thái sân");
                yield return Press("ĐỐI THỦ");
                Verify(statusSeat==1&&statusUnits.Count>0&&statusUnits.TrueForAll(j=>
                    PublicUnit(Board.sides[1].units[j])),"no hidden opposing monsters in status");
                Snap("status-away");
                yield return Press("Về bàn đấu");
                Verify(Board.rev==14&&Board.active==1&&Board.actor==0&&ChainOpen,"read during a response");
            }
            yield return Demonstrate("ready/0");
            yield return Observe("reply-detail",57);
            yield return Demonstrate(CommandKey(picked));
            Verify(Board.rev==15,"defender committed the reply");
            yield return SettleTable();
            yield return Observe("resolved",41);
            Home();yield return Frames(3);
            if(recording)Mark("Thử tay đầu và cài đặt");
            yield return Demonstrate("Kho bài");
            yield return Observe("catalog",27);
            yield return Demonstrate("Rút thử 5 lá");
            yield return Observe("draw",43);
            yield return Demonstrate("sample/4");
            yield return Observe("draw-effect",36);
            yield return Demonstrate("Rút lại");
            yield return Observe("redraw",38);
            yield return Demonstrate("Quay lại");
            EscapeLibrary();yield return Frames(4);
            Verify(page==Place.Home,"leave the unedited library");
            yield return Demonstrate("Cài đặt");
            yield return Observe("sound",32);
            yield return Demonstrate("Hiển thị");
            yield return Observe("graphics",32);
            yield return Demonstrate("Trận đấu");
            yield return Demonstrate("Lớn");
            yield return Observe("settings",34);
            yield return Demonstrate("Đã xong");
            yield return Observe("return",25);
            Debug.Log("Controls PASS • tutorial, both fields, positions, reader, response, sample and settings");
        }
    }
}

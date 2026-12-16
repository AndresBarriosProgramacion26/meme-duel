using System;
using System.Collections;
using UnityEngine;
using static MemeDuel.G;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        int dragEventNumber;
        IEnumerator DragEvent(CardPointer input,Vector2 p)
        {
            Probe=p;cardProbe=input;dragEventNumber++;
            yield return Drawn;
            Verify(cardProbe==CardPointer.None&&Consumed,"pointer "+dragEventNumber+" "+input+" "+p+" at "+page+" "+overlay+" rev "+Board?.rev);
            yield return Drawn;
        }
        IEnumerator DragSetup(string key,int rev)
        {
            var original=Array.Find(reel.clips,t=>t.key==key)??Array.Find(tutorials.clips,t=>t.key==key);
            var copy=JsonUtility.FromJson<Tape>(JsonUtility.ToJson(original.tape));
            Array.Resize(ref copy.moves,rev);
            Probe=noPointer;
            yield return InPosition(copy,1);
        }
        int Offered(string verb,bool guard=false)
        {
            Verify(pendingDrop!=null&&pendingDrop.owner.board==Board&&overlay==Overlay.None,"waiting for player after release");
            int action=pendingDrop.options.FindIndex(i=>Board.actions[i].verb==verb&&Board.actions[i].guard==guard);
            Verify(action>=0,"post-drop option "+verb+"/"+guard+" • "+string.Join(" ",pendingDrop.options.ConvertAll(i=>VerbLabel(i))));
            return pendingDrop.options[action];
        }
        IEnumerator ConfirmDrop(string verb,bool guard=false)
        {
            int action=Offered(verb,guard);
            yield return Press("drop/"+action);
            Verify(pendingDrop==null,"choice dismissed after "+verb);
        }
        IEnumerator DragTest()
        {
            for(int n=1;n<=60;n++){
                for(int side=0;side<2;side++)for(int i=0;i<n;i++){
                    var r=HandLayout.Bounds(side,n,i,false);
                    float radians=HandLayout.Angle(side,n,i)*Mathf.Deg2Rad;
                    float dy=Mathf.Abs(Mathf.Sin(radians))*r.width*.5f+Mathf.Abs(Mathf.Cos(radians))*r.height*.5f;
                    Verify(r.center.y-dy>=5&&r.center.y+dy<=893&&r.x>316&&r.xMax<1284,"hand edges");
                }
            }
            yield return DragSetup("duo",0);
            var pos=CardPoint(0);
            var dst=stage.Bounds(stage.Find(Zone.Unit,0,1)).center;
            var empty=new Vector2(224,354);
            for(int j=0;j<5;j++){
                var slot=stage.Find(Zone.Unit,0,j);
                var place=stage.Bounds(slot).center;
                yield return DragEvent(CardPointer.Press,CardPoint(0));
                yield return DragEvent(CardPointer.Move,place);
                yield return DragEvent(CardPointer.Release,place);
                int defense=Offered("summon",true);
                Probe=Control("drop/"+defense);
                yield return Frames(4);
                Verify(Board.rev==0&&Board.actions[defense].to==j&&pendingDrop.action==defense&&stage.HasPreview(slot),
                    "defense preview at column "+(j+1));
                Snap("slot-"+(j+1));
                yield return DragEvent(CardPointer.Cancel,place);
                Probe=noPointer;
                yield return Drawn;
                Verify(!stage.HasPreview(slot)&&pendingDrop==null&&Board.rev==0,"cancel each column");
            }
            // A single click still selects. A short movement before release is a click, too.
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,pos+new Vector2(3,-2));
            Verify(hasChoice&&picked>=0&&Board.rev==0,"click fallback");Snap("tap");
            int guardChoice=methods.FindIndex(m=>Board.actions[m.choices[0]].guard);
            var button=controls.FindLast(c=>c.label==VerbLabel(methods[guardChoice].choices[0])).rect;
            Verify(button.width>120&&Board.rev==0,"both stances offered without changing the board");
            yield return DragEvent(CardPointer.Press,button.center);
            yield return DragEvent(CardPointer.Move,dst);
            Verify(Board.actions[DropAt(dst)].guard,"command respects posture");
            Snap("hybrid");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&Board.sides[0].units[1].hidden,"button then drag resolves once");
            yield return DragSetup("duo",0);
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,pos);
            var directButton=controls.FindLast(c=>c.label==VerbLabel(picked)).rect;
            int target=Board.actions[picked].to;
            yield return DragEvent(CardPointer.Press,directButton.center);
            yield return DragEvent(CardPointer.Release,directButton.center);
            Verify(Board.rev==1&&Board.sides[0].units[target].id==db.Id("Q15"),"click suggested slot once");
            stage.CancelScene();yield return Drawn;
            var other=stage.Bounds(stage.Find(Zone.Unit,0,target==3?1:3)).center;
            yield return DragEvent(CardPointer.Press,CardPoint(0));
            yield return DragEvent(CardPointer.Release,other);
            Verify(Board.rev==1&&pendingDrop!=null,"second release is not a play");
            yield return ConfirmDrop("special");
            Verify(Board.rev==2,"click and drag in one turn");
            yield return DragSetup("duo",0);
            GUIReset();
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,empty);
            Verify(Carrying&&DropAt(empty)<0,"invalid spot");
            yield return DragEvent(CardPointer.Release,empty);
            Verify(!hasChoice&&Board.rev==0&&!Carrying&&Board.sides[0].hand[0]==db.Id("Q15"),"bounce");
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);
            Snap("summon");
            Verify(Board.rev==0&&!Board.actions[DropAt(dst)].guard,"attack stance");
            yield return DragEvent(CardPointer.Release,dst);
            int guard=Offered("summon",true);
            Verify(pendingDrop.options.Count==2&&Board.rev==0,"both positions offered without spending");
            Snap("decide");
            Probe=controls.FindLast(item=>item.label=="drop/"+guard).rect.center;
            yield return Frames(4);
            Verify(pendingDrop.action==guard&&stage.HasPreview(stage.Find(Zone.Unit,0,1)),"defense preview");
            Snap("rotate");
            yield return Press("Đọc toàn bộ");
            Verify(overlay==Overlay.Inspect&&inspectId==db.Id("Q15")&&Board.rev==0,"read during decision");
            yield return Press("Quay lại");
            Verify(pendingDrop!=null&&pendingDrop.action==guard&&overlay==Overlay.None&&Board.rev==0,"reading preserves unconfirmed slot and pose");
            yield return DragEvent(CardPointer.Cancel,dst);
            Verify(Board.rev==0&&carry==null&&pendingDrop==null,"post-drop cancel");
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,dst);
            yield return HitPoint(new Vector2(70,672),"outside drop choices");
            Verify(Board.rev==0&&pendingDrop==null&&!hasChoice,"outside cancels");
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,dst);
            yield return HitPoint(stage.Bounds(stage.Find(Zone.Unit,0,4)).center,"change destination");
            Verify(Board.rev==0&&Board.actions[Offered("summon")].to==4,"new cell before accepting");
            yield return Press("×");
            Verify(Board.rev==0&&pendingDrop==null,"visible close button cancels");
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==0&&Board.actions[Offered("summon")].to==1,"fast release retained cell");
            yield return ConfirmDrop("summon");
            Verify(Board.rev==1&&Board.sides[0].units[1].id==db.Id("Q15")&&!Board.sides[0].units[1].guard,"fast release");
            stage.CancelScene();yield return Drawn;
            pos=CardPoint(0);dst=stage.Bounds(stage.Find(Zone.Unit,0,3)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&Offered("special",true)>=0,"both special positions");Snap("special");
            yield return ConfirmDrop("special");
            Verify(Board.rev==2&&Board.sides[0].units[3].id==db.Id("Q16"),"special summon");
            stage.CancelScene();yield return Drawn;Snap("placed");

            yield return DragSetup("duo",0);
            yield return DragEvent(CardPointer.Press,CardPoint(0));
            yield return DragEvent(CardPointer.Move,dst);
            yield return DragEvent(CardPointer.Release,dst);
            yield return ConfirmDrop("summon",true);
            Verify(Board.rev==1&&Board.sides[0].units[3].guard&&Board.sides[0].units[3].hidden,"set by gesture");

            stage.CancelScene();Probe=noPointer;yield return Frames(4);Snap("guard");
            yield return Press("Trạng thái sân");
            Verify(overlay==Overlay.Status&&statusUnits.Count==0&&activeRules.Count==0,"no details or sources for a set monster");
            Snap("status-private");
            yield return Press("Về bàn đấu");
            yield return DragSetup("chapter1",1);
            yield return Press("Bộ phụ");
            int card=db.Id("MM-E1");
            var item=controls.Find(x=>x.label==db.Name(card));
            Verify(item.rect.width>0,"extra list");
            dst=stage.Bounds(stage.Find(Zone.Unit,0,2)).center;
            yield return DragEvent(CardPointer.Press,item.rect.center);
            yield return DragEvent(CardPointer.Move,dst);
            Verify(overlay==Overlay.None&&carry.pile&&Carrying,"leave pile while dragging");Snap("fusion");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&!WaitingForPayment&&pendingDrop!=null,"extra confirmation first");
            yield return Press("drop/"+pendingDrop.anchor);
            Verify(Board.rev==1&&WaitingForPayment&&overlay==Overlay.Materials,"no automatic payment");Snap("price");
            yield return Press("Quay lại");
            Verify(Board.rev==1&&!WaitingForPayment&&overlay==Overlay.None,"cost canceled");
            yield return Press("Bộ phụ");
            yield return DragEvent(CardPointer.Press,item.rect.center);
            yield return DragEvent(CardPointer.Release,dst);
            yield return Press("drop/"+pendingDrop.anchor);
            yield return Press("DÙNG NHÓM NÀY");
            Verify(Board.rev==2&&Board.sides[0].units[2].id==card,"pay at requested slot");
            stage.CancelScene();yield return Drawn;
            yield return DragEvent(CardPointer.Press,CardPoint(1));
            yield return DragEvent(CardPointer.Move,dst);Snap("spell");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==3,"target spell by drop");
            yield return DragSetup("chapter1",19);
            pos=stage.Bounds(stage.Find(Zone.Unit,0,3)).center;
            dst=stage.Bounds(stage.Find(Zone.Unit,1,5)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);Snap("attack");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==20,"attack a monster");
            stage.CancelScene();yield return Drawn;
            pos=stage.Bounds(stage.Find(Zone.Unit,0,6)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,LifeFrame(1).center);
            Verify(Board.rev==20,"life gauge is not a target");
            dst=stage.DefendedUI(1);
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);Snap("direct");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==21&&stage.Direct&&stage.Striking,"hit companion by gesture");
            Home();yield return Drawn;
            yield return Press("HƯỚNG DẪN CHƠI");
            Verify(page==Place.Guided&&studyStep==0,"open hands-on practice");
            pos=controls.Find(x=>x.label=="Chọn Hand 0").rect.center;
            dst=stage.Bounds(stage.Find(Zone.Unit,0,1)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);Snap("guided");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==0&&pendingDrop!=null,"tutorial also asks");Snap("guided-menu");
            yield return Press("drop/"+studyAction);
            Verify(Board.rev==1&&studyPart==StudyPart.Result,"practice drag");
            yield return SpellDropTest();
            yield return Scenario("brainrot","ai-hoi",2466,1,5);
            Verify(Board.sides[0].hand[1]==db.Id("BR-15"),"second card is the fusion spell");
            for(int extra=5;extra<=6;extra++){
                var shared=stage.Find(Zone.Unit,0,extra);
                var place=stage.Bounds(shared).center;
                yield return DragEvent(CardPointer.Press,CardPoint(1));
                yield return DragEvent(CardPointer.Move,place);
                Verify(DropAt(place)>=0,"shared zone is a valid target "+extra);
                yield return DragEvent(CardPointer.Release,place);
                int pose=Offered("merge",true);
                var list=pendingDrop.options;
                Verify(pendingDrop.pairByMonster&&list.Count>=4&&list.Count%2==0&&list[1]==pose,
                    "each fusion monster has one page");
                for(int k=0;k<list.Count;k+=2){
                    var m=Board.actions[list[k]];var alternate=Board.actions[list[k+1]];
                    Verify(m.from==alternate.from&&!m.guard&&alternate.guard&&m.to==extra&&alternate.to==extra,
                        "two stances, same fusion monster and shared position");
                }
                yield return Press("Sau");
                Verify(pendingDrop.action==list[2]&&Board.rev==5,"next pair does not pay");
                yield return Press("Đọc toàn bộ");
                Verify(overlay==Overlay.Inspect&&inspectId==packet.source[list[2]],"inspect the requested fusion monster");
                yield return Press("Quay lại");
                yield return Press("Trước");
                Verify(pendingDrop.action==list[0]&&Board.rev==5,"previous pair does not pay");
                Probe=Control("drop/"+pose);
                yield return Frames(4);
                Verify(Board.rev==5&&Board.actions[pose].to==extra&&pendingDrop.action==pose&&stage.HasPreview(shared),
                    "fusion preview in shared column "+extra);
                Snap("shared-"+(extra-4));
                yield return DragEvent(CardPointer.Cancel,place);
                Probe=noPointer;yield return Drawn;
                Verify(!stage.HasPreview(shared)&&pendingDrop==null&&Board.rev==5,"no cost for a shared slot preview");
            }
            Debug.Log("Drag checks • click, release, cancel, guard, summon, special, payment, spell, attack, direct, guided");
        }
        IEnumerator SpellDropTest()
        {
            // Same hand and back-row cell. The spell can target either enemy,
            // and only the final choice of a victim should spend its 800 LP.
            foreach(bool activate in new[]{false,true}){
                yield return Scenario("cs","meo",3,1,7);
                int spell=db.Id("CS16"),lp=Board.sides[0].lp,victim=Board.sides[1].units[5].id;
                Verify(Board.sides[0].hand[2]==spell&&victim>=0,"paid spell and second target");
                var cell=stage.Find(Zone.Back,0,3);
                yield return ShowDrag(CardPoint(2),stage.SlotBounds(cell).center);
                int cast=Offered("cast"),set=Offered("set");
                var placed=Board.actions[set];
                Verify(pendingDrop.options.Count==2&&placed.from==2&&placed.to==3&&placed.side==0&&
                    Board.actions[cast].from==2&&LifeCost(cast)=="Trả 800 LP","activate or set the dragged spell");
                Verify(Board.rev==7&&Board.sides[0].lp==lp&&Board.sides[0].supports[3].id==-2,"release spends nothing");
                if(!activate){
                    Snap("spell-choices");
                    yield return ConfirmDrop("set");
                    var support=Board.sides[0].supports[3];
                    Verify(Board.rev==8&&match.tape.moves[7].Equals(placed)&&support.hidden&&support.id==spell&&
                        Board.sides[0].lp==lp&&Board.sides[1].units[5].id==victim,"set only in the requested cell");
                    continue;
                }
                yield return ConfirmDrop("cast");
                Verify(choosingTarget&&Board.rev==7&&Board.sides[0].lp==lp&&!stage.HasPreview(cell),
                    "activation awaits a target without spending LP");
                int target=AimAt(Zone.Unit,1,5);
                Verify(target>=0&&AimAt(Zone.Unit,1,2)>=0&&target!=cast,"choose a different legal enemy");
                var chosen=Board.actions[target];
                Snap("spell-target");
                yield return HitPoint(stage.Bounds(stage.Find(Zone.Unit,1,5)).center,"target second enemy");
                Verify(Board.rev==8&&match.tape.moves[7].Equals(chosen)&&Board.sides[0].lp==lp-800&&
                    Board.sides[0].supports[3].id==-2&&Board.sides[1].units[5].id==-2&&
                    Array.IndexOf(Board.sides[1].@out,victim)>=0,"activate once and banish the selected enemy");
                Verify(Array.Exists(Board.cues,e=>e.kind=="damage"&&e.n==800&&e.side==0&&e.text=="Trả 800 LP")&&
                    history.Exists(e=>e.label=="Trả 800 LP"&&e.side==0),"paid LP identified in the public journal");
                stage.CancelScene();Probe=noPointer;
                yield return Drawn;
                OpenLog();yield return Drawn;Snap("spell-paid");ClosePopup();
            }
        }
    }
}

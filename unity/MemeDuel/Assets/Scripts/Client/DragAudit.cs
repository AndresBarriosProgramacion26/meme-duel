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
            // A single click still selects. A short movement before release is a click, too.
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,pos+new Vector2(3,-2));
            Verify(hasChoice&&picked>=0&&Board.rev==0,"click fallback");Snap("tap");
            int guardChoice=methods.FindIndex(m=>Board.actions[m.choices[0]].guard);
            yield return Press("Đổi cách "+guardChoice);
            Verify(Board.actions[picked].guard&&Board.rev==0,"choose set without committing");
            var button=controls.FindLast(c=>c.label==VerbLabel(picked)).rect;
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
            yield return DragEvent(CardPointer.Next,dst);
            Verify(Board.actions[DropAt(dst)].guard,"defense preview");Snap("rotate");
            yield return DragEvent(CardPointer.Cancel,dst);
            Verify(Board.rev==0&&carry==null,"cancel");
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&Board.sides[0].units[1].id==db.Id("Q15")&&!Board.sides[0].units[1].guard,"fast release");
            stage.CancelScene();yield return Drawn;
            pos=CardPoint(0);dst=stage.Bounds(stage.Find(Zone.Unit,0,3)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==2&&Board.sides[0].units[3].id==db.Id("Q16"),"special summon");
            stage.CancelScene();yield return Drawn;Snap("placed");

            yield return DragSetup("duo",0);
            yield return DragEvent(CardPointer.Press,CardPoint(0));
            yield return DragEvent(CardPointer.Move,dst);
            yield return DragEvent(CardPointer.Next,dst);
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&Board.sides[0].units[3].guard&&Board.sides[0].units[3].hidden,"set by gesture");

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
            Verify(Board.rev==1&&WaitingForPayment&&overlay==Overlay.Materials,"no automatic payment");Snap("price");
            yield return Press("Quay lại");
            Verify(Board.rev==1&&!WaitingForPayment&&overlay==Overlay.None,"cost canceled");
            yield return Press("Bộ phụ");
            yield return DragEvent(CardPointer.Press,item.rect.center);
            yield return DragEvent(CardPointer.Release,dst);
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
            yield return Press("Bài 1");
            yield return Press("Đáp án "+(CurrentStudy.answer+1));
            yield return Press("RA SÂN TẬP");
            pos=controls.Find(x=>x.label=="Chọn Hand 0").rect.center;
            dst=stage.Bounds(stage.Find(Zone.Unit,0,1)).center;
            yield return DragEvent(CardPointer.Press,pos);
            yield return DragEvent(CardPointer.Move,dst);Snap("guided");
            yield return DragEvent(CardPointer.Release,dst);
            Verify(Board.rev==1&&studyPart==StudyPart.Result,"practice drag");
            Debug.Log("Drag checks • click, release, cancel, guard, summon, special, payment, spell, attack, direct, guided");
        }
    }
}

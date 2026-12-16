using System.Collections;
using UnityEngine;
using static MemeDuel.G;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        IEnumerator TryOrnament(int key,int pause=4,int segment=0)
        {
            Vector2 point=stage.SceneryPoint(key,segment);
            int hit=stage.SceneryAt(point,out int result);
            string label=stage.SceneryName(key);
            Debug.Log("Ornament "+key+" • "+label+" • "+point+" hit "+hit+" part "+result);
            Verify(hit==key, "projection "+label+" at "+point);
            int n=propClicks;
            if(recording)yield return Follow(point,label,11,4);
            else yield return HitPoint(point,label);
            Verify(propClicks==n+1&&lastSound==stage.SceneryCode(key),"tactile reaction "+key+" "+label);
            yield return Frames(pause);
        }
        IEnumerator PreviewPan(float dx,float dy,int count)
        {
            var a=new Vector2(794,420);
            var b=a+new Vector2(dx,dy);
            BeginRotation(a,-1,0);
            for(int i=1;i<=count;i++){
                var v=Vector2.Lerp(a,b,Mathf.SmoothStep(0,1,i/(float)count));
                MoveCamera(v);
                yield return Drawn;
            }
            EndRotation(b,false,-1,-1);
        }
        IEnumerator InspectFields()
        {
            profile.familiar=profile.skin=0;profile.reduced=false;profile.coach=true;
            Apply();Home();yield return Frames(4);
            yield return Press("Linh thú");
            yield return Frames(3);Snap("four-fields");
            yield return Press("Xem thử sân");yield return Frames(4);
            Verify(page==Place.Field&&nearStyle==0&&farStyle==1,"default comparison");
            for(int i=0;i<4;i++){
                yield return TrialStyle(FieldName(i),true);
                for(int j=0;j<4;j++){
                    yield return TrialStyle(FieldName(j),false);
                    yield return Frames(3);
                    Verify(stage.FieldSkin(0)==i&&stage.FieldSkin(1)==j&&profile.skin==0,"independent halves "+i+j);
                    CheckSlotGeometry();Snap("map-"+i+j);
                }
            }
            for(int round=0;round<2;round++){
                yield return TrialStyle(FieldName(round*2),true);
                yield return TrialStyle(FieldName(round*2+1),false);
                for(int k=0;k<DuelStage.ObjectCount;k++){
                    yield return TryOrnament(k,7);
                    Verify(!stage.Busy&&lastProp==k,"field remains interactive "+k);
                    if(k%6==5)Snap("corner-"+round+"-"+k);
                }
                yield return Press("Góc thấp");yield return Frames(2);Snap("tilt-"+round);
                yield return TryOrnament(11,8);
                yield return Press("Góc mặc định");
                yield return Press("Xem gần");
                Verify(stage.ViewingItem&&stage.ViewKey==11,"display last item");
                yield return Frames(3);Snap("hero-"+(1+round*2));
                int before=propClicks;
                var point=stage.SceneryPoint(stage.ViewKey);
                BeginRotation(point,11,0);
                EndRotation(point,false,11,1);
                Verify(propClicks==before,"releasing over a different section stays silent");
                foreach(int px in new[]{8,9,10}){
                    BeginRotation(point,11,0);
                    EndRotation(point+Vector2.right*px,false,11,0);
                    if(px<9)before++;
                    Verify(!fieldHeld&&propClicks==before,"camera slop "+px);
                    yield return Frames(9);
                }
                yield return PreviewPan(238,52,21);
                Verify(Mathf.Abs(stage.ItemYaw)>53&&stage.ItemTilt<32&&propClicks==before,"orbit, no accidental prop");
                Snap("side-"+round);
                yield return Press("Góc mặc định");
                for(int k=0;k<DuelStage.ObjectCount;k++){
                    yield return Press("gallery/"+k);
                    Verify(stage.ViewKey==k,"gallery next "+k);
                    Verify(stage.FramingSafe(),"item fits title and footers "+stage.SceneryName(k));
                    yield return TryOrnament(k,stage.SceneryCode(k) switch{20=>22,17=>11,7=>11,_=>9});
                    Snap("toy-"+stage.SceneryCode(k).ToString("00"));
                }
                Back();yield return Frames(2);
                Verify(page==Place.Field&&!stage.ViewingItem&&stage.Camera.farClipPlane==85,"camera restored");
            }
            yield return TrialStyle(FieldName(2),true);
            yield return Press("Dùng sân này");
            Verify(page==Place.Mascots&&profile.skin==2,"choose coral");
            yield return Press(FieldName(3));
            Verify(profile.skin==3,"choose orbit");
            yield return Press("Xem thử sân");
            yield return TrialStyle(FieldName(1),true);
            yield return Press("Quay lại");
            Verify(profile.skin==3,"cancelled selection is not saved");
            profile.reduced=true;Apply();yield return Press("Xem thử sân");yield return Frames(4);
            foreach(int quality in new[]{0,1,2}){
                stage.SetPropDetail(quality);yield return Frames(2);
                Snap("detail-"+quality);
            }
            Snap("still-a");yield return TryOrnament(5,3);Snap("still-lit");
            yield return Frames(38);Snap("still-b");
            yield return Press("Dùng sân này");
            Home();profile.reduced=false;Apply();yield return Drawn;
            yield return DragSetup("duo",0);
            yield return SettleTable();
            yield return Frames(4);Snap("in-match");
            yield return ConfirmCosmeticOnly(true);
            int prior=propClicks;
            yield return ShowDrag(CardPoint(0),stage.SlotBounds(stage.Find(Zone.Unit,0,1)).center);
            Verify(pendingDrop!=null&&propClicks==prior&&Board.rev==0,"a drag is still a game gesture");
            Snap("choices");
            Debug.Log("Ornaments PASS • 16 pairs / 24 unique meshes / "+propClicks+" recorded interactions");
        }

        IEnumerator ConfirmCosmeticOnly(bool local)
        {
            var board=Board;int rev=board.rev,log=history.Count;
            string digest=roomDigest;
            int commands=lanCommands;
            yield return Frames(3);
            int touches=propClicks;
            var start=stage.SceneryPoint(2);
            BeginFieldTap(2,0,start);ReleaseFieldTap(2,0,start+Vector2.right*9);
            BeginFieldTap(2,0,start);ReleaseFieldTap(2,1,start);
            BeginFieldTap(2,0,start);ReleaseFieldTap(-1,-1,start);
            BeginFieldTap(2,0,start);StopFieldDrag();ReleaseFieldTap(2,0,start);
            Verify(touches==propClicks,"moved, missed and cancelled touches are silent");
            yield return TryOrnament(2,5);
            if(local){
                yield return TryOrnament(11,7);
                Snap("roof-tap");
            }
            var oldView=stage.Camera.transform.position;
            yield return Press("Góc toàn sân");yield return Frames(2);
            Verify(WithoutPanels&&(stage.Camera.transform.position-oldView).sqrMagnitude>1,"temporary scenery view");
            yield return TryOrnament(11,6);
            Snap(local?"in-match-open":"guest-tap");
            if(local){
                for(int k=0;k<DuelStage.ObjectCount-1;k++)
                    yield return TryOrnament(k,3,k%6==4?2:0);
            }
            yield return Press("Trở về sân");
            Verify(stage.Camera.transform.position==oldView,"original game projection");
            Verify(!WithoutPanels&&Board==board&&Board.rev==rev&&history.Count==log&&roomDigest==digest&&
                !orderSent&&commands==lanCommands&&overlay==Overlay.None&&!hasChoice&&!stage.Busy,"non-blocking decoration");
        }
    }
}

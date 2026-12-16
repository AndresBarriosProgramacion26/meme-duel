using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // The table normally renders the new snapshot. During contact we temporarily retain
        // the old physical print at the struck zone until its removal becomes visible.
        readonly struct Removal
        {
            public readonly Station zone;
            public readonly int id,side;
            public readonly string kind;
            public readonly bool wasHidden,guard;
            public Removal(Station s,Cue cue,Fighter before)
            {zone=s;id=cue.id;side=cue.side;kind=cue.kind;wasHidden=before.hidden;guard=before.guard;}
        }
        // A shared zone may have changed ownership in the new snapshot.
        // Show the grave's new top card when the old face has finished breaking up.
        int heldPiles;
        public bool PileMoving(Station z)=>z.zone==Zone.Grave&&(heldPiles&(1<<z.side))!=0;
        void HoldGraves()
        {
            foreach(var e in exits){
                if(e.kind!="break"||(heldPiles&(1<<e.side))!=0)continue;
                var old=previousView.sides[e.side];
                var pile=goalView.sides[e.side].grave;
                if(pile.Length==0||pile.Length==old.grave.Length&&old.grave[pile.Length-1]==pile[pile.Length-1])continue;
                heldPiles|=1<<e.side;
                ShowZone(Find(Zone.Grave,e.side),old);
            }
        }
        void UpdateGraves()
        {
            for(int side=0;side<2;side++)
                if((heldPiles&(1<<side))!=0)ShowZone(Find(Zone.Grave,side),goalView.sides[side]);
            heldPiles=0;
        }
        Station attacker,defender;
        (bool broken,string label) clash;
        // Rust also emits "shield" without a card or a slot for equal ATK/DEF.
        // Only the shield at the actual target can colour this strike.
        internal static (bool broken,string label) StrikeNotice(Cue attack,Cue[] cues)
        {
            if(attack.target<0)return default;
            bool tied=false;
            foreach(var e in cues){
                if(e.kind!="shield"||e.side!=attack.dest)continue;
                if(e.slot==attack.target)return (true,"VỠ KHIÊN");
                if(e.slot==-1)tied=true;
            }
            return tied?(false,"Hòa chỉ số • Không mất LP"):default;
        }
        int faceDefender;
        Vector3 strikeUnit,strikeSide;
        public bool Acting(Station z)
        {
            if(!Busy||Finale||reduced)return false;
            if(attacker==z||defender==z)return true;
            foreach(var e in exits)if(e.zone==z)return true;
            return false;
        }
        void QueueRemoval(Cue cue)
        {
            if(cue.slot<0||cue.slot>=7||cue.id<0)return;
            var before=previousView.sides[cue.side].units[cue.slot];
            if(before.id==-2||!before.hidden&&before.id!=cue.id)return;
            var slot=Find(Zone.Unit,cue.side,cue.slot);
            if(slot==null)return;
            foreach(var exit in exits)if(exit.zone==slot)return;
            exits.Add(new Removal(slot,cue,before));
        }
        static Vector3 Over(Station zone)=>zone.at+Vector3.up*(.080f+zone.lift*.41f);
        void StartStrike()
        {
            var c=Shot;
            attacker=Find(Zone.Unit,c.side,c.slot);
            defender=c.target<0?null:Find(Zone.Unit,c.dest,c.target);
            src=attacker==null?Vector3.up*.2f:Over(attacker);
            dst=defender!=null?Over(defender):DefendedPoint(c.dest);
            strikeUnit=dst-src;strikeUnit.y=0;strikeUnit.Normalize();
            strikeSide=Vector3.Cross(strikeUnit,Vector3.up);
            faceDefender=-1;clash=StrikeNotice(c,goalView.cues);
            if(defender!=null){
                var f=previousView.sides[c.dest].units[c.target];
                if(!f.hidden)faceDefender=f.id;
                foreach(var e in goalView.cues){
                    if(e.kind=="flip"&&e.side==c.dest&&e.slot==c.target)faceDefender=e.id;
                }
            }
        }
        static float Throb(float p,float on,float top,float off)=>Ease(on,top,p)*(1-Ease(top,off,p));
        void PlaceActing(Station s,int id,Vector3 point,Quaternion rotation,float size=1)
        {
            // Fade out the rectangular contact shadow as the card leaves
            // the table. A full black rectangle at the source reads as a hole.
            s.shadow.enabled=size>.26f&&Mathf.Abs(point.y-s.lift)<.21f&&
                (new Vector2(point.x-s.at.x,point.z-s.at.z)).sqrMagnitude<.085f;
            var tr=s.face.transform;
            tr.SetLocalPositionAndRotation(point,rotation);
            size*=CardSize(s);
            tr.localScale=new Vector3(W*size,1,D*size);
            s.face.enabled=size>.01f;
            if(s.face.enabled)prints.TintFace(s.face,id);
        }
        void StrikeMotion(float p)
        {
            if(attacker==null)return;
            if(Direct){DirectMotion(p);return;}
            float bend=Throb(p,0,.26f,.47f);
            float jab=Throb(p,.28f,.50f,.89f);
            float tip=Throb(p,.42f,.52f,.77f);
            float raise=bend*.36f+jab*.52f;
            var angle=Quaternion.AngleAxis(-14*bend+7*tip,strikeSide)*Quaternion.Euler(0,Shot.side==0?0:180,0);
            var here=src+strikeUnit*(-.38f*bend+.54f*jab)+Vector3.up*raise;
            PlaceActing(attacker,Shot.id,here,angle);
            if(defender!=null){
                var u=previousView.sides[Shot.dest].units[Shot.target];
                float roll=u.hidden?Ease(.20f,.43f,p):1;
                float bounce=Throb(p,.49f,.59f,.91f);
                var rot=Quaternion.Euler(0,(Shot.dest==1?180:0)+(u.guard?90:0),0);
                if(roll<1){
                    rot=rot*Quaternion.Euler(0,0,roll<.5f?180*roll:-180*(1-roll));
                }
                var at=dst+strikeUnit*.21f*bounce+Vector3.up*(.25f*bounce+.65f*Sin(roll*Mathf.PI));
                PlaceActing(defender,roll<.5f?-1:faceDefender,at,Quaternion.AngleAxis(-10*bounce,strikeSide)*rot);
            }
            float fly=Ease(.25f,.505f,p),fade=1-Ease(.50f,.73f,p);
            float energy=Ease(.16f,.30f,p)*fade;
            if(energy>.008f){
                for(int k=0;k<strip.Length;k++){
                    float q=fly*k/(strip.Length-1f);
                    strip[k]=Vector3.Lerp(here+Vector3.up*.13f,dst,q)+Vector3.up*(.64f*Sin(q*Mathf.PI));
                }
                Stripe(0,Alpha(hue,energy*.19f),Alpha(hue,energy),.055f,.38f);
                Stripe(1,Alpha(Ivory,energy*.26f),Alpha(Ivory,energy),.014f,.138f);
            }else foreach(var line in trails)line.enabled=false;
            var focus=p<.26f?here:Vector3.Lerp(here,dst,fly)+Vector3.up*(.64f*Sin(fly*Mathf.PI));
            float t=Mathf.InverseLerp(.50f,.98f,p);
            float burst=Ease(.475f,.508f,p)*(1-Ease(.55f,.87f,p));
            float scale=deadly?1.43f:1;
            float ring=(.72f+3.73f*EaseOut(t))*scale;
            Panel(land,focus+Vector3.up*.12f,Quaternion.identity,ring,ring);
            Tint(land,Alpha(clash.broken?Sky:hue,.86f*burst));
            float blaze=.57f+1.03f*bend+.86f*energy+3.41f*scale*burst;
            Panel(flash,focus+Vector3.up*.13f,Quaternion.identity,blaze,blaze);
            Tint(flash,Alpha(Color.Lerp(hue,Ivory,tip*.85f),Mathf.Clamp01(bend+energy+burst)));
            if(t>0)Spark(dst,t,hue,32);
            if(t<=0||Shake<=0)return;
            float rumble=Mathf.Exp(-9*t)*(1-Ease(.40f,.95f,t))*Shake*scale;
            arena.localPosition=rumble*(strikeUnit*.119f*Sin(33*t)+strikeSide*.048f*Sin(62*t));
            arena.localRotation=Quaternion.Euler(0,0,rumble*Sin(50*t)*.76f);
        }
        void RemoveMotion(float p)
        {
            foreach(var e in exits){
                if(e.zone==destination||secondary.Contains(e.zone))continue;
                float t=Mathf.InverseLerp(.515f,.951f,p);
                if(t<=0&&(e.zone==attacker||e.zone==defender))continue;
                float collapse=Ease(.03f,.94f,t);
                bool faceDown=e.wasHidden&&e.zone!=defender;
                int id=faceDown?-1:e.id;
                var pos=Over(e.zone);
                float yaw=(e.side==1?180:0)+(e.guard?90:0);
                float height=t*.91f;
                if(e.kind=="return"){
                    pos=Vector3.Lerp(pos,new Vector3(0,.64f,e.side==0?-6:6),collapse);
                    height=0;
                }else if(e.kind=="exile"){
                    height=2.45f*t;
                    yaw+=177*t*t;
                }else{
                    yaw+=(e.zone.index%2==0?12:-12)*collapse;
                }
                var rot=Quaternion.Euler(-11*t,yaw,13*t);
                PlaceActing(e.zone,id,pos+Vector3.up*height,rot,1-collapse);
                foreach(var piece in e.zone.stack)piece.enabled=false;
            }
        }
        void MoveFighters(float p)
        {
            if(reduced||dramatic)return;
            if(Shot.kind=="attack")StrikeMotion(p);
            if(exits.Count>0)RemoveMotion(p);
            if(heldPiles!=0&&p>=.89f)UpdateGraves();
        }
        void Fragments()
        {
            if(exits.Count==0||ActionTime<.515f)return;
            float p=Mathf.InverseLerp(.515f,1f,ActionTime);
            foreach(var e in exits){
                if(e.kind=="return")continue;
                var center=ToUI(arena.TransformPoint(Over(e.zone)));
                Color col=e.kind=="exile"?C(0xd494ff):Sun;
                Stardust(center,p,.84f,143,false);
                for(int i=0;i<11;i++){
                    float t=Mathf.Clamp01((p-(i%5)*.028f)*1.18f);
                    if(t>=.995f)continue;
                    float d=EaseOut(t);
                    var u=Rot2(i*2.399963f);
                    var loc=center+u*(14+(54+i%4*21)*d)+Vector2.up*(-61*t+131*t*t);
                    var n=new Vector2(-u.y,u.x);
                    float s=(1-t)*(11+i%4*4);
                    Stroke(loc-u*s*.7f,loc+u*s*.7f,Alpha(i%3==1?Ivory:col,1-t*t),s*.42f);
                    Stroke(loc,loc+n*s*.56f,Alpha(i%2==0?col:Ivory,1-t),s*.15f);
                }
            }
        }
        void DrawStrike()
        {
            var a=ToUI(arena.TransformPoint(src));
            var b=ToUI(arena.TransformPoint(dst));
            float p=ActionTime;
            float weight=Ease(0,.13f,p)*(1-Ease(.42f,.53f,p));
            var u=(b-a).normalized;
            var n=new Vector2(-u.y,u.x);
            var c=Shot.side==0?Mint:Rose;
            // A narrow targeting line becomes a white core with coloured edges at release.
            if(weight>0){
                float k=Ease(.23f,.50f,p);
                var head=Vector2.Lerp(a,b,.24f+.76f*Ease(.05f,.49f,p));
                Stroke(a,b,Alpha(c,.21f*weight),3);
                Stroke(a,head,Alpha(c,.33f*weight),9+12*k);
                Stroke(a,head,Alpha(Ivory,.86f*weight),2+4*k);
                for(int i=0;i<3;i++){
                    var h=head-u*(i*17);
                    Stroke(h-u*17+n*15,h,Alpha(c,weight*(1-.22f*i)),8);
                    Stroke(h-u*17-n*15,h,Alpha(c,weight*(1-.22f*i)),8);
                    Stroke(h-u*17-n*15,h,Alpha(Ivory,weight*(1-.22f*i)),2);
                    Stroke(h-u*17+n*15,h,Alpha(Ivory,weight*(1-.22f*i)),2);
                }
                string label=Shot.target<0?"ĐÁNH TRỰC TIẾP":"TẤN CÔNG";
                var panel=R(543,Shot.side==0?646:143,514,69);
                Box(panel,Alpha(Ink,.956f*weight),10);
                Box(R(panel.x+12,panel.y+3,panel.width-24,3),Alpha(c,weight),2);
                Mid(Inset(panel,4),label+"    /    "+Shot.n+" ATK",26,Alpha(Ivory,weight),Face.Smash,17);
            }
            if(p<.485f)return;
            float t=Mathf.InverseLerp(.485f,1,p);
            float f=Ease(.0f,.06f,t)*(1-Ease(.12f,.77f,t));
            if(f<=.002f&&clash.label==null)return;
            float radius=(deadly?283:182)*EaseOut(t*1.6f);
            var accent=clash.broken?Sky:c;
            for(int j=0;j<22&&f>.002f;j++){
                var v=Rot2(j*2.399963f+p*.19f);
                float r=radius*(.54f+.15f*(j%4));
                var core=b+v*r*(.16f+.71f*t);
                Stroke(core,b+v*r,Alpha(accent,.43f*f),j%3==0?7:3);
                Stroke(core,b+v*r,Alpha(Ivory,f),j%3==0?2:1);
            }
            if(clash.label!=null){
                float opacity=Ease(.0f,.06f,t)*(1-Ease(.75f,1,t));
                float width=clash.broken?236:424;
                var panel=R(Mathf.Clamp(b.x-width/2,310,1290-width),b.y-51,width,46);
                Border(panel,Alpha(Ink,.94f*opacity),Alpha(clash.broken?Sky:Pale,opacity),9);
                Mid(Inset(panel,5),clash.label,22,Alpha(Ivory,opacity),Face.Bold,14);
            }
        }
    }
}

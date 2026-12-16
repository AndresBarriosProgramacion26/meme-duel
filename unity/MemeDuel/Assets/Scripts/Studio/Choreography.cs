using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        const float Charge=1.25f;
        const float Reveal=2.34f;
        Transform rig;
        readonly List<Station> secondary=new List<Station>();
        readonly List<Cue> entries=new List<Cue>();
        public int ShownId {get;private set;}=-1;
        public string SummonedCode=>Shot.id>=0?db.cards[Shot.id].original.code:null;
        public bool ShowsCard(int id)=>ShownId>=0 && ShownId==id;
        public IReadOnlyList<int> Materials=>gifts;
        public int ArrivalCount=>entries.Count;
        public bool PublicArrival=>entries.Count>0;
        public int LiveAttack { get; private set; }
        public int LiveGuard { get; private set; }
        Renderer land,flash;
        readonly Renderer[] sparks=new Renderer[32];
        readonly LineRenderer[] trails=new LineRenderer[2];
        readonly Vector3[] strip=new Vector3[67];
        readonly List<int> gifts=new List<int>();
        public DuelAudio sound;
        public float Elapsed {get;private set;}
        public float Duration {get;private set;}
        public bool Busy => Duration>0 && Elapsed<Duration;
        public bool QuickPortrait=>Busy && !dramatic && active!=null && !FullOverlay && !contact;
        public bool PlannedSpotlight=>Busy&&dramatic;
        public bool Spotlight => PlannedSpotlight&&!contact&&!FullOverlay;
        public int Channel {get;private set;}
        public Cue Shot {get;private set;}
        public int Damage {get;private set;}
        public int Hurt {get;private set;}
        public float Fraction=>Duration>0?Mathf.Clamp01(Elapsed/Duration):1;
        bool dramatic,hit,simpleFly,reviewHand;
        Station destination;
        Vector3 src,dst;
        Color hue;
        readonly List<Vector2> giftsAt=new List<Vector2>();
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        static float EaseOut(float f) => 1-Mathf.Pow(1-Mathf.Clamp01(f),3);
        static float Sin(float x) => Mathf.Sin(x);
        static float Cos(float x) => Mathf.Cos(x);
        static Vector3 Orbit(float r,float a,float y=0)=>new Vector3(r*Cos(a),y,r*Sin(a));

        void BuildRig()
        {
            rig=Node("Broadcast",arena).transform;
            land=Aura(rig,Vector3.zero,7,7,Mint,2);
            flash=Aura(rig,Vector3.zero,5,5,Mint,3);
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=Aura(rig,Vector3.zero,1,1,Ivory,i%4==0?5:0);
            var beamPaint=new Material(Resources.Load<Shader>("Studio/BeamPath"));
            for(int j=0;j<trails.Length;j++){
                var r=trails[j]=Node("Beam",rig).AddComponent<LineRenderer>();
                r.sharedMaterial=beamPaint;
                r.useWorldSpace=false;r.numCornerVertices=2;r.numCapVertices=2;
                r.textureMode=LineTextureMode.Stretch;r.positionCount=strip.Length;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
            ResetObjects();
        }
        void ResetObjects()
        {
            foreach(var t in trails)t.enabled=false;
            foreach(var q in sparks)q.enabled=false;
            ShownId=-1;PortraitOnScreen=false;
            land.enabled=flash.enabled=false;
        }
        public void CancelScene()
        {
            if(Busy)sound?.DropAction();
            if(Spotlight)sound?.Cue("skip");
            if(destination!=null)destination.face.enabled=destination.shadow.enabled=destination.occupied;
            foreach(var slot in secondary)slot.face.enabled=slot.shadow.enabled=slot.occupied;
            secondary.Clear();
            entries.Clear();
            RestoreTable();
            ClearBeats();
            Duration=Elapsed=force=PeakBoard=PeakNeighbor=0;
            NeighborCount=0;
            gifts.Clear();giftsAt.Clear();
            ResetObjects();
            destination=null;active=null;
            LookBase();
        }
        // A successful arrival carries the public cost from Rust. A rewind or a
        // reconnect in the middle of a chain needs no private move history.
        void Collect(Board from,Board goal,Move? act,Cue cue)
        {
            var player=goal.sides[cue.side];
            if(cue.entry=="pendulum"){
                for(int n=0;n<player.supports.Length;n++){
                    var t=player.supports[n];
                    if(t.id<0||t.hidden||db.cards[t.id].scale<=0)continue;
                    gifts.Add(t.id);giftsAt.Add(Bounds(Find(Zone.Back,cue.side,n)).center);
                }
                return;
            }
            if(cue.paid==null)return;
            // Only the local player's last selection may supply a hand position.
            ulong selected=cue.side==0&&from!=null&&from.actor==0&&from.chain.Length==0?
                (act?.material??0UL):0UL;
            foreach(var cost in cue.paid){
                if(cost.id<0)continue;
                gifts.Add(cost.id);
                if(cost.slot>=0){
                    var station=Find(Zone.Unit,cue.side,cost.slot);
                    giftsAt.Add(station!=null?Bounds(station).center:origin);
                    continue;
                }
                var at=new Vector2(800,cue.side==0?839:51);
                if(selected!=0){
                    var hand=from.sides[0].hand;
                    for(int n=0;n<hand.Length&&n+7<64;n++){
                        ulong bit=1UL<<(n+7);
                        if((selected&bit)==0||hand[n]!=cost.id)continue;
                        at=HandLayout.Center(0,hand.Length,n,reviewHand);
                        selected&=~bit;
                        break;
                    }
                }
                giftsAt.Add(at);
            }
        }
        public void Play(Board previous,Board goal,Move? input,bool full,bool review=false)
        {
            CancelScene();
            reviewHand=review;
            State(goal);
            Shot=default;Damage=0;hit=false;dramatic=false;simpleFly=false;
            Hurt=0;int priority=0;
            bool delayActors=!reduced&&previous!=null&&goal.resolution?.Length>0;
            foreach(var e in goal.cues){
                if((e.kind=="extra"||e.kind=="summon"||e.kind=="flip") && e.id>=0 && e.slot>=0)
                    entries.Add(e);
                if(e.kind=="damage"||e.kind=="heal"){
                    Damage=e.kind=="heal"?e.n:-e.n;Hurt=e.side;
                }
                if(!delayActors&&(e.kind=="trap"||e.kind=="cancel"))pets[e.side].React("trap");
                int rank=e.kind=="extra"?19:e.kind=="summon"?16:e.kind=="attack"?13:e.kind=="trap"?11:
                    e.kind=="cancel"?10:e.kind=="spell"?9:e.kind=="setunit"||e.kind=="set"||e.kind=="scale"?8:
                    e.kind=="flip"||e.kind=="turncard"?7:e.kind=="turn"?5:e.kind=="offer"?4:e.kind=="draw"?3:1;
                if(rank>priority){Shot=e;priority=rank;}
            }
            PrepareBeats(previous,goal,full);
            if(priority==0){Duration=touchAt=.12f;FinishTiming();return;}
            var c=Shot;
            bool enter=(c.kind=="extra"||c.kind=="summon") && c.id>=0;
            var style=c.id>=0?db.cards[c.id].style:"";
            Channel=c.entry=="pendulum"?5:c.entry=="ritual"?3:
                c.entry=="merge"?0:c.entry!="fuse"?-1:
                style=="fusion"?0:style=="synchro"?1:style=="xyz"?2:style=="link"?4:-1;
            if(c.id>=0){LiveAttack=db.cards[c.id].atk;LiveGuard=db.cards[c.id].def;}
            if(enter&&Channel<0&&db.cards[c.id].level>=7)Channel=6;
            dramatic=full && !reduced && enter && Channel>=0;
            bool unit=enter||c.kind=="flip"||c.kind=="turncard"||c.kind=="setunit";
            if(unit||c.kind=="set"||c.kind=="scale")destination=Find(unit?Zone.Unit:Zone.Back,c.side,c.slot);
            dst=destination==null?Vector3.zero:destination.at+Vector3.up*destination.lift;
            if(enter){
                if(!delayActors)pets[c.side].React(c.kind);
                if(destination!=null && destination.id==c.id && !destination.concealed){
                    var unitState=goal.sides[c.side].units[c.slot];
                    LiveAttack=unitState.atk;LiveGuard=unitState.def;
                }else{
                    // A later effect has already moved this monster. Never cover a replacement.
                    destination=null;
                    dramatic=false;
                }
            }
            Duration=reduced?.14f:.43f;
            hue=Team(c.side);
            if(!reduced && enter && destination!=null){
                // Effects may resolve more than one summon at once. Animate each surviving card
                // into its own public slot and restore them all on skip, replay seek or exit.
                foreach(var next in entries){
                    var place=Find(Zone.Unit,next.side,next.slot);
                    if(place==null || place==destination || place.concealed || place.id!=next.id ||
                       secondary.Contains(place) || secondary.Count>=6)continue;
                    secondary.Add(place);
                    place.face.enabled=place.shadow.enabled=false;
                }
                if(full) Duration=.81f+.073f*secondary.Count;
                // Ordinary summons keep the table in view. Reserve a short reaction
                // only for the first public arrival, never an incidental partner.
                if(full&&Channel<0&&c.entry!=null){
                    string code=SummonedCode;
                    if(code=="MM-01"||code=="MM-05"||code=="Q15"||code=="Q16"){
                        ReadyPortrait();
                        if(active!=null)Duration+=.32f;
                    }
                }
            }
            if(dramatic){
                Duration=Charge+Reveal;
                ReadyPortrait();
                hue=StylesColor[Channel];
                Collect(previous,goal,input,c);
                if(destination!=null)destination.face.enabled=destination.shadow.enabled=false;
                ScheduleSound("charge");
            }else{
                if(destination!=null && destination.occupied && !reduced){
                    simpleFly=true;
                    destination.face.enabled=destination.shadow.enabled=false;
                    // A flat print travels through the 2D overlay to the projected zone.
                }
                if(c.kind=="attack"){
                    if(!delayActors)pets[c.side].React("attack");
                    Duration=reduced?.22f:.70f;
                }
                switch(c.kind){
                    case "trap":case "cancel": ScheduleSound("trap");break;
                    case "summon":case "extra": ScheduleSound("summon");break;
                    case "turn":ScheduleSound("turn");break;
                    case "attack":ScheduleSound(Direct&&!reduced?"coil":"attack");break;
                    case "spell":case "offer":ScheduleSound("chain");break;
                    case "set":case "flip":case "turncard":ScheduleSound("flip");break;
                    case "draw":ScheduleSound("draw");break;
                    default:ScheduleSound("move");break;
                }
            }
            TimeBeats(full);
            PlanLanding(enter,full);
            FinishTiming();
            Motion(0);
        }
        void Stripe(int n,Color a,Color b,float start,float end)
        {
            var r=trails[n];r.enabled=true;
            r.startColor=a;r.endColor=b;r.startWidth=start;r.endWidth=end;
            r.SetPositions(strip);
        }
        static void Size(Transform t,float w,float d)=>t.localScale=new Vector3(w,1,d);
        static void Panel(Renderer r,Vector3 p,Quaternion q,float w,float d)
        {
            r.enabled=true;
            var t=r.transform;t.localPosition=p;t.localRotation=q;Size(t,w,d);
        }
        void Motion(float dt)
        {
            if(!Busy)return;
            if(PlayReply(ref dt))return;
            // Keep one full contact frame, even when a hitch or 2× replay
            // advances past the entire impulse. No time change to the rules.
            float before=Elapsed;
            Elapsed+=dt;
            if(!reduced&&before<touchAt){
                float moment=Direct?touchAt*ArrivalAt:touchAt;
                if((Direct||force>=.46f)&&before<moment&&Elapsed>moment+.026f)
                    Elapsed=moment+.012f;
            }
            if(sealVictory){
                float contact=bodyLength+(float)SealSource.Hit;
                sealContactFrame=before<contact&&Elapsed>=contact-.00005f;
                if(sealContactFrame)Elapsed=Mathf.Max(Elapsed,contact);
            }
            if(Elapsed>=Duration){
                if(Connected&&lifeTo[Shot.dest]<=0)EndContact(true);
                Duration=0;CancelScene();return;
            }
            if(endingLength>0&&Elapsed>=bodyLength){EnterEnding();if(sealVictory)SealBeat();return;}
            Counters();
            if(force>0 && Elapsed>=touchAt){Landing(Elapsed-touchAt);return;}
            if(dramatic){
                if(!swung&&force>=.46f&&Elapsed>=touchAt-.224f){swung=true;sound?.Cue("drop");}
                if(!hit&&Elapsed>=Charge){sound?.Cue("impact",Channel);hit=true;}
            }else Normal(Mathf.Clamp01(Elapsed/touchAt));
        }
        void Normal(float p)
        {
            MoveFighters(p);
        }
        void Spark(Vector3 focus,float p,Color tint,int count)
        {
            var billboard=cam.transform.rotation*Quaternion.Euler(-90,0,0);
            for(int i=0;i<count;i++){
                float t=Mathf.Clamp01((p-(i%6)*.021f)*1.18f);
                float a=i*2.399963f, energy=.75f+Mathf.Repeat(i*11.449f,1.9f);
                float r=energy*(1-(1-t)*(1-t));
                float y=t*energy*(2.3f-1.78f*t);
                float size=Sin(t*Mathf.PI)*(.046f+.015f*(i%5));
                var q=sparks[i];
                var pos=focus+Orbit(r,a,y*.62f);
                var angle=billboard*Quaternion.Euler(0,143.27f*i+p*(384+i),0);
                Panel(q,pos,angle,size*(i%2==0?.56f:1),size*(i%3==0?1:1.67f));
                Tint(q,Alpha(i%4==0?Sun:i%4==1?Ivory:i%4==2?tint:Rose,1-Ease(.7f,1,t)));
            }
        }
    }
}

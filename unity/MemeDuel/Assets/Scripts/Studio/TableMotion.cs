using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // These offsets are purely visual. No card coordinates cross the rules boundary.
        readonly struct RestPose
        {
            public readonly Transform tr;
            public readonly Vector3 at;
            public readonly Quaternion rot;
            public readonly Vector3 away;
            public readonly float delay, strength;
            public readonly bool center;
            public RestPose(Transform part, Vector3 origin, float weight, bool source)
            {
                tr=part;at=part.localPosition;rot=part.localRotation;
                var vector=at-origin;vector.y=0;
                float d=vector.magnitude;
                center=source;
                away=d>.0001f?vector/d:Vector3.forward;
                delay=source?0:Mathf.Min(.22f,d/26);
                strength=weight/(1+.32f*d+.034f*d*d);
            }
            public void Rest()=>tr.SetLocalPositionAndRotation(at,rot);
            public float Move(float t)
            {
                t-=delay;
                if(t<=0||t>=.376f){Rest();return 0;}
                float drop=Mathf.Exp(-10.25f*t)*(1-Ease(.25f,.376f,t));
                float front=Mathf.Sin(t*26);
                float rise=Mathf.Abs(front)*drop;
                if(center){
                    tr.localPosition=at+Vector3.up*(rise*strength*.051f);
                    return 0;
                }
                float slide=front*strength*drop;
                var position=at+strength*.19f*rise*Vector3.up+.143f*slide*away;
                // Tip around the edge furthest from the landing. Enough lift keeps the underside
                // clear of the play surface, even for a face-down defender or a short stack.
                float tip=8.2f*slide;
                var axis=Vector3.Cross(Vector3.up,away);
                var turn=Quaternion.AngleAxis(tip,axis)*Quaternion.AngleAxis(slide*2.3f,Vector3.up);
                tr.SetLocalPositionAndRotation(position,turn*rot);
                return Vector3.Distance(at,position);
            }
        }
        readonly List<RestPose> poses=new List<RestPose>(90);
        float force, touchAt;
        bool contact;
        public bool Impacting => Busy && contact;
        public float SinceContact=>contact?Elapsed-touchAt:-1;
        public float Weight=>force;
        public float Shake {get;set;}=1;
        public float PeakBoard { get; private set; }
        public float PeakNeighbor { get; private set; }
        public int NeighborCount {get;private set;}
        public float ContactAt=>touchAt;
        public bool AtRest=>poses.Count==0 && arena.localPosition.sqrMagnitude<.000001f &&
            Quaternion.Angle(arena.localRotation,Quaternion.identity)<.001f;

        void PlanLanding(bool enter,bool full)
        {
            touchAt=Duration;
            force=PeakBoard=PeakNeighbor=0;
            NeighborCount=0;
            if(reduced||!enter||destination==null||destination.concealed||Shot.id<0)return;
            var c=db.cards[Shot.id];
            var power=c.atk>=3000||c.level>=8?1f:c.level>=7||c.atk>=2500?.84f:
                c.level>=5||c.atk>=2100?.56f:.22f;
            if(c.extra||c.style=="ritual")power=Mathf.Max(power,c.style=="link"&&c.level<3?.55f:.78f);
            if(c.style=="link"&&c.level>=4)power=1f;
            if(!full)power*=.64f;
            force=power;
            // A small Pendulum portrait still gets a flat ripple, without a heavy board kick.
            if(power<.32f&&!dramatic){force=0;return;}
            Duration=touchAt+.60f;
        }
        float Impulse=>force<.32f?0:force*Shake;
        void BeginLanding()
        {
            ResetObjects();
            LookBase();
            contact=true;
            destination.face.enabled=destination.shadow.enabled=true;
            foreach(var slot in secondary)slot.face.enabled=slot.shadow.enabled=slot.occupied;
            sound?.Cue(force>=.76f?"slam":"land");
            if(Impulse<=0)return;
            var origin=destination.at;
            foreach(var s in slots){
                if(!s.occupied)continue;
                var scale=s.zone==Zone.Deck||s.zone==Zone.Extra||s.zone==Zone.Grave?.53f:1;
                s.face.transform.SetLocalPositionAndRotation(s.at+Vector3.up*s.lift,Quaternion.Euler(0,s.yaw,0));
                poses.Add(new RestPose(s.face.transform,origin,Impulse*scale,s==destination));
                if(s!=destination)NeighborCount++;
                for(int k=0;k<s.stack.Length;k++)if(s.stack[k].enabled)
                    poses.Add(new RestPose(s.stack[k].transform,origin,Impulse*scale*(.64f+.06f*k),s==destination));
            }
        }
        void Landing(float age)
        {
            if(!contact)BeginLanding();
            float drop=Mathf.Exp(-10.8f*age)*(1-Ease(.30f,.48f,age))*Impulse;
            float recoil=Sin(age*56),side=Sin(age*75);
            // Common motion originates at contact. Oscillation decays in real time, including
            // on 30 Hz displays. The 2D canvas and its hit targets are never camera children.
            arena.localPosition=drop*new Vector3(.064f*side,-.179f*recoil,.115f*recoil);
            arena.localRotation=Quaternion.Euler(.46f*recoil*drop,.18f*side*drop,-.35f*side*drop);
            PeakBoard=Mathf.Max(PeakBoard,arena.localPosition.magnitude);
            foreach(var pose in poses)PeakNeighbor=Mathf.Max(PeakNeighbor,pose.Move(age));
        }
        void RestoreTable()
        {
            contact=false;
            foreach(var p in poses)p.Rest();
            poses.Clear();
            arena.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        }
    }
}

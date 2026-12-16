using UnityEngine;
using Q = UnityEngine.Quaternion;
using V = UnityEngine.Vector3;

namespace MemeDuel
{
    public sealed partial class Headliner
    {
        static void Articulate(Side side,Q shoulder,Q forearm,Q palm,float trim)
        {
            side.arm.Turn(shoulder);
            side.guard.Turn(-4f,0,trim);
            side.cuff.Turn(Q.Inverse(shoulder)*forearm);
            side.paw.Turn(Q.Inverse(forearm)*palm);
        }

        // Bit Nova turns each flight ring into an independent sequencer.
        void PoseNova(float t,float enter,float impact,float open,float snap,float launch,float lift)
        {
            float beat=Mathf.Sin(13.8f*t);
            float hover=.06f+.077f*beat;
            float turn=Peak(t,.279f,.451f,.702f);
            rig.localPosition=new V(.114f*enter,hover+.901f*enter+.236f*launch-.094f*impact,.171f*enter);
            rig.localRotation=Q.Euler(0,22*enter-7*turn+3*lift,0)*Axis;
            body.Move(0,-.065f*impact+.06f*snap,.026f*impact);
            body.Turn(4*open-11*impact,8*turn,4*beat+4*snap);
            head.Turn(25-6*impact+2*open,6*turn,-6*turn-2*beat);
            charm.Turn(-2+8*impact,0,-11+5*beat);
            charm.Move(0,.105f*snap+.032f*impact,0);
            for (int i=0;i<2;i++)
            {
                bool right=i==1;
                float s=right?1:-1;
                var a=sides[i];
                float sway=Mathf.Sin(11*t+i*1.6f);
                bool wink=impact>.84f||(!right&&t>.582f&&t<.701f);
                a.blink.Show(wink);a.eye.Show(!wink);
                a.ear.Turn(-5*sway,0,s*(3.1f*beat+9*impact-6*snap));
                a.boot.Move(s*.023f*beat,.081f*impact,0);
                a.boot.Turn(7*sway+16*enter,6*beat,s*(9*sway+12*impact-7*launch));
                float high=right?Peak(t,.411f,.536f,.723f):Peak(t,.461f,.635f,.810f);
                Articulate(a,Q.Euler(19+22*impact,s*6,s*(19+36*open+6*beat+11*high)),
                    Q.Euler(23+16*enter,s*22,s*(26+43*open+36*high)),
                    Q.Euler(12+8*beat,-s*12,s*(16+62*open+60*high)),-s*(11+21*open));
                a.wing.Turn(3*beat,-s*(63-59*open),s*(-19+24*open+4*snap+2*beat));
                a.rotor.Turn(0,0,s*(405*t+146*open));
                for(int j=0;j<a.vanes.Length;j++)
                {
                    a.vanes[j].Turn(0,0,-s*(99*t+51*open+2*beat));
                    a.vanes[j].Move(0,0,-.058f*Peak(t,.36f+j*.091f,.43f+j*.091f,.57f+j*.091f));
                }
            }
        }

        // Yuzu takes a slower, heavier landing. The fan leaves unfold from the
        // same angle, with their tips separated in depth when folded.
        void PoseZen(float t,float enter,float impact,float open,float launch,float lift)
        {
            float breeze=Mathf.Sin(8.74f*t);
            float breathe=Peak(t,.27f,.56f,.91f);
            float reveal=Peak(t,.551f,.633f,.796f);
            float citrusHop=Peak(t,.275f,.347f,.431f);
            rig.localPosition=new V(0,.971f*enter+.247f*launch,.277f*enter);
            rig.localRotation=Q.Euler(0,-12*enter+7*open-8*lift,0)*Axis;
            body.Move(0,-.179f*impact+.025f*breathe,0);
            body.Turn(7*open-9*impact,3*breeze,-1.73f*breeze);
            head.Turn(23-4*impact+2*reveal,-8*breathe,3*reveal+2.3f*breeze);
            charm.Turn(32*reveal+6*impact,0,-2*breeze);
            citrus.Move(0,.151f*citrusHop+.031f*launch,0);
            citrus.Turn(-5*impact,11*breeze,9*citrusHop-3*breeze);
            for (int i=0;i<2;i++)
            {
                var a=sides[i];
                float s=i==0?-1:1;
                bool blink=impact>.83f||(i==1&&reveal>.58f);
                a.eye.Show(!blink);a.blink.Show(blink);
                a.ear.Turn(-5*breeze,0,s*(8*impact-11*reveal+5*launch));
                a.boot.Move(0,(i==0?.078f:.175f)*enter+.112f*launch,0);
                a.boot.Turn(-8*enter+5*launch,-s*12,0);
                Articulate(a,Q.Euler(17+15*impact,s*8,s*(36+27*open+12*lift)),
                    Q.Euler(46-22*breathe,s*19,s*(7+54*open+17*reveal)),
                    Q.Euler(39-14*open,-s*14,s*(26+69*breathe+22*reveal)),-s*(9+34*open));
                a.wing.Turn(3*lift,-s*(48-41*open),s*(-23+24*open+3*breeze));
                a.rotor.Turn(0,0,-s*(128*t+116*open));
                for(int j=0;j<3;j++)
                {
                    float spread=Ease(t,.243f+.029f*j,.454f+.033f*j);
                    float flutter=Peak(t,.368f+.031f*j,.472f+.032f*j,.62f+.023f*j);
                    a.vanes[j].Turn(0,0,s*((j-1)*29*(1-spread)+(1-j)*2*flutter));
                }
            }
        }

        // Quạc brakes one foot at a time, then levels the twin fans and salutes.
        void PoseNitro(float t,float enter,float impact,float open,float snap,float launch,float lift)
        {
            float roll=Peak(t,.123f,.276f,.491f);
            float bob=Mathf.Sin(12*t);
            float sway=Peak(t,.36f,.569f,.809f);
            rig.localPosition=new V(-.439f*enter+.052f*roll,
                .823f*enter+.416f*launch,.718f*enter-.086f*launch);
            rig.localRotation=Q.Euler(0,-27*enter+10*roll-6*open,0)*Axis;
            body.Move(.055f*roll,-.184f*impact+.026f*snap,.035f*impact);
            body.Turn(-11*enter-14*impact+6*open,8*snap-4*launch,6*roll-3.2f*sway+4*lift);
            head.Turn(23+8*enter+5*open,6*sway,6*sway-5*roll);
            charm.Turn(-14*enter-18*snap+12*impact,0,-7*bob);
            for(int i=0;i<2;i++)
            {
                var a=sides[i];
                bool right=i==1;
                float s=right?1:-1;
                float phase=Mathf.Sin(21*t+i*1.74f);
                float step=right?Peak(t,.01f,.17f,.327f):Peak(t,0,.086f,.227f);
                float greet=(right?.2f:1f)*sway;
                bool wink=impact>.844f||(right&&t>.601f&&t<.705f);
                a.eye.Show(!wink);a.blink.Show(wink);
                a.ear.Turn(6*phase,27*enter+12*phase,9*phase+s*8*lift);
                a.boot.Move(0,.183f*step+.188f*launch,s*(.247f*enter+.086f*step));
                a.boot.Turn(-s*21*step+8*launch,-s*(14+4*open),0);
                Articulate(a,Q.Euler(9+19*roll,9*s,s*(17+48*open+18*greet)),
                    Q.Euler(27+13*i+15*enter,17*s,s*(13+22*open+67*greet)),
                    Q.Euler(16+21*open-22*greet,-11*s,s*(12+21*open+107*greet+8*phase*greet)),
                    -s*(11+28*open+14*greet));
                a.wing.Move(0,-.147f*roll-.036f*open,0);
                a.wing.Turn(-5*enter,-s*(51-46*open),s*(-21*enter-10*roll+1.3f*snap+4*lift));
                a.rotor.Turn(0,0,s*(751*t+193*open+114*launch));
                a.vanes[0].Turn(0,0,s*(-4+4*open+2.7f*lift));
                a.vanes[1].Turn(0,-s*(21*enter+8*lift),s*(-17*enter+8*snap));
                a.vanes[2].Turn(s*8*phase,0,s*(8*enter-6*snap+4*bob));
            }
        }
    }
}

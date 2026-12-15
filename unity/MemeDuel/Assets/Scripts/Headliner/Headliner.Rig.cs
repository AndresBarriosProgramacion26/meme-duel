using UnityEngine;
using UnityEngine.Rendering;
using Q = UnityEngine.Quaternion;
using V = UnityEngine.Vector3;

namespace MemeDuel
{
    public sealed partial class Headliner
    {
        // Unity's baked FBX axis conversion leaves a single X rotation on the
        // root. Conjugate rotations into that space to keep posing in table axes.
        static readonly Q Axis = Q.Euler(90,0,0);
        static readonly Q Inverse = Q.Inverse(Axis);
        static readonly int AccentId = Shader.PropertyToID("_Accent");
        static readonly int ChargeId = Shader.PropertyToID("_Charge");
        static readonly int SweepId = Shader.PropertyToID("_Sweep");

        sealed class Joint
        {
            public readonly Transform bone;
            readonly V origin;
            public Joint(Transform parent,string path)
            {
                bone=parent.Find(path);
                if (bone==null) throw new System.InvalidOperationException("Atlas • missing joint " + path);
                origin=bone.localPosition;
            }
            public void Turn(Q rotation) => bone.localRotation=Inverse*rotation*Axis;
            public void Turn(float x,float y,float z) => Turn(Q.Euler(x,y,z));
            public void Move(float x,float y,float z) => bone.localPosition=origin+Inverse*new V(x,y,z);
            public void Show(bool visible)
            {
                if (bone.gameObject.activeSelf!=visible) bone.gameObject.SetActive(visible);
            }
        }

        sealed class Side
        {
            public readonly Joint boot,ear,eye,blink,arm,guard,cuff,paw,wing,rotor;
            public readonly Joint[] vanes = new Joint[3];
            public Side(Transform rig,Joint body,Joint head,string suffix)
            {
                boot=new Joint(rig,"Boot_"+suffix);
                ear=new Joint(head.bone,"Ear_"+suffix);
                eye=new Joint(head.bone,"Iris_"+suffix);
                blink=new Joint(head.bone,"Blink_"+suffix);
                arm=new Joint(body.bone,"Arm_"+suffix);
                guard=new Joint(arm.bone,"Guard_"+suffix);
                cuff=new Joint(arm.bone,"Cuff_"+suffix);
                paw=new Joint(cuff.bone,"Paw_"+suffix);
                wing=new Joint(body.bone,"Wing_"+suffix);
                rotor=new Joint(wing.bone,"Rotor_"+suffix);
                for(int i=0;i<3;i++) vanes[i]=new Joint(wing.bone,"Vane"+i+"_"+suffix);
            }
        }

        static readonly string[] Models = { "MuopAtlas", "BitNova", "YuzuZen", "QuacNitro" };
        int activeModel=-1;
        Transform rig;
        Joint body,head,charm,citrus;
        readonly Side[] sides = new Side[2];
        Material enamel;

        partial void Prepare(Color tint,int familiar)
        {
            int model=familiar>=0&&familiar<Models.Length ? familiar : 0;
            if (rig!=null&&activeModel!=model) Release();
            if (rig==null)
            {
                GameObject source=Resources.Load<GameObject>("Headliner/"+Models[model]);
                Shader paint=Resources.Load<Shader>("Headliner/Atlas");
                if (source==null||paint==null)
                {
                    Debug.LogError("Meme Duel • thiếu "+Models[model]+".fbx hoặc Atlas.shader",this);
                    return;
                }
                rig=Instantiate(source,transform,false).transform;
                activeModel=model;
                rig.name=Models[model];
                enamel=new Material(paint){ name="Atlas • enamel" };
                foreach(Transform part in rig.GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer=gameObject.layer;
                foreach(MeshRenderer part in rig.GetComponentsInChildren<MeshRenderer>(true))
                {
                    part.sharedMaterial=enamel;
                    part.shadowCastingMode=ShadowCastingMode.Off;
                    part.receiveShadows=false;
                    part.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    part.lightProbeUsage=LightProbeUsage.Off;
                }
                try
                {
                    body=new Joint(rig,"Chassis");
                    head=new Joint(body.bone,"Face");
                    charm=model==0?null:new Joint(head.bone,"Charm");
                    citrus=model==2?new Joint(head.bone,"Citrus"):null;
                    sides[0]=new Side(rig,body,head,"L");
                    sides[1]=new Side(rig,body,head,"R");
                }
                catch(System.InvalidOperationException)
                {
                    Release();
                    throw;
                }
            }
            enamel.SetColor(AccentId,tint);
        }

        partial void Release()
        {
            if (rig!=null)
            {
                rig.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(rig.gameObject); else DestroyImmediate(rig.gameObject);
            }
            if (enamel!=null)
            {
                if (Application.isPlaying) Destroy(enamel); else DestroyImmediate(enamel);
            }
            activeModel=-1; rig=null; body=head=charm=citrus=null; sides[0]=sides[1]=null; enamel=null;
        }

        static float Ease(float t,float a,float b)=>Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        static float Peak(float t,float a,float b,float c)=>Ease(t,a,b)*(1f-Ease(t,b,c));

        // Every channel is an absolute sample. Camera cuts, pausing or seeking
        // backwards do not alter the reveal or require an Animator controller.
        partial void Pose(float progress)
        {
            if(rig==null) return;
            float t=progress;
            float enter=1f-Ease(t,.012f,.27f);
            float impact=Peak(t,.199f,.274f,.408f);
            float open=Ease(t,.258f,.49f);
            float snap=Peak(t,.348f,.496f,.606f);
            float launch=Ease(t,.807f,1f);
            float lift=Peak(t,.72f,.816f,.969f);
            float arc=Mathf.Sin(7.35f*t);
            float sway=Peak(t,.433f,.56f,.87f);
            enamel.SetFloat(ChargeId,Mathf.Clamp01(.25f+impact*.5f+open*.59f+snap*.68f+lift*.3f));
            enamel.SetFloat(SweepId,Ease(t,.294f,.591f));
            if (activeModel==1)
            {
                PoseNova(t,enter,impact,open,snap,launch,lift);
                return;
            }
            if (activeModel==2)
            {
                PoseZen(t,enter,impact,open,launch,lift);
                return;
            }
            if (activeModel==3)
            {
                PoseNitro(t,enter,impact,open,snap,launch,lift);
                return;
            }
            float pitch=6.5f*open-14f*impact-4f*enter+3*lift;
            rig.localPosition=new V(0,1.085f*enter+.301f*launch,.33f*enter-.065f*launch);
            rig.localRotation=Q.Euler(0,-19f*enter+4f*impact-3f*open+7f*launch,0)*Axis;
            body.Move(0,-.205f*impact+.059f*snap+.025f*arc*open,.043f*impact);
            body.Turn(pitch,8f*enter-5f*snap+3f*launch,-3f*enter+2.1f*sway);
            head.Turn(23f-pitch*.43f-8f*impact+4f*open,3.5f*sway+9f*enter,-4.3f*sway+4*impact);
            for (int i=0;i<2;i++)
            {
                var a=sides[i];
                bool right=i==1;
                float s=right?1f:-1f;
                float salute=right?open:0f;
                float tuck=1-open;
                float wave=right?Peak(t,.528f,.623f,.785f):0f;
                bool blink=impact>.79f||(right&&t>.586f&&t<.676f);
                a.blink.Show(blink);a.eye.Show(!blink);
                a.ear.Turn(5*impact,0,s*(9*impact-5*snap+6*wave));
                a.boot.Move(0,enter*(right?.124f:.325f)+launch*(right?.078f:.224f),enter*(right?-.063f:.147f));
                a.boot.Turn(-11*enter+12*launch,-s*(12+3*open),-s*(6*enter+4*launch));

                Q shoulder=Q.Euler(18*enter+27*impact+9*open,s*(6+8*open),
                    s*(19+28*open+19*salute+8*snap+13*impact+8*lift));
                Q forearm=Q.Euler(42-18*enter-24*salute+15*impact,s*(12+9*open),
                    s*(11+29*open+86*salute+12*wave+13*snap));
                Q hand=Q.Euler(16+15*open-14*salute,s*(11*open-7*wave)+(right?0:32*open),
                    s*(11+21*open+127*salute-22*wave+8*lift));
                a.arm.Turn(shoulder);
                a.guard.Turn(-6,0,-s*(12+16*open+19*salute));
                a.cuff.Turn(Q.Inverse(shoulder)*forearm);
                a.paw.Turn(Q.Inverse(forearm)*hand);

                // The folded vanes initially stack behind the backpack. The
                // leading edge opens first, the lower vanes follow in sequence.
                a.wing.Turn(-7*enter+6*launch,-s*(48*tuck+4-5*snap),
                    s*(-29*tuck+2.6f*snap+4.4f*lift-7.5f*launch));
                a.rotor.Turn(0,0,s*(694*t+219*open+109*launch));
                for (int j=0;j<3;j++)
                {
                    float fan=Ease(t,.243f+.029f*j,.443f+.027f*j);
                    float flutter=Peak(t,.398f+.023f*j,.461f+.029f*j,.544f+.029f*j);
                    float angle=(j-1)*(1f-fan)*19f+(1-j)*flutter*5.4f+arc*open*.72f;
                    a.vanes[j].Turn(0,-s*tuck*j*3.5f,s*angle);
                }
            }
        }
    }
}

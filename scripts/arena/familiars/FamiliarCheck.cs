using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.Reflection;
using System.Linq;
using V=UnityEngine.Vector3;
namespace MemeDuel
{
    internal static class FamiliarCheck
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly Type Type=typeof(DuelFamiliar);
        static readonly FieldInfo Clock=Type.GetField("clock",Flags), Elapsed=Type.GetField("elapsed",Flags);
        static readonly MethodInfo Pose=Type.GetMethod("Pose",Flags);
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new Exception("Familiar error: "+reason);
        }
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var pet=new GameObject("Validation rig").AddComponent<DuelFamiliar>();
            Transform parent=pet.transform;
            V p=new V(4.1f,-1.9f,3.5f);
            Quaternion q=Quaternion.Euler(0,-13f,0);
            V s=new V(.872f,.872f,.872f);
            parent.position=p;parent.rotation=q;parent.localScale=s;
            int sampled=0,defenseSamples=0,setups=0;
            // Existing profiles and saved matches address the roster by these IDs.
            string[] expected={"Mướp","Bit","Yuzu","Quạc","Turbo","Lân","Mực","Luna"};
            Check(DuelFamiliar.Count==expected.Length&&expected.SequenceEqual(DuelFamiliar.Names),"roster IDs changed");
            string[] cues={"idle","summon","extra","attack","damage","heal","trap","win","lose","tap"};
            float[] angles={6f,22f,48f,60f,78f};
            float[] times={0f,.04f,.14f,.28f,.55f,.72f,1.2f,2.19f,2.37f,4f,15f};
            float[] contacts={-.41f,-.19f,0f,.045f,.16f,.31f,.64f,.85f};
            Mesh[] old=null;
            Material prior=null;
            // A full pass followed by alternating story and field companions exercises rig reuse.
            foreach(int id in Enumerable.Range(0,DuelFamiliar.Count).Concat(new[]{0,4,1,5,2,6,3,7}))
            {
                pet.Setup(id);
                setups++;
                string name=DuelFamiliar.Names[id];
                Check(pet.Model==id&&parent.childCount==1&&parent.GetChild(0).name==name,"wrong model/parent "+name);
                if(old!=null)Check(old.All(m=>m==null),"leaked meshes");
                Check(prior==null,"leaked material");
                var gl=pet.GetComponentsInChildren<Renderer>(true);
                var parts=pet.GetComponentsInChildren<Transform>(true);
                old=pet.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();
                Check(gl.Length==old.Length&&gl.Length>5,"missing mesh or renderer");
                Check(gl.All(r=>r.sharedMaterial.shader.isSupported),"shader error");
                Check(gl.Select(r=>r.sharedMaterial).Distinct().Count()==1,"multiple materials");
                prior=gl[0].sharedMaterial;
                var node=parent.GetChild(0);pet.Setup(id);
                Check(parent.GetChild(0)==node,"same setup allocated new model");
                void CheckPose(bool reduced)
                {
                    Check(parent.position==p&&parent.rotation==q&&parent.localScale==s,"arena root mutated");
                    foreach(var f in parts)
                    {
                        Check(f.localPosition.sqrMagnitude<100,"node NaN");
                        Check(Mathf.Abs(Quaternion.Dot(f.localRotation,f.localRotation)-1)<.002f,"bad rotation");
                        // Mực stretches its leading arms to 1.36x while blocking.
                        var scale=f.localScale;
                        Check(scale.x>0&&scale.y>0&&scale.z>0&&scale.sqrMagnitude<6&&scale.sqrMagnitude>.1f,"bad scale");
                    }
                    foreach(var r in gl)
                        Check(r.bounds.size.sqrMagnitude<12&&r.bounds.size.sqrMagnitude>.00001f,"invalid render bounds");
                    if(reduced)
                    {
                        Check(Mathf.Abs(prior.GetColor("_Fx").a)<.001f,"reduced motion flash");
                        Check(Mathf.Abs(node.localPosition.z)<.001f&&Mathf.Abs(node.localPosition.x)<.001f,"motion in accessible mode");
                    }
                }
                foreach(bool reduced in new[]{false,true})
                foreach(float elev in angles)
                {
                    pet.SetReducedMotion(reduced);pet.SetLookElevation(elev);
                    foreach(string cue in cues)
                    {
                        pet.React(cue);
                        foreach(float t in times)
                        {
                            Elapsed.SetValue(pet,t);Clock.SetValue(pet,t);Pose.Invoke(pet,null);sampled++;
                            CheckPose(reduced);
                        }
                    }
                    // Direct hits own a separate pose path. Interrupt a tap from both sides,
                    // sample contact and release the brace before the next preview.
                    foreach(float push in new[]{-1f,1f})
                    foreach(bool lethal in new[]{false,true})
                    {
                        pet.React("tap");
                        foreach(float t in contacts)
                        {
                            pet.Defend(t,1f,push,lethal);
                            if(t==.045f)
                            {
                                pet.React("damage");
                                Check(reduced?node.localScale==V.one:node.localScale.y<.99f,"missed contact "+name);
                            }
                            CheckPose(reduced);defenseSamples++;
                        }
                        pet.EndDefense();
                        Check(node.localScale==V.one,"stuck in defense "+name);
                    }
                }
                if(setups<=DuelFamiliar.Count)
                    Debug.Log($"Verified familiar {id} {name}: {gl.Length} renderers, {old.Sum(m=>(long)m.GetIndexCount(0)/3)} triangles.");
            }
            UnityEngine.Object.DestroyImmediate(pet.gameObject);
            Check(old.All(m=>m==null)&&prior==null,"disposed model retained resources");
            Debug.Log($"Verified {sampled} cue samples, {defenseSamples} direct-hit samples, {DuelFamiliar.Count} models, {setups} setups, {cues.Length} cues, {angles.Length} angles, 2 motion modes.");
        }
    }
}

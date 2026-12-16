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
            int sampled=0;
            string[] names={"Mướp","Bit","Yuzu","Quạc"};
            Mesh[] old=null;
            foreach(int id in new[]{0,1,2,3,1,3,0,2})
            {
                pet.Setup(id);
                Check(parent.childCount==1&&parent.GetChild(0).name==names[id],"wrong model/parent");
                if(old!=null)Check(old.All(m=>m==null),"leaked meshes");
                var gl=pet.GetComponentsInChildren<Renderer>(true);
                var parts=pet.GetComponentsInChildren<Transform>(true);
                old=pet.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();
                Check(gl.Length==old.Length&&gl.Length>5,"missing mesh or renderer");
                Check(gl.All(r=>r.sharedMaterial.shader.isSupported),"shader error");
                Check(gl.Select(r=>r.sharedMaterial).Distinct().Count()==1,"multiple materials");
                var node=parent.GetChild(0);pet.Setup(id);
                Check(parent.GetChild(0)==node,"same setup allocated new model");
                foreach(bool reduced in new[]{false,true})
                foreach(float elev in new[]{6f,22f,48f,60f,78f})
                foreach(string cue in new[]{"idle","summon","extra","attack","damage","heal","trap","win","lose","tap"})
                {
                    pet.SetReducedMotion(reduced);pet.SetLookElevation(elev);
                    pet.React(cue);
                    foreach(float t in new[]{0f,.04f,.14f,.28f,.55f,.72f,1.2f,2.19f,2.37f,4f,15f})
                    {
                        Elapsed.SetValue(pet,t);Clock.SetValue(pet,t);Pose.Invoke(pet,null);sampled++;
                        Check(parent.position==p&&parent.rotation==q&&parent.localScale==s,"arena root mutated");
                        foreach(var f in parts)
                        {
                            Check(f.localPosition.sqrMagnitude<100,"node NaN");
                            Check(Mathf.Abs(Quaternion.Dot(f.localRotation,f.localRotation)-1)<.002f,"bad rotation");
                            Check(f.localScale.sqrMagnitude<5&&f.localScale.sqrMagnitude>.1f,"bad scale");
                        }
                        foreach(var r in gl)
                            Check(r.bounds.size.sqrMagnitude<12&&r.bounds.size.sqrMagnitude>.00001f,"invalid render bounds");
                        if(reduced)
                        {
                            var mat=gl[0].sharedMaterial;
                            Check(Mathf.Abs(mat.GetColor("_Fx").a)<.001f,"reduced motion flash");
                            Check(Mathf.Abs(node.localPosition.z)<.001f&&Mathf.Abs(node.localPosition.x)<.001f,"motion in accessible mode");
                        }
                    }
                }
            }
            UnityEngine.Object.DestroyImmediate(pet.gameObject);
            Check(old.All(m=>m==null),"disposed model retained meshes");
            Debug.Log("Verified "+sampled+" samples, 4 models, 8 setups, 10 cues, 5 angles, 2 motion modes.");
        }
    }
}

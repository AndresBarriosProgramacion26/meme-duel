using UnityEngine;
using UnityEditor.SceneManagement;
using System;
using System.Linq;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
namespace MemeDuel
{
    internal static class HeroCheck
    {
        static void Check(bool value,string msg)
        {
            if(!value)throw new Exception("Familiar error: "+msg);
        }
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var hero=new GameObject("Atlas check").AddComponent<Headliner>();
            Transform parent=hero.transform;
            V pos=new V(.323f,.014f,-.182f);
            Q rot=Q.Euler(0,15,0);
            parent.position=pos;parent.rotation=rot;
            Color tint=new Color(.37f,1f,.81f);
            hero.Setup(tint);
            Check(parent.childCount==1&&parent.GetChild(0).name=="MuopAtlas","legacy setup");
            string[] names={"MuopAtlas","BitNova","YuzuZen","QuacNitro"};
            int count=0;
            Material mat=null;
            string old=null;
            foreach(int id in new[]{0,1,2,3,1,-3,16,3,0})
            {
                parent.gameObject.SetActive(false);
                hero.Setup(tint,id);
                parent.gameObject.SetActive(true);
                Check(parent.childCount==1,"duplicate instance");
                string name=parent.GetChild(0).name;
                Check(name==names[id>=0&&id<4?id:0],"missing asset or invalid fallback");
                if(old!=null&&old!=name)Check(mat==null,"previous material leaked");
                old=name;
                var renderers=hero.GetComponentsInChildren<MeshRenderer>(true);
                var joints=hero.GetComponentsInChildren<Transform>(true);
                Check(renderers.Length>=28,"bad renderer count");
                mat=renderers[0].sharedMaterial;
                Check(mat.shader.isSupported,"unsupported shader");
                Check(renderers.All(r=>r.sharedMaterial==mat),"material count");
                var instance=parent.GetChild(0);
                hero.Setup(Color.red,id);
                Check(parent.GetChild(0)==instance,"same model reloaded");
                Check(mat.GetColor("_Accent").r>.99f,"tint ignored");
                hero.Animate(.55f);
                var pos0=joints.Select(r=>r.localPosition).ToArray();
                var rot0=joints.Select(r=>r.localRotation).ToArray();
                for(int frame=-3;frame<=183;frame++)
                {
                    float t=frame/180f;
                    hero.Animate(t);
                    count++;
                    Check(parent.position==pos&&parent.rotation==rot,"host transform changed");
                    foreach(var bone in joints)
                        Check(bone.localPosition.sqrMagnitude<100f&&Mathf.Abs(Q.Dot(bone.localRotation,bone.localRotation)-1)<.001f,"invalid pose");
                    foreach(var r in renderers)
                        Check(r.bounds.size.sqrMagnitude<22f&&r.bounds.size.sqrMagnitude>.0001f,"bad bounds");
                }
                hero.Animate(.55f);
                for(int i=0;i<joints.Length;i++)
                    Check(pos0[i]==joints[i].localPosition&&rot0[i]==joints[i].localRotation,"sampling is order dependent");
            }
            UnityEngine.Object.DestroyImmediate(hero.gameObject);
            Check(mat==null,"material leaked at end");
            Debug.Log("Verified "+count+" pose samples + switch/reuse, cleanup, tint and rewind checks.");
        }
    }
}
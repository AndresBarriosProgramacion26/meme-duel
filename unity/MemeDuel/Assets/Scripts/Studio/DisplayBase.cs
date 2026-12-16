using System.Collections.Generic;
using UnityEngine;

namespace MemeDuel
{
    internal static partial class StudioModel
    {
        // Rail fixtures carry the toys over the outside edge of the arena.
        // The beveled profile and the luminous inset form one closed mesh.
        public static Transform DisplayBase(Transform parent,Color accent)
        {
            const string key="Prop.mount";
            if(!library.TryGetValue(key,out var parts)){
                var v=new List<Vector3>();
                var ix=new List<int>();
                var col=new List<Color32>();
                Color32 dark=new Color32(19,29,62,0),rim=new Color32(64,84,124,0),
                    gloss=new Color32(154,177,217,0),led=new Color32(255,255,255,255);
                void Tier(float outer,float low,float inner,float high,Color32 tint){
                    for(int i=0;i<24;i++){
                        float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                        var l=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var r=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                        int j=v.Count;
                        v.Add(l*outer+Vector3.up*low);v.Add(l*inner+Vector3.up*high);
                        v.Add(r*inner+Vector3.up*high);v.Add(r*outer+Vector3.up*low);
                        for(int n=0;n<4;n++)col.Add(tint);
                        if(inner>0){ix.Add(j);ix.Add(j+1);ix.Add(j+2);}
                        if(outer>0){ix.Add(j);ix.Add(j+2);ix.Add(j+3);}
                    }
                }
                Tier(0,-.57f,.71f,-.57f,dark);Tier(.71f,-.57f,.93f,-.27f,dark);
                Tier(.93f,-.27f,1,-.19f,rim);Tier(1,-.19f,1,-.064f,dark);
                Tier(1,-.064f,.95f,-.022f,gloss);Tier(.95f,-.022f,.90f,-.022f,led);
                Tier(.9f,-.022f,.86f,0,rim);Tier(.86f,0,0,0,dark);
                var mesh=new Mesh{name=key};
                mesh.SetVertices(v);mesh.SetColors(col);mesh.SetTriangles(ix,0,true);
                mesh.RecalculateNormals();mesh.UploadMeshData(true);
                parts=library[key]=new[]{new Section{mesh=mesh}};
            }
            var plate=Node("Plinth",parent);
            var r=Bind(plate,parts[0].mesh,Paint("Scenery","0",Color.white));
            Tint(r,accent);
            return plate.transform;
        }

        // Tiny faceted sparks are one draw when lit and no draws at rest.
        // All toys reuse the same immutable flight seeds.
        public static Renderer Sparks(Transform parent)
        {
            const string key="Prop.sparks";
            if(!library.TryGetValue(key,out var parts)){
                var points=new List<Vector3>();var ix=new List<int>();var seeds=new List<Vector3>();
                for(int i=0;i<14;i++){
                    int k=points.Count;
                    points.Add(Vector3.up*1.75f);points.Add(Vector3.down*1.75f);
                    points.Add(Vector3.left);points.Add(Vector3.forward);
                    points.Add(Vector3.right);points.Add(Vector3.back);
                    var seed=new Vector3(i*2.4f,(i*7%13)/13f,(i*11%17)/17f);
                    for(int j=0;j<6;j++)seeds.Add(seed);
                    for(int j=0;j<4;j++){
                        int a=k+2+j,b=k+2+(j+1)%4;
                        ix.Add(k);ix.Add(a);ix.Add(b);
                        ix.Add(k+1);ix.Add(b);ix.Add(a);
                    }
                }
                var mesh=new Mesh{name=key};
                mesh.SetVertices(points);mesh.SetUVs(0,seeds);mesh.SetTriangles(ix,0);
                mesh.bounds=new Bounds(Vector3.up,Vector3.one*5);
                mesh.UploadMeshData(true);
                parts=library[key]=new[]{new Section{mesh=mesh}};
            }
            var burst=Bind(Node("Glints",parent),parts[0].mesh,Paint("Glints","gems",Color.white));
            burst.enabled=false;return burst;
        }
    }
}

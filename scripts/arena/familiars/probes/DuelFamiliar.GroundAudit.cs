#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using UnityEngine;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Isolated editor project only. Measure visible triangle vertices, not
        // rotated bounding boxes or just the feet. A coat or tail can clip too.
        // The far actor reaches 1.10 × 1.225 of its native size during a hit.
        const float DeckY=.280f, MountY=.285f, PeakScale=1.10f*1.225f;
        const float FloorLimit=(DeckY-MountY)/PeakScale;
        sealed class GroundProbe
        {
            public readonly Transform joint;
            public readonly MeshRenderer renderer;
            public readonly Vector3[] vertices;
            public readonly int[] ids;
            public GroundProbe(MeshFilter part)
            {
                joint = part.transform;
                renderer = part.GetComponent<MeshRenderer>();
                var mesh = part.sharedMesh;
                if (!mesh.isReadable) throw new InvalidOperationException(part.name);
                var raw = mesh.vertices;
                var used = new bool[raw.Length];
                foreach (int id in mesh.triangles) used[id] = true;
                ids = Enumerable.Range(0,raw.Length).Where(i=>used[i]).ToArray();
                vertices = ids.Select(id=>raw[id]).ToArray();
            }

            public GroundPoint Sample(int f,float t)
            {
                var m=joint.localToWorldMatrix;
                float a=m.m10,b=m.m11,c=m.m12,d=m.m13;
                var p=vertices;
                float lowest=float.PositiveInfinity;
                int ix=-1;
                for (int i=0;i<p.Length;i++)
                {
                    float y=a*p[i].x+b*p[i].y+c*p[i].z+d;
                    if(y<lowest) {lowest=y; ix=i;}
                }
                if(ix<0||float.IsNaN(lowest))throw new InvalidDataException(joint.name);
                var v=m.MultiplyPoint3x4(p[ix]);
                return new GroundPoint{mesh=joint.name,frame=f,time=t,id=ids[ix],x=v.x,y=v.y,z=v.z};
            }
        }
        struct GroundPoint
        {
            public string mesh;
            public int frame,id;
            public float time,x,y,z;
            public string Row(string prefix)
            {
                return string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F6},{4},{5:F8},{6:F8},{7:F8},{8:F5}",
                    prefix,mesh,frame,time,id,x,y,z,(y-FloorLimit)*1000f);
            }
        }
        public static void VerifyFloor(string output,bool sweep)
        {
            const float dt=1f/60f;
            Directory.CreateDirectory(output);
            var utf8=new UTF8Encoding(false);
            using var summary=new StreamWriter(Path.Combine(output,"minima.csv"),false,utf8);
            using var near=new StreamWriter(Path.Combine(output,"near.csv"),false,utf8);
            using var frames=new StreamWriter(Path.Combine(output,"frames.csv"),false,utf8);
            using var actor=new StreamWriter(Path.Combine(output,"worst.csv"),false,utf8);
            string header="id,actor,elevation,cue,part,frame,seconds,vertex,x_m,y_m,z_m,gap_mm";
            summary.WriteLine(header+",visible_frames,near_frames,below_frames");
            near.WriteLine(header+",visible_frames,near_frames,below_frames");
            frames.WriteLine(header);
            actor.WriteLine(header);
            int clipped=0;
            int nposes=0;
            long nverts=0;
            var cues=new[]{"idle","tap","summon","extra","attack","damage","heal","trap","win","lose","defend","knockout","hit_L","hit_R","ko_L","ko_R"};
            for(int id=0;id<Count;id++)
            {
                var holder=new GameObject("Ground tests "+id){hideFlags=HideFlags.HideAndDontSave};
                try
                {
                    var rig=holder.AddComponent<DuelFamiliar>();
                    CollectingMeshes=true;
                    rig.Setup(id);
                    CollectingMeshes=false;
                    var probes=holder.GetComponentsInChildren<MeshFilter>(true).Select(p=>new GroundProbe(p)).ToArray();
                    if(rig.Model!=id||probes.Length==0)throw new InvalidOperationException("No meshes "+id);
                    foreach(float angle in sweep?new[]{7,14.3f,22,38,60,64,78}:new[]{14.3f,22,60,64})
                    {
                        rig.SetLookElevation(angle);
                        var worst=new GroundPoint {y=float.PositiveInfinity};
                        string worstPrefix="";
                        foreach(string cue in cues)
                        {
                            bool hit=cue=="defend"||cue=="knockout"||cue.StartsWith("hit_")||cue.StartsWith("ko_");
                            bool fatal=cue=="knockout"||cue.StartsWith("ko_");
                            float push=cue=="defend"?.76f:cue=="knockout"?-.76f:cue.EndsWith("_L")?-1f:1f;
                            int phases=sweep && !hit && cue!="idle"?8:1;
                            for(int phase=0;phase<phases;phase++)
                            {
                                string key=id+","+Names[id]+","+angle.ToString(CultureInfo.InvariantCulture)+","+cue+(phase==0?"":"@"+phase);
                                var lows=new GroundPoint[probes.Length];
                                var visible=new int[probes.Length];
                                var close=new int[probes.Length];
                                var below=new int[probes.Length];
                                rig.EndDefense();
                                rig.clock=id*.63f+phase*.4723f;
                                rig.React(hit?"idle":cue);
                                int count=hit?106:cue=="idle"?(sweep?721:361):phase>0?76:121;
                                for(int f=0;f<count;f++)
                                {
                                    float t=hit?(f-30)/60f:f/60f;
                                    if(hit)rig.Defend(t,cue=="defend"?1f:1.2f,push,fatal);
                                    else if(f!=0){rig.clock+=dt;rig.elapsed+=dt;rig.Pose();}
                                    var global=new GroundPoint{y=float.PositiveInfinity};
                                    for(int k=0;k<probes.Length;k++)
                                    {
                                        var p=probes[k];
                                        if(!p.joint.gameObject.activeInHierarchy||!p.renderer.enabled)continue;
                                        var point=p.Sample(f,t);
                                        nverts+=p.vertices.Length;
                                        if(point.y<global.y)global=point;
                                        if(visible[k]==0||point.y<lows[k].y)lows[k]=point;
                                        visible[k]++;
                                        if(point.y<=.026f)close[k]++;
                                        if(point.y<FloorLimit){below[k]++;clipped++;}
                                    }
                                    if(global.mesh==null)throw new InvalidOperationException("Hidden actor "+key);
                                    if(global.y<worst.y){worst=global;worstPrefix=key;}
                                    frames.WriteLine(global.Row(key));nposes++;
                                }
                                for(int k=0;k<probes.Length;k++)if(visible[k]>0){
                                    string row=lows[k].Row(key)+","+visible[k]+","+close[k]+","+below[k];
                                    summary.WriteLine(row);
                                    if(close[k]>0)near.WriteLine(row);
                                }
                            }
                        }
                        actor.WriteLine(worst.Row(worstPrefix));
                        actor.Flush();summary.Flush();near.Flush();frames.Flush();
                        Debug.Log("GROUND "+worst.Row(worstPrefix));
                    }
                }
                finally {CollectingMeshes=false;DestroyImmediate(holder);}
            }
            if(clipped!=0)throw new InvalidDataException("Ground clipping on "+clipped+" joint samples. See "+output);
            Debug.Log("Verified floor clearance for "+nposes+" poses and "+nverts+" vertex samples.");
        }
    }
}
#endif

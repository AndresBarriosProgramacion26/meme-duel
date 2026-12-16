using System.Buffers;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MemeDuel
{
    internal static partial class StudioModel
    {
        // One draw per animated pivot. Different coloured parts of a toy and
        // every repetition of the same street share the same vertex palette.
        sealed class Pigments
        {
            public readonly Vector3 pivot;
            readonly List<(Vector3[] v,Vector3[] n,int[] ix,Color32 c,Vector3 offset)> sections
                =new List<(Vector3[],Vector3[],int[],Color32,Vector3)>();
            int vertices,indices;
            public Pigments(Vector3 anchor){pivot=anchor;}

            public void Add(Vector3[] v,Vector3[] n,int[] ix,Color32 color,Vector3 origin)
            {
                sections.Add((v,n,ix,color,origin-pivot));
                vertices+=v.Length;
                indices+=ix.Length;
            }
            public Mesh Make(string label,Matrix4x4[] street)
            {
                // A 15-section rim used to grow five Lists per pivot. Count
                // the data once, rent staging space, upload only the used range.
                int copies=street?.Length??1;
                int nv=vertices*copies,ni=indices*copies;
                var positions=ArrayPool<Vector3>.Shared.Rent(nv);
                var normals=ArrayPool<Vector3>.Shared.Rent(nv);
                var colors=ArrayPool<Color32>.Shared.Rent(nv);
                var band=ArrayPool<Vector2>.Shared.Rent(nv);
                var triangles=ArrayPool<int>.Shared.Rent(ni);
                try{
                    int start=0,index=0;
                    foreach(var part in sections){
                        for(int k=0;k<copies;k++){
                            var tr=street==null?Matrix4x4.identity:street[k];
                            var nt=street==null?Matrix4x4.identity:tr.inverse.transpose;
                            for(int i=0;i<part.v.Length;i++){
                                var p=part.v[i]+part.offset;
                                positions[start+i]=street==null?p:tr.MultiplyPoint3x4(p);
                                normals[start+i]=street==null?part.n[i].normalized:nt.MultiplyVector(part.n[i]).normalized;
                                colors[start+i]=part.c;
                                band[start+i]=new Vector2(k,part.v[i].y);
                            }
                            foreach(int i in part.ix)triangles[index++]=start+i;
                            start+=part.v.Length;
                        }
                    }
                    var mesh=new Mesh{name=label,indexFormat=nv>65534?IndexFormat.UInt32:IndexFormat.UInt16};
                    mesh.SetVertices(positions,0,nv);
                    mesh.SetNormals(normals,0,nv);
                    mesh.SetUVs(0,band,0,nv);
                    mesh.SetColors(colors,0,nv);
                    mesh.SetTriangles(triangles,0,ni,0,true);
                    mesh.UploadMeshData(true);
                    return mesh;
                }finally{
                    ArrayPool<Vector3>.Shared.Return(positions);
                    ArrayPool<Vector3>.Shared.Return(normals);
                    ArrayPool<Color32>.Shared.Return(colors);
                    ArrayPool<Vector2>.Shared.Return(band);
                    ArrayPool<int>.Shared.Return(triangles);
                }
            }
        }

        // Local space remains Y up. For a border, matrices are only supplied
        // at construction and describe a fixed layout relative to the half.
        public static Transform Ornament(string name,Transform parent,Color accent,
            Matrix4x4[] street=null,int seat=0)
        {
            bool repeat=street!=null;
            string id="Prop."+name+(repeat?"."+seat:"");
            if(!library.TryGetValue(id,out var pieces)){
                var joints=new Dictionary<string,Pigments>();
                Decode(name,(joint,finish,color,origin,v,n,ix)=>{
                    if(!joints.TryGetValue(joint,out var group))
                        joints[joint]=group=new Pigments(repeat?Vector3.zero:origin);
                    // Alpha is a material flag, not transparency. Keep the
                    // colour of a window distinct from the LED on the dock.
                    color.a=finish=="Beam"?(byte)255:
                        joint=="Lights"||finish=="FestPaper"||finish=="FestHoney"||(joint.StartsWith("Lantern")&&finish=="FestLight")||finish=="Acid"||finish=="Core"||finish=="Home"||finish=="Away"?(byte)120:(byte)0;
                    group.Add(v,n,ix,color,origin);
                });
                pieces=new Section[joints.Count];
                int j=0;
                foreach(var pair in joints)
                    pieces[j++]=new Section{pivot=pair.Key,origin=pair.Value.pivot,
                        mesh=pair.Value.Make(id+"."+pair.Key,street)};
                library[id]=pieces;
            }
            var root=Node(name,parent).transform;
            int kind=repeat?(name=="CanalEaves"?2:name=="ReefLine"?3:1):0;
            var mat=Paint("Scenery",kind.ToString(),Color.white,kind);
            foreach(var piece in pieces){
                var joint=Node(piece.pivot,root,piece.origin);
                var renderer=Bind(joint,piece.mesh,mat);
                Tint(renderer,accent);
            }
            return root;
        }
    }
}

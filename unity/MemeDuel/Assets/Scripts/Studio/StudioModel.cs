using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace MemeDuel
{
    // Shared immutable meshes authored in Blender. Instances have independent tints and pivots.
    // MDA1 is emitted by arena/blender/stage/build_stage.py, already scaled in metres and Y-up.
    internal static class StudioModel
    {
        sealed class Section { public Mesh mesh; public string pivot, finish; public Vector3 origin; public Color color; }
        static readonly Dictionary<string,Section[]> library=new Dictionary<string,Section[]>();
        static readonly Dictionary<string,Material> paints=new Dictionary<string,Material>();
        static Mesh surface;
        public static GameObject Node(string name,Transform parent,Vector3 at=default)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=at;
            return go;
        }
        static Mesh Surface
        {
            get{
                if(surface!=null)return surface;
                surface=new Mesh{ name="1m mat",
                    vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),
                                   new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)},
                    uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
                    triangles=new[]{0,1,2,0,2,3}
                };
                surface.RecalculateNormals();
                return surface;
            }
        }
        static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Section[] Sections(string name)
        {
            if(library.TryGetValue(name,out var found))return found;
            var bytes=Resources.Load<TextAsset>("Studio/"+name);
            if(bytes==null)throw new FileNotFoundException("Thiếu mesh Blender "+name);
            using(var r=new BinaryReader(new MemoryStream(bytes.bytes,false))){
                if(new string(r.ReadChars(4))!="MDA1")throw new InvalidDataException(name);
                var sections=new Section[r.ReadInt32()];
                for(int n=0;n<sections.Length;n++){
                    var s=sections[n]=new Section{
                        pivot=r.ReadString(),finish=r.ReadString(),
                        color=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255),origin=Vec(r)
                    };
                    int vc=r.ReadInt32(),ic=r.ReadInt32();
                    var v=new Vector3[vc];var norm=new Vector3[vc];var ix=new int[ic];
                    for(int i=0;i<vc;i++){ v[i]=Vec(r); norm[i]=Vec(r); }
                    for(int i=0;i<ic;i++)ix[i]=r.ReadInt32();
                    s.mesh=new Mesh{name=name+"."+s.pivot+"."+s.finish,
                        indexFormat=vc>65534?IndexFormat.UInt32:IndexFormat.UInt16,
                        vertices=v,normals=norm,triangles=ix};
                    s.mesh.RecalculateBounds();
                    s.mesh.UploadMeshData(true);
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(name);
                Resources.UnloadAsset(bytes);
                library[name]=sections;
                return sections;
            }
        }
        internal static Material Paint(string shader,string key,Color color,int mode=0)
        {
            var tag=shader+"."+key;
            if(paints.TryGetValue(tag,out var m))return m;
            m=new Material(Resources.Load<Shader>("Studio/"+shader)){name=tag, color=color,enableInstancing=false};
            m.SetFloat(shader=="Enamel"?"_Emission":shader=="Print"?"_Mode":"_Kind",mode);
            if(shader=="Atmosphere")m.renderQueue=mode==1?2990:mode==3?3010:3000;
            return paints[tag]=m;
        }
        internal static Renderer Bind(GameObject obj,Mesh mesh,Material material)
        {
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        public static Transform Add(string name,Transform parent,Vector3 position,Color tint)
        {
            var root=Node(name,parent,position).transform;
            foreach(var section in Sections(name)){
                var joint=root.Find(section.pivot);
                if(joint==null)joint=Node(section.pivot,root,section.origin).transform;
                string k=section.finish;
                bool luminous=k=="Beam"||k=="Home"||k=="Away"||k=="Acid"||k=="Core";
                var mat=Paint("Enamel",k,section.color,luminous?1:0);
                var renderer=Bind(Node(k,joint),section.mesh,mat);
                if(k=="Beam")Tint(renderer,tint);
            }
            return root;
        }
        public static Renderer Plane(string name, Transform parent, Vector3 pos,float w,float d,bool overlay=false,int mode=0)
        {
            var obj=Node(name,parent,pos);
            obj.transform.localScale=new Vector3(w,1,d);
            return Bind(obj,Surface,Paint(overlay?"Atmosphere":"Print",mode.ToString(),Color.white,mode));
        }
        static readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        public static void Tint(Renderer r,Color color,Texture tex=null,int finish=0,int foil=0,Texture subject=null)
        {
            props.Clear();
            props.SetColor("_Color",color);
            if(tex!=null){
                props.SetTexture("_MainTex",tex);
                props.SetFloat("_Finish",finish);
                props.SetFloat("_FoilTier",foil);
                props.SetFloat("_HasSubject",subject?1f:0f);
                if(subject)props.SetTexture("_Subject",subject);
            }
            r.SetPropertyBlock(props);
        }
        public static Renderer Aura(Transform parent,Vector3 pos,float w,float d,Color color,int kind)
        {
            var r=Plane("Aura",parent,pos,w,d,true,kind);
            Tint(r,color);
            return r;
        }
        public static void Beam(Transform root,Color tint)
        {
            foreach(Transform joint in root){
                var beam=joint.Find("Beam");
                if(beam!=null)Tint(beam.GetComponent<Renderer>(),tint);
            }
        }
        public static void Clear()
        {
            foreach(var list in library.Values)
                foreach(var s in list)UnityEngine.Object.Destroy(s.mesh);
            foreach(var m in paints.Values)UnityEngine.Object.Destroy(m);
            if(surface)UnityEngine.Object.Destroy(surface);
            library.Clear();paints.Clear();
        }
    }
}

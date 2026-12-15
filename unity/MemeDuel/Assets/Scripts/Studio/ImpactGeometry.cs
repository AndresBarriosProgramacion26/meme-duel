using System.Collections.Generic;
using UnityEngine;

namespace MemeDuel
{
    // A crack is a continuous tapered strip. Its longitudinal coordinate is also the
    // reveal threshold, so the seed, shape and joins survive a pause or replay seek.
    internal sealed class ImpactGeometry
    {
        readonly System.Random rng;
        readonly List<Vector3> vertices=new List<Vector3>(4096);
        readonly List<Vector4> uv=new List<Vector4>(4096);
        readonly List<int> triangles=new List<int>(6144);
        readonly bool scar;
        ImpactGeometry(int seed,bool permanent){rng=new System.Random(seed);scar=permanent;}
        float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        static Vector2 Dir(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));

        void Path(Vector2 root,float bearing,float length,float width,float start,float end,int depth)
        {
            int parts=Mathf.Max(4,Mathf.RoundToInt(length/Pick(.16f,.28f)));
            var points=new Vector2[parts+1];
            var edges=new Vector2[parts];
            points[0]=root;
            float leg=length/parts;
            float skew=0;
            for(int i=0;i<parts;i++){
                if((i&3)==0)skew=Pick(-.28f,.28f);
                var step=Dir(bearing+skew+Pick(-.62f,.62f));
                edges[i]=new Vector2(-step.y,step.x);
                points[i+1]=points[i]+step*(leg*Pick(.67f,1.33f));
            }
            int first=vertices.Count;
            float seed=Pick(0,11);
            for(int i=0;i<=parts;i++){
                float u=i/(float)parts,age=Mathf.Lerp(start,end,u);
                var p=points[i];var prev=edges[Mathf.Max(0,i-1)];
                var normal=(prev+edges[Mathf.Min(i,parts-1)]).normalized;
                float half=width*Pick(.63f,1.24f)*Mathf.Sqrt(1.01f-u)/Mathf.Max(.6f,Vector2.Dot(normal,prev));
                int index=first+2*i;
                for(int k=-1;k<=1;k+=2){
                    var v=p+normal*(k*half);
                    vertices.Add(new Vector3(v.x,0,v.y));
                    uv.Add(new Vector4(k,age,seed+leg*i,normal.x*.8f+normal.y*.6f));
                }
                if(i==0)continue;
                triangles.Add(index-2);triangles.Add(index-1);triangles.Add(index);
                triangles.Add(index);triangles.Add(index-1);triangles.Add(index+1);
            }
            if(depth==0)return;
            int sign=rng.Next(2)*2-1;
            for(int j=rng.Next(1,4);j<parts-1;j+=rng.Next(3,7)){
                float u=j/(float)parts;
                float v=Mathf.Lerp(start,end,u);
                float size=Pick(.16f,.49f);
                float reach=Mathf.Clamp(length*size*(1-.65f*u),.29f,scar?3.35f:1.75f);
                Path(points[j],bearing+sign*Pick(.44f,1.43f),reach,width*Pick(.27f,.57f)*(1-.4f*u),
                    v,v+(end-start)*reach/length,depth-1);
                sign=-sign;
            }
        }
        Mesh Build(string title)
        {
            var mesh=new Mesh{name=title};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(36,8,36));
            mesh.UploadMeshData(true);
            return mesh;
        }
        // Local +Z half, mirrored for the other player. The first three roots start
        // near the LP display. Severe damage reaches the centre and opposite edge.
        public static Mesh Wounds()
        {
            var g=new ImpactGeometry(81461,true);
            var corner=new Vector2(6.06f,3.41f);
            g.Path(corner,3.20f,13.9f,.144f,0,1,2);
            g.Path(corner,3.62f,9.1f,.128f,0,.77f,2);
            g.Path(corner,2.63f,6.4f,.123f,0,.69f,2);
            g.Path(corner,4.56f,4.7f,.090f,.025f,.44f,1);
            g.Path(corner,.15f,3.6f,.107f,0,.32f,1);
            g.Path(new Vector2(-4.68f,4.96f),-.89f,7.8f,.138f,.32f,1.02f,2);
            g.Path(new Vector2(-4.68f,4.96f),-2.51f,6.4f,.134f,.32f,.94f,2);
            g.Path(new Vector2(.28f,.05f),.42f,7.3f,.163f,.59f,1,2);
            g.Path(new Vector2(.28f,.05f),2.97f,8.2f,.13f,.59f,1.04f,2);
            g.Path(new Vector2(-8.90f,1.41f),.28f,8.5f,.123f,.68f,1.11f,2);
            return g.Build("LP • split ceramic");
        }
        public static Mesh Crater()
        {
            var g=new ImpactGeometry(47154,false);
            for(int i=0;i<15;i++){
                float heading=i*(Mathf.PI*2/15)+g.Pick(-.16f,.16f);
                float extent=i%3==0?g.Pick(4.24f,6.02f):g.Pick(2.38f,4.29f);
                g.Path(Dir(heading)*.18f,heading,extent,g.Pick(.112f,.258f),0,extent/6,2);
            }
            return g.Build("Landing • radial fracture");
        }

        // Small enamel chips are triangles in the same draw. The vertex shader
        // integrates the ballistic arc and spin per piece, never per GameObject.
        public static Mesh Chips()
        {
            var g=new ImpactGeometry(717907,false);
            for(int i=0;i<96;i++){
                float heading=i*2.399963f;
                float size=g.Pick(.055f,.22f)*(i%4==0?1.35f:.72f);
                float aspect=g.Pick(.34f,.89f);
                float speed=g.Pick(1.1f,4.8f);
                float life=g.Pick(.27f,.69f);
                float tint=g.Pick(.0f,1f);
                int first=g.vertices.Count;
                for(int j=0;j<4;j++){
                    var v=Dir(j*1.5707963f+g.Pick(-.38f,.38f))*(g.Pick(.57f,1.15f)*size);
                    g.vertices.Add(new Vector3(v.x,v.y*aspect,j==0?.24f*size:0));
                    g.uv.Add(new Vector4(heading,speed,life,tint));
                }
                g.triangles.Add(first);g.triangles.Add(first+1);g.triangles.Add(first+2);
                g.triangles.Add(first+2);g.triangles.Add(first+3);g.triangles.Add(first);
            }
            return g.Build("Enamel chips");
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using C = UnityEngine.Color;

namespace MemeDuel
{
    /// <summary>
    /// Geometry is baked once per articulated part. No meshes, textures or
    /// material instances are allocated by the animation loop.
    /// </summary>
    internal sealed class FamiliarGeometry
    {
        public const float Soft = .08f, Satin = .29f, Enamel = .62f, Glass = .92f, Flat = 2f;
        internal const float Tau = Mathf.PI * 2f;
        readonly List<V> vertices = new List<V>(512);
        readonly List<V> normals = new List<V>(512);
        readonly List<Color32> paint = new List<Color32>(512);
        readonly List<Vector2> finish = new List<Vector2>(512);
        readonly List<int> triangles = new List<int>(2048);

        public readonly struct Surface
        {
            public readonly V p, n;
            public readonly C c;
            public Surface(V position, V normal, C color)
            {
                p = position; n = normal.normalized; c = color;
            }
        }

        public void Bake(Transform joint, Material material, List<Mesh> allocated)
        {
            if (vertices.Count == 0) return;
            var mesh = new Mesh { name = joint.name };
            if (vertices.Count > 65534) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, finish);
            mesh.SetColors(paint);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
#if UNITY_EDITOR
            if (!DuelFamiliar.CollectingMeshes)
#endif
                mesh.UploadMeshData(true);
            allocated.Add(mesh);
            Attach(joint,material,mesh);
        }
        public static void Attach(Transform joint,Material material,Mesh mesh)
        {
            var f = joint.gameObject.AddComponent<MeshFilter>();
            f.sharedMesh = mesh;
            var r = joint.gameObject.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.sharedMaterial = material;
        }

        void Triangle(int a, int b, int c)
        {
            V n = V.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (n.sqrMagnitude < 1e-18f) return;
            bool flip = V.Dot(n, normals[a] + normals[b] + normals[c]) < 0f;
            triangles.Add(a); triangles.Add(flip ? c : b); triangles.Add(flip ? b : c);
        }

        public void Grid(int cols, int rows, Func<float,float,Surface> sample, float outline, float gloss)
        {
            var surface = new Vector2(outline, gloss);
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= cols; i++)
            {
                var s = sample(i / (float)cols, j / (float)rows);
                int k = vertices.Count;
                vertices.Add(s.p);
                normals.Add(s.n);
                paint.Add(s.c);
                finish.Add(surface);
                if (i == 0 || j == 0) continue;
                int d = k - cols - 1;
                Triangle(d-1, d, k);
                Triangle(d-1, k, k-1);
            }
        }

        static float SignedPower(float value, float exponent)
        {
            if (Mathf.Abs(value) < 1e-6f) return 0f;
            return Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), exponent);
        }

        public static V SuperPoint(V u, V axes, float power)
        {
            return new V(SignedPower(u.x,power)*axes.x, SignedPower(u.y,power)*axes.y, SignedPower(u.z,power)*axes.z);
        }

        /// <summary>Power 1 is an ellipsoid; values below 1 make rounded hard-surface shapes.</summary>
        public void Blob(V center, V radius, C color, float outline=.008f, float gloss=Soft,
            float power=1f, int sides=16, V angles=default, Func<V,V,C> palette=null)
        {
            var rot = Quaternion.Euler(angles);
            V inv = new V(1f/radius.x,1f/radius.y,1f/radius.z);
            Grid(sides, Mathf.Max(6, sides/2), (u,v) => {
                float a = u * Tau;
                float b = (v-.5f)*Mathf.PI;
                float ring = Mathf.Cos(b);
                var unit = new V(Mathf.Sin(a)*ring, Mathf.Sin(b), -Mathf.Cos(a)*ring);
                V p = rot * SuperPoint(unit,radius,power);
                V n = rot * SuperPoint(unit,inv,2f-power);
                C c = palette == null ? color : palette(p,unit);
                return new Surface(center+p,n,c);
            },outline,gloss);
        }

        public static V Bezier(V a, V b, V c, V d, float t)
        {
            float s = 1f - t;
            return a*(s*s*s) + b*(3f*t*s*s) + c*(3f*t*t*s) + d*(t*t*t);
        }

        public void Arc(V a,V b,V c,V d,float start,float end,C color,float outline=.002f,
            float gloss=Soft,int sections=12,int sides=8)
        {
            Pipe(t=>Bezier(a,b,c,d,t),t=>Mathf.Lerp(start,end,t),t=>color,outline,gloss,sections,sides);
        }

        public void Ring(V center,V axisA,V axisB,float tube,C color,float outline=.003f,
            float gloss=Satin,int sections=24,int sides=8)
        {
            Pipe(t=>center+axisA*Mathf.Cos(Tau*t)+axisB*Mathf.Sin(Tau*t),t=>tube,t=>color,
                outline,gloss,sections,sides,true);
        }

        // Parallel transport avoids abrupt changes of tube orientation on tight bends.
        public void Pipe(Func<float,V> curve,Func<float,float> radius,Func<float,C> palette,
            float outline,float gloss,int sections=12,int sides=8,bool closed=false)
        {
            var cross = new V[sections+1];
            var up = new V[sections+1];
            var path = new V[sections+1];
            var widths = new float[sections+1];
            var colors = new C[sections+1];
            V last = V.forward;
            for (int i=0;i<=sections;i++)
            {
                float t = i/(float)sections;
                float dt = .2f/sections;
                V f = curve(closed ? t+dt : Mathf.Min(1f,t+dt));
                V b = curve(closed ? t-dt : Mathf.Max(0f,t-dt));
                V tangent = (f-b).normalized;
                if (i==0 && Mathf.Abs(V.Dot(tangent,last)) > .9f) last = V.up;
                cross[i] = V.Cross(tangent,last).normalized;
                last = V.Cross(cross[i],tangent).normalized;
                up[i] = last;
                path[i] = curve(t);
                widths[i] = radius(t);
                colors[i] = palette(t);
            }
            if (closed) { up[sections] = up[0]; cross[sections] = cross[0]; }
            Grid(sides,sections,(u,v)=>{
                int row = Mathf.RoundToInt(v*sections);
                V n = cross[row]*Mathf.Cos(u*Tau) + up[row]*Mathf.Sin(u*Tau);
                return new Surface(path[row]+n*widths[row],n,colors[row]);
            },outline,gloss);
        }

        public void Prism(V center,V radius,C color,int sides,float outline=.005f,
            float gloss=Enamel,V angles=default)
        {
            var r = Quaternion.Euler(angles);
            for (int i=0;i<sides;i++)
            {
                float a=Tau*i/sides, b=Tau*(i+1)/sides;
                V x=new V(radius.x*Mathf.Sin(a),radius.y*Mathf.Cos(a),0);
                V y=new V(radius.x*Mathf.Sin(b),radius.y*Mathf.Cos(b),0);
                var n=new V(Mathf.Sin((a+b)*.5f),Mathf.Cos((a+b)*.5f),0);
                Grid(1,1,(s,t)=>new Surface(center+r*(V.Lerp(x,y,s)+V.forward*((2f*t-1)*radius.z)),
                    r*n,color),outline,gloss);
                foreach (int sign in new []{-1,1})
                {
                    V dir=V.forward*sign;
                    Grid(1,1,(s,t)=>new Surface(center+r*(V.Lerp(x,y,s)*t+dir*radius.z),r*dir,color),0,gloss);
                }
            }
        }
    }
}

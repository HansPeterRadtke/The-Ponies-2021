using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briar {
    // All coordinates are in tiles, with +Z pointing towards the front of a model.
    // Components are built in one vertex buffer and shared across instances.
    internal sealed class Carve {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> triangles = new List<int>();
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        private static Material glaze;

        internal static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        internal static Transform Part(Transform parent, string key, Vector3 offset, Action<Carve> draw) {
            if (!Cache.TryGetValue(key, out var mesh) || !mesh) {
                var sculpt = new Carve();
                draw(sculpt);
                mesh = new Mesh { name = key };
                mesh.SetVertices(sculpt.vertices);
                mesh.SetColors(sculpt.colors);
                mesh.SetTriangles(sculpt.triangles, 0);
                if(key.StartsWith("Briar ") || key.EndsWith(" kiosk") || key.StartsWith("Mill ")) {
                    var detail = new Vector2[sculpt.vertices.Count];
                    for (int i=0;i<detail.Length;i++) {
                        var c= sculpt.colors[i];
                        if(c.r>c.g*1.17f && c.g>c.b*1.13f && c.r<232) detail[i]=Vector2.right;
                    }
                    mesh.uv = detail;
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Cache[key] = mesh;
            }
            if (!glaze) glaze = new Material(Resources.Load<Shader>("BriarTint")) { name = "Briar enamel" };
            var go = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = glaze;
            return go.transform;
        }

        // Stack counterclockwise rings from bottom to top. Alpha zero is self-lit.
        private void Ring(int count, Func<int, Vector3> point, int tint, bool start) {
            var color = new Color32((byte)(tint >> 16), (byte)(tint >> 8), (byte)tint,
                tint > 0xffffff ? (byte)0 : (byte)255);
            int first = vertices.Count;
            for (int j = 0; j < count; j++) {
                vertices.Add(point(j));
                colors.Add(color);
                if (start) continue;
                int a = first + j, b = first + (j+1) % count;
                triangles.Add(a-count); triangles.Add(a); triangles.Add(b-count);
                triangles.Add(b-count); triangles.Add(a); triangles.Add(b);
            }
        }

        // A folded blade. The ridge, tip and underside each catch a different amount of light.
        internal void Leaf(int tint,Vector3 start,Vector3 tip,Vector3 halfWidth,float ridge) {
            var c=Vector3.Lerp(start,tip,.45f);
            var mid=c+Vector3.up*ridge;
            for(int side=0;side<2;side++) {
                int first=vertices.Count;
                vertices.Add(start); vertices.Add(c-halfWidth); vertices.Add(tip); vertices.Add(c+halfWidth); vertices.Add(mid);
                var color=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
                for(int i=0;i<5;i++) colors.Add(color);
                for(int j=0;j<4;j++) {
                    int next=(j+1)%4;
                    triangles.Add(first+4);
                    triangles.Add(first+(side==0?j:next));
                    triangles.Add(first+(side==0?next:j));
                }
            }
        }

        // Elliptical sections run along the muzzle, with a plane for the forehead
        // and a narrower jaw. Each section specifies height, depth and two radii.
        internal void Profile(int tint,params Vector4[] sections) {
            for(int i=0;i<sections.Length;i++) {
                var s=sections[i];
                Ring(20,j=>{
                    float a=2*Mathf.PI*j/20;
                    return V(s.z*Mathf.Cos(a),s.x-s.w*Mathf.Sin(a),s.y);
                },tint,i==0);
            }
        }

        // Radii, not diameters. Use fewer rings for small detailing.
        internal void Oval(int tint, Vector3 center, Vector3 radii, float pitch=0, float yaw=0, float roll=0, int sides=14) {
            var rotation = Quaternion.Euler(pitch,yaw,roll);
            int rows = sides/2 + 1;
            for (int k = 0; k <= rows; k++) {
                float phi = Mathf.PI * (k/(float)rows - .5f);
                float y = Mathf.Sin(phi) * radii.y, r = Mathf.Cos(phi);
                Ring(sides, j => {
                    float a = j * 2f * Mathf.PI / sides;
                    return center + rotation * V(radii.x*r*Mathf.Cos(a), y, radii.z*r*Mathf.Sin(a));
                },tint,k==0);
            }
        }

        internal void Post(int tint, Vector3 from, Vector3 to, float baseRadius, float topRadius, int sides=12) {
            var axis = to - from;
            var rotation = Quaternion.FromToRotation(Vector3.up,axis);
            for (int i = 0; i < 6; i++) {
                float t = i<=1 ? 0 : i==2 ? .025f : i==3 ? .975f : 1;
                float r = Mathf.Lerp(baseRadius,topRadius,t) * (i==0 || i==5 ? 0 : i==1 || i==4 ? .93f : 1);
                var center = from + axis*t;
                Ring(sides, j => {
                    float a = 2*Mathf.PI*j/sides;
                    return center + rotation * V(r*Mathf.Cos(a),0,r*Mathf.Sin(a));
                },tint,i==0);
            }
        }

        // Tapered hair and foliage follow a cubic curve. Parallel transport keeps
        // the oval cross-section oriented consistently through each bend.
        internal void Sweep(int tint,Vector3 start,Vector3 a,Vector3 b,Vector3 end,
            Vector3 across,float width,float depth,int rows=14,int sides=10) {
            for(int i=0;i<=rows;i++) {
                float t=(float)i/rows,s=1-t;
                var center=start*(s*s*s)+a*(3*s*s*t)+b*(3*s*t*t)+end*(t*t*t);
                var along=((a-start)*(s*s)+(b-a)*(2*s*t)+(end-b)*(t*t)).normalized;
                var normal=Vector3.Cross(along,across).normalized;
                across=Vector3.Cross(normal,along);
                float r=i==0 || i==rows ? 0 : Mathf.Pow(Mathf.Sin(Mathf.PI*t),.59f)*(1.26f-.55f*t);
                Ring(sides,j=>{
                    float angle=2*Mathf.PI*j/sides;
                    return center+r*(width*Mathf.Cos(angle)*across-depth*Mathf.Sin(angle)*normal);
                },tint,i==0);
            }
        }

        internal void Box(int tint, Vector3 center, Vector3 size, float bevel=.025f, float yaw=0, float pitch=0, float roll=0) {
            Vector3 h = size * .5f;
            float b = Mathf.Min(bevel*.49f,.69f*Mathf.Min(h.x,Mathf.Min(h.y,h.z)));
            var q = Quaternion.Euler(pitch,yaw,roll);
            for (int row = 0; row<8; row++) {
                int k = Mathf.Min(row,7-row);
                float y = (row<4 ? -1 : 1)*(h.y-(k==3 ? b : k==2 ? b*.28f : 0));
                float r = k==3 ? b : k==2 ? .72f*b : .05f*b;
                Ring(12, j => {
                    int corner = j/3;
                    float a = Mathf.PI * (corner*.5f + j%3*.25f);
                    float x = (corner==0 || corner==3 ? 1 : -1)*(h.x-b);
                    float z = (corner<2 ? 1 : -1)*(h.z-b);
                    if (k==0) return center+q*V(0,y,0);
                    return center + q*V(x+r*Mathf.Cos(a),y,z+r*Mathf.Sin(a));
                },tint,row==0);
            }
        }
    }
}

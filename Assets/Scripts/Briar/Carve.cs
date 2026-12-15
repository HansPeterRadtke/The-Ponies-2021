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
        private static Material glaze,illustration;
        private bool figure;

        internal static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        internal static Transform Part(Transform parent, string key, Vector3 offset, Action<Carve> draw) {
            bool pony=key.StartsWith("Sorrel ") || key.StartsWith("Dapple ")
                || key.StartsWith("Frost ") || key.StartsWith("Wear ");
            if (!Cache.TryGetValue(key, out var mesh) || !mesh) {
                var sculpt = new Carve { figure=pony };
                draw(sculpt);
                mesh = new Mesh { name = key,
                    indexFormat=sculpt.vertices.Count>65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(sculpt.vertices);
                mesh.SetColors(sculpt.colors);
                mesh.SetTriangles(sculpt.triangles, 0);
                if(!pony && (key.StartsWith("Briar ") || key.EndsWith(" kiosk") || key.StartsWith("Mill "))) {
                    var detail = new Vector2[sculpt.vertices.Count];
                    for (int i=0;i<detail.Length;i++) {
                        var c= sculpt.colors[i];
                        if(c.r>c.g*1.17f && c.g>c.b*1.13f && c.r<232) detail[i]=Vector2.right;
                    }
                    mesh.uv = detail;
                }
                mesh.RecalculateNormals();
                if(pony) sculpt.AddInk(mesh);
                mesh.RecalculateBounds();
                Cache[key] = mesh;
            }
            if (!glaze) glaze = new Material(Resources.Load<Shader>("BriarTint")) { name = "Briar enamel" };
            if (pony && !illustration) illustration=new Material(Resources.Load<Shader>("BriarPony")) { name="Storybook paint" };
            var go = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = pony ? illustration : glaze;
            return go.transform;
        }

        // Only callers that own a unique cache key may release it. Shared furnishing
        // meshes use their permanent keys and are never released with a preview.
        internal static void ReleaseOwned(string key) {
            if (!Cache.TryGetValue(key,out var mesh)) return;
            Cache.Remove(key);
            if(mesh) UnityEngine.Object.Destroy(mesh);
        }

        // A reversed copy of the painted surfaces forms the ink silhouette in
        // the same draw call. Skip facial lines, pupils and other flat details.
        private void AddInk(Mesh mesh) {
            var back=new int[vertices.Count];
            int count=vertices.Count;
            var normals=new List<Vector3>(mesh.normals);
            var stroke=new List<Vector2>(2*count);
            for(int i=0;i<count;i++) stroke.Add(Vector2.zero);
            for(int i=0;i<count;i++) {
                if(colors[i].a==0) continue;
                back[i]=vertices.Count;
                vertices.Add(vertices[i]);
                colors.Add(colors[i]);
                normals.Add(normals[i]);
                stroke.Add(Vector2.right);
            }
            if(vertices.Count==count) return;
            int faces=triangles.Count;
            for(int i=0;i<faces;i+=3) {
                int a=back[triangles[i]],b=back[triangles[i+1]],c=back[triangles[i+2]];
                if(a==0 || b==0 || c==0) continue;
                triangles.Add(a);triangles.Add(c);triangles.Add(b);
            }
            if(vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,stroke);
            mesh.SetTriangles(triangles,0);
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

        // Draw a solid oval on a curved surface. In contrast with a view-facing
        // sprite, the eye follows the cheek through a full turn of the head.
        internal void Patch(int tint,Func<float,float,Vector3> surface,int segments=36,int bands=5) {
            for(int i=0;i<=bands;i++) {
                float radius=i/(float)bands;
                Ring(segments,j=>{
                    float angle=2*Mathf.PI*j/segments;
                    return surface(radius*Mathf.Cos(angle),radius*Mathf.Sin(angle));
                },tint,i==0);
            }
        }

        // A regular surface grid keeps stripes and broad terrain faces on the
        // exact same geometry. Winding follows dP/du crossed with dP/dv.
        internal void Surface(int tint,Func<float,float,Vector3> surface,int columns=16,int rows=8) {
            columns=Mathf.Max(1,columns);
            rows=Mathf.Max(1,rows);
            int first=vertices.Count;
            var color=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,
                tint>0xffffff?(byte)0:(byte)255);
            for(int y=0;y<=rows;y++) for(int x=0;x<=columns;x++) {
                vertices.Add(surface(x/(float)columns,y/(float)rows));
                colors.Add(color);
                if(x==0 || y==0) continue;
                int i=first+y*(columns+1)+x,a=i-columns-2,b=i-columns-1,c=i-1;
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(b);triangles.Add(i);triangles.Add(c);
            }
        }

        // Elliptical sections from the sole up. Keeping the last ring rounded
        // leaves room for the lower leg to pivot inside the hoof as it walks.
        internal void Upright(int tint,params Vector4[] sections) {
            const int segments=20;
            for(int i=0;i<sections.Length;i++) {
                var s=sections[i];
                Ring(segments,j=>{
                    float a=2*Mathf.PI*j/segments;
                    return V(s.z*Mathf.Cos(a),s.x,s.y+s.w*Mathf.Sin(a));
                },tint,i==0);
            }
        }

        // Elliptical sections run along the muzzle, with a plane for the forehead
        // and a narrower jaw. Each section specifies height, depth and two radii.
        internal void Profile(int tint,params Vector4[] sections) {
            for(int i=0;i<sections.Length;i++) {
                var s=sections[i];
                int planes=figure?28:12;
                Ring(planes,j=>{
                    float a=2*Mathf.PI*j/planes;
                    return V(s.z*Mathf.Cos(a),s.x-s.w*Mathf.Sin(a),s.y);
                },tint,i==0);
            }
        }

        // Radii, not diameters. Use fewer rings for small detailing.
        internal void Oval(int tint, Vector3 center, Vector3 radii, float pitch=0, float yaw=0, float roll=0, int sides=14,float taper=0) {
            var rotation = Quaternion.Euler(pitch,yaw,roll);
            sides=Mathf.Min(sides,figure?32:16);
            int rows = sides/2 + 1;
            for (int k = 0; k <= rows; k++) {
                float phi = Mathf.PI * (k/(float)rows - .5f);
                float y = Mathf.Sin(phi) * radii.y, r = Mathf.Cos(phi)*(1-taper*Mathf.Sin(phi));
                Ring(sides, j => {
                    float a = j * 2f * Mathf.PI / sides;
                    return center + rotation * V(radii.x*r*Mathf.Cos(a), y, radii.z*r*Mathf.Sin(a));
                },tint,k==0);
            }
        }

        internal void Post(int tint, Vector3 from, Vector3 to, float baseRadius, float topRadius, int sides=12) {
            if(figure) sides=Mathf.Min(sides,20);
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
            Vector3 across,float width,float depth,int rows=14,int sides=10,
            int stripe=0,int sheen=0,int band=0) {
            if(figure) { rows=Mathf.Min(rows,22); sides=Mathf.Clamp(sides,10,16); }
            // Use the very same rings for the two hair colours. A separate tube
            // can dive through the fringe, leaving disconnected spots.
            if(stripe!=0) sides=24;
            int first=vertices.Count;
            for(int i=0;i<=rows;i++) {
                float t=(float)i/rows,s=1-t;
                var center=start*(s*s*s)+a*(3*s*s*t)+b*(3*s*t*t)+end*(t*t*t);
                var along=((a-start)*(s*s)+(b-a)*(2*s*t)+(end-b)*(t*t)).normalized;
                var normal=Vector3.Cross(along,across).normalized;
                across=Vector3.Cross(normal,along);
                float r=i==0 || i==rows ? 0 :
                    Mathf.Pow(Mathf.Sin(Mathf.PI*t),figure?.52f:.59f)*(1.26f-.55f*t);
                Ring(sides,j=>{
                    float angle=2*Mathf.PI*j/sides;
                    return center+r*(width*Mathf.Cos(angle)*across-depth*Mathf.Sin(angle)*normal);
                },tint,i==0);
            }
            if(stripe==0) return;
            void Ribbon(int tint,int startAngle,int spans) {
                var color=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
                for(int row=0;row<=rows;row++) {
                    int ring=first+row*sides;
                    var middle=(vertices[ring]+vertices[ring+sides/2])*.5f;
                    for(int j=0;j<=spans;j++) {
                        int k=vertices.Count;
                        var pos=vertices[ring+(startAngle+j+sides)%sides];
                        vertices.Add(pos+(pos-middle)*.026f);
                        colors.Add(color);
                        if(row==0 || j==0) continue;
                        int old=k-spans-1;
                        triangles.Add(old-1);triangles.Add(k-1);triangles.Add(old);
                        triangles.Add(old);triangles.Add(k-1);triangles.Add(k);
                    }
                }
            }
            Ribbon(stripe,band,3);
            Ribbon(sheen,band-1,1);
        }

        internal void Box(int tint, Vector3 center, Vector3 size, float bevel=.025f, float yaw=0, float pitch=0, float roll=0) {
            Vector3 h = size * .5f;
            var q=Quaternion.Euler(pitch,yaw,roll);
            var color=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,tint>0xffffff?(byte)0:(byte)255);
            // Give each face its own normals. Only larger padded items get clipped corners.
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d) {
                int i=vertices.Count;
                vertices.Add(center+q*a); vertices.Add(center+q*b);
                vertices.Add(center+q*c); vertices.Add(center+q*d);
                for(int j=0;j<4;j++) colors.Add(color);
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
                triangles.Add(i+2);triangles.Add(i+3);triangles.Add(i);
            }
            Vector3 x=Vector3.right*h.x,y=Vector3.up*h.y,z=Vector3.forward*h.z;
            float cut=bevel>.04f ? Mathf.Min(.22f*bevel,Mathf.Min(h.x,h.z)*.25f) : 0;
            Vector3 inset=Vector3.right*cut;
            Face(-x+inset+y-z,-x+inset+y+z,x-inset+y+z,x-inset+y-z);
            Face(-x+inset-y-z,x-inset-y-z,x-inset-y+z,-x+inset-y+z);
            for(int sign=-1;sign<=1;sign+=2) {
                var a=(x-inset)*sign;
                var b=z*sign;
                var c=(z-Vector3.forward*cut)*sign;
                var d=x*sign;
                Face(-a-y+b,a-y+b,a+y+b,-a+y+b);
                Face(d-y+c,d-y-c,d+y-c,d+y+c);
                if(cut<=0) continue;
                Face(a-y+b,d-y+c,d+y+c,a+y+b);
                Face(d-y-c,a-y-b,a+y-b,d+y-c);
                Face(a+y-b,a+y+b,d+y+c,d+y-c);
                Face(a-y-b,d-y-c,d-y+c,a-y+b);
            }
        }
    }
}

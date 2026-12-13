using Controllers;
using UnityEngine;

namespace Briar {
    // All coordinates, including the click point, are measured from the top left.
    // These are hardware cursors. The regular pointer is supplied by the operating system.
    public static class OrchardPointer {
        private static readonly Texture2D[] Cache = new Texture2D[11];
        private static readonly Vector2[] Arrow = {
            new Vector2(1,1), new Vector2(18.9f,16.9f), new Vector2(11.9f,17.1f),
            new Vector2(15.7f,25.9f), new Vector2(10.7f,28.1f),
            new Vector2(7,19.5f), new Vector2(1,25)
        };
        private const int Ink=0x142331, Paper=0xfffdf3, Teal=0x087665, Gold=0xffc965, Red=0xc33846;

        public static Texture2D Icon(CursorType type) {
            var index = (int)type;
            if (index<=0 || index>=Cache.Length) return null;
            if (Cache[index]) return Cache[index];
            var tex = new Texture2D(32,32,TextureFormat.RGBA32,false) {
                name="Orchard "+type, wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
            };
            var pixels = new Color32[1024];
            for (int y=0;y<32;y++)
                for (int x=0;x<32;x++) {
                    int r=0, g=0, b=0, count=0;
                    for (int i=0;i<4;i++) for (int j=0;j<4;j++) {
                        int c=Sample(type,x+(i+.5f)*.25f,y+(j+.5f)*.25f);
                        if (c<0) continue;
                        r+=c>>16; g+=(c>>8)&255; b+=c&255; count++;
                    }
                    if (count>0) pixels[(31-y)*32+x]=new Color32((byte)(r/count),(byte)(g/count),
                        (byte)(b/count),(byte)((255*count+8)/16));
                }
            tex.SetPixels32(pixels);
            tex.Apply(false,false);
            Cache[index]=tex;
            return tex;
        }

        private static int Sample(CursorType type,float x,float y) {
            // Leave a clear gutter between the arrow and its badge even on a 32 pixel cursor.
            var p=new Vector2(1+(x-1)*1.21f,1+(y-1)*1.21f);
            bool inside=false;
            float distance=100;
            for(int i=0;i<Arrow.Length;i++) {
                var a=Arrow[i];
                var b=Arrow[(i+1)%Arrow.Length];
                var edge=b-a;
                if ((a.y>p.y)!=(b.y>p.y) && p.x < a.x+(p.y-a.y)*edge.x/edge.y) inside=!inside;
                var d=p-a;
                float t=Mathf.Clamp01(Vector2.Dot(d,edge)/edge.sqrMagnitude);
                distance=Mathf.Min(distance,(d-edge*t).sqrMagnitude);
            }
            if(distance < .95f) return Ink;
            if(inside) return distance<1.6f ? Ink : Paper;

            // Offset badges leave both the point and the area immediately ahead unobstructed.
            float u=(x-23)*1.06f, v=(y-22.6f)*1.06f;
            float r=u*u+v*v;
            if(r>72) return -1;
            if(r>54) return Ink;
            if(r>44) return Paper;
            float aX=Mathf.Abs(u),aY=Mathf.Abs(v);
            switch(type) {
                case CursorType.Unavailable:
                    return Mathf.Abs(u-v)<1.36f || (r>17 && r<28) ? Paper : Red;
                case CursorType.Bulldozer:
                    return aX<4.8f && aY<1.38f ? Paper : Red;
                case CursorType.Delete:
                    return Mathf.Abs(aX-aY)<1.62f && aX+aY<7.6f ? Paper : Red;
                case CursorType.GoHere:
                    return Mathf.Abs(v+3.45f-aX)<1.68f && aX<4.64f ||
                        (aX<1.31f && aY<4.4f) ? Paper : Teal;
                case CursorType.InteractPony:
                    return (aX-2.1f)*(aX-2.1f)+(v+1.5f)*(v+1.5f)<7.1f ||
                        (v>=-1.6f && aX+.86f*v<4.03f) ? Paper : Red;
                case CursorType.Interact:
                    return aX+aY<3.12f || aX*.5f+aY<2.5f || aY*.5f+aX<2.5f ? Gold : Ink;
                case CursorType.Rotate:
                    return r<22 && r>7 && !(u>0&&v>0) || u>0 && v<.4f && v> -3 && Mathf.Abs(u-3.1f)<.4f-v ? Paper : Teal;
                case CursorType.Terrain:
                    return aX<1.16f && aY<4.75f || aY<1.16f && aX<4.75f ? Paper : Teal;
                case CursorType.Hourglass:
                    return aX<4.4f && (aY>3.1f || aX<aY) ? Gold : Ink;
                default:
                    return v>-.44f && v<3.84f && aX<3.21f || v>-4.68f && v<0 && aX<1.25f
                        || (u+3.12f)*(u+3.12f)+(v-.1f)*(v-.1f)<2.7f ? Paper : Teal;
            }
        }
    }
}

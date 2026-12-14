using Model.Property;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // All scenery outside the plot is visual only, with no colliders, tiles or save IDs.
    internal static class OrchardLane {
        internal static void Surround(Property lot) {
            var root=lot.transform;
            float w=lot.TerrainWidth,d=lot.TerrainHeight;
            var center=V(w*.5f,0,d*.5f);
            Part(root,"Far meadow",center,b=>b.Box(0x558450,V(0,-.106f,0),V(360,.12f,360)));
            for(int side=0;side<4;side++) {
                var q=Quaternion.Euler(0,side*90,0);
                float span=side%2==0?w:d;
                var origin=center+q*V(0,0,(side%2==0?d:w)*.5f);
                Part(root,"Orchard walk "+span,origin,b=>{
                    b.Box(0x8c8173,V(0,-.064f,1.34f),V(span+5.35f,.084f,2.68f));
                    b.Box(0x716b64,V(0,-.04f,.236f),V(span,.051f,.47f));
                    int count=Mathf.Clamp((int)span,1,160);
                    float step=span/count;
                    for(int i=0;i<count;i++) {
                        float x=(i+.5f)*step-span*.5f;
                        b.Box(i%3==0?0xc0b29e:0xb2a58f,V(x,.004f,.191f),V(step-.021f,.043f,.358f));
                        b.Box(0x615c55,V(x,-.018f,2.55f),V(step,.045f,.134f));
                        float a=Mathf.Sin(i*23.05f);
                        b.Oval(0x94897a,V(x,-.023f,1.46f+.58f*a),V(.14f+.05f*a,.009f,.082f),sides:6);
                    }
                }).localRotation=q;
                int clusters=Mathf.FloorToInt(span/3f);
                for(int i=0;i<clusters;i++) {
                    var p=origin+q*V(-span*.5f+1.5f+3*i,0,3.54f);
                    if(side==2 && Market.Present(lot) && p.x>=10 && p.x<=31) continue;
                    var hedge=Part(root,"Wild roses",p,Hedge);
                    hedge.localRotation=q;
                    if((i+side)%3==0 || i%5==1) {
                        var tree=Part(root,"Briar Spruce",p+q*V(-.423f,0,2.6f+i%3),
                            b=>Furnishings.Draw(b,CottageKit.Item.Spruce));
                        tree.localScale=Vector3.one*(.77f+.13f*(i%4));
                    }
                }
            }
        }

        private static void Hedge(Carve b) {
            b.Box(0x67564a,V(0,.121f,0),V(3,.235f,.512f));
            b.Box(0x9e8a72,V(0,.27f,0),V(2.999f,.084f,.594f));
            b.Box(0x384239,V(0,.586f,0),V(3,.048f,.038f));
            for(int j=0;j<14;j++) {
                float x=-1.396f+.214f*j;
                b.Box(0x39463d,V(x,.47f,0),V(.027f,.366f,.028f));
                b.Post(0x4c564c,V(x,.645f,0),V(x,.72f,0),.04f,.002f,4);
                for(int i=0;i<7;i++) {
                    var p=V(x,.108f+.082f*i,-.308f);
                    b.Leaf((i+j)%3==0?0x86953e:0x4b682e,p,p+V(.165f*Mathf.Sin(3.21f*i+j),.113f,-.175f),
                        V(.07f,.033f,.019f),.058f);
                }
                if(j%3==0) b.Oval(0xad413a,V(x,.675f,-.388f),V(.058f,.07f,.06f),sides:7);
            }
        }

        internal static void Veranda(Carve b,int w,int d) {
            // Knee braces and lanterns hang above the walking surface. Posts sit on grid intersections.
            const int timber=0x8e5140, trim=0xf4c982;
            for(int side=0;side<4;side++) {
                float half=(side%2==0?w:d)*.5f;
                var q=Quaternion.Euler(0,90*side,0);
                var edge=q*V(0,0,(side%2==0?d:w)*.5f);
                var right=q*Vector3.right;
                var post=edge-right*half;
                b.Box(timber,post-Vector3.up*1.26f,V(.156f,2.52f,.156f));
                b.Box(trim,post-Vector3.up*2.293f,V(.245f,.45f,.245f));
                b.Box(trim,post-Vector3.up*.244f,V(.227f,.125f,.227f));
                b.Box(timber,edge-Vector3.up*.067f,V(half*2+.154f,.171f,.167f),yaw:side*90);
                for(int s=-1;s<=1;s+=2)
                    b.Post(timber,edge+right*(s*half)-Vector3.up*.764f,
                        edge+right*(s*(half-.64f))-Vector3.up*.099f,.079f,.071f,8);
                int count=Mathf.Clamp(Mathf.RoundToInt(half*2),3,9);
                var prev=post-Vector3.up*.174f;
                for(int j=1;j<=count;j++) {
                    float t=(float)j/count;
                    var point=edge+right*(half*(2*t-1))-Vector3.up*(.174f+Mathf.Sin(Mathf.PI*t)*.334f);
                    b.Post(0x56372e,prev,point,.016f,.016f,6);
                    prev=point;
                    if(j==count) break;
                    b.Oval(j%2==1?0x1ffbb58:0x1fff2ac,point-Vector3.up*.124f,V(.105f,.134f,.105f),sides:8);
                    b.Post(0x764032,point-Vector3.up*.04f,point,.066f,.043f,8);
                }
            }
        }
    }
}

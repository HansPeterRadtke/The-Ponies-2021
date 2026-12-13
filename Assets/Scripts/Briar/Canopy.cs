using UnityEngine;
using static Briar.Carve;

namespace Briar {
    internal static class Canopy {
        private static readonly int[] Tips={0x8cbe45,0xacc94d,0x5da14a,0x84b93f,0x78a337};
        private static readonly int[] Fir={0x195947,0x206856,0x2d8460,0x54a869,0x84bf62};

        internal static void Grow(Carve b,bool apple) {
            var rng=new System.Random(apple?309:187);
            float Roll() => (float)rng.NextDouble();
            b.Post(0x653b30,V(0,0,0),V(.034f,1.94f,0),.193f,.082f,11);
            for(int j=0;j<7;j++) {
                var outwards=Quaternion.Euler(0,j*51.43f,0)*Vector3.forward;
                b.Post(0x804533,outwards*.347f,V(0,.39f,0),.027f,.099f,7);
                b.Post(j%2==0?0x865035:0x5a3029,outwards*.179f,
                    outwards*.115f+Vector3.up*(.72f+Roll()*.54f),.024f,.012f,6);
                if(j%2==1) continue;
                for(int k=0;k<8;k++) {
                    var q=Quaternion.Euler(0,51*j+26*k,0);
                    var p=q*V(0,0,.276f+Roll()*.189f);
                    b.Oval(k%2==0?0x7bb245:0x589247,p+V(0,.063f,0),V(.036f,.128f,.045f),41,k*61,j*23,6);
                }
            }
            if(apple) {
                for(int i=0;i<6;i++) {
                    bool crown=i==5;
                    var q=Quaternion.Euler(0,i*72,0);
                    var p=q*V(0,1.746f+i*.049f,crown?0:.521f);
                    if(crown) p=V(0,2.336f,0);
                    else b.Sweep(0x71412d,V(0,.65f,0),q*V(0,1.14f,.22f),q*V(0,1.26f,.58f),
                        p+q*V(0,.019f,.17f),q*Vector3.right,.109f,.108f);
                    float radius=crown?.769f:.636f;
                    b.Oval(crown?0x86b93f:i%2==0?0x4a873e:0x639942,p,Vector3.one*radius,sides:14);
                    for(int j=0;j<56;j++) {
                        float y=2*(j+.5f)/56f-1;
                        float c=Mathf.Sqrt(1-y*y),a=2.39996f*j;
                        var n=V(c*Mathf.Sin(a),y,c*Mathf.Cos(a));
                        if(crown && y<-.48f || !crown && Vector3.Dot(n,q*Vector3.forward)<-.16f) continue;
                        var pt=p+n*radius;
                        int color=y<-.39f?0x487938:Tips[(i+j)%5];
                        if(j%3==0) b.Oval(color,pt-n*.1f,V(.21f,.176f,.23f),j*27,i*52,0,8);
                        var v=Vector3.Cross(n,Vector3.up).normalized;
                        var f=pt+n*.044f;
                        b.Oval(color,f+v*.063f,V(.076f,.034f,.151f),-21+Roll()*56,137.51f*j,38,7);
                        b.Oval(y<0?0x639c43:Tips[(i+j+3)%5],f-v*.05f,V(.074f,.047f,.137f),31,137.51f*j-74,26,7);
                    }
                }
            } else {
                for(int layer=0;layer<5;layer++) {
                    float y=.582f+.472f*layer, r=.979f-.136f*layer;
                    b.Post(Fir[layer],V(0,y+.021f,0),V(0,y+1.12f,0),r*.82f,.01f,12);
                    for(int i=0;i<11;i++) {
                        float angle=i*32.727f+layer*61f;
                        var q=Quaternion.Euler(0,angle,0);
                        var end=q*V(0,y+Roll()*.16f,r*(.85f+.22f*Roll()));
                        b.Sweep(Fir[Mathf.Min(4,layer+i%2)],V(0,y+.89f,0),
                            q*V(0,y+.832f,r*.33f),q*V(0,y-.078f,r*.63f),end,
                            q*Vector3.right,.295f*r,.181f,9,7);
                        b.Sweep(Fir[Mathf.Min(4,layer+1)],V(0,y+.61f,0),
                            q*V(.04f,y+.464f,r*.43f),q*V(.11f,y+.052f,r*.79f),end+q*V(.14f,-.044f,-.108f),
                            q*Vector3.right,.142f*r,.102f,7,6);
                    }
                }
            }
        }
    }
}

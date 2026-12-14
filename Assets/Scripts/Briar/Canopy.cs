using UnityEngine;
using static Briar.Carve;

namespace Briar {
    internal static class Canopy {
        private static readonly int[] Tips={0x6a8b30,0x899f36,0x587737,0x96a641,0x728a32,0x486739};
        private static readonly int[] Fir={0x163b2a,0x254933,0x305b3c,0x426947,0x567947};
        private const int Wood=0x59402a;

        internal static void Grow(Carve b,bool apple) {
            var random=new System.Random(apple?309:187);
            float Roll() => (float)random.NextDouble();
            b.Post(Wood,V(0,0,0),V(.034f,apple?2.45f:3.31f,0),apple?.139f:.109f,.023f,9);
            for(int j=0;j<8;j++) {
                var direction=Quaternion.Euler(0,j*45,0)*Vector3.forward;
                b.Post(j%2==0?0x734e34:Wood,direction*.311f,V(0,.27f,0),.014f,.067f,5);
                var p=direction*(.18f+.13f*Roll());
                b.Leaf(0x486737,p,p+direction*.125f+Vector3.up*.225f,
                    Vector3.Cross(direction,Vector3.up)*.034f,.046f);
            }
            if(!apple) {
                // Uneven whorls with drooping sprays instead of a solid cone.
                for(int k=0;k<11;k++) {
                    float y=.87f+.243f*k;
                    float radius=1.04f*(1-k/12f);
                    int branches=10-k/3;
                    for(int i=0;i<branches;i++) {
                        var q=Quaternion.Euler(0,i*360f/branches+137*k+Roll()*13,0);
                        float r=radius*(.75f+.35f*Roll());
                        var basePos=V(0,y+.04f*Roll(),0);
                        var along=q*Vector3.forward;
                        var cross=q*Vector3.right;
                        var tip=basePos+along*r+Vector3.up*(.096f-r*.33f);
                        int tone=Mathf.Min(4,k/4+i%2);
                        b.Leaf(Fir[tone],basePos,tip,cross*r*.315f,-.076f*r);
                        for(int j=0;j<6;j++) {
                            float t=.05f+.134f*j;
                            var joint=Vector3.Lerp(basePos,tip,t)-V(0,Mathf.Sin(t*Mathf.PI)*r*.11f,0);
                            float length=r*(.45f-.032f*j);
                            for(int s=-1;s<=1;s+=2) {
                                var end=joint+(along*.65f+cross*(s*(.53f+.19f*Roll())))*length;
                                end.y+=r*(.042f-.238f*Roll())+.05f;
                                int color=Mathf.Min(4,tone+(j%3==0?1:0));
                                b.Leaf(Fir[color],joint,end,(cross*.66f-along*(s*.76f))*length*.26f,.046f);
                                b.Leaf(Fir[Mathf.Min(4,color+1)],joint+Vector3.up*.01f,
                                    end+along*.097f+V(0,.054f,0),cross*length*.115f,.028f);
                            }
                        }
                    }
                }
                // A tapering crown closes the last space between the upper whorls.
                for(int j=0;j<36;j++) {
                    var q=Quaternion.Euler(0,137.51f*j,0);
                    var root=V(.027f,2.77f+.017f*j,0);
                    var end=root+q*V(0,.14f+.19f*Roll(),.354f-.008f*j);
                    b.Leaf(Fir[2+j%3],root,end,q*Vector3.right*.075f,.038f);
                }
                return;
            }

            // Each fruiting bough ends in smaller branches with individual sprays.
            for(int i=0;i<13;i++) {
                var q=Quaternion.Euler(0,i<5?i*72:i*137.5f+44,0);
                float y=i<5?1.67f+i*.049f:i<10?2.17f+.15f*Roll():2.68f+.137f*Roll();
                float r=i<5?.89f:i<10?.735f:.298f;
                var start=V(0,y-.795f,0);
                var fork=q*V(.065f,y-.414f,r*.67f);
                var center=q*V(0,y,r);
                b.Post(Wood,start,fork,.083f,.06f,7);
                b.Post(0x67452b,fork,center,.069f,.027f,7);
                for(int twig=0;twig<9;twig++) {
                    float a=twig*2.39996f+1.67f*i;
                    var dir=V(Mathf.Sin(a),0,Mathf.Cos(a));
                    var end=center+dir*(.15f+.32f*Roll())+Vector3.up*(.48f*Roll()-.084f);
                    b.Post(Wood,center,end,.022f,.005f,5);
                    for(int j=0;j<19;j++) {
                        var spin=Quaternion.Euler(0,137.5f*j+36*i+11*twig,0);
                        float d=.117f+.181f*Roll();
                        var basePos=end+spin*V(0,Roll()*.24f-.16f,Roll()*.117f);
                        var leaf=basePos+spin*V(0,.25f*Roll()-.082f,d);
                        b.Leaf(Tips[(i+j+twig)%6],basePos,leaf,spin*Vector3.right*(.061f+.044f*Roll()),.048f);
                    }
                }
                if(i<5) {
                    var v=q*Vector3.forward;
                    for(int j=0;j<2;j++) {
                        var fruit=v*(j==0?1.237f:1.101f)+V(0,1.598f+i*.049f+.504f*j,0);
                        b.Post(Wood,center,fruit+Vector3.up*.189f-v*.05f,.018f,.008f,6);
                    }
                }
            }
        }
    }
}

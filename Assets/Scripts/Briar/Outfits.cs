using System.Collections.Generic;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    internal static class Outfits {
        internal static readonly string[] Colours={"Natural","Mulberry","Sea glass","Chestnut","Twilight","Apricot"};
        internal static readonly string[] Hats={"Bare","Daisies","Beret","Sun hat","Specs","Bow"};
        // Coat, shade, main mane, locks, glints, neckerchief, muzzle.
        private static readonly int[][] Dyes={
            new[]{0xe58a4a,0xb85135,0x702e35,0xad4740,0xe07146,0x0fa69d,0xffca94},
            new[]{0xbe83ae,0x884674,0x55274e,0x903462,0xf4828a,0x51c4ab,0xffcbd3},
            new[]{0x74beb6,0x459997,0x164254,0x146773,0x48a694,0xff944e,0xc3e6cf},
            new[]{0xac694a,0x804332,0x331f36,0x633442,0x945144,0x479cb4,0xeab387},
            new[]{0x868acd,0x515e9b,0x2d2c61,0x5352a1,0x9a8ded,0xe99942,0xc5c7f5},
            new[]{0xf3b682,0xc8855d,0x87314b,0xc94b61,0xf68175,0x2a9494,0xffecd4},
            new[]{0x7796ac,0x475976,0x283551,0x42537a,0x7087aa,0xef5262,0xd9dfe0}
        };
        private static readonly Dictionary<(Mesh,int),Mesh> Swatches=new Dictionary<(Mesh,int),Mesh>();
        internal static Mesh Tint(Mesh original,int palette) {
            if(palette==0) return original;
            var key=(original,palette);
            if(Swatches.TryGetValue(key,out var copy) && copy) return copy;
            var colors=original.colors32;
            bool changed=false;
            for(int i=0;i<colors.Length;i++) {
                var c=colors[i];
                if(c.a==0) continue;
                int id=(c.r<<16)+(c.g<<8)+c.b;
                int j=System.Array.IndexOf(Dyes[0],id);
                if(j<0) j=System.Array.IndexOf(Dyes[6],id);
                if(j<0) continue;
                int tint=Dyes[palette][j];
                colors[i]=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
                changed=true;
            }
            if(!changed) return Swatches[key]=original;
            copy=Object.Instantiate(original);
            copy.name=original.name+" / "+Colours[palette];
            copy.colors32=colors;
            return Swatches[key]=copy;
        }
        internal static void Draw(Carve b,int kind) {
            const int red=0xc23757, berry=0x822641, honey=0xffbd51, cream=0xfff1b6;
            void Bloom(Vector3 c,float radius,int color) {
                for(int k=0;k<8;k++) {
                    var q=Quaternion.Euler(0,0,k*45);
                    b.Oval(color,c+q*V(0,.64f*radius,0),V(.297f*radius,.62f*radius,.209f*radius),roll:k*45,sides:10);
                }
                b.Oval(honey,c+V(0,0,radius*.23f),V(.48f*radius,.48f*radius,.22f*radius),sides:12);
            }
            if(kind==1) {
                for(int i=-3;i<=3;i++) {
                    float d=i/3f;
                    var c=V(.295f*d,.391f-.158f*d*d,.316f-.173f*d*d);
                    b.Oval(0x519650,c,V(.113f,.045f,.061f),roll:-i*19);
                    Bloom(c+V(0,.014f,.039f),.078f,i%2==0?cream:0xff8194);
                }
            } else if(kind==2) {
                b.Oval(berry,V(.038f,.387f,.038f),V(.358f,.075f,.331f),-9,0,-12,24);
                b.Oval(red,V(.064f,.444f,.037f),V(.402f,.132f,.372f),-6,0,-13,28);
                b.Post(berry,V(.09f,.531f,.062f),V(.119f,.614f,.065f),.029f,.026f);
                Bloom(V(.263f,.369f,.333f),.079f,cream);
            } else if(kind==3) {
                b.Post(0xe4a350,V(0,.381f,.037f),V(0,.425f,.037f),.542f,.548f,32);
                b.Post(0xffcf79,V(0,.423f,.036f),V(0,.624f,.026f),.326f,.251f,28);
                b.Post(0x358987,V(0,.424f,.037f),V(0,.493f,.034f),.329f,.31f,30);
                b.Oval(0xfac26b,V(0,.615f,.026f),V(.248f,.036f,.247f),sides:24);
                Bloom(V(.226f,.486f,.278f),.09f,cream);
            } else if(kind==4) {
                for(int s=-1;s<=1;s+=2) {
                    var c=V(s*.251f,.02f,.308f);
                    var rot=Quaternion.Euler(0,40*s,0);
                    Vector3 P(int j) => c+rot*V(.136f*Mathf.Cos(j*Mathf.PI/12),.145f*Mathf.Sin(j*Mathf.PI/12),0);
                    for(int i=0;i<24;i++) b.Post(0x513039,P(i),P(i+1),.012f,.012f,6);
                    b.Post(0xeeb15a,P(s==1?0:12),V(.31f*s,.015f,.018f),.011f,.013f,8);
                    b.Post(0x754136,P(s==1?12:0),V(0,.035f,.391f),.012f,.011f,9);
                    b.Oval(0xffd46b,P(4),V(.015f,.015f,.015f),sides:8);
                }
            } else if(kind==5) {
                var c=V(.18f,.389f,.236f);
                for(int s=-1;s<=1;s+=2) {
                    b.Oval(0x932b55,c+V(.119f*s,.035f*s,0),V(.128f,.116f,.044f),roll:s*18);
                    b.Oval(0xf45c7f,c+V(.111f*s,.058f*s,.015f),V(.123f,.103f,.051f),roll:s*24);
                    b.Sweep(red,c,c+V(.04f*s,-.072f,0),c+V(.104f*s,-.136f,.031f),
                        c+V(.165f*s,-.192f,.018f),Vector3.right,.046f,.024f);
                }
                b.Oval(honey,c+Vector3.forward*.071f,V(.061f,.063f,.051f));
            }
        }
    }
}

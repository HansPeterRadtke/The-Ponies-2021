using UnityEngine;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    internal static class Studio {
        private const int Ink=0x203f47,Oak=0x925238,Edge=0xe0a15b,Teal=0x318d87,Gold=0xffbf55,
            Cream=0xffedc3,Plum=0x753f5b,Rose=0xf15f55;
        private static readonly int[] Paint = { Rose,Gold,Teal,Plum,0x5388b0,Cream };

        private static void Desk(Carve b,int surface) {
            for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2) {
                var p=V(.37f*i,0,.29f*j);
                b.Post(Ink,p,p+Vector3.up*.742f,.048f,.061f,8);
                b.Post(Gold,p+Vector3.up*.03f,p+Vector3.up*.094f,.052f,.052f,8);
            }
            b.Box(Oak,V(0,.202f,0),V(.803f,.082f,.623f));
            b.Box(surface,V(0,.686f,0),V(.91f,.173f,.742f));
            b.Box(Edge,V(0,.79f,0),V(.962f,.094f,.821f));
            for(int i=-1;i<=1;i+=2) {
                b.Box(surface,V(.223f*i,.686f,.377f),V(.402f,.119f,.043f));
                b.Oval(Gold,V(.223f*i,.684f,.41f),Vector3.one*.034f);
            }
        }

        private static void Gear(Carve b,Vector3 p,float r,int c,int teeth) {
            b.Post(c,p,p+Vector3.forward*.046f,r,r,24);
            b.Post(Ink,p+Vector3.forward*.046f,p+Vector3.forward*.053f,r*.65f,r*.65f,20);
            b.Oval(Edge,p+Vector3.forward*.06f,new Vector3(.026f,.026f,.023f));
            for(int i=0;i<teeth;i++) {
                float a=i*360f/teeth;
                b.Box(c,p+Quaternion.Euler(0,0,a)*V(0,r,.024f),V(r*.27f,r*.34f,.038f),.005f,roll:a);
            }
        }

        internal static void Draw(Carve b,Item item) {
            switch(item) {
                case Item.Cart:
                    Desk(b,Teal);
                    for(int i=0;i<4;i++) b.Post(Cream,V(-.18f,.24f+i*.049f,.042f),
                        V(-.18f,.281f+i*.049f,.042f),.166f,.189f,20);
                    b.Oval(Rose,V(-.163f,.926f,.028f),V(.229f,.152f,.226f));
                    b.Post(Cream,V(-.163f,1.027f,.028f),V(-.163f,1.071f,.028f),.213f,.221f,24);
                    b.Oval(0xf8cf8c,V(-.163f,1.069f,.028f),V(.197f,.024f,.198f));
                    b.Post(Oak,V(-.094f,1.06f,.036f),V(.054f,1.396f,-.062f),.023f,.029f);
                    for(int j=0;j<2;j++) {
                        var p=V(.282f,.848f,.196f-j*.374f);
                        b.Post(j==0?Cream:0xb8dabb,p,p+Vector3.up*.192f,.098f,.094f,16);
                        b.Post(Edge,p+Vector3.up*.19f,p+Vector3.up*.232f,.107f,.103f);
                        b.Oval(Plum,p+Vector3.up*.252f,Vector3.one*.033f);
                    }
                    break;
                case Item.Workshop:
                    Desk(b,Ink);
                    b.Box(Teal,V(0,1.123f,-.291f),V(.88f,.692f,.085f));
                    b.Box(Edge,V(0,1.48f,-.291f),V(.932f,.073f,.149f));
                    Gear(b,V(-.175f,1.22f,-.23f),.154f,Gold,12);
                    Gear(b,V(.105f,1.143f,-.23f),.112f,0xef8753,10);
                    Gear(b,V(.265f,1.285f,-.23f),.081f,Cream,8);
                    b.Box(0x814c3c,V(-.09f,.876f,.13f),V(.524f,.085f,.319f));
                    b.Post(Cream,V(-.09f,.925f,.13f),V(-.09f,.942f,.13f),.144f,.144f,24);
                    b.Post(Ink,V(-.182f,.953f,.13f),V(-.09f,.956f,.13f),.01f,.011f);
                    b.Post(Ink,V(-.09f,.953f,.13f),V(-.055f,.953f,.19f),.01f,.011f);
                    break;
                case Item.Mirror:
                    b.Oval(Plum,V(0,.064f,0),V(.466f,.067f,.28f),sides:20);
                    b.Post(Oak,V(0,.086f,0),V(0,.53f,0),.121f,.08f);
                    b.Oval(Gold,V(0,.993f,0),V(.447f,.755f,.084f),sides:28);
                    b.Oval(Plum,V(0,.993f,.034f),V(.403f,.706f,.073f),sides:26);
                    b.Oval(0x83bdbb,V(0,.993f,.063f),V(.382f,.68f,.071f),sides:26);
                    for(int j=0;j<2;j++)
                        b.Oval(0xe4f6db,V(-.14f+j*.094f,1.19f,.126f),V(.022f,.222f-j*.056f,.008f),roll:-27);
                    for(int i=-1;i<=1;i++) b.Oval(i==0?Rose:Gold,V(.093f*i,1.71f-.053f*Mathf.Abs(i),.027f),
                        V(.051f,.087f,.053f),roll:-32*i);
                    break;
                case Item.Barre:
                    b.Box(Teal,V(0,.035f,0),V(.953f,.067f,.753f));
                    for(int i=-1;i<=1;i+=2) {
                        b.Box(Gold,V(.396f*i,.071f,0),V(.04f,.008f,.72f));
                        var p=V(.389f*i,0,-.183f);
                        b.Post(Ink,p,p+Vector3.up*.923f,.054f,.034f);
                        b.Oval(Gold,p+Vector3.up*.916f,Vector3.one*.059f);
                        b.Oval(Plum,V(.25f*i,.14f,.181f),V(.098f,.072f,.096f));
                    }
                    b.Post(Edge,V(-.48f,.843f,-.183f),V(.48f,.843f,-.183f),.043f,.043f);
                    b.Post(Rose,V(-.47f,.33f,-.183f),V(.47f,.33f,-.183f),.031f,.031f);
                    break;
                case Item.Chess:
                    Desk(b,Plum);
                    for(int i=0;i<8;i++) for(int j=0;j<8;j++) {
                        var p=V((i-3.5f)*.096f,.85f,(j-3.5f)*.096f);
                        b.Box((i+j)%2==0?Ink:Cream,p,V(.096f,.028f,.096f),.002f);
                        if((i*3+j*5)%9>1) continue;
                        int color=j<4?0xbf4a39:Gold;
                        b.Post(color,p,p+Vector3.up*.117f,.041f,.018f);
                        b.Oval(color,p+Vector3.up*.128f,Vector3.one*.035f,sides:10);
                    }
                    break;
                case Item.Easel:
                    for(int i=-1;i<=1;i+=2)
                        b.Post(Oak,V(.383f*i,0,.276f),V(.089f*i,1.77f,0),.052f,.039f);
                    b.Post(Oak,V(0,0,-.423f),V(0,1.69f,0),.05f,.046f);
                    b.Box(Cream,V(0,1.205f,.193f),V(.88f,.826f,.061f));
                    b.Box(0xf7b476,V(0,1.205f,.229f),V(.784f,.736f,.016f));
                    b.Oval(0x1fff6c1,V(-.179f,1.392f,.243f),V(.096f,.096f,.008f),sides:22);
                    b.Oval(0x6577a0,V(.083f,1.078f,.25f),V(.306f,.182f,.008f),roll:9);
                    b.Oval(Teal,V(-.132f,1.002f,.264f),V(.249f,.204f,.008f),roll:-18);
                    b.Box(Ink,V(0,.921f,.28f),V(.78f,.163f,.019f));
                    for(int i=0;i<4;i++) b.Post(0x204951,V(.17f+i*.054f,.96f,.29f),
                        V(.17f+i*.054f,1.228f-i*.058f,.29f),.059f,.003f,9);
                    b.Box(Edge,V(0,.748f,.212f),V(.966f,.087f,.396f));
                    for(int i=0;i<6;i++) b.Oval(Paint[i],V(-.357f+i*.146f,.809f,.35f),V(.051f,.021f,.046f));
                    break;
            }
        }

        internal static void DrawTool(Carve b,Skill subject) {
            switch(subject) {
                case Skill.Cooking:
                    b.Oval(Oak,V(0,0,.218f),V(.057f,.038f,.084f));
                    b.Post(Edge,V(0,0,0),V(0,0,.18f),.019f,.017f);
                    break;
                case Skill.Mechanical:
                    Gear(b,V(0,.056f,.218f),.085f,Gold,9);
                    b.Post(Ink,V(0,0,0),V(0,.056f,.218f),.025f,.019f);
                    break;
                case Skill.Logic:
                    b.Post(Oak,V(0,0,0),V(0,.039f,.206f),.029f,.017f);
                    b.Oval(Gold,V(0,.137f,.218f),V(.102f,.101f,.017f));
                    b.Oval(0x9bdde0,V(0,.137f,.218f),V(.081f,.08f,.021f));
                    break;
                case Skill.Creativity:
                    b.Post(Oak,V(0,0,0),V(0,0,.226f),.019f,.015f);
                    b.Post(Gold,V(0,0,.218f),V(0,0,.276f),.026f,.031f);
                    b.Post(Rose,V(0,0,.276f),V(0,0,.383f),.032f,.001f);
                    break;
            }
        }
    }
}

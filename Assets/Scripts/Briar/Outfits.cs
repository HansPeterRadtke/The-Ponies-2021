using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // Store the RGB value so old households survive a reordering of the swatch grid.
    // Zero inherits the corresponding colour of the current preset.
    [System.Serializable]
    public struct CoatPaint {
        public int coat,mane,stripe,scarf;
        public bool Custom => (coat|mane|stripe|scarf)!=0;
        internal void Set(int part,int rgb) {
            switch(part) {
                case 0: coat=rgb; break;
                case 1: mane=rgb; break;
                case 2: stripe=rgb; break;
                case 3: scarf=rgb; break;
            }
        }
        internal void Validate() {
            coat=Outfits.Valid(coat);
            mane=Outfits.Valid(mane);
            stripe=Outfits.Valid(stripe);
            scarf=Outfits.Valid(scarf);
        }
    }

    internal static class Outfits {
        // Measured sRGB, no gamma conversion. Source palette.json SHA-256
        // 948211259bba2ec91ad295a4ab2d9c4ddc37fd0ea6b9fef473289687a72a08bb
        internal const int Lilac=0xe0adf2;
        internal const int Indigo=0x394883;
        internal const int Plum=0x753f99;
        internal const int Orchid=0xfa5aa1;
        internal const int Honey=0xfbc474;
        internal const int Straw=0xf7f1b5;
        internal const int Tan=0xdaa969;
        internal const int Ice=0xa9e4fb;
        internal const int Coral=0xfa585b;
        internal const int Orange=0xf88045;
        internal const int Green=0x71c85d;
        internal const int Blue=0x33a6e3;
        internal const int Violet=0x77429a;
        internal const int Pearl=0xf2f3f8;
        internal const int Iris=0x7162b1;
        internal const int Lemon=0xfaf5b4;
        internal const int Blush=0xf8c3df;
        internal const int Pink=0xf9c4e0;
        internal const int Rose=0xf85aa1;
        internal const int Mauve=0xd49ed7;
        internal const int Leaf=0x62d166;
        internal static readonly int[] Swatches={
            Pearl,Lemon,Straw,Honey,Tan,Orange,Coral,
            Blush,Pink,Rose,Orchid,Mauve,Lilac,Plum,
            Green,Leaf,Ice,Blue,Indigo,Iris,Violet
        };
        internal static int Valid(int rgb) => System.Array.IndexOf(Swatches,rgb)>=0?rgb:0;
        internal static Color32 RGB(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        internal static readonly string[] Colours={"Natural","Mulberry","Sea glass","Primrose","Orchard","Petal"};
        internal static readonly string[] Hats={"Bare","Daisies","Beret","Sun hat","Specs","Bow"};

        // Distinct colour keys in the shared geometry identify the seven dyeable regions.
        internal static readonly int[] Tags={0xe58a4a,0xb85135,0x702e35,0xad4740,0xe07146,0x0fa69d,0xffca94};
        // Coat, mane, stripe, neckerchief. The last row is the cool natural coat.
        private static readonly int[,] Sets={
            {Honey,Straw,Orange,Blue},
            {Lilac,Indigo,Iris,Lemon},
            {Ice,Iris,Blue,Orange},
            {Lemon,Blush,Coral,Blue},
            {Mauve,Leaf,Green,Indigo},
            {Pink,Rose,Blush,Green},
            {Pearl,Iris,Mauve,Coral}
        };
        internal static int Colour(int preset,bool warm,CoatPaint paint,int field,int appearance=0) {
            int custom=field==0?paint.coat:field==1?paint.mane:field==2?paint.stripe:paint.scarf;
            if(custom!=0) return custom;
            var original=OriginalPonies.Colours(appearance);
            return original!=null ? original[field] : Sets[preset==0 && !warm?6:preset,field];
        }
        internal static Color32[] Dyes(int preset,bool warm,CoatPaint paint,int appearance=0) {
            Color32 coat=RGB(Colour(preset,warm,paint,0,appearance));
            Color32 mane=RGB(Colour(preset,warm,paint,1,appearance));
            Color32 stripe=RGB(Colour(preset,warm,paint,2,appearance));
            Color32 accent=appearance==OriginalPonies.Twilight ? RGB(Colour(preset,warm,paint,3,appearance)) : Color32.Lerp(stripe,RGB(Pearl),.27f);
            return new[]{coat,Color32.Lerp(coat,RGB(Indigo),.34f),mane,stripe,
                accent,RGB(Colour(preset,warm,paint,3,appearance)),
                Color32.Lerp(coat,RGB(Pearl),.52f)};
        }

        // Per-model working copy, independent of other residents and of the mesh cache.
        // Repeated clicks update this buffer instead of caching every possible colour combination.
        internal sealed class DyeMesh {
            private readonly Mesh mesh;
            private readonly Color32[] pixels;
            private readonly int[] regions;
            internal DyeMesh(MeshFilter part) {
                var source=part.sharedMesh;
                pixels=source.colors32;
                regions=new int[pixels.Length];
                bool found=false;
                for(int i=0;i<pixels.Length;i++) {
                    var c=pixels[i];
                    int rgb=(c.r<<16)|(c.g<<8)|c.b;
                    regions[i]=c.a==0?-1:System.Array.IndexOf(Tags,rgb);
                    found|=regions[i]>=0;
                }
                if(!found) return;
                mesh=Object.Instantiate(source);
                mesh.name=source.name+" / wardrobe";
                mesh.MarkDynamic();
                part.sharedMesh=mesh;
            }
            internal void Paint(Color32[] dye) {
                if(!mesh) return;
                for(int i=0;i<pixels.Length;i++)
                    if(regions[i]>=0) pixels[i]=dye[regions[i]];
                mesh.colors32=pixels;
            }
            internal void Release() { if(mesh) Object.Destroy(mesh); }
        }
        internal static void Draw(Carve b,int kind) {
            const int red=Coral, berry=Plum, honey=Honey, cream=Straw;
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
                    b.Oval(Green,c,V(.113f,.045f,.061f),roll:-i*19);
                    Bloom(c+V(0,.014f,.039f),.078f,i%2==0?cream:Rose);
                }
            } else if(kind==2) {
                b.Oval(berry,V(.038f,.387f,.038f),V(.358f,.075f,.331f),-9,0,-12,24);
                b.Oval(red,V(.064f,.444f,.037f),V(.402f,.132f,.372f),-6,0,-13,28);
                b.Post(berry,V(.09f,.531f,.062f),V(.119f,.614f,.065f),.029f,.026f);
                Bloom(V(.263f,.369f,.333f),.079f,cream);
            } else if(kind==3) {
                b.Post(Tan,V(0,.381f,.037f),V(0,.425f,.037f),.542f,.548f,32);
                b.Post(Honey,V(0,.423f,.036f),V(0,.624f,.026f),.326f,.251f,28);
                b.Post(Blue,V(0,.424f,.037f),V(0,.493f,.034f),.329f,.31f,30);
                b.Oval(Straw,V(0,.615f,.026f),V(.248f,.036f,.247f),sides:24);
                Bloom(V(.226f,.486f,.278f),.09f,cream);
            } else if(kind==4) {
                for(int s=-1;s<=1;s+=2) {
                    var c=V(s*.267f,.02f,.296f);
                    var rot=Quaternion.Euler(0,40*s,0);
                    Vector3 P(int j) => c+rot*V(.136f*Mathf.Cos(j*Mathf.PI/12),.145f*Mathf.Sin(j*Mathf.PI/12),0);
                    for(int i=0;i<24;i++) b.Post(0x513039,P(i),P(i+1),.012f,.012f,6);
                    b.Post(0xeeb15a,P(s==1?0:12),V(.357f*s,.015f,.018f),.011f,.013f,8);
                    b.Post(0x754136,P(s==1?12:0),V(0,.035f,.42f),.012f,.011f,9);
                    b.Oval(0xffd46b,P(4),V(.015f,.015f,.015f),sides:8);
                }
            } else if(kind==5) {
                var c=V(.18f,.389f,.236f);
                for(int s=-1;s<=1;s+=2) {
                    b.Oval(0x932b55,c+V(.119f*s,.035f*s,0),V(.128f,.116f,.044f),roll:s*18);
                    b.Oval(Orchid,c+V(.111f*s,.058f*s,.015f),V(.123f,.103f,.051f),roll:s*24);
                    b.Sweep(red,c,c+V(.04f*s,-.072f,0),c+V(.104f*s,-.136f,.031f),
                        c+V(.165f*s,-.192f,.018f),Vector3.right,.046f,.024f);
                }
                b.Oval(honey,c+Vector3.forward*.071f,V(.061f,.063f,.051f));
            }
        }
    }
}

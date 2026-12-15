using Model.Ponies;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // Appearance is an explicit, optional identity. Zero keeps every pre-existing
    // household and its own colours; it is never inferred from a name or species.
    public static class OriginalPonies {
        public const int Custom=0, Twilight=1, Applejack=2, Rainbow=3, Rarity=4, Fluttershy=5, Pinkie=6;
        public static readonly string[] Names={"Custom","Twilight Sparkle","Applejack","Rainbow Dash","Rarity","Fluttershy","Pinkie Pie"};
        public static bool Valid(int appearance) => appearance>=Custom && appearance<=Pinkie;
        public static PonyRace Race(int appearance) {
            switch(appearance) {
                case Twilight: case Rarity: return PonyRace.Unicorn;
                case Rainbow: case Fluttershy: return PonyRace.Pegasus;
                default: return PonyRace.EarthPony;
            }
        }
        public static bool Compatible(int appearance,PonyRace race) => Valid(appearance) && (appearance==Custom || Race(appearance)==race);
        public static bool CanTint(int appearance,int channel) => Valid(appearance) && channel>=0 && channel<4 &&
            (appearance==Custom || appearance==Twilight || channel<2 || (appearance==Rainbow && channel==2));

        // The exact display-RGB samples come from the retained S1E1 video frames
        // 161, 536, 621, 743, 840 and 1240 in the owner's mlp-german reference set.
        // Video colour conversion is approximate; this is not a studio colour key.
        internal static int[] Colours(int appearance) {
            switch(appearance) {
                case Twilight:return new[]{Outfits.Lilac,Outfits.Indigo,Outfits.Plum,Outfits.Orchid};
                case Applejack:return new[]{Outfits.Honey,Outfits.Straw,Outfits.Straw,Outfits.Tan};
                case Rainbow:return new[]{Outfits.Ice,Outfits.Coral,Outfits.Orange,Outfits.Blue};
                case Rarity:return new[]{Outfits.Pearl,Outfits.Iris,Outfits.Iris,Outfits.Iris};
                case Fluttershy:return new[]{Outfits.Lemon,Outfits.Blush,Outfits.Blush,Outfits.Blush};
                case Pinkie:return new[]{Outfits.Pink,Outfits.Rose,Outfits.Rose,Outfits.Rose};
                default:return null;
            }
        }

        internal static int[] Iris(int appearance) {
            switch(appearance) {
                case Twilight:return new[]{0x150296d,0x1804197,0x1bd84ce};
                case Applejack:return new[]{0x12f662e,0x168ad56,0x1b7df8d};
                case Rainbow:return new[]{0x1632258,0x1a94487,0x1de8cbd};
                case Rarity:return new[]{0x126417f,0x1497fc0,0x19acbef};
                case Fluttershy:return new[]{0x1186268,0x14baeb3,0x1a0e3db};
                case Pinkie:return new[]{0x125647e,0x14b9fc2,0x19bdaf3};
                default:return null;
            }
        }

        // All colour bands share one tapered volume. Mirroring the surface,
        // rather than stacking coloured tubes across X, keeps every colour
        // visible in the two side profiles used by the original animation.
        private static void BandedLock(Carve b,int[] colours,Vector3 start,Vector3 a,Vector3 c,Vector3 end,float width,float depth,Vector3[] tips=null) {
            for(int i=0;i<colours.Length;i++) {
                float lower=Mathf.Asin(-1+2f*i/colours.Length),upper=Mathf.Asin(-1+2f*(i+1)/colours.Length);
                var tip=tips==null?end:tips[i];
                Vector3 Point(float t,float angle,int sign,float radius=1) {
                    float s=1-t;
                    var center=start*(s*s*s)+a*(3*s*s*t)+c*(3*s*t*t)+end*(t*t*t);
                    if(tips!=null) center+=(tip-end)*Mathf.SmoothStep(0,1,(t-.58f)/.42f);
                    var along=((a-start)*(s*s)+(c-a)*(2*s*t)+(end-c)*(t*t)).normalized;
                    var normal=Vector3.Cross(Vector3.right,along).normalized;
                    float r=radius*Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),tips==null?.56f:.8f)*(1.26f-.55f*t);
                    return center+r*(Vector3.right*(sign*width*Mathf.Cos(angle))+normal*(depth*Mathf.Sin(angle)));
                }
                for(int side=-1;side<=1;side+=2) {
                    int sign=side;
                    b.Surface(colours[i],(t,v)=>Point(t,Mathf.Lerp(lower,upper,sign>0?v:1-v),sign),26,4);
                    if(tips==null) continue;
                    // Closed wedge faces let the last section separate into a
                    // pointed tuft without opening holes between the colours.
                    for(int edge=0;edge<2;edge++) {
                        float angle=edge==0?lower:upper;
                        bool reverse=edge==0?sign<0:sign>0;
                        b.Surface(colours[i],(t,v)=>Point(t,angle,sign,reverse?1-v:v),26,1);
                    }
                }
            }
        }

        private static void TwilightFringe(Carve b,int hair,int purple,int pink) {
            Vector3 Front(float u,float v) {
                float angle=Mathf.Lerp(-1.33f,1.33f,u),x=Mathf.Sin(angle);
                float y=Mathf.Lerp(.125f+.025f*x*x*x*x,.37f-.05f*x*x,v);
                float across=(.335f-.035f*v)*x,z=(.367f-.237f*v)*Mathf.Cos(angle)+.004f;
                float cap=1-across*across/(.337f*.337f)-(y-.27f)*(y-.27f)/(.127f*.127f);
                if(cap>0) z=Mathf.Max(z,-.062f+.315f*Mathf.Sqrt(cap)+.003f);
                return V(across,y,z);
            }
            b.Surface(hair,Front,32,14);
            b.Surface(hair,(u,v)=>Front(u,0)+V(0,.005f,-.035f)*(1-v),32,1);
            for(int side=0;side<=1;side++) {
                int edge=side;
                b.Surface(hair,(u,v)=>Front(edge,v)+Vector3.back*(.03f*(edge==1?u:1-u)),1,14);
            }
            void Band(int tint,float left,float right) {
                b.Surface(tint,(u,v)=>{
                    float angle=Mathf.Lerp(left,right,u);
                    return Front((angle+1.33f)/2.66f,v)+V(Mathf.Sin(angle),.25f,Mathf.Cos(angle))*.004f;
                },4,14);
                b.Surface(tint,(u,v)=>{
                    float angle=Mathf.Lerp(left,right,u),x=.3f*Mathf.Sin(angle),arc=Mathf.Lerp(.74f,-.9f,v);
                    float ring=Mathf.Sqrt(1-x*x/(.337f*.337f));
                    var p=V(x,.27f+.127f*ring*Mathf.Cos(arc),-.062f+.315f*ring*Mathf.Sin(arc));
                    p=Vector3.Lerp(Front((angle+1.33f)/2.66f,1),p,Mathf.SmoothStep(0,1,v/.12f));
                    var normal=V(p.x/(.337f*.337f),(p.y-.27f)/(.127f*.127f),(p.z+.062f)/(.315f*.315f)).normalized;
                    return p+normal*.005f;
                },4,18);
            }
            Band(purple,.12f,.36f);
            Band(pink,.36f,.51f);
        }

        // The six silhouettes deliberately retain the series' graphic shapes:
        // straight striped hair, tied blonde hair, short rainbow spikes, violet
        // ringlets, long pink curls and the rounded dark-pink curls, respectively.
        internal static void HeadMane(Carve b,int look) {
            int h=Outfits.Tags[2],stripe=Outfits.Tags[3],pink=Outfits.Tags[4];
            switch(look) {
                case Twilight:
                    b.Oval(h,V(0,.27f,-.062f),V(.337f,.127f,.315f),sides:28);
                    TwilightFringe(b,h,stripe,pink);
                    break;
                case Applejack:
                    b.Oval(h,V(0,.239f,-.095f),V(.327f,.132f,.30f),sides:28);
                    b.Sweep(h,V(.282f,.247f,-.112f),V(.283f,.477f,.178f),V(-.173f,.292f,.428f),V(-.363f,.211f,.253f),Vector3.up,.158f,.095f,22,14);
                    b.Sweep(h,V(.151f,.31f,.022f),V(.16f,.389f,.3f),V(-.179f,.19f,.42f),V(-.341f,.23f,.31f),Vector3.up,.078f,.044f,18);
                    CowboyHat(b);
                    break;
                case Rainbow:
                    b.Oval(h,V(0,.245f,-.087f),V(.32f,.107f,.296f),sides:24);
                    BandedLock(b,new[]{h,stripe,Outfits.Straw},V(0,.255f,-.147f),V(0,.49f,.065f),V(0,.31f,.445f),V(0,.13f,.43f),.24f,.105f,
                        new[]{V(-.18f,.18f,.435f),V(.015f,.072f,.46f),V(.19f,.225f,.365f)});
                    break;
                case Rarity:
                    b.Oval(h,V(0,.257f,-.095f),V(.325f,.139f,.295f),sides:28);
                    b.Sweep(h,V(.233f,.252f,-.154f),V(.103f,.66f,.112f),V(-.423f,.424f,.398f),V(-.383f,.035f,.255f),Vector3.up,.19f,.133f,22,16);
                    b.Sweep(h,V(-.384f,.047f,.257f),V(-.493f,-.197f,.223f),V(-.22f,-.22f,.265f),V(-.238f,-.052f,.293f),Vector3.up,.091f,.081f,19,14);
                    b.Sweep(0x154428b,V(-.294f,.387f,.378f),V(-.412f,.208f,.39f),V(-.433f,-.15f,.286f),V(-.295f,-.131f,.321f),Vector3.up,.008f,.009f,22);
                    break;
                case Fluttershy:
                    b.Oval(h,V(0,.273f,-.09f),V(.328f,.139f,.29f),sides:28);
                    b.Sweep(h,V(.261f,.254f,-.101f),V(.114f,.605f,.18f),V(-.404f,.435f,.422f),V(-.367f,-.292f,.236f),Vector3.up,.174f,.109f,22,16);
                    b.Sweep(0x1dc8db5,V(.055f,.433f,.285f),V(-.29f,.42f,.418f),V(-.403f,.13f,.365f),V(-.382f,-.221f,.293f),Vector3.up,.008f,.008f,20);
                    break;
                case Pinkie:
                    b.Oval(h,V(0,.295f,-.075f),V(.343f,.196f,.307f),sides:28);
                    b.Oval(h,V(-.202f,.371f,.105f),V(.193f,.188f,.173f),roll:24,sides:24);
                    b.Oval(h,V(.142f,.399f,-.01f),V(.172f,.221f,.192f),roll:-17,sides:24);
                    b.Sweep(h,V(-.107f,.412f,.166f),V(-.428f,.451f,.366f),V(-.448f,.093f,.357f),V(-.245f,.047f,.34f),Vector3.up,.166f,.11f,22,14);
                    b.Sweep(h,V(-.246f,.046f,.339f),V(-.16f,-.035f,.319f),V(-.394f,-.067f,.326f),V(-.339f,.096f,.362f),Vector3.up,.077f,.063f,17);
                    b.Oval(h,V(.264f,.117f,-.145f),V(.118f,.164f,.144f),sides:24);
                    break;
            }
        }

        private static void CowboyHat(Carve b) {
            // Applejack's tan pinched crown and turned brim, not the generic sun hat.
            b.Oval(Outfits.Tan,V(0,.423f,-.074f),V(.456f,.034f,.352f),pitch:7,sides:30);
            for(int s=-1;s<=1;s+=2)
                b.Sweep(Outfits.Tan,V(s*.294f,.424f,-.325f),V(s*.488f,.516f,-.173f),V(s*.468f,.507f,.17f),V(s*.309f,.436f,.24f),Vector3.up,.028f,.055f,18);
            b.Oval(0xc3955e,V(0,.463f,-.078f),V(.278f,.041f,.241f),pitch:6,sides:26);
            b.Oval(Outfits.Tan,V(0,.535f,-.088f),V(.275f,.147f,.232f),pitch:7,sides:28);
            for(int s=-1;s<=1;s+=2)
                b.Oval(Outfits.Tan,V(s*.112f,.629f,-.108f),V(.13f,.059f,.177f),pitch:5,roll:s*7,sides:24);
            b.Sweep(0x1b88950,V(0,.665f,-.24f),V(0,.642f,-.14f),V(0,.642f,-.035f),V(0,.655f,.026f),Vector3.right,.014f,.008f,12);
        }

        internal static void NeckMane(Carve b,int look) {
            int h=Outfits.Tags[2],stripe=Outfits.Tags[3],pink=Outfits.Tags[4];
            switch(look) {
                case Twilight:
                    b.Upright(h,new Vector4(.731f,.054f,0,0),new Vector4(.731f,.054f,.187f,.086f),
                        new Vector4(.87f,.035f,.207f,.103f),new Vector4(1.18f,.079f,.19f,.115f),
                        new Vector4(1.48f,.17f,.166f,.1f),new Vector4(1.53f,.18f,0,0));
                    for(int s=-1;s<=1;s+=2) {
                        b.Sweep(stripe,V(s*.12f,1.49f,.15f),V(s*.23f,1.19f,.092f),V(s*.24f,.86f,.066f),V(s*.184f,.739f,.058f),Vector3.forward,.034f,.01f,21);
                        b.Sweep(pink,V(s*.141f,1.49f,.19f),V(s*.236f,1.18f,.135f),V(s*.239f,.86f,.107f),V(s*.184f,.74f,.098f),Vector3.forward,.027f,.009f,21);
                    }
                    break;
                case Applejack:
                    b.Sweep(h,V(0,1.49f,.154f),V(-.06f,1.22f,.015f),V(-.147f,1.03f,.027f),V(-.172f,.89f,.089f),Vector3.right,.167f,.105f,22,14);
                    b.Oval(Outfits.Coral,V(-.168f,.915f,.076f),V(.101f,.027f,.086f),roll:-14,sides:20);
                    b.Sweep(h,V(-.168f,.909f,.075f),V(-.293f,.799f,.086f),V(-.228f,.664f,.225f),V(-.107f,.753f,.259f),Vector3.right,.137f,.108f,18,14);
                    b.Sweep(h,V(-.15f,.9f,.083f),V(-.086f,.74f,.027f),V(-.064f,.662f,.13f),V(-.112f,.682f,.209f),Vector3.right,.086f,.089f,17);
                    break;
                case Rainbow:
                    BandedLock(b,new[]{Outfits.Green,Outfits.Blue,Outfits.Violet},V(0,1.5f,.145f),V(0,1.2f,-.015f),V(0,1.03f,-.01f),V(0,.9f,.09f),.16f,.13f);
                    break;
                case Rarity:
                    b.Sweep(h,V(.12f,1.5f,.175f),V(.269f,1.27f,.04f),V(.326f,.955f,.135f),V(.293f,.79f,.25f),Vector3.forward,.162f,.122f,22,16);
                    b.Sweep(h,V(.296f,.8f,.247f),V(.388f,.624f,.39f),V(.26f,.658f,.545f),V(.235f,.858f,.442f),Vector3.right,.139f,.103f,22,14);
                    b.Sweep(h,V(.234f,.852f,.443f),V(.223f,.965f,.395f),V(.345f,.966f,.348f),V(.33f,.863f,.382f),Vector3.right,.077f,.063f,18);
                    b.Sweep(0x154428b,V(.351f,1.18f,.156f),V(.47f,.927f,.25f),V(.435f,.691f,.447f),V(.281f,.742f,.55f),Vector3.up,.008f,.009f,22);
                    break;
                case Fluttershy:
                    b.Sweep(h,V(-.21f,1.46f,.185f),V(-.31f,1.13f,.239f),V(-.351f,.553f,.363f),V(-.285f,.276f,.488f),Vector3.right,.174f,.114f,22,16);
                    b.Sweep(h,V(-.285f,.282f,.484f),V(-.178f,.083f,.55f),V(-.401f,.115f,.659f),V(-.392f,.326f,.591f),Vector3.right,.109f,.089f,20,14);
                    b.Sweep(0x1dc8db5,V(-.374f,1.12f,.355f),V(-.511f,.7f,.4f),V(-.455f,.316f,.52f),V(-.319f,.18f,.603f),Vector3.up,.008f,.008f,22);
                    break;
                case Pinkie:
                    for(int i=0;i<5;i++) {
                        float y=1.42f-i*.145f;
                        b.Oval(h,V((i%2==0?-.035f:.06f),y,.065f+i*.006f),V(.193f-i*.011f,.159f,.158f),roll:i%2==0?-17:22,sides:24);
                    }
                    b.Sweep(h,V(.085f,.951f,.086f),V(.24f,.84f,.192f),V(.123f,.657f,.26f),V(.011f,.77f,.245f),Vector3.right,.115f,.102f,19);
                    break;
            }
        }

        internal static void Tail(Carve b,int look) {
            int h=Outfits.Tags[2],stripe=Outfits.Tags[3],pink=Outfits.Tags[4];
            switch(look) {
                case Twilight:
                    b.Sweep(h,V(0,.023f,.081f),V(0,.174f,-.489f),V(0,-.478f,-.641f),V(.011f,-.59f,-.827f),Vector3.right,.218f,.147f,22,16,stripe,pink,3);
                    b.Upright(h,new Vector4(-.59f,-.76f,0,0),new Vector4(-.59f,-.76f,.137f,.075f),new Vector4(-.48f,-.701f,.163f,.094f),new Vector4(-.415f,-.664f,0,0));
                    break;
                case Applejack:
                    b.Sweep(h,V(0,.032f,.086f),V(0,.205f,-.543f),V(.01f,-.284f,-.498f),V(.012f,-.393f,-.543f),Vector3.right,.201f,.167f,22,16);
                    b.Oval(Outfits.Coral,V(.01f,-.347f,-.515f),V(.121f,.031f,.113f),pitch:-19,sides:20);
                    b.Sweep(h,V(.01f,-.36f,-.52f),V(.01f,-.559f,-.635f),V(.03f,-.667f,-.588f),V(.057f,-.618f,-.803f),Vector3.right,.191f,.151f,19,14);
                    b.Sweep(h,V(.025f,-.391f,-.535f),V(.193f,-.542f,-.654f),V(.17f,-.678f,-.656f),V(.091f,-.624f,-.762f),Vector3.right,.081f,.094f,18);
                    break;
                case Rainbow:
                    BandedLock(b,new[]{h,stripe,Outfits.Straw,Outfits.Green,Outfits.Blue,Outfits.Violet},
                        V(0,.024f,.085f),V(0,.21f,-.528f),V(0,-.379f,-.559f),V(0,-.495f,-.83f),.16f,.19f);
                    break;
                case Rarity:
                    b.Sweep(h,V(0,.026f,.08f),V(0,.45f,-.54f),V(0,.235f,-.963f),V(0,-.255f,-.825f),Vector3.right,.233f,.209f,22,16);
                    b.Sweep(h,V(0,-.25f,-.827f),V(0,-.585f,-.819f),V(.018f,-.573f,-.421f),V(.025f,-.293f,-.442f),Vector3.right,.205f,.159f,22,16);
                    b.Sweep(h,V(.024f,-.299f,-.445f),V(.03f,-.115f,-.461f),V(.028f,-.182f,-.679f),V(.03f,-.351f,-.618f),Vector3.right,.129f,.095f,18,14);
                    break;
                case Fluttershy:
                    b.Sweep(h,V(0,.023f,.087f),V(0,.244f,-.57f),V(0,-.52f,-.552f),V(.024f,-.682f,-.776f),Vector3.right,.204f,.162f,22,16);
                    b.Sweep(h,V(.023f,-.676f,-.772f),V(.046f,-.734f,-.972f),V(.065f,-.461f,-1.033f),V(.061f,-.45f,-.891f),Vector3.right,.121f,.093f,20,14);
                    break;
                case Pinkie:
                    b.Sweep(h,V(0,.028f,.084f),V(0,.428f,-.614f),V(.028f,.154f,-.844f),V(.036f,-.148f,-.783f),Vector3.right,.252f,.24f,22,16);
                    b.Oval(h,V(.012f,.114f,-.551f),V(.228f,.215f,.248f),pitch:19,sides:26);
                    b.Oval(h,V(.026f,-.135f,-.71f),V(.22f,.215f,.189f),pitch:-21,sides:26);
                    b.Oval(h,V(.035f,-.38f,-.64f),V(.196f,.195f,.188f),pitch:24,sides:26);
                    b.Sweep(h,V(.036f,-.391f,-.636f),V(.045f,-.67f,-.538f),V(.052f,-.592f,-.827f),V(.055f,-.461f,-.802f),Vector3.right,.14f,.133f,20,14);
                    break;
            }
        }

        internal static void Mark(Carve b,int look,int side) {
            Vector3 Flank(float dy,float dz,float lift) {
                float y=.762f+dy,z=-.312f+dz;
                float dx=z<-.36f?.66f*(z+.36f):-.1f*(z+.36f);
                float radius=.295f+dx,t=(y-.692f)/(.282f+dx);
                return V(side*(radius*Mathf.Sqrt(Mathf.Max(0,1-t*t))+lift),y,z);
            }
            void Spot(int rgb,float y,float z,float w,float h,float angle=0,float lift=.008f) {
                float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
                b.Patch(rgb|0x1000000,(u,v)=>Flank(y+u*side*w*c-v*h*s,z+u*side*w*s+v*h*c,lift),20,3);
            }
            void Line(int rgb,float y0,float z0,float y1,float z1,float width=.004f,float lift=.011f) {
                float dy=y1-y0,dz=z1-z0,length=Mathf.Sqrt(dy*dy+dz*dz);
                Spot(rgb,(y0+y1)*.5f,(z0+z1)*.5f,length*.52f,width,Mathf.Atan2(dz,dy),lift);
            }
            void Star(int rgb,float y,float z,float size,int points,float inner,float lift=.009f) {
                b.Patch(rgb|0x1000000,(u,v)=>{
                    u*=side;
                    float angle=Mathf.Atan2(v,u),radius=Mathf.Sqrt(u*u+v*v);
                    float step=(angle+2*Mathf.PI)%(2*Mathf.PI)*points/Mathf.PI;
                    int i=Mathf.FloorToInt(step);float a=i*Mathf.PI/points,c=(i+1)*Mathf.PI/points;
                    float p=i%2==0?size:size*inner,q=i%2==0?size*inner:size;
                    var rim=Vector2.Lerp(new Vector2(Mathf.Cos(a)*p,Mathf.Sin(a)*p),new Vector2(Mathf.Cos(c)*q,Mathf.Sin(c)*q),step-i);
                    return Flank(y+rim.x*radius,z+rim.y*radius,lift);
                },points*8,3);
            }
            switch(look) {
                case Twilight:
                    Star(0xffffff,.005f,0,.083f,6,.37f);
                    Star(Outfits.Orchid,.006f,0,.072f,6,.38f,.011f);
                    for(int i=0;i<5;i++) {float a=i*2*Mathf.PI/5+.3f;Star(0xffffff,.006f+Mathf.Cos(a)*.117f,Mathf.Sin(a)*.104f,.022f,6,.34f);}
                    break;
                case Applejack:
                    for(int i=0;i<3;i++) {
                        float y=i==0?.057f:-.035f,z=i==0?0:(i==1?-.056f:.056f);
                        Spot(Outfits.Coral,y,z-.013f,.04f,.026f);Spot(Outfits.Coral,y,z+.013f,.04f,.026f);
                        Line(0x8c653c,y+.031f,z,y+.055f,z-.006f,.003f);
                        Spot(0x71a958,y+.051f,z+.014f,.011f,.021f,-.5f,.012f);
                    }
                    break;
                case Rainbow:
                    Spot(0xffffff,.069f,0,.032f,.073f);
                    Spot(0xffffff,.09f,-.037f,.034f,.039f);Spot(0xffffff,.098f,.018f,.038f,.04f);
                    int[] bolt={Outfits.Coral,Outfits.Straw,Outfits.Blue};
                    for(int i=0;i<3;i++) {
                        float z=(i-1)*.021f;
                        Line(bolt[i],.047f,z,-.012f,z-.018f,.012f);
                        Line(bolt[i],-.012f,z-.018f,-.002f,z+.02f,.012f);
                        Line(bolt[i],-.002f,z+.02f,-.094f,z-.005f,.011f);
                    }
                    break;
                case Rarity:
                    for(int i=0;i<3;i++) {
                        float y=i==0?.06f:-.037f,z=i==0?0:(i==1?-.055f:.055f);
                        b.Patch(0x16bd3ee,(u,v)=>{
                            u*=side;
                            float d=Mathf.Sqrt(u*u+v*v)/(Mathf.Abs(u)+Mathf.Abs(v)+.0001f);
                            return Flank(y+u*d*.054f,z+v*d*.032f,.009f);
                        },24,3);
                        Line(0x369bc8,y-.05f,z,y+.05f,z,.002f,.012f);
                        Line(0x369bc8,y,z-.029f,y+.014f,z,.002f,.012f);Line(0x369bc8,y+.014f,z,y,z+.029f,.002f,.012f);
                        Line(0x369bc8,y,z-.029f,y-.017f,z,.002f,.012f);Line(0x369bc8,y-.017f,z,y,z+.029f,.002f,.012f);
                    }
                    break;
                case Fluttershy:
                    for(int i=0;i<3;i++) {
                        float y=i==0?.066f:-.034f,z=i==0?0:(i==1?-.06f:.06f);
                        for(int s=-1;s<=1;s+=2) {Spot(Outfits.Blush,y+.013f,z+s*.026f,.027f,.02f,-s*.35f);Spot(Outfits.Blush,y-.019f,z+s*.02f,.018f,.015f,s*.3f);}
                        Spot(0x62bfc0,y,z,.034f,.007f,0,.013f);Spot(0x62bfc0,y+.034f,z,.009f,.009f,0,.014f);
                        Line(0x62bfc0,y+.037f,z,y+.051f,z-.011f,.002f,.013f);Line(0x62bfc0,y+.037f,z,y+.051f,z+.011f,.002f,.013f);
                    }
                    break;
                case Pinkie:
                    for(int i=0;i<3;i++) {
                        float y=i==0?.07f:.005f,z=i==0?0:(i==1?-.059f:.059f);int rgb=i==0?Outfits.Straw:0x79cde5;
                        Spot(rgb,y,z,.039f,.027f);Spot(rgb,y-.041f,z,.007f,.009f);
                        Line(rgb,y-.046f,z,y-.074f,z+.008f,.0025f);Line(rgb,y-.074f,z+.008f,y-.101f,z-.004f,.0025f);
                    }
                    break;
            }
        }
    }
}

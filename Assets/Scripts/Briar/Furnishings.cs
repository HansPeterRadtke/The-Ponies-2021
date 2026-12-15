using UnityEngine;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    internal static class Furnishings {
        const int Ink=0x342c3e, Oak=0x945f3c, Bark=0x543b32, Honey=Outfits.Tan, Pine=0x263855,
            Mint=Outfits.Ice, Porcelain=Outfits.Pearl, Rose=Outfits.Coral, Brass=Outfits.Honey, Ocean=Outfits.Indigo,
            Light=0x1ffe595, Leaf=0x439460, Lime=Outfits.Green;
        static readonly int[] Spines = {Rose,Ocean,Brass,Pine,Mint,Outfits.Plum,Porcelain};

        private static void Legs(Carve b,float x,float z,float h) {
            for(int i=-1;i<=1;i+=2)
                for(int j=-1;j<=1;j+=2) {
                    b.Post(Bark,V(i*x,0,j*z),V(i*x*.91f,h,j*z*.91f),.044f,.06f,8);
                    b.Post(Honey,V(i*x,.035f,j*z),V(i*x,.082f,j*z),.048f,.048f,8);
                }
        }

        // Keep the doorway's threshold and jambs when the surrounding walls are down.
        // This is the same 0.3-tile cutaway height used by Wall's short mesh.
        internal static void DrawOpening(Carve b, bool window, bool lowered) {
            float height = lowered ? .3f : 2.5f;
            for(int i=-1;i<=1;i+=2) {
                b.Box(Pine,V(i*.45f,height*.5f,0),V(.106f,height,.172f),.014f);
                b.Box(Mint,V(i*.45f,.13f,0),V(.114f,.26f,.214f),.013f);
                if (!lowered) {
                    b.Box(Oak,V(0,2.14f,i*.096f),V(.97f,.1f,.053f));
                    b.Oval(Brass,V(0,2.314f,i*.09f),V(.092f,.092f,.028f),sides:10);
                }
            }
            if (!lowered) {
                b.Box(Pine,V(0,2.296f,0),V(.898f,.409f,.159f),.014f);
                b.Box(Mint,V(0,2.442f,0),V(.99f,.109f,.196f),.015f);
            }
            if (window) {
                float panelHeight = lowered ? height : .998f;
                b.Box(Mint,V(0,panelHeight*.5f,0),V(.868f,panelHeight,.125f),.01f);
                if (!lowered) {
                    b.Box(Oak,V(0,.989f,0),V(.942f,.106f,.275f),.012f);
                    b.Box(Pine,V(0,1.631f,0),V(.047f,1.102f,.063f),.008f);
                    b.Box(Pine,V(0,1.584f,0),V(.863f,.047f,.067f),.008f);
                }
                b.Box(Pine,V(0,.062f,0),V(.944f,.122f,.157f),.01f);
            } else {
                b.Box(Oak,V(0,.016f,0),V(.837f,.032f,.255f),.008f);
            }
        }

        internal static void Draw(Carve b,Item item) {
            if(ClassicObjects.Contains(item)){ClassicObjects.Draw(b,item);return;}
            if(PonyObjects.Contains(item)){PonyObjects.Draw(b,item);return;}
            switch(item) {
                case Item.CanopyBed: case Item.Shower: case Item.Wardrobe:
                case Item.Basin: case Item.NightLight: case Item.Aquarium:
                    HouseDetails.Draw(b,item);
                    break;
                case Item.Planter: case Item.Spring: case Item.Roses:
                    KitchenGarden.Draw(b,item);
                    break;
                case Item.Cart: case Item.Workshop: case Item.Mirror:
                case Item.Barre: case Item.Chess: case Item.Easel:
                    Studio.Draw(b,item);
                    break;
                case Item.Chair:
                    Legs(b,.325f,.31f,.42f);
                    b.Box(Oak,V(0,.438f,0),V(.808f,.122f,.79f),.054f);
                    b.Box(Mint,V(0,.516f,.025f),V(.744f,.116f,.64f),.056f);
                    for (int i=-2;i<=2;i++)
                        b.Post(i%2==0?Oak:Honey,V(i*.165f,.46f,-.314f),V(i*.166f,1.12f,-.4f),.04f,.039f);
                    b.Box(Oak,V(0,1.096f,-.392f),V(.815f,.171f,.113f),.05f);
                    break;
                case Item.Loveseat:
                    Legs(b,.81f,.348f,.201f);
                    for(int j=-3;j<=3;j++) {
                        b.Oval(0x603328,V(.21f*j,.864f,-.163f),V(.028f,.028f,.025f),sides:9);
                        b.Oval(0xb48868,V(.21f*j,.868f,-.15f),V(.016f,.016f,.016f),sides:8);
                    }
                    b.Box(0xc49464,V(0,.99f,-.174f),V(1.69f,.023f,.031f),.009f);
                    b.Box(0xe7a857,V(0,.304f,.458f),V(1.63f,.033f,.027f),.009f);
                    b.Box(Pine,V(0,.253f,0),V(1.893f,.29f,.899f),.122f);
                    b.Box(Ocean,V(0,.648f,-.326f),V(1.89f,.809f,.263f),.13f,pitch:-8);
                    for(int i=-1;i<=1;i+=2) {
                        b.Box(0x52699a,V(i*.393f,.456f,.07f),V(.775f,.226f,.76f),.102f);
                        b.Box(Ocean,V(i*.864f,.531f,.013f),V(.218f,.48f,.91f),.106f);
                        b.Box(i<0 ? Outfits.Straw : Outfits.Iris,V(i*.58f,.73f,-.09f),V(.36f,.378f,.211f),.1f,14*i,-14,12*i);
                        b.Oval(Porcelain,V(.58f*i,.736f,.025f),V(.039f,.039f,.017f),sides:8);
                    }
                    break;
                case Item.OakTable:
                    Legs(b,.799f,.305f,.825f);
                    b.Box(Bark,V(0,.706f,0),V(1.61f,.146f,.655f));
                    for(int i=-1;i<=1;i++) b.Box(i==0?0x9d6943:0xb08050,V(0,.842f,i*.30f),V(1.927f,.132f,.298f),.024f);
                    break;
                case Item.EndTable:
                    Legs(b,.316f,.292f,.5f);
                    b.Box(Bark,V(0,.137f,0),V(.717f,.062f,.697f));
                    b.Box(Oak,V(0,.501f,0),V(.733f,.219f,.695f));
                    b.Box(Bark,V(0,.631f,0),V(.813f,.05f,.786f));
                    b.Box(0x996c43,V(0,.67f,0),V(.851f,.041f,.83f));
                    b.Box(Bark,V(0,.5f,.346f),V(.667f,.171f,.04f));
                    b.Box(0xb27948,V(0,.5f,.366f),V(.628f,.144f,.02f));
                    b.Post(Brass,V(0,.5f,.37f),V(0,.5f,.407f),.032f,.037f,6);
                    b.Box(0x74362f,V(-.084f,.716f,.066f),V(.36f,.044f,.274f),yaw:18);
                    b.Box(Porcelain,V(-.084f,.746f,.066f),V(.351f,.023f,.262f),yaw:18);
                    b.Box(0x74362f,V(-.084f,.762f,.066f),V(.36f,.012f,.274f),yaw:18);
                    break;
                case Item.Cupboard:
                    b.Box(Pine,V(0,.46f,0),V(.92f,.902f,.755f));
                    for(int i=-1;i<=1;i+=2) {
                        b.Box(Mint,V(i*.223f,.49f,.389f),V(.425f,.75f,.07f));
                        b.Box(0x749ab1,V(i*.223f,.44f,.421f),V(.332f,.537f,.026f));
                        b.Oval(Brass,V(i*.09f,.69f,.466f),V(.043f,.043f,.042f));
                    }
                    b.Box(Porcelain,V(0,.96f,0),V(.997f,.114f,.89f));
                    break;
                case Item.Pot:
                    b.Post(0xcd573e,V(0,0,0),V(0,.38f,0),.185f,.255f,18);
                    b.Post(0xfea768,V(0,.306f,0),V(0,.40f,0),.274f,.276f,18);
                    b.Oval(Bark,V(0,.392f,0),V(.247f,.023f,.247f));
                    for(int j=0;j<12;j++) {
                        float a=j*137.5f;
                        b.Oval(j%2==0?Leaf:j%3==0?Lime:0x72bc60,Quaternion.Euler(0,a,0)*V(0,.55f+.026f*(j%4),.117f),
                            V(.08f,.034f,.322f),-(27+12*(j%5)),a,0,10);
                    }
                    break;
                case Item.Clock:
                    b.Box(Bark,V(0,.043f,0),V(.494f,.085f,.269f));
                    b.Post(Oak,V(0,.28f,-.107f),V(0,.28f,.107f),.245f,.245f,24);
                    b.Post(Porcelain,V(0,.28f,.106f),V(0,.28f,.115f),.198f,.195f,24);
                    b.Post(Ink,V(0,.28f,.123f),V(-.104f,.333f,.123f),.014f,.012f,6);
                    b.Post(Ink,V(0,.28f,.123f),V(.069f,.402f,.123f),.014f,.012f,6);
                    break;
                case Item.Lamp:
                case Item.Lantern:
                    bool tall = item==Item.Lamp;
                    float h=tall ? 1.382f : .756f;
                    b.Post(Bark,V(0,0,0),V(0,.127f,0),.243f,.206f);
                    b.Post(Pine,V(0,.1f,0),V(0,h,0),.061f,.037f);
                    b.Post(Brass,V(0,h-.107f,0),V(0,h,0),.081f,.094f);
                    b.Post(Light,V(0,h,0),V(0,h+.407f,0),tall?.373f:.155f,tall?.247f:.185f,16);
                    b.Post(tall?Honey:Pine,V(0,h+.402f,0),V(0,h+(tall?.445f:.589f),0),.251f,tall?.244f:.024f,16);
                    b.Post(tall?Honey:Pine,V(0,h,0),V(0,h+.037f,0),tall?.382f:.2f,tall?.377f:.193f,16);
                    if(tall) for(int j=0;j<16;j++) {
                        var dir=Quaternion.Euler(0,22.5f*j,0)*Vector3.forward;
                        b.Post(0x1ffc068,dir*.372f+V(0,h,0),dir*.249f+V(0,h+.407f,0),.009f,.006f,6);
                    }
                    if(!tall) for(int j=0;j<4;j++) {
                        var dir=Quaternion.Euler(0,j*90,0)*V(.154f,0,0);
                        b.Post(Ink,dir+V(0,h,0),dir*1.17f+V(0,h+.43f,0),.017f,.017f,6);
                    }
                    break;
                case Item.Books:
                    b.Box(Bark,V(0,.924f,-.146f),V(.907f,1.815f,.083f));
                    for(int i=-1;i<=1;i+=2) b.Box(Oak,V(.423f*i,.923f,0),V(.084f,1.845f,.452f));
                    for(int r=0;r<=4;r++) {
                        float y=.081f+r*.434f;
                        b.Box(Oak,V(0,y,0),V(.94f,.073f,.466f));
                        if(r==4) break;
                        for(int i=0;i<6;i++) {
                            float height=.245f+.037f*((r*3+2*i)%4);
                            b.Box(Spines[(i+2*r)%7],V((i-2.5f)*.121f,y+.037f+height*.5f,.033f),
                                V(.106f,height,.291f),.009f);
                            b.Box(Honey,V((i-2.5f)*.121f,y+.107f,.18f),V(.098f,.023f,.011f));
                        }
                    }
                    break;
                case Item.BerryTree:
                case Item.Spruce:
                    Canopy.Grow(b,item==Item.BerryTree);
                    break;
                case Item.Border:
                    for(int i=0;i<9;i++) {
                        float a=i*137.5f;
                        var p=Quaternion.Euler(0,a,0)*V(0,.244f+i%4*.056f,.13f+.09f*(i%3));
                        b.Post(Leaf,V(p.x,0,p.z),p,.015f,.012f,6);
                        b.Oval(i%2==0?Leaf:Lime,V(p.x,.126f,p.z),V(.173f,.078f,.102f),0,a,32,8);
                        for (int k=0;k<5;k++) b.Oval(i%2==0?0xff7d8c:Porcelain,
                            p+Quaternion.Euler(0,72*k,0)*V(.071f,0,0),V(.052f,.025f,.051f),sides:8);
                        b.Oval(Brass,p,V(.051f,.048f,.052f),sides:8);
                    }
                    break;
                case Item.Fence:
                    b.Box(Porcelain,V(0,.264f,0),V(1,.107f,.069f));
                    b.Box(Porcelain,V(0,.594f,0),V(1,.107f,.069f));
                    for(int i=-1;i<=1;i++) b.Box(0xf4d9af,V(i*.333f,.37f,.085f),V(.145f,.743f,.095f));
                    break;
                case Item.Hearth:
                    b.Box(0x915444,V(0,.693f,-.163f),V(.922f,1.387f,.412f));
                    b.Box(Ink,V(0,.513f,.057f),V(.71f,.827f,.109f));
                    for(int i=-1;i<=1;i+=2)
                        for(int j=0;j<5;j++) b.Box(j%2==0?0xb8674b:0xc9865b,V(.39f*i,.131f+j*.225f,.109f),V(.181f,.218f,.31f));
                    b.Box(0x664241,V(0,.084f,.064f),V(.988f,.153f,.729f));
                    b.Box(Oak,V(0,1.264f,0),V(.985f,.171f,.564f));
                    b.Box(Honey,V(0,1.327f,0),V(.999f,.035f,.584f));
                    for(int j=0;j<3;j++) {
                        var p=V(.25f-.109f*j,1.356f,.106f);
                        float h0=.119f+.057f*j;
                        b.Post(0xffecd4,p,p+Vector3.up*h0,.049f,.048f,10);
                        b.Oval(Light,p+Vector3.up*(h0+.05f),V(.027f,.062f,.027f),roll:j*8,sides:9);
                    }
                    b.Post(0x398383,V(-.256f,1.35f,.078f),V(-.256f,1.489f,.078f),.119f,.145f);
                    for(int j=0;j<6;j++) {
                        var p=V(-.256f,1.487f,.078f);
                        var dir=Quaternion.Euler(0,j*60,0)*Vector3.forward;
                        b.Sweep(j%2==0?Leaf:Lime,p,p+dir*.132f+Vector3.up*.157f,
                            p+dir*.218f+Vector3.up*.087f,p+dir*.24f-Vector3.up*.055f,Vector3.up,.025f,.061f,8,7);
                    }
                    for(int j=-1;j<=1;j++) {
                        b.Oval(0x1ff7f29,V(.138f*j,.377f,.18f),V(.112f,j==0?.312f:.202f,.097f),0,0,-12*j);
                        b.Oval(Light,V(.111f*j,.291f,.244f),V(.081f,.142f,.063f));
                    }
                    b.Post(Bark,V(-.25f,.186f,.229f),V(.25f,.215f,.314f),.06f,.065f);
                    break;
                case Item.Bath:
                    Legs(b,.29f,.262f,.17f);
                    b.Box(0xc3c6c7,V(0,.313f,0),V(.924f,.439f,.897f),.029f);
                    b.Box(0x80aebb,V(0,.551f,0),V(.84f,.07f,.824f));
                    for(int i=-1;i<=1;i+=2) {
                        b.Box(Porcelain,V(.44f*i,.536f,0),V(.105f,.173f,.978f));
                        b.Box(Porcelain,V(0,.536f,.434f*i),V(.78f,.173f,.11f));
                        for(int k=-2;k<=2;k++)
                            b.Box(0xe4e1d6,V(.177f*k,.303f,.45f*i),V(.165f,.306f,.029f));
                    }
                    b.Post(Brass,V(0,.42f,-.435f),V(0,.777f,-.435f),.034f,.03f);
                    b.Post(Brass,V(0,.763f,-.435f),V(0,.763f,-.266f),.034f,.03f);
                    for(int j=0;j<6;j++) b.Oval(0xdcf8eb,V(.115f*(j-2.5f),.626f,-.233f+.071f*(j%2)),V(.093f,.092f,.088f));
                    break;
                case Item.Bed:
                    Legs(b,.367f,.85f,.327f);
                    b.Box(Oak,V(0,.344f,0),V(.955f,.189f,1.945f));
                    b.Box(Oak,V(0,.548f,-.901f),V(.982f,.907f,.11f));
                    b.Box(Porcelain,V(0,.515f,0),V(.953f,.197f,1.813f),.093f);
                    b.Box(Mint,V(0,.648f,.246f),V(.955f,.141f,1.367f),.066f);
                    for(int i=0;i<5;i++) b.Box(i%2==0?Pine:Porcelain,V(0,.719f,i*.201f-.153f),V(.898f,.008f,.061f));
                    b.Box(0xffe6be,V(0,.679f,-.645f),V(.723f,.197f,.365f),.091f);
                    break;
                case Item.Fridge:
                    b.Box(Pine,V(0,.913f,0),V(.912f,1.814f,.791f),.013f);
                    b.Box(0xcbc8b7,V(0,.717f,.375f),V(.903f,1.297f,.156f),.073f);
                    b.Box(0xe6e1d1,V(0,1.61f,.375f),V(.903f,.426f,.156f),.071f);
                    b.Box(Ink,V(.281f,1.074f,.465f),V(.073f,.437f,.067f));
                    for(int i=-4;i<=4;i++) b.Box(0x484742,V(.084f*i,.112f,.454f),V(.064f,.039f,.007f));
                    b.Box(0xf0dfbb,V(-.141f,1.06f,.46f),V(.291f,.314f,.011f),roll:8);
                    for(int k=0;k<4;k++) b.Box(0x63594b,V(-.141f,1.12f-.039f*k,.469f),V(.159f,.008f,.009f),roll:8);
                    b.Box(0xa0433d,V(-.141f,1.19f,.477f),V(.081f,.07f,.024f));
                    b.Box(Ink,V(.24f,1.575f,.465f),V(.201f,.044f,.047f));
                    break;
                case Item.Range:
                    b.Box(Pine,V(0,.48f,0),V(.945f,.954f,.861f),.054f);
                    b.Box(Ink,V(0,.443f,.425f),V(.715f,.438f,.062f));
                    b.Box(Brass,V(0,.683f,.463f),V(.752f,.048f,.061f));
                    for(int j=-1;j<=1;j++) b.Oval(Porcelain,V(.228f*j,.821f,.438f),V(.069f,.069f,.04f));
                    for(int j=-1;j<=1;j+=2) b.Post(Ink,V(.215f*j,.954f,0),V(.215f*j,.989f,0),.18f,.18f);
                    break;
                case Item.Bin:
                    b.Box(0x59665b,V(0,.336f,0),V(.465f,.668f,.439f));
                    for(int i=-2;i<=2;i++) b.Box(0x788073,V(i*.083f,.325f,.221f),V(.018f,.552f,.019f));
                    b.Box(0x39464a,V(0,.667f,0),V(.513f,.058f,.487f));
                    b.Box(0x778383,V(0,.709f,0),V(.483f,.045f,.451f));
                    b.Box(Brass,V(0,.757f,0),V(.172f,.061f,.063f));
                    b.Box(0x313334,V(0,.039f,.254f),V(.161f,.046f,.101f));
                    break;
                case Item.Stereo:
                    Legs(b,.345f,.166f,.403f);
                    b.Box(Oak,V(0,.644f,0),V(.903f,.57f,.477f),.064f);
                    b.Box(Ink,V(0,.645f,.24f),V(.828f,.454f,.034f));
                    for(int j=-1;j<=1;j+=2) {
                        b.Post(Honey,V(j*.251f,.647f,.251f),V(j*.251f,.647f,.277f),.15f,.15f,20);
                        b.Post(Bark,V(j*.251f,.647f,.276f),V(j*.251f,.647f,.289f),.127f,.126f,20);
                        b.Oval(Porcelain,V(j*.251f,.647f,.29f),V(.046f,.046f,.024f));
                    }
                    b.Box(0x1fcce76,V(0,.737f,.267f),V(.156f,.063f,.031f));
                    break;
                case Item.Toilet:
                    b.Box(Porcelain,V(0,.603f,-.287f),V(.554f,.858f,.226f),.066f);
                    b.Post(Porcelain,V(0,0,.048f),V(0,.418f,.048f),.179f,.344f,20);
                    b.Oval(Pine,V(0,.43f,.052f),V(.356f,.048f,.35f));
                    b.Oval(Porcelain,V(0,.466f,.047f),V(.253f,.021f,.235f));
                    b.Box(Brass,V(.174f,.917f,-.172f),V(.122f,.052f,.052f));
                    break;
                case Item.Mug:
                    b.Post(Porcelain,V(0,0,0),V(0,.024f,0),.22f,.231f);
                    b.Post(Ocean,V(0,.022f,0),V(0,.22f,0),.108f,.136f);
                    b.Oval(Bark,V(0,.22f,0),V(.116f,.012f,.116f));
                    b.Oval(Ocean,V(.126f,.123f,0),V(.085f,.075f,.024f));
                    break;
                case Item.AppleCrate:
                    for(int j=0;j<3;j++)
                        for(int i=-1;i<=1;i+=2) {
                            b.Box(Oak,V(0,.081f+j*.146f,i*.341f),V(.866f,.132f,.057f));
                            b.Box(Honey,V(i*.403f,.081f+j*.146f,0),V(.059f,.132f,.693f));
                        }
                    for(int i=0;i<12;i++)
                        b.Oval(i%4==0?Lime:Rose,V((i%4-1.5f)*.19f,.42f+i%3*.027f,(i/4-1)*.201f),V(.104f,.117f,.105f),sides:10);
                    break;
                case Item.Passage:
                case Item.Casement:
                    DrawOpening(b,item==Item.Casement,false);
                    break;
                case Item.Board:
                    b.Box(Oak,V(0,.032f,0),V(.525f,.064f,.384f));
                    b.Oval(Porcelain,V(0,.112f,0),V(.145f,.089f,.131f));
                    break;
                case Item.Breakfast:
                    b.Post(Porcelain,V(0,0,0),V(0,.034f,0),.241f,.25f);
                    for(int i=0;i<3;i++) b.Post(Honey,V(0,.038f+i*.047f,0),V(0,.08f+i*.047f,0),.178f,.177f);
                    b.Oval(Rose,V(0,.201f,0),V(.047f,.05f,.046f));
                    break;
                case Item.Puddle:
                    b.Oval(0x6da2ad,V(0,.011f,0),V(.413f,.014f,.257f));
                    break;
            }
        }
    }
}

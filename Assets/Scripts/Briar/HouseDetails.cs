using Model.Property;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    public sealed class HouseDetails : MonoBehaviour {
        private const int Wood=0x774139, Oak=0xbc7047, Pine=0x295a62, Leaf=0x41996c,
            Green=0x63b39f, Gold=0xf5b54f, Porcelain=0xffefcf, Blue=0x418fa2, Pink=0xdc6573;
        private readonly Transform[] moving=new Transform[3];
        private readonly Transform[] fins=new Transform[3];
        private readonly Transform[] spray=new Transform[12];
        private PropertyObject site;
        private Item kind;
        private float clock;
        internal static void Draw(Carve b,Item item) {
            switch(item) {
                case Item.CanopyBed:
                    b.Box(Wood,V(0,.334f,0),V(.94f,.217f,1.96f));
                    b.Box(0x973b57,V(0,.764f,-.932f),V(.953f,1.026f,.082f));
                    b.Box(0xf39f8e,V(0,.854f,-.867f),V(.836f,.697f,.096f),.047f);
                    for(int i=-2;i<=2;i++) for(int j=0;j<3;j++)
                        b.Oval(Gold,V(i*.144f,.784f+j*.14f,-.815f),V(.026f,.027f,.016f),sides:8);
                    b.Box(Porcelain,V(0,.504f,0),V(.966f,.209f,1.818f),.102f);
                    b.Box(Pink,V(0,.633f,.254f),V(.953f,.169f,1.381f),.079f);
                    for(int j=-1;j<5;j++) for(int i=-1;i<=1;i++)
                        b.Box((i+j)%2==0?0xfead87:0xea7888,V(.263f*i,.722f,.065f+.19f*j),V(.118f,.015f,.118f),.006f,yaw:45);
                    b.Box(Porcelain,V(0,.692f,-.62f),V(.81f,.177f,.376f),.086f);
                    for(int s=-1;s<=1;s+=2) {
                        b.Post(Wood,V(.419f*s,0,-.896f),V(.419f*s,1.837f,-.896f),.066f,.047f);
                        b.Post(Wood,V(.419f*s,0,.876f),V(.419f*s,.986f,.876f),.069f,.043f);
                        b.Oval(Gold,V(.419f*s,1.871f,-.896f),V(.074f,.082f,.074f));
                        b.Oval(Gold,V(.419f*s,1.012f,.876f),V(.074f,.082f,.074f));
                        for(int j=0;j<3;j++) b.Sweep(j==1?0xf3797a:0xb23952,V(.174f*s,1.924f,-.83f+j*.098f),
                            V(.533f*s,1.798f,-.839f+j*.101f),V(.466f*s,1.054f,-.824f+j*.117f),V(.438f*s,.609f,-.71f+j*.088f),
                            Vector3.forward,.111f,.058f);
                        b.Post(Gold,V(s*.405f,1.822f,-.891f),V(0,2.104f,-.891f),.032f,.037f);
                    }
                    b.Box(Wood,V(0,.647f,.888f),V(.912f,.14f,.104f));
                    b.Box(0xb73954,V(0,1.858f,-.729f),V(.986f,.125f,.518f),.052f);
                    b.Oval(0xf39585,V(0,1.886f,-.761f),V(.469f,.202f,.203f));
                    b.Oval(Gold,V(0,2.12f,-.781f),V(.075f,.079f,.102f));
                    break;
                case Item.Shower:
                    b.Box(Pine,V(0,.046f,0),V(.982f,.108f,.961f));
                    b.Box(Porcelain,V(0,.114f,0),V(.948f,.053f,.921f));
                    b.Box(Pine,V(0,1.11f,-.443f),V(.941f,2.202f,.099f));
                    for(int x=-2;x<=2;x++) for(int j=0;j<11;j++)
                        b.Box(j==7?Gold:(j+x)%2==0?0x70b6c4:0x9bdacb,V(x*.18f,.222f+j*.184f,-.386f),V(.17f,.174f,.027f),.012f);
                    b.Post(Gold,V(0,.656f,-.31f),V(0,2.054f,-.31f),.028f,.033f);
                    b.Post(Gold,V(0,2.054f,-.31f),V(0,2.054f,.072f),.034f,.037f);
                    b.Post(Gold,V(0,1.936f,.068f),V(0,2.059f,.068f),.237f,.093f,20);
                    b.Post(Wood,V(0,1.917f,.068f),V(0,1.947f,.068f),.211f,.211f,20);
                    for(int s=-1;s<=1;s+=2) {
                        b.Post(0xc08950,V(0,.733f,-.31f),V(s*.216f,.733f,-.31f),.034f,.034f);
                        b.Oval(s==1?Pink:Blue,V(.215f*s,.739f,-.295f),V(.055f,.061f,.081f));
                    }
                    for(int i=-2;i<=2;i++) b.Box(Oak,V(i*.165f,.148f,.032f),V(.139f,.033f,.644f));
                    break;
                case Item.Basin:
                    b.Box(Pine,V(0,.345f,-.043f),V(.842f,.67f,.741f));
                    for(int s=-1;s<=1;s+=2) {
                        b.Box(Green,V(.194f*s,.36f,.333f),V(.37f,.54f,.044f));
                        b.Oval(Gold,V(s*.082f,.497f,.37f),V(.032f,.034f,.031f));
                    }
                    b.Box(Porcelain,V(0,.715f,-.02f),V(.936f,.091f,.797f));
                    b.Post(Porcelain,V(0,.758f,.066f),V(0,.939f,.066f),.201f,.304f,24);
                    b.Oval(0x77c9d2,V(0,.932f,.066f),V(.268f,.021f,.257f));
                    b.Post(Gold,V(0,.762f,-.241f),V(0,1.131f,-.241f),.029f,.026f);
                    b.Post(Gold,V(0,1.133f,-.241f),V(0,1.133f,-.049f),.029f,.026f);
                    b.Oval(Gold,V(0,1.511f,-.359f),V(.408f,.486f,.066f),sides:24);
                    b.Oval(0xb9e8e1,V(0,1.511f,-.319f),V(.364f,.45f,.052f),sides:24);
                    for(int i=0;i<2;i++) b.Box(0xf2fcf0,V(-.148f+i*.096f,1.559f,-.271f),V(.047f,.381f-i*.082f,.009f),roll:-26);
                    b.Post(Blue,V(.332f,.762f,-.209f),V(.332f,.964f,-.209f),.066f,.082f);
                    for(int i=0;i<2;i++) b.Post(i==0?Pink:Porcelain,V(.315f,.872f,-.213f),V(.266f+i*.117f,1.147f,-.204f),.014f,.02f);
                    break;
                case Item.Wardrobe:
                    b.Box(Wood,V(0,.985f,0),V(.934f,1.875f,.694f));
                    b.Box(Oak,V(0,1.914f,0),V(.984f,.136f,.804f));
                    b.Box(Gold,V(0,1.84f,0),V(.956f,.049f,.718f));
                    b.Box(Oak,V(0,.13f,0),V(.958f,.214f,.772f));
                    for(int s=-1;s<=1;s+=2) {
                        b.Box(Pine,V(.22f*s,1.009f,.359f),V(.411f,1.523f,.065f));
                        b.Box(Green,V(.22f*s,1.012f,.391f),V(.317f,1.423f,.03f));
                        b.Oval(Gold,V(.09f*s,.929f,.424f),V(.046f,.046f,.037f));
                        b.Post(Pine,V(.22f*s,.64f,.423f),V(.22f*s,1.265f,.423f),.009f,.013f);
                        for(int k=0;k<4;k++) b.Oval(Pine,V(.22f*s+((k%2==0)?-.046f:.046f),.713f+k*.146f,.422f),V(.037f,.077f,.011f),roll:k%2==0?41:-41,sides:10);
                        for(int k=0;k<6;k++) b.Oval(Porcelain,V(.22f*s,1.36f,.43f)+Quaternion.Euler(0,0,k*60)*V(0,.078f,0),V(.035f,.055f,.014f),roll:k*60,sides:10);
                        b.Oval(Gold,V(.22f*s,1.36f,.453f),V(.047f,.041f,.018f));
                    }
                    break;
                case Item.NightLight:
                    Chest(b);
                    b.Post(Gold,V(0,.733f,0),V(0,.83f,0),.21f,.164f);
                    Vector3 Arc(float a) => V(.266f*Mathf.Cos(a),1.118f+.266f*Mathf.Sin(a),0);
                    for(int k=0;k<24;k++) {
                        float a=1.061f+k*.173f;
                        b.Post(0x1ffda6d,Arc(a),Arc(a+.175f),.017f+.077f*Mathf.Sin(k*.13f),.017f+.077f*Mathf.Sin((k+1)*.13f),10);
                    }
                    for(int i=0;i<5;i++) {
                        var q=Quaternion.Euler(0,0,i*72);
                        b.Post(0x1fff2ba,V(.079f,1.166f,0),V(.079f,1.166f,0)+q*V(0,.107f,0),.046f,.008f,6);
                    }
                    break;
                case Item.Aquarium:
                    Chest(b);
                    b.Box(0x194765,V(0,1.058f,-.281f),V(.889f,.713f,.046f));
                    b.Box(0x7ad8df,V(0,1.359f,0),V(.87f,.028f,.54f));
                    b.Box(Pine,V(0,1.42f,0),V(.921f,.094f,.64f));
                    b.Box(Gold,V(0,1.376f,0),V(.913f,.037f,.617f));
                    for(int i=-1;i<=1;i+=2) {
                        b.Box(Pine,V(.422f*i,1.071f,.282f),V(.033f,.633f,.032f));
                        for(int j=-2;j<=2;j++)
                            b.Oval(j%2==0?Leaf:Green,V(.303f*i,.873f,-.099f+j*.073f),V(.031f,.149f+j*.022f,.038f),roll:13*j,sides:9);
                    }
                    for(int k=0;k<24;k++) b.Oval(k%2==0?0xe9b683:0xb67268,V(-.36f+.096f*(k%8),.757f,-.167f+.165f*(k/8)),V(.067f,.058f,.093f),sides:8);
                    break;
            }
        }
        private static void Chest(Carve b) {
            b.Box(Wood,V(0,.367f,0),V(.838f,.692f,.543f));
            b.Box(Oak,V(0,.705f,0),V(.931f,.092f,.645f));
            for(int j=0;j<2;j++) {
                b.Box(Pine,V(0,.211f+.294f*j,.275f),V(.764f,.253f,.049f));
                b.Oval(Gold,V(0,.226f+.294f*j,.321f),V(.066f,.04f,.035f));
            }
        }
        internal void Prepare(Item item) {
            kind=item;
            if(item==Item.Aquarium) {
                for(int i=0;i<3;i++) {
                    moving[i]=Part(transform,"Minnow "+i,V(0,1+i*.11f,0),b=>{
                        b.Oval(i==0?0xf58826:i==1?0xffdc57:0xf87785,Vector3.zero,V(.038f,.049f,.083f),sides:12);
                        b.Oval(Porcelain,V(0,0,.006f),V(.041f,.052f,.015f),sides:10);
                        for(int s=-1;s<=1;s+=2) b.Oval(0x223049,V(.027f*s,.011f,.051f),V(.011f,.012f,.012f),sides:8);
                    });
                    fins[i]=Part(moving[i],"Fin",V(0,0,-.064f),b=>b.Post(Pink,Vector3.zero,V(0,0,-.052f),.009f,.041f,5));
                }
            }
            for(int i=0;i<spray.Length;i++) {
                spray[i]=Part(transform,item==Item.Aquarium?"Pearl":"Jet",Vector3.zero,b=>
                    b.Oval(0x1a5e5f4,Vector3.zero,V(.009f,item==Item.Aquarium?.012f:.054f,.009f),sides:8));
                spray[i].gameObject.SetActive(false);
            }
        }
        private void LateUpdate() {
            if(!site) site=GetComponentInParent<PropertyObject>();
            if(!site) return;
            clock+=Time.deltaTime;
            bool tank=kind==Item.Aquarium;
            bool tap=kind==Item.Basin;
            bool run=site.users.Count>0;
            if(tank) for(int j=0;j<3;j++) {
                float a=clock*(1.12f+j*.12f)+2.17f*j;
                moving[j].localPosition=V(.269f*Mathf.Sin(a),Mathf.Lerp(.91f+.133f*j,1.28f,run?.75f:0)+.051f*Mathf.Cos(2*a),.151f*Mathf.Cos(a));
                moving[j].localRotation=Quaternion.LookRotation(V(.269f*Mathf.Cos(a),-.051f*Mathf.Sin(2*a),-.151f*Mathf.Sin(a)));
                fins[j].localRotation=Quaternion.Euler(0,Mathf.Sin(a*10)*38,0);
            }
            for(int i=0;i<spray.Length;i++) {
                bool active=tank || (run && (!tap || i<3));
                if(spray[i].gameObject.activeSelf!=active) spray[i].gameObject.SetActive(active);
                if(!active) continue;
                float t=Mathf.Repeat(clock*(tank?.58f:tap?4:1.93f)+i*.383f,1);
                float r=.043f+i*.014f;
                spray[i].localPosition=tank?V(.262f+.026f*Mathf.Cos(i+6*t),.79f+t*.558f,.166f+.01f*i):
                    tap?V(0,1.118f-.155f*t,-.051f):V(r*Mathf.Cos(i*2.39f),1.883f-1.682f*t*t,.068f+r*Mathf.Sin(i*2.39f));
            }
        }
    }
}

using Model.Ponies;
using Model.Property;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // All four feet use distance travelled, so walking remains synchronized at every game speed.
    public sealed class MeadowPony : MonoBehaviour {
        private Pony pony;
        private PonyRace rigRace;
        private int appearance;
        private Transform root, body, head, tail, eyes, blink, words;
        private readonly Transform[] ears = new Transform[2], hooves = new Transform[4];
        private float sleep, soak, chat, expression;
        private OrchardVoice voice;
        private Transform lips;
        private readonly Transform[] inflection=new Transform[4];
        private readonly Transform[] brows=new Transform[2];
        private float hoofClock;
        private Quaternion heading;
        private readonly Transform[] legs = new Transform[4];
        private readonly Transform[] fetlocks = new Transform[4];
        private Vector3 previous;
        private RenderTexture portrait;
        private float clock, stride, moving, crouch;
        private const int Cream=0xffedc9;

        internal static void Fit(Pony owner) {
            var rig = owner.gameObject.AddComponent<MeadowPony>();
            rig.pony = owner;
            var model = owner.model;
            model.GetComponent<Renderer>().enabled = false;
            var quad = model.Find("Quad");
            if (quad) quad.gameObject.SetActive(false);
            model.localPosition = V(.5f,0,.5f);
            model.localScale = Vector3.one;
            owner.HoofSlot.transform.localPosition = V(0,.72f,.921f);
            var collider = model.GetComponent<BoxCollider>();
            collider.center = V(0,.83f,.114f);
            collider.size = V(.75f,1.66f,1.28f);
            owner.Rotation = owner.race == PonyRace.Pegasus ? ObjectRotation.SouthEast : ObjectRotation.SouthWest;

            rig.Build(model,owner.race);
            rig.AddMarker();
            rig.voice=owner.gameObject.AddComponent<OrchardVoice>();
            rig.voice.Init(owner);
        }

        internal static MeadowPony Display(Transform parent, PonyRace race, Vector3 position, float angle) {
            var model = new GameObject(race.ToString()).transform;
            model.SetParent(parent,false);
            model.localPosition = position;
            model.localRotation = Quaternion.Euler(0,angle,0);
            var rig=model.gameObject.AddComponent<MeadowPony>();
            rig.Build(model,race);
            return rig;
        }

        private bool keeper;
        private int headwear;
        internal static MeadowPony Keeper(Transform parent,int n,Vector3 position) {
            var model=new GameObject(Market.Hosts[n]).transform;
            model.SetParent(parent,false);
            model.localPosition=position;
            model.localRotation=Quaternion.Euler(0,n==0?-12:n==1?13:-16,0);
            var rig=model.gameObject.AddComponent<MeadowPony>();
            rig.keeper=true;
            rig.Build(model,n==1?PonyRace.Pegasus:n==2?PonyRace.Unicorn:PonyRace.EarthPony);
            rig.Apply(n==0?3:n==1?2:4,n==0?2:n==1?1:4);
            rig.clock+=n*1.07f;
            rig.voice=model.gameObject.AddComponent<OrchardVoice>();
            rig.voice.InitHost(n);
            return rig;
        }
        internal void Reply() { if(keeper && voice) voice.Counter(true); }

        // Angular distance along the cheek, in head space. Each layer has the
        // same curvature and a small separation to avoid flicker at side angles.
        private static Vector3 Cheek(int side,float across,float height,float lift) {
            float angle=side*(.714f+across/.36f);
            float ring=Mathf.Sqrt(Mathf.Max(0,1-height*height/(.34f*.34f)));
            return V((.36f+lift)*Mathf.Sin(angle)*ring,height,(.346f+lift)*Mathf.Cos(angle)*ring);
        }

        private static void DrawEye(Carve b,int side,bool sunny,bool magic,int look=0) {
            const int ink=0x1181328;
            const int paper=0x1fffefe;
            int edge=sunny?0x1115d68:magic?0x150296d:0x1284479;
            int mid=sunny?0x11ac7b2:magic?0x1b862ca:0x146a9de;
            int baseTint=sunny?0x18cf0be:magic?0x1f6b6ff:0x19eeafe;
            var iris=OriginalPonies.Iris(look);
            if(iris!=null) {edge=iris[0];mid=iris[1];baseTint=iris[2];}
            void Oval(int tint,float x,float y,float w,float h,float lift) {
                b.Patch(tint,(u,v)=>Cheek(side,x+u*w*side+v*.013f,y+v*h,lift));
            }
            Oval(ink,0,.026f,.137f,.16f,.006f);
            Oval(paper,-.001f,.019f,.129f,.147f,.0095f);
            Oval(edge,-.031f,.022f,.091f,.138f,.013f);
            Oval(mid,-.031f,.009f,.082f,.122f,.016f);
            Oval(baseTint,-.031f,-.031f,.073f,.079f,.019f);
            Oval(0x10f1020,-.038f,.04f,.065f,.107f,.022f);
            Oval(paper,-.065f,.092f,.032f,.037f,.025f);
            Oval(paper,-.011f,.027f,.016f,.018f,.026f);
            for(int i=0;i<2;i++) {
                float x=.092f+i*.022f, y=.133f-i*.035f;
                b.Sweep(ink,Cheek(side,x,y,.01f),Cheek(side,x+.054f,y+.014f,.012f),
                    Cheek(side,x+.066f,y+.027f,.018f),Cheek(side,x+.081f,y+.063f-i*.011f,.021f),
                    Vector3.up,.013f,.009f,10,8);
            }
        }

        private void Build(Transform model, PonyRace race,int look=0) {
            rigRace=race;
            appearance=OriginalPonies.Compatible(look,race)?look:0;
            bool sunny = race == PonyRace.Pegasus;
            string id = sunny ? "Sorrel" : "Dapple";
            if (race == PonyRace.Unicorn) id = "Frost";
            if(appearance!=0) id+=" "+OriginalPonies.Names[appearance];
            warm=sunny;
            var tags=Outfits.Tags;
            int coat=tags[0],shade=tags[1],hair=tags[2],lockColor=tags[3];
            int sheen=tags[4],scarf=tags[5];
            root = new GameObject("Pose").transform;
            root.SetParent(model,false);
            body = Part(root,id+" barrel",Vector3.zero,b => {
                b.Profile(coat,new Vector4(.682f,-.591f,0,0),
                    new Vector4(.703f,-.535f,.179f,.19f),new Vector4(.691f,-.36f,.295f,.282f),
                    new Vector4(.694f,-.197f,.279f,.26f),new Vector4(.672f,.041f,.249f,.247f),
                    new Vector4(.714f,.24f,.253f,.292f),new Vector4(.729f,.39f,.189f,.222f),
                    new Vector4(.773f,.465f,0,0));
                b.Post(coat,V(0,.691f,.228f),V(0,1.237f,.401f),.227f,.165f,20);
                if(appearance==0) {
                b.Oval(hair,V(0,1.01f,.071f),V(.149f,.328f,.143f),26);
                b.Oval(lockColor,V(.044f,.95f,.054f),V(.135f,.265f,.14f),34);
                b.Oval(scarf,V(0,.958f,.32f),V(.228f,.063f,.229f),24);
                b.Oval(0xf4b642,V(0,.856f,.559f),V(.065f,.069f,.034f));
                for(int s=-1;s<=1;s+=2) {
                    b.Sweep(scarf,V(0,.88f,.525f),V(.08f*s,.835f,.597f),
                        V(.103f*s,.701f,.566f),V(.131f*s,.66f,.472f),Vector3.right,.049f,.016f);
                    for(int i=0;i<3;i++) {
                        float z=i*.075f;
                        b.Sweep(i==1?lockColor:hair,V(.029f*s,1.278f,.22f-z),V(.251f*s,1.087f,.22f-z),
                            V(.194f*s,.948f,.038f-z),V(.133f*s,.879f,-.046f-z),Vector3.forward,.084f,.041f);
                    }
                }
                b.Oval(0xffeda2,V(-.014f,.878f,.589f),V(.019f,.019f,.009f),sides:8);
                } else OriginalPonies.NeckMane(b,appearance);
                for (int sign=-1;sign<=1;sign+=2) {
                    if (sunny) {
                        for (int j=0;j<3;j++) {
                            var axis=V(sign*(.324f+j*.008f),.71f+j*.065f,
                                appearance==0?-.035f-.052f*j:.13f-.035f*j);
                            b.Oval(coat,axis,V(.056f,.062f,appearance==0?.174f+.039f*j:.134f+.022f*j),9+j*3,sign*4,0,20);
                        }
                        b.Oval(coat,V(sign*.354f,.786f,.116f),V(.068f,.107f,.14f),12,sign*10,0,18);
                    } else if(appearance==0) {
                        // A painted four-leaf sprig curves around the rump.
                        Vector3 Flank(float dy,float dz,float lift) {
                            float y=.762f+dy, z=-.299f+dz;
                            float dx=z<-.36f?.66f*(z+.36f):-.1f*(z+.36f);
                            float r=.295f+dx;
                            float t=(y-.692f)/(.282f+dx);
                            return V(sign*(r*Mathf.Sqrt(1-t*t)+lift),y,z);
                        }
                        for(int j=0;j<4;j++) {
                            float angle=j*Mathf.PI*.5f+.31f;
                            float a=Mathf.Cos(angle),q=Mathf.Sin(angle);
                            b.Patch(j%2==0?0x125897c:0x14eb592,(u,v)=>{
                                float r=.047f+.052f*u*sign;
                                float w=.039f*v;
                                return Flank(r*a-w*q,r*q+w*a,.006f);
                            },18,4);
                        }
                        b.Patch(0x1fbc474,(u,v)=>Flank(u*.023f*sign,v*.023f,.011f),16,2);
                    }
                    if(appearance!=0) OriginalPonies.Mark(b,appearance,sign);
                }
            });
            head = Part(body,id+" head",V(0,1.244f,.42f),b => {
                b.Oval(coat,Vector3.zero,V(.36f,.34f,.346f),sides:32);
                // The bridge ends under the eyes. Broad cheeks carry into a
                // short rounded muzzle with a shallow chin and a lifted smile.
                b.Profile(coat,
                    new Vector4(-.139f,.145f,0,0),new Vector4(-.144f,.202f,.217f,.139f),
                    new Vector4(-.153f,.252f,.208f,.133f),new Vector4(-.165f,.309f,.190f,.121f),
                    new Vector4(-.17f,.362f,.177f,.109f),new Vector4(-.17f,.40f,.156f,.094f),
                    new Vector4(-.17f,.428f,.121f,.074f),new Vector4(-.17f,.444f,.077f,.053f),
                    new Vector4(-.17f,.452f,.042f,.032f),new Vector4(-.17f,.456f,0,0));
                for (int s=-1;s<=1;s+=2) {
                    b.Oval(0x1663953,V(s*.111f,-.139f,.429f),V(.018f,.012f,.008f),-13,s*39,s*27,14);
                    Vector3[] curve={
                        V(0,-.214f,.451f),V(.049f*s,-.218f,.444f),V(.088f*s,-.216f,.434f),
                        V(.123f*s,-.209f,.415f),V(.151f*s,-.194f,.393f),V(.168f*s,-.174f,.369f)
                    };
                    for(int j=1;j<curve.Length;j++) b.Post(0x1553048,curve[j-1],curve[j],.0075f,.0075f,8);
                    if(appearance==0) b.Oval(hair,V(s*.298f,.113f,-.129f),V(.078f,.192f,.141f),-20,0,-s*9,20);
                    if(appearance==OriginalPonies.Applejack)
                        for(int j=0;j<3;j++) b.Patch(0x1fff7d1,(u,v)=>Cheek(s,.12f+j*.018f+u*.012f*s,-.094f+(j==1?.024f:0)+v*.008f,.009f),14,2);
                }
                if(appearance==0) {
                b.Oval(hair,V(0,.248f,-.077f),V(.338f,.155f,.328f),-7,0,0,24);
                if(sunny) {
                    b.Sweep(hair,V(.257f,.245f,-.108f),V(.286f,.445f,.184f),V(-.113f,.232f,.421f),
                        V(-.311f,.171f,.118f),Vector3.up,.157f,.098f,20,14,lockColor,sheen,3);
                    b.Sweep(hair,V(.087f,.308f,.062f),V(.307f,.34f,.134f),V(.352f,.213f,.111f),
                        V(.377f,.041f,-.013f),Vector3.up,.086f,.068f,16);
                } else {
                    b.Sweep(hair,V(-.293f,.129f,-.054f),V(-.225f,.551f,.091f),
                        V(.232f,.37f,.331f),V(.372f,.077f,.068f),Vector3.up,.198f,.171f,21,14,lockColor,sheen,-6);
                    b.Sweep(hair,V(-.207f,.259f,.152f),V(-.12f,.384f,.34f),
                        V(.102f,.168f,.351f),V(.141f,.205f,.26f),Vector3.up,.107f,.101f,17);
                }
                } else OriginalPonies.HeadMane(b,appearance);
                if (race==PonyRace.Unicorn) {
                    b.Post(coat,V(0,.239f,.219f),V(0,.563f,.345f),.085f,.024f,16);
                    b.Oval(coat,V(0,.563f,.345f),V(.024f,.024f,.024f));
                    for(int i=1;i<=3;i++) {
                        float r=.092f-.015f*i;
                        b.Oval(shade,V(0,.241f+.076f*i,.219f+.029f*i),V(r,.01f,r),20,0,14);
                    }
                }
            });
            head.localScale=V(1.02f,1.02f,1);
            eyes=Part(head,id+" eyes",Vector3.zero,b=>{
                for(int s=-1;s<=1;s+=2) DrawEye(b,s,sunny,race==PonyRace.Unicorn,appearance);
            });
            lips=Part(head,id+" speaking",V(0,-.217f,.449f),b=>{
                b.Oval(0x1482130,Vector3.zero,V(.094f,.052f,.019f),pitch:-21,sides:20);
                b.Oval(0x1e27176,V(0,-.021f,.017f),V(.061f,.019f,.009f),pitch:-21,sides:16);
            });
            lips.localScale=V(1,.025f,1);
            for(int i=0;i<2;i++) {
                int s=i==0?-1:1;
                brows[i]=Part(head,id+" brow "+s,V(s*.198f,.197f,.205f),b=>{
                    b.Sweep(0x149314b,V(-.067f,0,0),V(-.024f,.028f,.018f),V(.037f,.023f,.019f),
                        V(.067f,0,0),Vector3.up,.011f,.008f,10,7);
                });
                brows[i].localRotation=Quaternion.Euler(0,s*43,0);
            }
            blink=Part(head,id+" resting",Vector3.zero,b=>{
                for(int sign=-1;sign<=1;sign+=2) {
                    Vector3 Lash(int j)=>Cheek(sign,j*.029f,-.011f+.0024f*j*j,.011f);
                    for(int j=-4;j<4;j++) b.Post(0x1181328,Lash(j),Lash(j+1),.012f,.012f,8);
                    b.Post(0x1181328,Lash(3),Cheek(sign,.15f,.009f,.019f),.012f,.005f,8);
                }
            });
            blink.gameObject.SetActive(false);
            for(int i=0;i<2;i++) {
                int s=i==0?-1:1;
                ears[i]=Part(head,id+" ear "+s,V(s*.227f,.226f,-.116f),b=>{
                    b.Oval(coat,V(s*.054f,.137f,-.039f),V(.107f,.19f,.074f),-16,s*14,-s*24,24,.29f);
                    b.Oval(shade,V(s*.07f,.153f,.013f),V(.062f,.125f,.032f),-16,s*14,-s*24,20,.24f);
                });
            }
            tail = Part(body,id+" tail",V(0,.787f,-.476f),b => {
                if(appearance!=0) {OriginalPonies.Tail(b,appearance);return;}
                b.Sweep(hair,V(0,.016f,.105f),V(0,.316f,-.697f),V(.03f,-.73f,-.343f),
                    V(.091f,-.574f,-.785f),Vector3.right,.205f,.193f,21,16);
                for(int s=-1;s<=1;s+=2) {
                    b.Sweep(lockColor,V(.026f*s,.049f,.035f),V(.294f*s,.286f,-.718f),
                        V(.219f*s,-.638f,-.333f),V(.102f*s,-.559f,-.728f),Vector3.up,.064f,.066f,21);
                    b.Sweep(hair,V(.035f*s,0,.065f),V(.14f*s,.116f,-.546f),
                        V(.169f*s,-.871f,-.273f),V(.075f*s,-.467f,-.622f),Vector3.right,.106f,.129f,18,12);
                }
                b.Sweep(sheen,V(0,.082f,-.086f),V(.042f,.212f,-.888f),V(.054f,-.499f,-.553f),
                    V(.085f,-.562f,-.771f),Vector3.right,.049f,.029f,21);
            });
            for (int i=0;i<4;i++) {
                bool rear = i>=2;
                float z = rear ? -.31f : .226f;
                legs[i] = Part(root,id+(rear?" haunch":" shoulder"),V(i%2==0?-.158f:.158f,.64f,z),b => {
                    b.Oval(coat,V(0,-.071f,0),V(rear?.133f:.115f,.245f,rear?.178f:.116f),rear?-9:0,sides:20);
                    b.Post(coat,V(0,-.32f,0),V(0,-.101f,0),.081f,.106f,18);
                });
                fetlocks[i] = Part(legs[i],id+" sock",V(0,-.298f,0),b => {
                    b.Oval(coat,Vector3.zero,V(.081f,.079f,.081f),sides:16);
                    b.Post(coat,V(0,-.226f,0),V(0,.014f,0),.103f,.081f,18);
                });
                hooves[i]=Part(fetlocks[i],id+" hoof",V(0,-.217f,0),b=>{
                    b.Upright(coat,new Vector4(-.125f,.014f,0,0),
                        new Vector4(-.125f,.014f,.111f,.13f),new Vector4(-.111f,.014f,.119f,.138f),
                        new Vector4(-.079f,.012f,.117f,.131f),new Vector4(-.022f,.004f,.107f,.111f),
                        new Vector4(.012f,0,.101f,.101f),new Vector4(.055f,0,.079f,.079f),
                        new Vector4(.081f,0,0,0));
                });
            }
            root.localScale=V(.94f,1.08f,1.04f);
            clock = sunny ? 0 : 1.7f;
        }

        private Outfits.DyeMesh[] pieces;
        private bool warm;
        private readonly Transform[] hats=new Transform[Outfits.Hats.Length];
        private bool dirtyPortrait;
        internal void Dress() => Apply(pony.life.Palette,pony.life.Accessory,pony.life.Paint,pony.life.Appearance);
        internal void Apply(int palette,int kind,CoatPaint paint=default,int appearance=0) {
            int next=OriginalPonies.Compatible(appearance,rigRace)?appearance:0;
            if(this.appearance!=next) {
                var model=root.parent;
                root.gameObject.SetActive(false);
                if(pieces!=null) foreach(var piece in pieces) piece.Release();
                pieces=null;
                Destroy(root.gameObject);
                System.Array.Clear(hats,0,hats.Length);
                Build(model,rigRace,next);
            }
            headwear=kind;
            if(pieces==null)
                pieces=System.Array.ConvertAll(root.GetComponentsInChildren<MeshFilter>(true),p=>new Outfits.DyeMesh(p));
            var dye=Outfits.Dyes(palette,warm,paint,this.appearance);
            foreach(var piece in pieces) piece.Paint(dye);
            for(int i=1;i<hats.Length;i++) {
                if(i==kind && !hats[i]) hats[i]=Part(head,"Wear "+Outfits.Hats[i],Vector3.zero,b=>Outfits.Draw(b,kind));
                if(hats[i]) hats[i].gameObject.SetActive(i==kind);
            }
            dirtyPortrait=true;
        }

        private void AddMarker() {
            var marker = pony.indicator;
            marker.GetComponent<Renderer>().enabled = false;
            if (marker.TryGetComponent<Collider>(out var c)) c.enabled = false;
            marker.transform.localScale = Vector3.one;
            var flag = Part(marker.transform,"Selection plumbob",Vector3.zero,b => {
                b.Post(0x28b92f,Vector3.zero,V(0,.248f,0),.104f,0,4);
                b.Post(0x169426,Vector3.zero,V(0,-.248f,0),.104f,0,4);
            });
            flag.rotation = Quaternion.Euler(0,45,0);
        }

        private void Start() {
            previous=transform.position;
            heading=root.parent.rotation;
            if(!pony) return;
            words=Part(transform,"Conversation",Vector3.zero,b=>{
                b.Oval(0x1fff9dc,Vector3.zero,V(.295f,.174f,.067f),sides:20);
                b.Post(0x1fff9dc,V(-.12f,-.201f,0),V(-.059f,-.10f,0),.009f,.084f);
            });
            inflection[0]=Part(words,"Ellipsis",Vector3.zero,b=>{
                for(int i=-1;i<=1;i++) b.Oval(0x1a45140,V(i*.103f,0,-.066f),V(.032f,.033f,.021f),sides:8);
            });
            inflection[1]=Part(words,"Affection",V(0,.01f,-.076f),b=>{
                for(int i=-1;i<=1;i+=2)
                    b.Oval(0x1e95157,V(.039f*i,0,0),V(.059f,.104f,.019f),roll:-i*42);
            });
            inflection[2]=Part(words,"Surprise",V(0,0,-.076f),b=>{
                b.Post(0x1b24733,V(0,-.018f,0),V(0,.098f,0),.017f,.039f);
                b.Oval(0x1b24733,V(0,-.072f,0),V(.031f,.031f,.022f),sides:10);
            });
            inflection[3]=Part(words,"Delight",V(0,0,-.075f),b=>{
                for(int s=-1;s<=1;s+=2) {
                    var p=V(.055f*s,.049f,0);
                    b.Post(0x128746e,p+V(-.027f,-.024f,0),p,.012f,.014f,7);
                    b.Post(0x128746e,p,p+V(.027f,-.024f,0),.014f,.012f,7);
                }
                b.Sweep(0x128746e,V(-.084f,-.014f,0),V(-.04f,-.106f,0),V(.04f,-.106f,0),V(.084f,-.014f,0),
                    Vector3.up,.023f,.015f,12,8);
            });
            foreach(var icon in inflection)
                icon.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            words.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            words.gameObject.SetActive(false);
        }

        internal RenderTexture Portrait() {
            if (!dirtyPortrait && portrait && portrait.IsCreated()) return portrait;
            dirtyPortrait=false;
            if (!portrait) portrait = new RenderTexture(288,288,24) { name="Household portrait",antiAliasing=2,filterMode=FilterMode.Bilinear };
            var bust = Instantiate(head, V(-32,0,-32), Quaternion.Euler(0,151,0));
            bust.GetChild(0).localScale = Vector3.one;
            bust.GetChild(0).gameObject.SetActive(true);
            var eyeLids=bust.Find(blink.name);
            if(eyeLids) eyeLids.gameObject.SetActive(false);
            int layer = LayerMask.NameToLayer("Preview");
            foreach (Transform piece in bust.GetComponentsInChildren<Transform>()) piece.gameObject.layer = layer;
            var lens = new GameObject("Portrait camera").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=1<<layer;
            lens.orthographic=true;
            bool tall=headwear==2 || headwear==3 || headwear==5 || appearance==OriginalPonies.Applejack;
            bool wide=appearance==OriginalPonies.Rarity || appearance==OriginalPonies.Pinkie;
            lens.orthographicSize=Mathf.Max(tall?.633f:appearance==0?.527f:.57f,wide?.64f:0);
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(0,0,0,0);
            lens.transform.rotation=Quaternion.Euler(8,0,0);
            lens.transform.position=bust.position+Vector3.up*(tall?.149f:.095f)-lens.transform.forward*3;
            if(appearance==OriginalPonies.Pinkie) {
                bool found=false;var bounds=new Bounds();
                foreach(var renderer in bust.GetComponentsInChildren<Renderer>()) {
                    if(!renderer.enabled) continue;
                    if(!found) {bounds=renderer.bounds;found=true;} else bounds.Encapsulate(renderer.bounds);
                }
                if(found) lens.transform.position+=Vector3.right*(bounds.center.x-bust.position.x);
            }
            lens.farClipPlane=5;
            lens.targetTexture=portrait;
            // Portrait colours remain legible at night. Only the preview camera uses neutral light.
            var air=Shader.GetGlobalVector("_OrchardAir");
            try {
                Shader.SetGlobalVector("_OrchardAir",Vector4.zero);
                lens.Render();
            } finally { Shader.SetGlobalVector("_OrchardAir",air); }
            lens.targetTexture=null;
            bust.gameObject.SetActive(false);
            Destroy(bust.gameObject);
            Destroy(lens.gameObject);
            return portrait;
        }

        private void OnDestroy() {
            if(pieces!=null) foreach(var piece in pieces) piece.Release();
            if (portrait) Destroy(portrait);
        }

        // Plant each diagonal pair for half a stride. The joint solution keeps the flat
        // part of the hoof on the floor while the knee and hock bend in opposite directions.
        private void PoseLeg(int i,float dance,float fold,float rest) {
            float phase=Mathf.Repeat(stride+(i==0 || i==3 ? 0 : .5f),1);
            float swing=Mathf.Max(0,(phase-.5f)*2);
            float z=(phase<.5f ? .241f-phase*.964f : Mathf.SmoothStep(-.241f,.241f,swing))*moving;
            float lift=.136f*Mathf.Sin(Mathf.PI*swing)*moving;
            float hip=.638f-.072f*moving+crouch+.039f*Mathf.Abs(dance);
            const float upper=.298f,lower=.217f;
            float y=hip-crouch-.125f-lift;
            float d=Mathf.Clamp(Mathf.Sqrt(y*y+z*z),.086f,upper+lower);
            float bend=Mathf.Acos(Mathf.Clamp((d*d-upper*upper-lower*lower)/(2*upper*lower),-1f,1f));
            if(i>=2) bend=-bend;
            float forward=Mathf.Atan2(-z,y)-Mathf.Atan2(lower*Mathf.Sin(bend),upper+lower*Mathf.Cos(bend));
            float turn=forward*Mathf.Rad2Deg+18*dance*(i%2==0?1:-1);
            float knee=bend*Mathf.Rad2Deg;
            turn=Mathf.Lerp(turn,i<2?-55:55,fold);
            knee=Mathf.Lerp(knee,i<2?79:-79,fold);
            turn=Mathf.Lerp(turn,i<2?-68:68,rest);
            knee=Mathf.Lerp(knee,i<2?122:-122,rest);
            legs[i].localRotation=Quaternion.Euler(turn,0,0);
            legs[i].localPosition=V(legs[i].localPosition.x,hip,legs[i].localPosition.z);
            fetlocks[i].localRotation=Quaternion.Euler(knee,0,0);
            hooves[i].localRotation=Quaternion.Euler(-(turn+knee)*(1-fold),0,0);
        }

        private Transform blanket, suds, pages,can,spout,brush;
        private void Water(bool active) {
            if(active && !can) {
                can=Part(head,"Copper watering can",V(0,-.239f,.396f),b=>{
                    b.Post(0x488579,V(0,-.24f,.071f),V(0,-.096f,.071f),.116f,.098f);
                    b.Post(0xf0af5c,V(0,-.115f,.071f),V(0,-.091f,.071f),.109f,.106f);
                    b.Sweep(0xd48547,V(0,-.144f,.161f),V(0,.085f,.168f),V(0,.073f,-.062f),V(0,-.122f,-.018f),
                        Vector3.right,.024f,.018f);
                    b.Post(0x478179,V(0,-.207f,.14f),V(0,-.109f,.336f),.043f,.019f);
                    b.Post(0xf9bd68,V(0,-.11f,.334f),V(0,-.093f,.376f),.019f,.051f);
                });
                spout=Part(can,"Water drops",V(0,-.107f,.374f),b=>{
                    for(int i=0;i<8;i++) {
                        float f=i/8f;
                        b.Oval(0x182dbe9,V(.024f*Mathf.Sin(i*2.7f),-.043f*f,.274f*f),V(.012f,.014f,.024f),sides:8);
                    }
                });
            }
            if(!can) return;
            can.gameObject.SetActive(active);
            if(!active) return;
            can.localRotation=Quaternion.Euler(34+8*Mathf.Sin(clock*3f),6*Mathf.Cos(clock*4),0);
            spout.localPosition=V(0,-.106f,.374f+.04f*Mathf.Repeat(clock*6,1));
        }
        private readonly Transform[] implements=new Transform[Academy.Count];
        private readonly Transform[] plates=new Transform[3];
        private void Supper(int meal) {
            for(int i=0;i<plates.Length;i++) {
                if(i==meal && !plates[i]) plates[i]=Part(root,"Picnic "+i,V(0,.847f,1.015f),b=>{
                    b.Post(0xe5f4ed,Vector3.zero,V(0,.035f,0),.145f,.201f,18);
                    if(i==1) {
                        b.Post(0x278887,V(0,.035f,0),V(0,.145f,0),.113f,.171f,18);
                        b.Post(0xff9d42,V(0,.143f,0),V(0,.15f,0),.141f,.144f,18);
                        b.Oval(0xffefbf,V(.038f,.151f,0),V(.059f,.011f,.039f));
                    } else {
                        b.Post(0xe5983e,V(0,.035f,0),V(0,.102f,0),.114f,.174f,16);
                        for(int j=0;j<7;j++) b.Oval(i==0?0xc43963:0xeb5331,V(.095f*Mathf.Sin(j*.9f),.098f,.095f*Mathf.Cos(j*.9f)),
                            V(.046f,.037f,.047f),sides:10);
                    }
                    b.Oval(0x6da042,V(0,i==1?.152f:.116f,0),V(.055f,.018f,.033f),yaw:25);
                });
                if(plates[i] && plates[i].gameObject.activeSelf!=(i==meal)) plates[i].gameObject.SetActive(i==meal);
            }
        }
        private void Train(Lessons.Lesson session,Skill? extra) {
            for(int i=0;i<implements.Length;i++) {
                var subject=session!=null && session.Mode!=Session.Study?(Skill?)session.Subject:extra;
                bool active=subject==(Skill)i && subject!=Skill.Charisma && subject!=Skill.Body;
                if(active && !implements[i]) implements[i]=Part(head,"Practice "+subject,
                    V(0,-.213f,.418f),b=>Studio.DrawTool(b,(Skill)i));
                var tool=implements[i];
                if(!tool) continue;
                if(tool.gameObject.activeSelf!=active) tool.gameObject.SetActive(active);
                if(active) tool.localRotation=Quaternion.Euler(12*Mathf.Cos(clock*4),18*Mathf.Sin(clock*4),0);
            }
        }
        private void Read(bool reading) {
            if(reading && !pages) {
                pages=Part(root,"Open book",V(0,.847f,.928f),b=>{
                    for(int i=-1;i<=1;i+=2) {
                        var center=V(i*.106f,0,0);
                        b.Box(0x65313b,center,V(.219f,.03f,.266f),.01f,roll:i*14);
                        b.Box(Cream,center+Vector3.up*.03f,V(.197f,.032f,.241f),.009f,roll:i*14);
                        for(int j=0;j<4;j++) b.Box(0x724d42,center+V(0,.047f,j*.045f-.067f),
                            V(.137f,.005f,.008f),.002f,roll:i*14);
                    }
                });
            }
            if(!pages) return;
            if(pages.gameObject.activeSelf!=reading) pages.gameObject.SetActive(reading);
            if(reading) pages.localRotation=Quaternion.Euler(-32,0,Mathf.Sin(clock*2)*4);
        }
        private readonly Transform[] bubbles=new Transform[7];

        private void RestDetails(bool asleep,bool bathing) {
            if(asleep && !blanket) {
                blanket=Part(root,"Patchwork cover",Vector3.zero,b=>{
                    for(int i=0;i<8;i++) {
                        float z=-.811f+i*.119f;
                        float crest=.53f-.11f*Mathf.Cos(i*.79f);
                        int main=i==6?0xffdda3:i%2==0?0x449a98:0x328586;
                        for(int j=0;j<12;j++) {
                            float t=Mathf.PI*(j+.5f)/12;
                            float x=.46f*Mathf.Cos(t), y=crest*Mathf.Sin(t);
                            float roll=Mathf.Atan2(-crest*Mathf.Cos(t),.46f*Mathf.Sin(t))*Mathf.Rad2Deg;
                            b.Box(main,V(x,.711f+y,z),V(.183f,.061f,.134f),.021f,roll:roll);
                        }
                    }
                });
            }
            if(blanket) blanket.gameObject.SetActive(asleep);
            if(bathing && !suds) {
                suds=Part(root,"Foam",Vector3.zero,b=>{
                    for(int j=0;j<38;j++) {
                        float a=j*Mathf.PI*2/38;
                        var p=V(.37f*Mathf.Cos(a),.643f+(j%3)*.035f,.319f*Mathf.Sin(a));
                        b.Oval(j%2==0?0xb7e6f4:0xf7fbf4,p,Vector3.one*(.076f+.017f*(j%4)),sides:10);
                    }
                });
                for(int i=0;i<bubbles.Length;i++) bubbles[i]=Part(suds,"Floating soap",Vector3.zero,b=>{
                    b.Oval(0x9bdde3,Vector3.zero,Vector3.one*.054f,sides:10);
                    b.Oval(0x1ffffff,V(.023f,.031f,-.031f),Vector3.one*.012f,sides:8);
                });
            }
            if(suds) suds.gameObject.SetActive(bathing);
            if(bathing) for(int i=0;i<bubbles.Length;i++) {
                float t=Mathf.Repeat(i*.291f+clock*.45f,1);
                bubbles[i].localPosition=V(.42f*Mathf.Cos(i*7.8f+t),.64f+t*.68f,.36f*Mathf.Sin(i*7.8f+t));
                bubbles[i].localScale=Vector3.one*Mathf.Sin(Mathf.PI*t);
            }
            for(int i=0;i<4;i++) {
                bool visible=!bathing && !asleep;
                if(legs[i].gameObject.activeSelf!=visible) legs[i].gameObject.SetActive(visible);
            }
            if(tail.gameObject.activeSelf==bathing) tail.gameObject.SetActive(!bathing);
        }

        internal Vector3 Hoof(int index) => hooves[index].position;

        private void LateUpdate() {
            float dt=pony || keeper ? Time.deltaTime : Time.unscaledDeltaTime;
            clock+=dt;
            float travel=Vector3.Distance(previous,transform.position);
            previous=transform.position;
            bool walking=travel>.0001f && travel<=3.1f*dt && pony && pony.currentAction!=null;
            if(walking) stride=Mathf.Repeat(stride+travel/.964f,1);
            moving=Mathf.MoveTowards(moving,walking?1:0,dt*13);
            var use=pony ? pony.currentAction as Model.Actions.ObjectAction : null;
            bool engaged=use!=null && use.target && !pony.IsWalking && use.target.users.Contains(pony);
            string action=engaged?use.identifier:null;
            bool sleeping=action=="singleBedSleep" || action==AtHome.Nap || action==ClassicActivities.Nap;
            var training=engaged?use as Lessons.Lesson:null;
            var practice=engaged?use as Lessons.Training:null;
            var chess=engaged?use as ChessBoard.Play:null;
            var classic=engaged?use as ClassicActivities.Use:null;
            bool piano=practice!=null && practice.target.Type=="piano";
            bool weights=practice!=null && practice.target.Type=="exercise";
            var visit=pony?pony.currentAction as Market.Visit:null;
            bool work=visit!=null && visit.Minutes>0 && (visit.Kind==Errand.Learn || visit.Kind==Errand.Shift);
            Skill? trade=practice!=null && !practice.Reading && practice.target.Type!="piano"?practice.Subject:
                work?Market.Subjects[visit.Stall]:engaged && use is Kitchen.Cook?Skill.Cooking:(Skill?)null;
            Train(training,trade);
            var eating=pony?pony.currentAction as Kitchen.Eat:null;
            var sharing=pony?pony.friends.speaking:null;
            int meal=sharing!=null && sharing.identifier.StartsWith(Kitchen.ShareId,System.StringComparison.Ordinal)
                ? sharing.identifier[sharing.identifier.Length-1]-'0' : eating?.Recipe??-1;
            Supper(meal);
            Water(action=="briar.garden.water");
            bool reading=action=="briar.read" || action==PonyActivities.Read || training?.Mode==Session.Study || practice?.Reading==true;
            Read(reading);
            bool bathing=action=="bathUse";
            bool sitting=action=="seatSit" || action=="toiletUse" || chess?.Seated==true || classic?.Seated==true || piano || weights;
            sleep=Mathf.MoveTowards(sleep,sleeping?1:0,dt*2);
            soak=Mathf.MoveTowards(soak,bathing?1:0,dt*2);
            float dance=action=="stereoDance" ? Mathf.Sin(clock*9.6f) :
                training?.Subject==Skill.Body || practice?.Subject==Skill.Body && !weights ? Mathf.Sin(clock*5.2f) : 0;
            crouch=Mathf.MoveTowards(crouch,sitting?.19f:sleeping?.31f:0,dt*1.6f);
            float fold=Mathf.Clamp01(crouch*10+soak);
            var talk=pony ? pony.friends.speaking : null;
            float step=Mathf.Repeat(stride*2,1);
            if(voice) voice.Perform(action,walking && step<hoofClock);
            hoofClock=step;
            bool myTurn=voice && voice.Talking;
            float mouth=voice ? voice.Mouth : 0;
            lips.localScale=V(.74f+.3f*mouth,.024f+mouth,1);
            bool tense=talk?.identifier=="briar.argue";
            bool laugh=myTurn && voice.Tone==OrchardVoice.Line.Laugh;
            expression=Mathf.MoveTowards(expression,tense?-1:laugh?1:0,Time.unscaledDeltaTime*7);
            for(int i=0;i<2;i++) {
                float side=i==0?-1:1;
                brows[i].localRotation=Quaternion.Euler(0,side*43,-side*(expression*21+mouth*4));
            }
            chat=Mathf.MoveTowards(chat,myTurn?1:0,dt*6);

            var direction=root.parent.rotation;
            Vector3 offset=Vector3.zero;
            if(pony) RestDetails(sleeping,bathing);
            if(sleeping) {
                var bed=use.target.Model;
                direction=bed.rotation*Quaternion.Euler(0,180,0);
                offset=bed.position+bed.forward*.164f-root.parent.position;
            } else if(bathing || action=="shower") {
                direction=use.target.Model.rotation;
                if(!bathing) offset=Vector3.up*.167f;
            } else if(piano || weights) {
                var station=use.target.Model;
                direction=station.rotation*Quaternion.Euler(0,180,0);
                offset=station.TransformPoint(piano?V(0,.05f,.35f):V(0,.08f,.28f))-root.parent.position;
            }
            heading=Quaternion.RotateTowards(heading,direction,dt*480);
            root.rotation=heading;
            root.position=root.parent.position+offset;
            float nod=(.42f*Mathf.Sin(7.7f*clock)+mouth*.83f)*chat;
            if(action!=null && action.StartsWith("briar.garden.")) nod+=1.74f+1.12f*Mathf.Sin(3.9f*clock);
            if(action=="briar.pause" || action==AtHome.Watch) nod-=.82f+.34f*Mathf.Sin(clock*2);
            if(action==AtHome.Wash || action==AtHome.Feed) nod+=1.38f+.793f*Mathf.Sin(clock*3);
            if(action==AtHome.Brush) nod+=.61f+.23f*Mathf.Cos(clock*11);
            if(action==AtHome.Brush && !brush) brush=Part(head,"Toothbrush",V(0,-.22f,.439f),b=>{
                b.Post(0xe56870,V(-.12f,0,.042f),V(.23f,0,.042f),.019f,.027f);
                b.Box(Cream,V(-.07f,.027f,.036f),V(.103f,.04f,.04f));
                for(int j=0;j<6;j++) b.Oval(0xfafaf2,V(-.091f+j*.018f,.06f,.036f),V(.019f,.016f,.019f),sides:8);
            });
            if(brush) {
                brush.gameObject.SetActive(action==AtHome.Brush);
                brush.localPosition=V(.07f*Mathf.Sin(clock*13),-.22f,.439f);
            }
            if(meal>=0) nod+=1.36f+Mathf.Sin(clock*4.8f);
            if(action==PonyActivities.Apple)nod+=1.15f+.45f*Mathf.Sin(clock*6.5f);
            if((training!=null && !reading) || trade.HasValue) nod+=.61f+.56f*Mathf.Sin(4.2f*clock);
            if(chess!=null)nod+=1.3f+.35f*Mathf.Sin(clock*1.7f);
            float bob=.013f*Mathf.Sin(2.7f*clock)+.039f*moving*Mathf.Abs(Mathf.Cos(stride*Mathf.PI*2));
            body.localPosition=V(.045f*dance,crouch+bob+.067f*Mathf.Abs(dance)-.056f*moving-.04f*soak,.387f*soak);
            body.localRotation=Quaternion.Euler(sleep*5-34*soak,0,dance*9+sleep*5);
            head.localPosition=V(0,1.244f-sleep*.393f+.019f*nod,.42f+.044f*chat);
            head.localRotation=Quaternion.Euler(-2+(reading?26:0)+3*Mathf.Sin(2*clock)+fold*12+18*soak+12*Mathf.Abs(dance)+nod*8-12*Mathf.Max(expression,0),
                8*Mathf.Sin(clock*1.7f)+sleep*27,3*Mathf.Sin(clock)-sleep*15+chat*5);
            tail.localRotation=Quaternion.Euler(-7+6*Mathf.Cos(clock*2.7f),15*Mathf.Sin(clock*2.5f)+69*sleep,0);
            for(int i=0;i<2;i++) {
                float twitch=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*2.5f+i*2)),13);
                ears[i].localRotation=Quaternion.Euler(-12*twitch-24*sleep,19*twitch,(i==0?1:-1)*(twitch*18+sleep*29-32*Mathf.Min(expression,0)));
            }
            float open=Mathf.Clamp01(Mathf.Abs(clock%3.73f-3.5f)*13)*(1-sleep)*(1-.91f*Mathf.Max(0,expression));
            eyes.localScale=V(1,Mathf.Max(.035f,open),1);
            if(blink.gameObject.activeSelf!=(open<.16f)) {
                blink.gameObject.SetActive(open<.16f);
                eyes.gameObject.SetActive(open>=.16f);
            }
            for(int i=0;i<4;i++) PoseLeg(i,dance,fold,sleep);
            if(chess!=null && chess.Reaching>0)legs[0].localRotation*=Quaternion.Euler(-54*chess.Reaching,0,0);
            if(piano || weights || action==ClassicActivities.Computer || action==PonyActivities.Sew)
                for(int i=0;i<2;i++)legs[i].localRotation*=Quaternion.Euler((weights?-22:-11)+(weights?19:7)*Mathf.Sin(clock*(weights?2.8f:8)+i*2),0,0);
            if(!pony) return;
            pony.indicator.transform.localPosition=V(.5f,2.095f+bob+.045f*Mathf.Sin(clock*3),.5f);
            bool show=myTurn && !sleeping;
            if(words.gameObject.activeSelf!=show) words.gameObject.SetActive(show);
            if(show && Camera.main) {
                int symbol=voice.Tone==OrchardVoice.Line.Admire?1:tense?2:
                    voice.Tone==OrchardVoice.Line.Glad || laugh ? 3 : 0;
                for(int i=0;i<inflection.Length;i++) {
                    if(inflection[i].gameObject.activeSelf!=(i==symbol))
                        inflection[i].gameObject.SetActive(i==symbol);
                }
                words.localScale=Vector3.one*(1+.064f*mouth);
                var cam=Camera.main.transform;
                words.rotation=cam.rotation;
                var partner=talk==null ? null : talk.pony==pony ? talk.target : talk.pony;
                float side=partner?Mathf.Sign(Vector3.Dot(root.position-partner.model.position,cam.right)):1;
                words.position=root.position+Vector3.up*(2.13f+.021f*nod)+cam.right*(pony.IsSelected?.59f*side:0);
            }
        }
    }
}

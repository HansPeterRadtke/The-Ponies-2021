using Model.Ponies;
using Model.Property;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    // All four feet use distance travelled, so walking remains synchronized at every game speed.
    public sealed class MeadowPony : MonoBehaviour {
        private Pony pony;
        private Transform body, head, tail, eyes;
        private readonly Transform[] legs = new Transform[4];
        private readonly Transform[] fetlocks = new Transform[4];
        private Vector3 previous;
        private RenderTexture portrait;
        private float clock, stride, moving, crouch;
        private const int Ink=0x302336, Cream=0xffedc9, Boot=0x473043;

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
            collider.center = V(0,.64f,.08f);
            collider.size = V(.64f,1.26f,1.04f);
            owner.Rotation = owner.race == PonyRace.Pegasus ? ObjectRotation.SouthEast : ObjectRotation.SouthWest;

            rig.Build(model,owner.race);
            rig.AddMarker();
        }

        internal static void Display(Transform parent, PonyRace race, Vector3 position, float angle) {
            var model = new GameObject(race.ToString()).transform;
            model.SetParent(parent,false);
            model.localPosition = position;
            model.localRotation = Quaternion.Euler(0,angle,0);
            model.gameObject.AddComponent<MeadowPony>().Build(model,race);
        }

        private void Build(Transform model, PonyRace race) {
            bool sunny = race == PonyRace.Pegasus;
            string id = sunny ? "Sorrel" : "Dapple";
            if (race == PonyRace.Unicorn) id = "Frost";
            int coat = sunny ? 0xe58a4a : 0x7796ac;
            int shade = sunny ? 0xb85135 : 0x475976;
            int hair = sunny ? 0x702e35 : 0x283551;
            int lockColor = sunny ? 0xad4740 : 0x42537a;
            int iris = sunny ? 0x128787 : 0xb36926;
            int scarf = sunny ? 0x0fa69d : 0xef5262;
            body = Part(model,id+" barrel",Vector3.zero,b => {
                b.Oval(coat,V(0,.646f,-.04f),V(.31f,.293f,.508f),sides:22);
                b.Oval(coat,V(0,.68f,-.307f),V(.308f,.302f,.301f),sides:20);
                b.Oval(coat,V(0,.84f,.265f),V(.236f,.415f,.238f),24,sides:20);
                b.Oval(hair,V(0,1.01f,.071f),V(.149f,.328f,.143f),26);
                b.Oval(lockColor,V(.044f,.95f,.054f),V(.135f,.265f,.14f),34);
                b.Oval(scarf,V(0,.958f,.32f),V(.259f,.09f,.259f),24);
                b.Oval(0xf4b642,V(0,.856f,.559f),V(.065f,.069f,.034f));
                b.Oval(0xffeda2,V(-.014f,.878f,.589f),V(.019f,.019f,.009f),sides:8);
                for (int sign=-1;sign<=1;sign+=2) {
                    if (sunny) {
                        for (int j=0;j<3;j++)
                            b.Oval(j==0?0xffe6be:0xf9b872,V(sign*(.286f+j*.018f),.72f+j*.058f,-.06f),
                                V(.063f,.077f,.237f+j*.033f),12+j*4,sign*6,0,12);
                    } else {
                        for (int j=0;j<5;j++)
                            b.Oval(0xc5d5da,V(sign*(.292f-j*.005f),.717f+(j%2)*.07f,-.26f+j*.078f),
                                V(.025f,.033f,.037f),sides:8);
                    }
                }
            });
            head = Part(body,id+" head",V(0,1.224f,.42f),b => {
                b.Oval(coat,Vector3.zero,V(.341f,.345f,.333f),sides:24);
                b.Oval(Cream,V(0,-.074f,.287f),V(.085f,.218f,.067f),16);
                b.Oval(sunny?0xffca94:0xd9dfe0,V(0,-.127f,.258f),V(.236f,.174f,.212f),14,sides:20);
                for (int s=-1;s<=1;s+=2) {
                    b.Oval(coat,V(s*.198f,.304f,-.055f),V(.092f,.194f,.078f),-12,0,-s*19);
                    b.Oval(0xe69780,V(s*.208f,.335f,.008f),V(.05f,.117f,.023f),-12,0,-s*19);
                    b.Oval(Boot,V(s*.116f,-.102f,.432f),V(.024f,.018f,.015f),0,s*21,s*22,10);
                    b.Oval(shade,V(s*.269f,-.095f,.183f),V(.055f,.022f,.018f),0,s*49);
                    for (int j=0;j<3;j++)
                        b.Oval(Cream,V(s*(.261f+j*.014f),-.09f+j*.012f,.211f-j*.017f),V(.007f,.007f,.007f),sides:8);
                    b.Oval(hair,V(s*.297f,.118f,-.077f),V(.058f,.162f,.148f),-20,0,-s*9);
                    b.Post(Boot,V(s*.053f,-.214f,.434f),V(s*.116f,-.193f,.419f),.008f,.009f,8);
                }
                b.Post(Boot,V(-.056f,-.215f,.434f),V(.056f,-.215f,.434f),.008f,.008f);
                b.Oval(hair,V(0,.24f,-.037f),V(.299f,.158f,.321f),-5);
                b.Oval(hair,V(.074f,.214f,.222f),V(.211f,.104f,.114f),3,-12,-22);
                b.Oval(lockColor,V(-.065f,.254f,.202f),V(.222f,.098f,.119f),8,12,22);
                b.Oval(lockColor,V(.063f,.331f,.049f),V(.113f,.102f,.194f),-11,19);
                if (race==PonyRace.Unicorn)
                    b.Post(0xffdc87,V(0,.22f,.231f),V(0,.567f,.351f),.077f,.004f);
            });
            eyes = Part(head,id+" eyes",V(0,.04f,0),b => {
                for (int s=-1;s<=1;s+=2) {
                    b.Oval(Ink,V(s*.219f,0,.225f),V(.107f,.14f,.041f),0,s*44,0,18);
                    b.Oval(0xfff9eb,V(s*.225f,-.006f,.235f),V(.093f,.124f,.04f),0,s*44);
                    b.Oval(iris,V(s*.23f,-.008f,.259f),V(.071f,.105f,.034f),0,s*44);
                    b.Oval(0x191528,V(s*.237f,.007f,.275f),V(.057f,.085f,.029f),0,s*44);
                    b.Oval(0x1ffffff,V(s*.238f,.057f,.302f),V(.028f,.03f,.025f),sides:10);
                    b.Oval(0x1ffffff,V(s*.273f,-.035f,.267f),V(.012f,.012f,.012f),sides:8);
                }
            });
            tail = Part(body,id+" tail",V(0,.787f,-.476f),b => {
                b.Oval(hair,V(0,-.046f,-.145f),V(.129f,.16f,.246f),-24);
                b.Oval(hair,V(0,-.249f,-.32f),V(.16f,.293f,.16f),22);
                b.Oval(lockColor,V(.05f,-.363f,-.36f),V(.153f,.223f,.138f),12,0,9);
                b.Oval(hair,V(.05f,-.527f,-.361f),V(.141f,.099f,.138f),21);
            });
            for (int i=0;i<4;i++) {
                bool rear = i>=2;
                float z = rear ? -.31f : .226f;
                legs[i] = Part(model,id+(rear?" haunch":" shoulder"),V(i%2==0?-.158f:.158f,.64f,z),b => {
                    b.Oval(coat,V(0,-.09f,0),V(.13f,.238f,rear?.158f:.124f),rear?-9:0);
                    b.Post(coat,V(0,-.342f,0),V(0,-.125f,0),.079f,.111f);
                });
                fetlocks[i] = Part(legs[i],id+" sock",V(0,-.298f,0),b => {
                    b.Post(Cream,V(0,-.23f,0),V(0,-.004f,0),.102f,.082f);
                    b.Post(Boot,V(0,-.342f,.022f),V(0,-.214f,0),.122f,.092f);
                    b.Post(shade,V(0,-.225f,0),V(0,-.188f,0),.101f,.096f);
                });
            }
            clock = sunny ? 0 : 1.7f;
        }

        private void AddMarker() {
            var marker = pony.indicator;
            marker.GetComponent<Renderer>().enabled = false;
            if (marker.TryGetComponent<Collider>(out var c)) c.enabled = false;
            marker.transform.localScale = Vector3.one;
            var flag = Part(marker.transform,"Selection star",Vector3.zero,b => {
                b.Oval(0x1fff0ac,Vector3.zero,V(.105f,.105f,.08f));
                for (int j=0;j<5;j++) {
                    var q = Quaternion.Euler(0,0,j*72);
                    b.Post(0x1ffbb37,q*V(0,.054f,0),q*V(0,.204f,0),.073f,.009f,6);
                }
            });
            flag.rotation = Quaternion.Euler(30,45,0);
        }

        private void Start() { previous = transform.position; }

        internal RenderTexture Portrait() {
            if (portrait && portrait.IsCreated()) return portrait;
            if (!portrait) portrait = new RenderTexture(160,160,24) { name="Household portrait",antiAliasing=2 };
            var bust = Instantiate(head, V(-32,0,-32), Quaternion.Euler(0,151,0));
            bust.GetChild(0).localScale = Vector3.one;
            int layer = LayerMask.NameToLayer("Preview");
            foreach (Transform piece in bust.GetComponentsInChildren<Transform>()) piece.gameObject.layer = layer;
            var lens = new GameObject("Portrait camera").AddComponent<Camera>();
            lens.enabled=false;
            lens.cullingMask=1<<layer;
            lens.orthographic=true;
            lens.orthographicSize=.485f;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(0,0,0,0);
            lens.transform.rotation=Quaternion.Euler(8,0,0);
            lens.transform.position=bust.position+Vector3.up*.053f-lens.transform.forward*3;
            lens.farClipPlane=5;
            lens.targetTexture=portrait;
            lens.Render();
            lens.targetTexture=null;
            bust.gameObject.SetActive(false);
            Destroy(bust.gameObject);
            Destroy(lens.gameObject);
            return portrait;
        }

        private void OnDestroy() {
            if (portrait) Destroy(portrait);
        }

        private void LateUpdate() {
            float dt = Time.deltaTime;
            clock += pony ? dt : Time.unscaledDeltaTime;
            float travel = Vector3.Distance(previous,transform.position);
            previous = transform.position;
            bool walking = travel > .0001f && travel <= 3.1f*dt;
            if (walking) stride += travel * 6.5f;
            moving = Mathf.MoveTowards(moving, walking ? 1 : 0,dt*12);
            var use = pony ? pony.currentAction as Model.Actions.ObjectAction : null;
            bool engaged = use != null && use.target && !pony.IsWalking && use.target.users.Contains(pony);
            string action = engaged ? use.identifier : null;
            float lift = action=="singleBedSleep" || action=="seatSit" || action=="toiletUse" ? .19f : 0;
            float dance = action=="stereoDance" ? Mathf.Sin(clock*9.6f) : 0;
            crouch = Mathf.MoveTowards(crouch,lift,dt*1.6f);
            float fold = Mathf.Clamp01(crouch*10);
            float bob = .013f*Mathf.Sin(2.7f*clock) + .038f*moving*Mathf.Abs(Mathf.Cos(stride));
            body.localPosition = V(.045f*dance,crouch+bob+.067f*Mathf.Abs(dance),0);
            body.localRotation = Quaternion.Euler(0,0,dance*9);
            head.localRotation = Quaternion.Euler(5+3*Mathf.Sin(2*clock)+fold*12+12*Mathf.Abs(dance),8*Mathf.Sin(clock*1.7f),3*Mathf.Sin(clock));
            tail.localRotation = Quaternion.Euler(-7+6*Mathf.Cos(clock*2.7f),15*Mathf.Sin(clock*2.5f),0);
            eyes.localScale = V(1,Mathf.Clamp(Mathf.Abs((clock%3.73f)-3.5f)*13,.05f,1),1);
            for (int i=0;i<4;i++) {
                float phase = stride + (i==0 || i==3 ? 0 : Mathf.PI);
                float bend = Mathf.Max(0,Mathf.Cos(phase))*moving;
                float step = Mathf.Sin(phase)*moving+dance*(i%2==0?1:-1)*.86f;
                float knee = (i<2?31:-25)*bend;
                legs[i].localRotation = Quaternion.Euler(25*step-knee*.5f+(i<2?-55:55)*fold,0,0);
                legs[i].localPosition = V(legs[i].localPosition.x,.64f-.056f*step*step+.077f*bend+crouch,legs[i].localPosition.z);
                fetlocks[i].localRotation = Quaternion.Euler(knee+(i<2?79:-79)*fold,0,0);
            }
            if (pony) pony.indicator.transform.localPosition = V(.5f,2.095f+bob+.045f*Mathf.Sin(clock*3),.5f);
        }
    }
}

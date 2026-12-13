using Assets.Scripts.Controllers;
using Model.Property;
using UnityEngine;
using UnityEngine.Rendering;
using static Briar.Carve;

namespace Briar {
    // Follow actual flowering borders. Moving or selling the planter also moves
    // or removes the visitor. The wings share geometry and never block a click.
    public sealed class GardenFlight : MonoBehaviour {
        private const int Count=3;
        private readonly Transform[] bodies=new Transform[Count];
        private readonly Transform[,] wings=new Transform[Count,2];
        private readonly PropertyObject[] perches=new PropertyObject[Count];
        private static readonly System.Guid Border=CottageKit.Key(CottageKit.Item.Border);
        private float clock,next;
        public int Visitors { get; private set; }

        void Start() {
            for(int i=0;i<Count;i++) {
                var body=Part(transform,"Meadow skipper",Vector3.zero,b=>
                    b.Oval(0x482832,Vector3.zero,V(.018f,.018f,.082f),sides:8));
                bodies[i]=body;
                int tint=i==0?0xffb534:i==1?0x5cbded:0xfa7348;
                for(int s=0;s<2;s++) {
                    int sign=s==0?-1:1;
                    wings[i,s]=Part(body,"Wing "+i+" "+s,Vector3.zero,b=>{
                        for(int j=0;j<2;j++) {
                            var at=V(sign*(.079f-.022f*j),0,.051f-j*.096f);
                            b.Oval(0x46293b,at,V(.098f-j*.036f,.009f,.064f-j*.008f),yaw:-sign*29,sides:10);
                            b.Oval(tint,at*.94f,V(.076f-j*.033f,.013f,.05f-j*.008f),yaw:-sign*29,sides:10);
                        }
                        b.Oval(0x1fff7d5,V(sign*.14f,.008f,.086f),Vector3.one*.013f,sides:7);
                    });
                }
                foreach(var r in body.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode=ShadowCastingMode.Off;
                body.gameObject.SetActive(false);
            }
        }

        void LateUpdate() {
            clock+=Time.deltaTime/Mathf.Max(Time.timeScale,1);
            if(Time.unscaledTime>=next) {
                next=Time.unscaledTime+.85f;
                int found=0;
                foreach(var prop in PropertyController.Property.propertyObjects.Values) {
                    if(!prop || prop.preset.guid!=Border || !prop.Model.gameObject.activeInHierarchy) continue;
                    bool near=false;
                    for(int i=0;i<found;i++)
                        if((perches[i].Model.position-prop.Model.position).sqrMagnitude<7) near=true;
                    if(near) continue;
                    perches[found++]=prop;
                    if(found==Count) break;
                }
                for(int i=found;i<Count;i++) perches[i]=null;
            }
            float sun=DayCycleController.Instance.Daylight;
            Visitors=0;
            for(int i=0;i<Count;i++) {
                var body=bodies[i];
                bool visible=sun>.36f && perches[i] && perches[i].Model.gameObject.activeInHierarchy;
                if(body.gameObject.activeSelf!=visible) body.gameObject.SetActive(visible);
                if(!visible) continue;
                Visitors++;
                float t=clock*(1.14f+i*.14f)+2.4f*i;
                float high=Mathf.SmoothStep(0,1,.42f+.72f*Mathf.Cos(.51f*t));
                body.position=perches[i].Model.position+V(.678f*Mathf.Sin(t)*high,
                    .464f+.05f*Mathf.Cos(t*4)+high*(.56f+.19f*Mathf.Cos(2.1f*t)),.61f*high*Mathf.Sin(2*t));
                body.localRotation=Quaternion.Euler(12*Mathf.Cos(2.1f*t),Mathf.Atan2(Mathf.Cos(t),1.8f*Mathf.Cos(2*t))*Mathf.Rad2Deg,
                    12*Mathf.Sin(3*t));
                float flap=34+(18+27*high)*Mathf.Sin(32*t);
                wings[i,0].localRotation=Quaternion.Euler(0,0,-flap);
                wings[i,1].localRotation=Quaternion.Euler(0,0,flap);
            }
        }
    }
}

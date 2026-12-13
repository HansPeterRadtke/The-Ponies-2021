using Model.Property;
using UnityEngine;
using static Briar.Carve;

namespace Briar {
    public sealed class OrchardTree : MonoBehaviour {
        private PropertyObject tree;
        private Transform fruit;
        private Transform falling;

        internal static void Plant(Transform model) {
            var script=model.gameObject.AddComponent<OrchardTree>();
            script.fruit=Part(model,"Ripe apples",Vector3.zero,b=>{
                for(int i=0;i<5;i++) {
                    var v=Quaternion.Euler(0,i*72,0)*Vector3.forward;
                    for(int j=0;j<2;j++) {
                        var center=v*(j==0?1.237f:1.101f)+V(0,1.598f+i*.049f+.504f*j,0);
                        b.Oval(j==0?0xdc3642:0xec4e32,center,V(.117f,.124f,.113f),sides:12);
                        b.Post(0x56342a,center+Vector3.up*.085f,center+Vector3.up*.21f-v*.068f,.015f,.009f,7);
                        b.Oval(0xb7d640,center+Vector3.up*.16f+Vector3.Cross(v,Vector3.up)*.092f,
                            V(.11f,.031f,.058f),25,i*72,-19,8);
                        b.Oval(0xffb686,center+v*.097f+V(0,.062f,0),V(.031f,.022f,.012f),-26,i*72,0,8);
                    }
                }
            });
        }

        void Start() {
            tree=GetComponentInParent<PropertyObject>();
            if(!tree) { enabled=false; return; }
            falling=Part(transform,"Falling apple",Vector3.zero,b=>{
                b.Oval(0xee4938,Vector3.zero,V(.123f,.113f,.124f));
                b.Post(0x71412d,V(0,.084f,0),V(.042f,.19f,0),.014f,.009f,7);
                b.Oval(0x7db346,V(-.051f,.136f,0),V(.083f,.024f,.046f),roll:-17);
            });
            falling.gameObject.SetActive(false);
        }

        void LateUpdate() {
            bool ripe=OrchardWork.Ripe(tree);
            if(fruit.gameObject.activeSelf!=ripe) fruit.gameObject.SetActive(ripe);
            bool picking=ripe && tree.users.Count>0;
            if(falling.gameObject.activeSelf!=picking) falling.gameObject.SetActive(picking);
            if(!picking) return;
            foreach(var pony in tree.users) {
                if(!pony) continue;
                float t=Mathf.Repeat(Time.time*.74f,1);
                var to=pony.model.position-transform.position;
                falling.position=transform.position+to*(.46f+.32f*t)+Vector3.up*(1.895f-1.42f*t*t);
                falling.localRotation=Quaternion.Euler(18,t*105,t*87);
                break;
            }
        }
    }
}

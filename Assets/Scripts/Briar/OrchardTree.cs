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
                    b.Oval(0xe75153,v*1.133f+V(0,1.617f+i*.061f,0),V(.092f,.101f,.096f),sides:10);
                    b.Oval(0xff7545,v*1.053f+V(0,2.067f+i*.051f,0),V(.112f,.118f,.11f),sides:10);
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

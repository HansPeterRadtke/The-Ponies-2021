using Model.Property;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    public sealed class PonyObjectDetails : MonoBehaviour {
        private Item kind;
        private PropertyObject site;
        private Transform wheel;
        private readonly Transform[] parts=new Transform[24];
        private float clock;
        internal void Prepare(Item id) {
            kind=id;
            if(id==Item.PartyCannon)for(int i=0;i<parts.Length;i++){
                int c=new[]{0xe65b90,0xe9c55c,0x68bbd0,0x8b6dc6}[i%4];
                parts[i]=Part(transform,"Briar confetti "+i,Vector3.zero,b=>b.Box(c,Vector3.zero,V(.025f,.07f,.005f),0));
                parts[i].gameObject.SetActive(false);
            }
            if(id==Item.SewingMachine) {
                wheel=Part(transform,"Briar Rarity handwheel",V(.35f,1.46f,0),b=>{
                    for(int i=0;i<24;i++){
                        float a=i*Mathf.PI/12,aa=(i+1)*Mathf.PI/12;
                        b.Post(0x9cdaea,V(0,Mathf.Sin(a)*.15f,Mathf.Cos(a)*.15f),V(0,Mathf.Sin(aa)*.15f,Mathf.Cos(aa)*.15f),.022f,.022f);
                    }
                    for(int i=0;i<4;i++){float a=i*Mathf.PI/2;b.Post(0x9cdaea,Vector3.zero,V(0,Mathf.Sin(a)*.14f,Mathf.Cos(a)*.14f),.011f,.011f);}
                });
            }
            if(id==Item.AppleBarrel)for(int i=0;i<8;i++) {
                parts[i]=Part(transform,"Briar barrel apple "+i,V((i%3-1)*.19f,.82f+(i/3)*.035f,(i/3-1)*.18f),b=>{
                    b.Oval(0xc44238,Vector3.zero,V(.092f,.095f,.09f));
                    b.Post(0x715031,V(0,.085f,0),V(.01f,.13f,0),.009f,.006f);
                    b.Leaf(0x6a9c46,V(0,.10f,0),V(.07f,.12f,.01f),V(0,0,.025f),.01f);
                });
            }
            if(id==Item.BirdPerch)for(int i=0;i<3;i++){
                int c=i==0?0x638dcb:i==1?0xe9bd58:0xc67c62;
                parts[i]=Part(transform,"Briar bird choir "+i,V((i-1)*.27f,1.50f+(i-1)*.035f,0),b=>{
                    b.Oval(c,Vector3.zero,V(.075f,.11f,.08f));
                    b.Oval(c,V(0,.105f,.02f),V(.06f,.06f,.06f));
                    b.Post(0xe2bb5f,V(0,.10f,.06f),V(0,.10f,.115f),.021f,.001f);
                    foreach(int s in new[]{-1,1})b.Oval(0x222334,V(s*.043f,.12f,.055f),V(.009f,.011f,.005f));
                    b.Oval(c,V(0,-.045f,-.09f),V(.04f,.04f,.095f),pitch:25);
                });
            }
        }
        private void Update() {
            if(!site)site=GetComponentInParent<PropertyObject>();
            if(!site || !PropertyController.Property)return;
            clock+=Time.deltaTime;
            if(wheel && site.users.Count>0)wheel.localRotation=Quaternion.Euler(clock*220,0,0);
            if(kind==Item.AppleBarrel){for(int i=0;i<8;i++)parts[i].gameObject.SetActive(i<site.data.GetInt("pony.apples",8));}
            if(kind==Item.BirdPerch)for(int i=0;i<3;i++){
                parts[i].localRotation=Quaternion.Euler(4*Mathf.Sin(clock*3+i),15*Mathf.Sin(clock+i*2),0);
                parts[i].localPosition=V((i-1)*.27f,1.5f+(i-1)*.035f+.012f*Mathf.Abs(Mathf.Sin(clock*4+i)),0);
            }
            if(kind==Item.PartyCannon){
                bool active=PropertyController.Property.GameTime<site.data.GetInt("pony.confetti.until",0);
                for(int i=0;i<parts.Length;i++){
                    parts[i].gameObject.SetActive(active);if(!active)continue;
                    float t=Mathf.Repeat(clock*.50f+i*.071f,1),a=i*2.39f;
                    parts[i].localPosition=V(Mathf.Sin(a)*t*1.6f,.92f+2.8f*t-2.7f*t*t,.75f+t*2.0f);
                    parts[i].localRotation=Quaternion.Euler(clock*70+i*11,clock*90,clock*120+i*17);
                }
            }
        }
    }
}

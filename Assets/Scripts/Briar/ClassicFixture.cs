using System.Linq;
using Model.Property;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    // Animated parts are separate from the shared static catalog mesh.
    public sealed class ClassicFixture : MonoBehaviour {
        private Item kind;
        private PropertyObject site;
        private Transform screen,figure,ball;
        private readonly Transform[] fish=new Transform[3];
        private AudioSource sound;
        private static AudioClip[] notes;
        private float clock,nextNote;
        internal void Prepare(Item item) {
            kind=item;
            if(item==Item.Television || item==Item.ColorTelevision || item==Item.Computer) {
                bool computer=item==Item.Computer, colour=item==Item.ColorTelevision;
                float w=computer?.37f:colour?.58f:.40f,h=computer?.27f:colour?.44f:.30f;
                bool mono=item==Item.Television;
                screen=Part(transform,"Briar classic screen "+item,V(computer?.06f:colour?-.07f:-.05f,ClassicObjects.ScreenHeight(item),ClassicObjects.ScreenFront(item)+.019f),b=>{
                    b.Box(mono?0x1656565:0x15c6970,Vector3.zero,V(w,h,.004f),0);
                    b.Box(mono?0x1909090:0x18e9d8b,V(0,-h*.30f,.005f),V(w,h*.25f,.003f),0);
                    for(int i=0;i<4;i++)b.Box(mono?0x1b2b2b2:0x1b5b7a5,V((i-1.5f)*w*.22f,h*.08f,.006f),V(w*.12f,h*.18f,.003f),0);
                });
                figure=Part(screen,"Briar classic screen figure "+item,Vector3.zero,b=>{
                    b.Oval(mono?0x1d0d0d0:0x1d7d0bc,V(0,h*.18f,.012f),V(h*.11f,h*.11f,.003f));
                    b.Box(mono?0x1454545:0x1374d63,V(0,-h*.04f,.014f),V(h*.17f,h*.25f,.004f),0);
                    foreach(int s in new[]{-1,1})b.Box(mono?0x1b8b8b8:0x1c2b9a2,V(s*h*.05f,-h*.22f,.014f),V(h*.055f,h*.17f,.004f),0,roll:s*12);
                });
                screen.gameObject.SetActive(false);
            }
            if(item==Item.Basketball || item==Item.Pinball) {
                ball=Part(transform,"Briar classic ball "+item,Vector3.zero,b=>{
                    float r=item==Item.Basketball?.12f:.027f;
                    b.Oval(item==Item.Basketball?0xa35e2c:0xc9d2d3,Vector3.zero,V(r,r,r),sides:16);
                    if(item==Item.Basketball)foreach(int s in new[]{-1,1})b.Post(0x392c22,V(-.11f,0,s*.035f),V(.11f,0,s*.035f),.006f,.006f);
                });
            }
            if(item==Item.ClassicAquarium) for(int i=0;i<fish.Length;i++) {
                int tint=i==0?0xd29044:i==1?0x527caa:0xce754e;
                fish[i]=Part(transform,"Briar classic fish "+i,Vector3.zero,b=>{
                    b.Oval(tint,Vector3.zero,V(.08f,.042f,.025f));
                    b.Box(tint,V(-.08f,0,0),V(.04f,.07f,.015f),0,roll:45);
                    b.Oval(0x161b22,V(.05f,.015f,.025f),V(.008f,.009f,.004f));
                });
            }
            if(item==Item.Piano){sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=.7f;sound.minDistance=3;sound.maxDistance=16;sound.volume=.24f;ClassicSoundMix.Bind(sound,0);}
        }
        private void Update() {
            if(!site)site=GetComponentInParent<PropertyObject>();
            if(!site || !PropertyController.Property)return;
            float scale=Time.timeScale;
            clock+=Time.deltaTime;
            bool used=site.users.Count>0;
            if(screen) {
                bool on=kind==Item.Computer?used:site.data.GetBool("classic.tv.on",false);
                screen.gameObject.SetActive(on);
                if(on){int c=site.data.GetInt("classic.tv.channel",0);figure.localPosition=V(.07f*Mathf.Sin(clock*(c+1)*.5f),.015f*Mathf.Abs(Mathf.Sin(clock*2)),0);figure.localScale=new Vector3(c==3?1.12f:1,1,1);}
            }
            if(ball) {
                if(kind==Item.Basketball){
                    float t=used?Mathf.Repeat(clock*.26f,1):0;
                    ball.localPosition=used?V(.06f*Mathf.Sin(clock),.45f+2.35f*4*t*(1-t),Mathf.Lerp(.70f,-.25f,t)):V(.3f,.13f,.64f);
                    ball.localRotation=Quaternion.Euler(clock*60,clock*90,0);
                }else{float x=used?.27f*Mathf.Sin(clock*4.4f):.29f,z=used?.04f+.58f*Mathf.Sin(clock*2.7f):.63f;ball.localPosition=V(x,1.18f-z*.12f,z);}
            }
            for(int i=0;i<fish.Length;i++)if(fish[i]){
                float phase=clock*.65f+i*2.1f;
                fish[i].localPosition=V(.24f*Mathf.Sin(phase),.76f+.27f*Mathf.Sin(phase*.6f+i),.365f);
                fish[i].localScale=new Vector3(Mathf.Cos(phase)>=0?1:-1,1,1);
            }
            if(sound && used && scale>0 && Time.unscaledTime>=nextNote) {
                EnsureNotes();
                var player=site.users.FirstOrDefault();int level=player?player.skills.Level(Skill.Creativity):0;
                int step=Mathf.FloorToInt(clock*1.6f);int note=new[]{0,2,4,7,4,2,5,4}[step%8];
                if(level<3 && step%5==1)note=1;
                sound.PlayOneShot(notes[note]);nextNote=Time.unscaledTime+Mathf.Max(.22f,.68f-.035f*level);
            }
            if(sound && (!used || scale<=0) && sound.isPlaying)sound.Stop();
        }
        private static void EnsureNotes() {
            if(notes!=null)return;
            notes=new AudioClip[8];
            for(int n=0;n<notes.Length;n++){
                float hz=261.6256f*Mathf.Pow(2,n/12f);var data=new float[22050];
                for(int i=0;i<data.Length;i++){
                    float t=i/22050f;
                    data[i]=.22f*(1-Mathf.Exp(-t*1000))*Mathf.Exp(-t*4)*
                        (Mathf.Sin(t*hz*2*Mathf.PI)+.35f*Mathf.Sin(t*hz*4*Mathf.PI)*Mathf.Exp(-t*4)+.13f*Mathf.Sin(t*hz*6*Mathf.PI)*Mathf.Exp(-t*9));
                }
                notes[n]=AudioClip.Create("Juniper piano "+n,data.Length,1,22050,false);notes[n].SetData(data,0);
            }
        }
    }
}

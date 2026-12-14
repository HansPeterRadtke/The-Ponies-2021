using System.Collections.Generic;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using UnityEngine;

namespace Briar {
    // All environmental sounds are built locally from filtered noise, resonances and chirps.
    public sealed class Soundscape : MonoBehaviour {
        internal enum Sound { Clip, Pat, Page, Rustle, Splash, Drip, Finch, Robin, Breeze, Cricket, Fire, Rain }
        private const int Rate=24000;
        private static readonly Dictionary<Sound,AudioClip> Clips=new Dictionary<Sound,AudioClip>();
        private static readonly System.Guid Hearth=CottageKit.Key(CottageKit.Item.Hearth);
        private readonly System.Random random=new System.Random();
        private AudioSource wind,night,hearth,bird,rain;
        private Skies skies;
        private float call,refresh,heat,pan;
        private bool robin;
        public float NightLevel => night ? night.volume : 0;
        public float HearthLevel => hearth ? hearth.volume : 0;

        internal static AudioSource Channel(GameObject owner,int priority,int channel=0) {
            var s=owner.AddComponent<AudioSource>();
            s.playOnAwake=false;
            s.spatialBlend=0;
            s.dopplerLevel=0;
            s.priority=priority;
            ClassicSoundMix.Bind(s,channel);
            return s;
        }

        internal static AudioClip Get(Sound id) {
            if(Clips.TryGetValue(id,out var clip) && clip) return clip;
            bool loop=id==Sound.Rain || id==Sound.Fire || id==Sound.Breeze || id==Sound.Cricket;
            bool song=id==Sound.Finch || id==Sound.Robin;
            var data=new float[loop?Rate*7:song?Rate*2:id==Sound.Splash?Rate:Rate/2];
            var rng=new System.Random(879+(int)id*19);
            float Rand() => (float)rng.NextDouble();
            void Tone(float at,float seconds,float hz,float end,float level,float fall,float trill=0) {
                int start=(int)(at*Rate), length=(int)(seconds*Rate);
                float phase=0, amp=level, decay=Mathf.Exp(-fall/length);
                for(int j=0;j<length && j+start<data.Length;j++) {
                    float t=(float)j/length;
                    phase+=2*Mathf.PI/Rate*(hz+(end-hz)*t+trill*Mathf.Sin(21*t));
                    data[j+start]+=amp*Mathf.Sin(phase)*Mathf.Min(1,Mathf.Min(j/64f,(length-j)/124f));
                    amp*=decay;
                }
            }
            void Dust(float at,float length,float level,float low,float high,float fall) {
                int start=(int)(at*Rate), len=(int)(length*Rate);
                float a=0,b=0,k=Mathf.Exp(-fall/len);
                for(int j=0;j<len && j+start<data.Length;j++) {
                    float n=Rand()*2-1;
                    a+=high*(n-a);b+=low*(a-b);
                    data[start+j]+=(a-b)*level*Mathf.Min(1,Mathf.Min(j/28f,(len-j)/84f));
                    level*=k;
                }
            }
            switch(id) {
            case Sound.Clip:
            case Sound.Pat:
                bool soft=id==Sound.Pat;
                for(int i=0;i<2;i++) {
                    float at=i*.04f;
                    Tone(at,.097f,soft?137:348,soft?86:211,i==0?.58f:.28f,7);
                    Tone(at,.075f,soft?355:824,soft?155:610,soft?.09f:.21f,8);
                    Dust(at,.095f,.71f,.03f,soft?.19f:.72f,6);
                }
                break;
            case Sound.Page:
            case Sound.Rustle:
                for(int i=0;i<11;i++) Dust(.034f*i,.098f,.14f+.19f*Rand(),.14f,id==Sound.Page?.61f:.84f,2);
                Tone(.34f,.093f,139,92,.065f,5);
                break;
            case Sound.Splash:
            case Sound.Drip:
                bool splash=id==Sound.Splash;
                Dust(0,splash?.83f:.31f,splash?.64f:.19f,.032f,.37f,4);
                for(int i=0;i<(splash?42:9);i++) {
                    float f=381+Rand()*1433;
                    Tone(Rand()*(splash?.71f:.26f),.088f,f,1.79f*f,.069f+Rand()*.048f,5);
                }
                break;
            case Sound.Finch:
            case Sound.Robin:
                bool high=id==Sound.Finch;
                for(int i=0;i<(high?6:4);i++) {
                    float a=high?i*.156f:i*.257f;
                    float f=high?2810+210*(i%3):1955+305*(i%2);
                    Tone(a,.061f,f,f*1.28f,.42f,.5f);
                    Tone(a+.057f,high?.092f:.158f,f*1.28f,f*(i%2==0?.79f:1.04f),.26f,2,63);
                }
                break;
            case Sound.Breeze:
                Dust(0,7,.58f,.012f,.056f,0);
                for(int i=0;i<9;i++) Dust(Rand()*5,1.61f,.03f,.055f,.34f,1);
                break;
            case Sound.Cricket:
                for(int i=0;i<10;i++) {
                    float start=.18f+.65f*i+.14f*Rand(),hz=3660+Rand()*342;
                    for(int j=0;j<5;j++) Tone(start+j*.051f,.042f,hz,hz-84,(.15f+.22f*Rand()),.61f);
                }
                break;
            case Sound.Rain:
                Dust(0,7,.35f,.07f,.53f,0);
                Dust(0,7,.56f,.004f,.041f,0);
                for(int i=0;i<370;i++) {
                    float at=Rand()*6.97f;
                    Dust(at,.043f+Rand()*.057f,.079f+.24f*Rand(),.1f,.88f,5);
                    float hz=403+Rand()*1183;
                    Tone(at,.056f,hz,1.31f*hz,.022f*Rand(),6);
                }
                break;
            case Sound.Fire:
                Dust(0,7,.44f,.005f,.135f,0);
                for(int i=0;i<73;i++) {
                    float at=Rand()*6.97f;
                    Dust(at,.017f+Rand()*.042f,.19f+.62f*Rand(),.08f,.75f,5);
                    Tone(at,.037f,577+Rand()*1722,447,.13f,7);
                }
                break;
            }
            if(loop) for(int i=0;i<Rate/8;i++) {
                float w=i*8f/Rate;
                data[i]*=w; data[data.Length-1-i]*=w;
            }
            clip=AudioClip.Create("Briar "+id,data.Length,1,Rate,false);
            clip.SetData(data,0);
            Clips[id]=clip;
            return clip;
        }

        private AudioSource Loop(Sound id) {
            var source=Channel(gameObject,165);
            source.clip=Get(id);
            ClassicSoundMix.SetSourceGain(source,0);
            source.loop=true;
            source.Play();
            return source;
        }

        void Start() {
            wind=Loop(Sound.Breeze);
            skies=GetComponent<Skies>();
            rain=Loop(Sound.Rain);
            night=Loop(Sound.Cricket);
            hearth=Loop(Sound.Fire);
            bird=Channel(gameObject,144);
            call=Time.unscaledTime+2.7f;
        }

        void Update() {
            var sun=DayCycleController.Instance;
            if(!sun || !Camera.main || !CameraController.Instance) return;
            var cam=Camera.main;
            if(Time.unscaledTime>=refresh) {
                refresh=Time.unscaledTime+.31f;
                var center=CameraController.Instance.holder.position;
                heat=0;
                foreach(var obj in PropertyController.Property.propertyObjects.Values) {
                    if(!obj || obj.preset.guid!=Hearth || !obj.Model.gameObject.activeInHierarchy) continue;
                    float level=Mathf.InverseLerp(10,1.5f,Vector3.Distance(center,obj.Model.position));
                    if(level<=heat) continue;
                    heat=level;
                    pan=Mathf.Clamp(cam.WorldToViewportPoint(obj.Model.position).x-.5f,-.65f,.65f);
                }
            }
            float dt=Time.unscaledDeltaTime*3;
            float live=ModeController.Instance.CurrentMode==HudPanel.Live?1:.27f;
            float close=Mathf.InverseLerp(13,3,cam.orthographicSize);
            float air=live*(1-.41f*close);
            float light=sun.Daylight;
            ClassicSoundMix.SetSourceGain(wind,Mathf.Lerp(ClassicSoundMix.SourceGain(wind),air*(.165f+.043f*Mathf.Sin(.49f*Time.unscaledTime)),dt));
            ClassicSoundMix.SetSourceGain(night,Mathf.Lerp(ClassicSoundMix.SourceGain(night),(1-light)*.064f*air,dt));
            ClassicSoundMix.SetSourceGain(hearth,Mathf.Lerp(ClassicSoundMix.SourceGain(hearth),heat*live*.169f,dt));
            hearth.panStereo=pan;
            float wet=skies?skies.Rain:0;
            ClassicSoundMix.SetSourceGain(rain,Mathf.Lerp(ClassicSoundMix.SourceGain(rain),live*wet*.245f,dt));
            ClassicSoundMix.SetSourceGain(bird,air*light*.132f*(1-wet));
            if(light>.45f && Time.unscaledTime>=call) {
                call=Time.unscaledTime+7.6f+random.Next(10);
                robin=!robin;
                bird.panStereo=robin?-.61f:.53f;
                bird.pitch=.88f+.22f*(float)random.NextDouble();
                bird.PlayOneShot(Get(robin?Sound.Robin:Sound.Finch));
            }
        }
    }
}

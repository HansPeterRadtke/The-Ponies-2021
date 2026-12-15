using System;
using Assets.Scripts.Controllers;
using Model.Ponies;
using UnityEngine;

namespace Briar {
    // Banks are baked offline. The animation reads the envelope of the actual take,
    // so mouth motion follows vowels even when the playback pitch varies.
    public sealed class OrchardVoice : MonoBehaviour {
        internal enum Line { Hello, Answer, Tease, Laugh, Admire, Glad, Protest, Grumble, Sorry, Quiet, Curious, Rest, Gather, Taste, Lesson, Trade }
        public const int Takes = 48;
        public const int VoiceCount = 6;
        private const float SlotSeconds = 2f;
        private static readonly string[] Names = { "Sorrel", "Clover", "Lyric", "Pip", "Marigold", "Chime" };
        private sealed class Take {
            internal AudioClip clip;
            internal float[] mouth;
        }
        private static readonly Take[][] Banks = new Take[VoiceCount][];
        private Take[] bank;
        private Take[][] original;
        private int appearance = -1;
        private static readonly Take[][][] OriginalBanks = new Take[7][][];
        private readonly int[] last = new int[Takes/3];
        private readonly System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
        private AudioSource speech, effect;
        private Pony actor;
        private Conversation conversation;
        private Take take;
        private int turn;
        private float voiceLevel;
        private float nextFoot, nextEffect;
        private string current;
        private bool held, audition;
        internal Line Tone { get; private set; }
        internal bool Talking => speech && (speech.isPlaying || held);
        public string CurrentLine => Talking && take!=null ? take.clip.name : "";
        public string VoiceName { get; private set; }
        public float Mouth { get; private set; }
        public int LinesSpoken { get; private set; }
        public int Footfalls { get; private set; }
        public static int Available(int voice) => Load(voice)?.Length ?? 0;

        private static Take[] Load(int index) {
            if(index<0 || index>=VoiceCount) return null;
            if(Banks[index]!=null && Banks[index][0].clip) return Banks[index];
            string id=Names[index];
            var src=Resources.Load<AudioClip>("BriarSpeech/"+id);
            if(!src) {
                Debug.LogError("Missing speech bank for "+id);
                return null;
            }
            var results=new Take[Takes];
            bool complete=false;
            try {
                if(src.channels!=1 || Mathf.Abs(src.length-Takes*SlotSeconds)>.04f) {
                    Debug.LogError("Invalid speech bank for "+id);
                    return null;
                }
                int rate=src.frequency;
                int samples=Mathf.RoundToInt(rate*SlotSeconds);
                var data=new float[samples];
                for(int i=0;i<Takes;i++) {
                    if(!src.GetData(data,i*samples)) {
                        Debug.LogError("Cannot decode speech bank for "+id);
                        return null;
                    }
                    int end=samples-1;
                    while(end>0 && Mathf.Abs(data[end])<.003f) end--;
                    int length=Mathf.Min(end+rate/38,samples);
                    if(length<rate/8) { Debug.LogError("Silent take "+id+" "+i); return null; }
                    var sound=AudioClip.Create(id+" "+(Line)(i/3)+" "+(i%3+1),length,1,rate,false);
                    var pcm=new float[length];
                    Array.Copy(data,pcm,length);
                    sound.SetData(pcm,0);
                    int step=Mathf.Max(1,rate/60);
                    var env=new float[length/step+1];
                    for(int j=0;j<length;j++) env[j/step]+=Mathf.Abs(pcm[j]);
                    for(int j=0;j<env.Length;j++) env[j]=Mathf.Clamp01(env[j]*7.6f/step);
                    results[i]=new Take {clip=sound,mouth=env};
                }
                Banks[index]=results;
                complete=true;
                return results;
            } finally {
                // Only trimmed takes remain resident; a failed decode leaves no partial bank.
                Resources.UnloadAsset(src);
                if(!complete) foreach(var item in results) if(item!=null && item.clip) Destroy(item.clip);
            }
        }

        public static int OriginalTakeCount(int character) {
            var groups=LoadOriginal(character);
            if(groups==null) return 0;
            int count=0;
            foreach(var group in groups) if(group!=null) count+=group.Length;
            return count;
        }
        private static Take[][] LoadOriginal(int character) {
            if(character<1 || character>=OriginalBanks.Length) return null;
            if(OriginalBanks[character]!=null) return OriginalBanks[character];
            var clips=OriginalPonyVoices.Load(character);
            if(clips==null) return null;
            var groups=new Take[clips.Length][];
            for(int i=0;i<clips.Length;i++) {
                if(clips[i]==null) continue;
                groups[i]=new Take[clips[i].Length];
                for(int j=0;j<clips[i].Length;j++) {
                    var clip=clips[i][j];
                    var pcm=new float[clip.samples];
                    if(!clip.GetData(pcm,0)) continue;
                    int step=Mathf.Max(1,clip.frequency/60);
                    var env=new float[pcm.Length/step+1];
                    for(int k=0;k<pcm.Length;k++) env[k/step]+=Mathf.Abs(pcm[k]);
                    for(int k=0;k<env.Length;k++) env[k]=Mathf.Clamp01(env[k]*7.6f/step);
                    groups[i][j]=new Take {clip=clip,mouth=env};
                }
            }
            OriginalBanks[character]=groups;
            return groups;
        }
        private void RefreshIdentity() {
            if(!actor) return;
            int selected=actor.life?.Appearance??0;
            if(selected==appearance) return;
            appearance=selected;
            if(speech) speech.Stop();
            held=false; take=null; Mouth=0;
            for(int i=0;i<last.Length;i++) last[i]=-1;
            bank=null; original=null;
            if(selected==0) {
                int index=actor.race==PonyRace.Pegasus?0:actor.race==PonyRace.Unicorn?2:1;
                VoiceName=Names[index];
                bank=Load(index);
            } else {
                VoiceName=OriginalPonyVoices.Name(selected);
                original=LoadOriginal(selected);
            }
        }

        internal void InitHost(int n) {
            if(n<0 || n>=3) throw new ArgumentOutOfRangeException(nameof(n));
            speech=Soundscape.Channel(gameObject,36,2);
            effect=Soundscape.Channel(gameObject,96);
            VoiceName=Names[n+3];
            bank=Load(n+3);
            for(int i=0;i<last.Length;i++) last[i]=-1;
        }
        internal void Init(Pony pony) {
            if(!pony) throw new ArgumentNullException(nameof(pony));
            actor=pony;
            speech=Soundscape.Channel(gameObject,32,2);
            effect=Soundscape.Channel(gameObject,96);
            RefreshIdentity();
        }

        private bool Say(Line kind,float level,bool preview=false) {
            RefreshIdentity();
            int group=(int)kind;
            Take chosen;
            if(appearance>0) {
                var candidates=original?[group];
                if(candidates==null || candidates.Length==0) return false;
                int count=candidates.Length;
                int variant=count==1 ? 0 : (last[group]+1+random.Next(last[group]<0?count:count-1))%count;
                last[group]=variant;
                chosen=candidates[variant];
            } else {
                if(bank==null) return false;
                int variant=(last[group]+1+random.Next(last[group]<0?3:2))%3;
                last[group]=variant;
                chosen=bank[group*3+variant];
            }
            if(chosen==null || !chosen.clip) return false;
            take=chosen;
            Tone=kind;
            audition=preview;
            held=false;
            speech.clip=take.clip;
            voiceLevel=level;
            ClassicSoundMix.SetSourceGain(speech,level);
            speech.mute=false;
            // Each bank already has its own vocal character. Keep formants and timing natural.
            speech.pitch=appearance>0 ? 1f : .99f+.02f*(float)random.NextDouble();
            speech.Play();
            LinesSpoken++;
            return true;
        }

        internal void Counter(bool reply) {
            if(!Talking) Say(reply?Line.Trade:Line.Hello,.67f);
        }
        public bool Greet() {
            RefreshIdentity();
            if(!actor || (actor.friends.speaking!=null && !actor.friends.speaking.canceled) ||
               current=="singleBedSleep") return false;
            if(Say(Line.Hello,.81f,true)) return true;
            // This method is the explicit voice preview. Conversation and need
            // actions never use these preview alternatives for missing lines.
            if(appearance>0) return Say(Line.Answer,.81f,true) || Say(Line.Glad,.81f,true) ||
                Say(Line.Admire,.81f,true) || Say(Line.Curious,.81f,true);
            return false;
        }

        // At normal speed two longer lines are followed by two short reactions.
        // Faster clocks skip beats instead of speeding up the recording.
        private void Exchange(Conversation talk,int stage) {
            bool me=talk.pony==actor;
            bool fast=Time.timeScale>1.1f;
            bool shortTurn=Time.timeScale>4;
            if(shortTurn) {
                if(me && stage<=2 && !Talking) Say(Line.Glad,.71f);
                return;
            }
            bool joke=talk.identifier=="briar.joke";
            bool tense=talk.identifier=="briar.argue";
            bool soft=talk.identifier=="briar.trust" || talk.identifier=="briar.amends";
            if(fast) {
                if(me && stage==1) Say(tense?Line.Grumble:soft?Line.Rest:Line.Glad,.72f);
                if(!me && stage==4) Say(tense?Line.Grumble:joke?Line.Laugh:Line.Glad,.72f);
                return;
            }
            if(me && stage==1) Say(tense?Line.Protest:joke?Line.Tease:talk.identifier=="briar.praise"?
                Line.Admire:talk.identifier=="briar.amends"?Line.Sorry:soft?Line.Quiet:Line.Hello,.8f);
            if(!me && stage==3) Say(tense?Line.Protest:joke?Line.Curious:soft?Line.Quiet:Line.Answer,.77f);
            if(me && stage==5) Say(tense?Line.Grumble:soft?Line.Rest:Line.Glad,.72f);
            if(!me && stage==6) Say(tense?Line.Grumble:joke?Line.Laugh:Line.Glad,.75f);
        }

        internal void Perform(string action,bool contact) {
            RefreshIdentity();
            var talk=actor?actor.friends.speaking:null;
            // CancelAction can run while the simulation is paused. Do not wait
            // for the next game tick to clear friends.speaking and stop the clip.
            if(talk!=null && talk.canceled) talk=null;
            bool paused=Time.timeScale<=0;
            if(talk!=conversation) {
                if(conversation!=null && conversation.canceled && !audition) { speech.Stop(); held=false; }
                conversation=talk;
                turn=0;
            }
            if(!audition && paused && !held && speech.isPlaying) { speech.Pause();held=true; }
            if(!paused && held) { speech.UnPause();held=false; }
            if(talk!=null && !paused) {
                int stage=talk.data.GetInt("exchange",0);
                if(stage!=turn) { turn=stage; Exchange(talk,stage); }
            }
            if(!paused && action!=current) {
                current=action;
                if(action=="bathUse" || action=="shower" || action==AtHome.Wash || action==AtHome.Brush) {
                    Play(Soundscape.Sound.Splash,.39f);
                    nextEffect=Time.unscaledTime+3;
                    if(!Talking) Say(Line.Rest,.38f);
                }
                if(action=="stereoDance" && !Talking) Say(Line.Glad,.48f);
                var lesson=actor ? actor.currentAction as Lessons.Lesson : null;
                if(action=="briar.read" || (lesson!=null && action!=null && lesson.Mode==Session.Study)) {
                    Play(Soundscape.Sound.Page,.46f);
                    nextEffect=Time.unscaledTime+4;
                    if(!Talking) Say(Line.Lesson,.45f);
                }
                if(action!=null && lesson!=null && lesson.Mode!=Session.Study && !Talking)
                    Say(Line.Lesson,.53f);
                if(action?.StartsWith("briar.cook.")==true) Play(Soundscape.Sound.Rustle,.42f);
                if(action=="briar.garden.water") Play(Soundscape.Sound.Splash,.37f);
                else if(action=="briar.apple" || action=="briar.harvest" || action?.StartsWith("briar.garden.")==true)
                    Play(Soundscape.Sound.Rustle,.52f);
                if((action=="singleBedSleep" || action==AtHome.Nap) && !Talking) Say(Line.Rest,.38f);
                if((action=="foodEat" || action=="briar.apple" || action=="briar.garden.eat" || action?.StartsWith("briar.picnic.")==true) && !Talking)
                    Say(Line.Taste,.46f);
                if((action=="briar.harvest" || action=="briar.garden.berry" || action=="briar.garden.water" || action=="briar.garden.pack") && !Talking)
                    Say(Line.Gather,.48f);
            }
            if(!paused && Time.unscaledTime>=nextEffect && (action=="briar.read" || action=="bathUse" || action=="shower" || action==AtHome.Brush)) {
                Play(action=="shower"?Soundscape.Sound.Splash:action=="briar.read"?Soundscape.Sound.Page:Soundscape.Sound.Drip,.27f);
                nextEffect=Time.unscaledTime+3.1f+random.Next(4);
            }
            if(!paused && actor && contact && Time.unscaledTime>=nextFoot) {
                var at=actor.TilePosition;
                bool hard=PropertyController.Property.GetFloorTile(at.x,at.y);
                Play(hard?Soundscape.Sound.Clip:Soundscape.Sound.Pat,hard?.29f:.23f);
                nextFoot=Time.unscaledTime+.112f;
                Footfalls++;
            }
            var cam=Camera.main;
            if(cam) {
                var pos=cam.WorldToViewportPoint((actor?actor.model.position:transform.position)+Vector3.up*.71f);
                float pan=Mathf.Clamp((pos.x-.5f)*1.5f,-.76f,.76f);
                speech.panStereo=pan;
                effect.panStereo=pan;
                float distance=Mathf.Max(Mathf.Abs(pos.x-.5f),Mathf.Abs(pos.y-.5f));
                float fade=Mathf.InverseLerp(.98f,.39f,distance);
                ClassicSoundMix.SetSourceGain(effect,fade);
                speech.mute=!audition && fade<.01f;
                if(Talking) ClassicSoundMix.SetSourceGain(speech,voiceLevel*(audition?1:fade));
            }
            float target=0;
            if(speech.isPlaying && take!=null) {
                int frame=Mathf.Clamp((int)(speech.time*60f),0,take.mouth.Length-1);
                target=take.mouth[frame];
            }
            if(!held) Mouth=Mathf.MoveTowards(Mouth,target,Time.unscaledDeltaTime*17f);
        }


        private void Play(Soundscape.Sound kind,float volume) {
            effect.pitch=.88f+(float)random.NextDouble()*.22f;
            effect.PlayOneShot(Soundscape.Get(kind),volume);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Controllers.Singletons;
using UnityEngine;

namespace Briar {
    // Small original scores and sound effects for a checkout with no external content.
    internal static class VillageSound {
        private const int Rate = 22050;
        private static readonly Dictionary<SoundType,AudioClip> Effects = new Dictionary<SoundType,AudioClip>();
        private static readonly int[] Roots = { 48, 45, 41, 43, 40, 45, 41, 43 };
        private static readonly int[] Tune = {
            72,76,79,81, 79,76,72,69, 72,77,76,72, 71,74,79,67,
            71,76,79,76, 72,69,64,69, 77,76,72,69, 67,71,74,79
        };

        // Use a damped oscillator to keep both synthesis time and sample peaks small.
        private static void Note(float[] data,float at,int note,float length,float level,float tone=1) {
            float angle = 2*Mathf.PI*440*Mathf.Pow(2,(note-69)/12f)*tone/Rate;
            float fall = Mathf.Exp(-6f/(Rate*length));
            float a = 2*fall*Mathf.Cos(angle), b = fall*fall;
            float prev = -Mathf.Sin(angle)*level, sample = 0;
            int start = Mathf.RoundToInt(at*Rate), end = Mathf.Min(data.Length,start+(int)(Rate*length));
            for (int i=start; i<end; i++) {
                data[i] += sample * Mathf.Min(1, Mathf.Min((i-start)/110f, (end-i)/128f));
                float next = a*sample-b*prev;
                prev=sample;
                sample=next;
            }
        }

        private static AudioClip Clip(string name,float[] samples) {
            var clip=AudioClip.Create(name,samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        internal static AudioClip Cue(SoundType key) {
            if (Effects.TryGetValue(key,out var clip) && clip) return clip;
            int pitch = key==SoundType.Deny ? 46 : key==SoundType.PlaceWall ? 52 :
                key==SoundType.PlaceFloor ? 57 : key==SoundType.Rotate ? 71 : key==SoundType.Sell ? 79 :
                key==SoundType.Buy || key==SoundType.QueueAdded ? 74 : key==SoundType.Woosh ? 55 : 67;
            var samples = new float[Rate/4];
            Note(samples,0,pitch,.112f,.12f);
            Note(samples,0,pitch+12,.053f,.043f,1.008f);
            if (key==SoundType.Deny || key==SoundType.QueueRemoved || key==SoundType.Sell)
                Note(samples,.078f,pitch-5,.147f,.08f);
            if (key==SoundType.Buy || key==SoundType.Place || key==SoundType.QueueAdded || key==SoundType.PieSelect)
                Note(samples,.069f,pitch+7,.156f,.081f);
            Effects[key]=Clip("Orchard "+key,samples);
            return Effects[key];
        }

        internal static void AddMusic(Dictionary<string,AudioClip> clips) {
            void Add(string group,string title,float beat,int shift,int variation) {
                if (clips.Keys.Any(key=>key.StartsWith("Music/"+group+"/"))) return;
                var song = new float[Mathf.CeilToInt(64*beat*Rate)];
                for(int bar=0;bar<16;bar++) {
                    int root=Roots[bar%8]+shift;
                    if (bar==15) root=48+shift;
                    float t=bar*4*beat;
                    Note(song,t,root,beat*3.5f,.081f);
                    Note(song,t+beat*2,root+7,beat*1.95f,.046f);
                    for (int i=0;i<4;i++) {
                        if (bar==15 && i>0) break;
                        int index=bar%8*4+(variation==1?3-i:i);
                        int pitch=bar==15 ? 72+shift : Tune[index]+shift;
                        float start=t+beat*(i+(i%2==1?.065f:0));
                        float level=i%2==0?.058f:.039f;
                        Note(song,start,pitch,2.1f*beat,level);
                        Note(song,start,pitch+12,1.3f*beat,.28f*level,1.001f);
                        if ((bar>=8 || variation==2) && i%2==0)
                            Note(song,start+beat*.55f,root+19,beat*1.42f,.026f);
                        if (variation==2) Note(song,start,root-12,beat*.68f,.08f);
                    }
                }
                clips["Music/"+group+"/"+title]=Clip(title,song);
            }
            Add("Buy","Acorn Market",.38f,2,0);
            Add("Build","Turning Oak",.46f,-3,1);
            if (!clips.Keys.Any(key=>key.StartsWith("Music/Radio/")))
                Add("Radio/Orchard","Orchard Hop",.326f,5,2);
        }
    }
}

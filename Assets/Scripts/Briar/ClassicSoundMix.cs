using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Briar {
    // Original sound options: effects, music and voices have independent gains.
    // Keep an unmixed gain for sources whose distance/ambience level changes.
    public static class ClassicSoundMix {
        private sealed class Channel { public int kind; public float gain; }
        private static readonly string[] Keys={"Briar.Sound.FX","Briar.Sound.Music","Briar.Sound.Vox"};
        private static readonly float[] levels={Read(0),Read(1),Read(2)};
        private static readonly Dictionary<AudioSource,Channel> sources=new Dictionary<AudioSource,Channel>();

        private static float Read(int channel) {
            float value=PlayerPrefs.GetFloat(Keys[channel],1);
            return float.IsNaN(value)||float.IsInfinity(value)?1:Mathf.Clamp01(value);
        }
        private static void Check(int channel) {
            if(channel<0||channel>=3)throw new ArgumentOutOfRangeException(nameof(channel));
        }
        public static float GetVolume(int channel) {Check(channel);return levels[channel];}

        public static void SetVolume(int channel,float value,bool persist=true) {
            Check(channel);
            if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentOutOfRangeException(nameof(value));
            levels[channel]=Mathf.Clamp01(value);
            RemoveDestroyed();
            foreach(var pair in sources)
                if(pair.Value.kind==channel)pair.Key.volume=pair.Value.gain*levels[channel];
            if(persist) {PlayerPrefs.SetFloat(Keys[channel],levels[channel]);PlayerPrefs.Save();}
        }

        public static void Bind(AudioSource source,int channel) {
            if(!source)return;
            Check(channel);RemoveDestroyed();
            if(!sources.TryGetValue(source,out var entry)) {
                entry=new Channel {gain=source.volume};sources.Add(source,entry);
            }
            entry.kind=channel;
            source.volume=entry.gain*levels[channel];
        }

        public static float SourceGain(AudioSource source) =>
            source&&sources.TryGetValue(source,out var entry)?entry.gain:source?source.volume:0;

        public static void SetSourceGain(AudioSource source,float value) {
            if(!source)return;
            if(!sources.TryGetValue(source,out var entry)) {
                Bind(source,0);entry=sources[source];
            }
            entry.gain=Mathf.Clamp01(value);
            source.volume=entry.gain*levels[entry.kind];
        }

        private static void RemoveDestroyed() {
            foreach(var source in sources.Keys.Where(source=>!source).ToArray())sources.Remove(source);
        }
    }
}

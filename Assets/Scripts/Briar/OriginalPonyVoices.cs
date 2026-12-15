using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace Briar {
    // Private local recordings live in the shared Content tree, outside Resources
    // and source control. A character can only use its explicit appearance bank.
    internal static class OriginalPonyVoices {
        [Serializable] internal sealed class Manifest {
            public int schema;
            public string language;
            public Entry[] clips;
        }
        [Serializable] internal sealed class Entry {
            public int appearance;
            public string line;
            public string file;
            public string sha256;
        }
        private const int Lines = 16;
        private static readonly AudioClip[][][] Banks = new AudioClip[7][][];
        private static readonly bool[] Loaded = new bool[7];
        internal static string Root => Path.Combine(Application.dataPath,"Content","OriginalVoices","de");
        private static readonly string[] Names = {
            "", "Twilight Sparkle", "Applejack", "Rainbow Dash", "Rarity", "Fluttershy", "Pinkie Pie"
        };
        internal static string Name(int appearance) =>
            appearance>0 && appearance<Names.Length ? Names[appearance] : "";
        internal static AudioClip[][] Load(int appearance) {
            if(appearance<1 || appearance>=Banks.Length) return null;
            if(Loaded[appearance]) return Banks[appearance];
            Loaded[appearance]=true;
            Banks[appearance]=Read(Root,appearance);
            return Banks[appearance];
        }

        // Accept a complete, hash-verified mono PCM take. Missing expressions stay
        // silent; they never borrow another pony's voice or an unrelated sentence.
        internal static AudioClip[][] Read(string root,int appearance) {
            if(appearance<1 || appearance>=Banks.Length) return null;
            var result=new AudioClip[Lines][];
            var lists=new System.Collections.Generic.List<AudioClip>[Lines];
            try {
                string manifest=Path.Combine(root,"voicepack.json");
                if(!File.Exists(manifest)) return null;
                if(new FileInfo(manifest).Length>65536) return null;
                var pack=JsonUtility.FromJson<Manifest>(File.ReadAllText(manifest));
                if(pack==null || pack.schema!=1 || pack.language!="de" ||
                   pack.clips==null || pack.clips.Length>128) return null;
                foreach(var entry in pack.clips) {
                    if(entry==null || entry.appearance!=appearance ||
                       !Enum.TryParse(entry.line,false,out OrchardVoice.Line line) ||
                       (int)line<0 || (int)line>=Lines || !SafeName(entry.file) ||
                       !HexHash(entry.sha256)) continue;
                    int group=(int)line;
                    if(lists[group]!=null && lists[group].Count>=8) continue;
                    string path=Path.Combine(root,entry.file);
                    if(!File.Exists(path)) continue;
                    long size=new FileInfo(path).Length;
                    if(size<44 || size>800000) continue;
                    byte[] data=File.ReadAllBytes(path);
                    using(var digest=SHA256.Create()) {
                        string hash=BitConverter.ToString(digest.ComputeHash(data)).Replace("-","").ToLowerInvariant();
                        if(!string.Equals(hash,entry.sha256,StringComparison.OrdinalIgnoreCase)) continue;
                    }
                    var clip=Decode(data,Name(appearance)+" "+entry.line+" "+entry.file);
                    if(!clip) continue;
                    if(lists[group]==null) lists[group]=new System.Collections.Generic.List<AudioClip>();
                    lists[group].Add(clip);
                }
                bool any=false;
                for(int i=0;i<Lines;i++) if(lists[i]!=null) { result[i]=lists[i].ToArray(); any=true; }
                return any ? result : null;
            } catch(Exception error) when(error is IOException || error is UnauthorizedAccessException ||
                error is ArgumentException || error is System.Security.SecurityException) {
                for(int i=0;i<Lines;i++) if(lists[i]!=null)
                    foreach(var clip in lists[i]) if(clip) UnityEngine.Object.Destroy(clip);
                Debug.LogWarning("Original pony voice pack could not be read: "+error.GetType().Name);
                return null;
            }
        }
        private static bool SafeName(string name) {
            if(string.IsNullOrEmpty(name) || name.Length>96 || !name.EndsWith(".wav",StringComparison.Ordinal)) return false;
            foreach(char c in name) if(!(c>='a'&&c<='z') && !(c>='A'&&c<='Z') &&
                !(c>='0'&&c<='9') && c!='_' && c!='-' && c!='.') return false;
            return name.IndexOf("..",StringComparison.Ordinal)<0 && Path.GetFileName(name)==name;
        }
        private static bool HexHash(string value) {
            if(value==null || value.Length!=64) return false;
            foreach(char c in value) if(!(c>='0'&&c<='9') && !(c>='a'&&c<='f') && !(c>='A'&&c<='F')) return false;
            return true;
        }
        private static int U16(byte[] b,int at) => b[at] | b[at+1]<<8;
        private static uint U32(byte[] b,int at) => (uint)(b[at] | b[at+1]<<8 | b[at+2]<<16 | b[at+3]<<24);
        private static bool Tag(byte[] b,int at,string value) {
            if(at<0 || at+value.Length>b.Length) return false;
            for(int i=0;i<value.Length;i++) if(b[at+i]!=value[i]) return false;
            return true;
        }
        internal static AudioClip Decode(byte[] bytes,string name) {
            if(bytes==null || bytes.Length<44 || !Tag(bytes,0,"RIFF") || !Tag(bytes,8,"WAVE") ||
               U32(bytes,4)!=bytes.Length-8) return null;
            int rate=0,offset=0,length=0;
            for(int at=12;at+8<=bytes.Length;) {
                uint size=U32(bytes,at+4);
                if(size>bytes.Length-at-8) return null;
                int count=(int)size;
                if(Tag(bytes,at,"fmt ")) {
                    if(count<16 || U16(bytes,at+8)!=1 || U16(bytes,at+10)!=1 ||
                       U16(bytes,at+20)!=2 || U16(bytes,at+22)!=16) return null;
                    uint hz=U32(bytes,at+12);
                    if(hz<16000 || hz>48000 || U32(bytes,at+16)!=hz*2) return null;
                    rate=(int)hz;
                } else if(Tag(bytes,at,"data")) { offset=at+8; length=count; }
                at+=8+count+(count&1);
            }
            if(rate==0 || offset==0 || length%2!=0 || length<rate/4 || length>rate*16) return null;
            var samples=new float[length/2];
            float peak=0;
            for(int i=0;i<samples.Length;i++) {
                samples[i]=(short)U16(bytes,offset+i*2)/32768f;
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            if(peak<.001f) return null;
            var sound=AudioClip.Create(name,samples.Length,1,rate,false);
            if(sound.SetData(samples,0)) return sound;
            UnityEngine.Object.Destroy(sound);
            return null;
        }
    }
}

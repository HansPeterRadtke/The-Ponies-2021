using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

public sealed class OriginalPonyVoiceTests {
    private static Type Loader => typeof(Briar.OrchardVoice).Assembly.GetType("Briar.OriginalPonyVoices",true);
    private static object Call(string method,params object[] args) =>
        Loader.GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);

    private static byte[] Wave() {
        const int rate=24000,count=6000;
        using(var stream=new MemoryStream())
        using(var writer=new BinaryWriter(stream)) {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36+count*2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate*2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count*2);
            for(int i=0;i<count;i++) writer.Write((short)(Math.Sin(i*2*Math.PI*240/rate)*12000));
            return stream.ToArray();
        }
    }
    private static string Hash(byte[] bytes) {
        using(var hash=SHA256.Create())
            return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    private static void Release(AudioClip[][] groups) {
        if(groups==null) return;
        foreach(var group in groups) if(group!=null)
            foreach(var clip in group) if(clip) UnityEngine.Object.DestroyImmediate(clip);
    }

    [Test]
    public void MonoRecordingKeepsItsRateDurationAndSamples() {
        var clip=(AudioClip)Call("Decode",Wave(),"Fixture");
        try {
            Assert.NotNull(clip);
            Assert.AreEqual(1,clip.channels);
            Assert.AreEqual(24000,clip.frequency);
            Assert.AreEqual(6000,clip.samples);
            var pcm=new float[6000];
            Assert.IsTrue(clip.GetData(pcm,0));
            Assert.That(pcm[25],Is.EqualTo(12000f/32768f).Within(.0001f));
        } finally { if(clip) UnityEngine.Object.DestroyImmediate(clip); }
    }

    [TestCase("truncated")]
    [TestCase("stereo")]
    [TestCase("float")]
    [TestCase("silence")]
    public void UnsupportedOrDamagedRecordingsStaySilent(string damage) {
        byte[] bytes=Wave();
        if(damage=="truncated") Array.Resize(ref bytes,bytes.Length-1);
        if(damage=="stereo") bytes[22]=2;
        if(damage=="float") bytes[20]=3;
        if(damage=="silence") Array.Clear(bytes,44,bytes.Length-44);
        Assert.IsNull(Call("Decode",bytes,"Damaged"));
    }

    [Test]
    public void ManifestKeepsCharactersSeparateAndRejectsChangedBytes() {
        string root=Path.Combine(Path.GetTempPath(),"ponies-voices-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        AudioClip[][] first=null,second=null;
        try {
            byte[] wave=Wave();
            File.WriteAllBytes(Path.Combine(root,"fixture.wav"),wave);
            string json="{\"schema\":1,\"language\":\"de\",\"clips\":["+
                "{\"appearance\":1,\"line\":\"Hello\",\"file\":\"fixture.wav\",\"sha256\":\""+Hash(wave)+"\"},"+
                "{\"appearance\":2,\"line\":\"Answer\",\"file\":\"fixture.wav\",\"sha256\":\""+Hash(wave)+"\"}]}";
            File.WriteAllText(Path.Combine(root,"voicepack.json"),json);
            first=(AudioClip[][])Call("Read",root,1);
            second=(AudioClip[][])Call("Read",root,2);
            Assert.NotNull(first[0]); Assert.IsNull(first[1]);
            Assert.IsNull(second[0]); Assert.NotNull(second[1]);
            Assert.IsNull(Call("Read",root,3));
            wave[60]^=1;
            File.WriteAllBytes(Path.Combine(root,"fixture.wav"),wave);
            Assert.IsNull(Call("Read",root,1),"A changed recording must not be used under an old identity receipt.");
        } finally {
            Release(first); Release(second);
            if(Directory.Exists(root)) Directory.Delete(root,true);
        }
    }

    [Test]
    public void MissingPackAndEscapingFileNamesStaySilent() {
        string root=Path.Combine(Path.GetTempPath(),"ponies-voices-"+Guid.NewGuid().ToString("N"));
        Assert.IsNull(Call("Read",root,1));
        Directory.CreateDirectory(root);
        try {
            string json="{\"schema\":1,\"language\":\"de\",\"clips\":[{\"appearance\":1,\"line\":\"Hello\",\"file\":\"../fixture.wav\",\"sha256\":\""+Hash(Wave())+"\"}]}";
            File.WriteAllText(Path.Combine(root,"voicepack.json"),json);
            Assert.IsNull(Call("Read",root,1));
            Assert.IsNull(Call("Read",root,0));
            Assert.IsNull(Call("Read",root,7));
        } finally { Directory.Delete(root,true); }
    }
}

using System;
using Briar;
using Model.Ponies;
using NUnit.Framework;
using UnityEngine;

namespace ThePonies.Tests {
    public class OriginalPonyAppearanceTests {
        private GameObject holder;
        private Pony pony;
        private HomeLife life;

        private void Resident(PonyRace race) {
            holder=new GameObject("Appearance fixture");
            holder.SetActive(false);
            pony=holder.AddComponent<Pony>();
            pony.race=race;
            pony.uuid=new Guid("df15e03a-e40e-4efb-925b-4788461c1c23");
            pony.ponyName="My saved resident";
            life=new HomeLife(pony);
        }
        [TearDown] public void Cleanup() {if(holder) UnityEngine.Object.DestroyImmediate(holder);}

        [Test]
        public void LegacySaveRetainsSpeciesNameColoursAndNoAssumedCharacter() {
            Resident(PonyRace.Pegasus);
            var old=JsonUtility.FromJson<LifeRecord>("{\"palette\":4,\"accessory\":5,\"nature\":2,\"paint\":{\"coat\":14724594,\"mane\":3754115,\"stripe\":7692185,\"scarf\":16407201}}");
            // These are actual allowed palette RGBs rather than a new colour index.
            old.paint=new CoatPaint{coat=0xe0adf2,mane=0x394883,stripe=0x753f99,scarf=0xfa5aa1};
            if(old.market==null) old.market=new MarketRecord();
            if(old.biography==null) old.biography="";
            life.Load(old);
            Assert.AreEqual(0,life.Appearance);
            Assert.AreEqual("",life.Biography);
            Assert.AreEqual(4,life.Palette);Assert.AreEqual(5,life.Accessory);
            Assert.AreEqual(PonyRace.Pegasus,pony.race);Assert.AreEqual("My saved resident",pony.ponyName);
            Assert.AreEqual(old.paint.coat,life.Colour(0));Assert.AreEqual(old.paint.mane,life.Colour(1));
            Assert.AreEqual(old.paint.stripe,life.Colour(2));Assert.AreEqual(old.paint.scarf,life.Colour(3));
            Assert.AreEqual(JsonUtility.ToJson(old),JsonUtility.ToJson(life.Save()));
        }

        [TestCase(OriginalPonies.Twilight,PonyRace.Unicorn,0xe0adf2,0x394883)]
        [TestCase(OriginalPonies.Applejack,PonyRace.EarthPony,0xfbc474,0xf7f1b5)]
        [TestCase(OriginalPonies.Rainbow,PonyRace.Pegasus,0xa9e4fb,0xfa585b)]
        [TestCase(OriginalPonies.Rarity,PonyRace.Unicorn,0xf2f3f8,0x7162b1)]
        [TestCase(OriginalPonies.Fluttershy,PonyRace.Pegasus,0xfaf5b4,0xf8c3df)]
        [TestCase(OriginalPonies.Pinkie,PonyRace.EarthPony,0xf9c4e0,0xf85aa1)]
        public void ExplicitOriginalPresetUsesSourceColoursAndRoundTrips(int appearance,PonyRace race,int coat,int mane) {
            Resident(race);
            Guid identity=pony.uuid;
            Assert.IsTrue(life.DressOriginal(appearance));
            Assert.AreEqual(appearance,life.Appearance);
            Assert.AreEqual(coat,life.Colour(0));Assert.AreEqual(mane,life.Colour(1));
            Assert.AreEqual(0,life.Accessory);
            life.Recolour(0,0xfaf5b4);
            string saved=JsonUtility.ToJson(life.Save());
            var restored=new HomeLife(pony);restored.Load(JsonUtility.FromJson<LifeRecord>(saved));
            Assert.AreEqual(appearance,restored.Appearance);Assert.AreEqual(0xfaf5b4,restored.Colour(0));
            Assert.AreEqual(saved,JsonUtility.ToJson(restored.Save()));
            Assert.AreEqual(identity,pony.uuid);Assert.AreEqual(race,pony.race);Assert.AreEqual("My saved resident",pony.ponyName);
        }

        [Test]
        public void InvalidOrIncompatiblePresetCannotSilentlyChangeAnExistingResident() {
            Resident(PonyRace.EarthPony);
            life.Load(new LifeRecord{palette=2,accessory=4,paint=new CoatPaint{coat=0xe0adf2}});
            string before=JsonUtility.ToJson(life.Save());
            foreach(int appearance in new[]{-1,7,OriginalPonies.Twilight,OriginalPonies.Rainbow}) {
                Assert.IsFalse(life.DressOriginal(appearance));
                Assert.AreEqual(before,JsonUtility.ToJson(life.Save()));
            }
            life.Load(new LifeRecord{appearance=OriginalPonies.Fluttershy,palette=2,paint=new CoatPaint{coat=0xe0adf2}});
            Assert.AreEqual(OriginalPonies.Custom,life.Appearance);Assert.AreEqual(PonyRace.EarthPony,pony.race);
            Assert.AreEqual(0xe0adf2,life.Colour(0));
        }

        [Test]
        public void BiographyPersistsLiteralTextWithoutChangingResidentIdentityOrAppearance() {
            Resident(PonyRace.Unicorn);
            life.DressOriginal(OriginalPonies.Rarity);
            const string text="A dressmaker.\nLoves <silk> & friends.\nKeeps her own story.";
            life.Biography=text;
            string saved=JsonUtility.ToJson(life.Save());
            var restored=new HomeLife(pony);restored.Load(JsonUtility.FromJson<LifeRecord>(saved));
            Assert.AreEqual(text,restored.Biography);
            Assert.AreEqual(OriginalPonies.Rarity,restored.Appearance);
            Assert.AreEqual("My saved resident",pony.ponyName);
            Assert.AreEqual(PonyRace.Unicorn,pony.race);
        }

        [Test]
        public void BiographyNormalizesLegacyNullAndBoundsPastedPlainText() {
            Resident(PonyRace.EarthPony);
            life.Load(new LifeRecord{biography=null});Assert.AreEqual("",life.Biography);
            life.Biography="First\r\nSecond\rThird\u0000\u001b\tLine";
            Assert.AreEqual("First\nSecond\nThird\tLine",life.Biography);
            life.Biography=new string('x',1100);
            Assert.AreEqual(1024,life.Biography.Length);
            life.Biography=new string('x',1023)+"\ud83d\udc34";
            Assert.AreEqual(1023,life.Biography.Length,"Length limiting must not retain half an emoji.");
            life.Biography=null;Assert.AreEqual("",life.Biography);
        }

        [Test]
        public void ReturningToCustomKeepsTheVisibleOriginalColoursAndUserOverrides() {
            Resident(PonyRace.Pegasus);
            Assert.IsTrue(life.DressOriginal(OriginalPonies.Fluttershy));
            life.Recolour(1,0x394883);
            int[] visible={life.Colour(0),life.Colour(1),life.Colour(2),life.Colour(3)};
            Assert.IsTrue(life.DressOriginal(OriginalPonies.Custom));
            Assert.AreEqual(0,life.Appearance);Assert.IsTrue(life.Paint.Custom);
            for(int i=0;i<visible.Length;i++)Assert.AreEqual(visible[i],life.Colour(i));
        }

        [Test]
        public void AccessoryAndColourEditsRetainExplicitIdentityUntilCustomPaletteIsSelected() {
            Resident(PonyRace.Unicorn);
            Assert.IsTrue(life.DressOriginal(OriginalPonies.Twilight));
            Assert.AreEqual(0x753f99,life.Colour(2));Assert.AreEqual(0xfa5aa1,life.Colour(3));
            life.Dress(life.Palette,4);
            Assert.AreEqual(OriginalPonies.Twilight,life.Appearance);
            life.Recolour(1,0x7162b1);
            Assert.AreEqual(OriginalPonies.Twilight,life.Appearance);Assert.AreEqual(0x7162b1,life.Colour(1));
            life.ResetColours();Assert.AreEqual(0x394883,life.Colour(1));
            life.Dress(2,4);
            Assert.AreEqual(OriginalPonies.Custom,life.Appearance);Assert.AreEqual(2,life.Palette);
            Assert.AreEqual(0xa9e4fb,life.Colour(0));
        }
    }
}

using System;
using System.Linq;
using Briar;
using Model.Data;
using Model.Ponies;
using NUnit.Framework;
using UnityEngine;

namespace ThePonies.Tests {
    public class SimsPersonalityTests {
        [Test] public void FiveIndependentTraitsUseTwentyFivePointsAndPermitUnspentPoints() {
            var profile=new SimsPersonality();Assert.IsTrue(profile.IsValid);Assert.AreEqual(25,profile.Points);Assert.AreEqual(0,profile.Remaining);
            CollectionAssert.AreEqual(new[]{5,5,5,5,5},Enumerable.Range(0,5).Select(i=>profile[i]));
            Assert.IsFalse(profile.TrySet(1,6));Assert.IsTrue(profile.TrySet(0,0));Assert.IsTrue(profile.TrySet(1,10));
            Assert.AreEqual(25,profile.Points);Assert.IsFalse(profile.TrySet(1,11));Assert.IsFalse(profile.TrySet(0,-1));Assert.IsFalse(profile.TrySet(5,0));
            for(int i=0;i<5;i++)Assert.IsTrue(profile.TrySet(i,0));
            Assert.IsTrue(profile.IsValid);Assert.AreEqual(0,profile.Points);Assert.AreEqual(25,profile.Remaining);
        }
        [Test] public void PersonalitySnapshotsAndJsonDoNotShareMutableDraftFields() {
            var original=new LifeRecord{nature=(int)Temperament.Scholar,personality=new SimsPersonality{Neat=0,Outgoing=10}};
            var snapshot=original.Snapshot();snapshot.personality.Outgoing=3;
            Assert.AreEqual(10,original.personality.Outgoing);
            var roundTrip=JsonUtility.FromJson<LifeRecord>(JsonUtility.ToJson(original));
            Assert.AreEqual(25,roundTrip.personality.Points);Assert.AreEqual(Temperament.Scholar,(Temperament)roundTrip.nature);
            roundTrip.personality.Neat=4;Assert.AreEqual(0,original.personality.Neat);
            var zero=new LifeRecord{personality=new SimsPersonality{Neat=0,Outgoing=0,Active=0,Playful=0,Nice=0}};
            var zeroRoundTrip=JsonUtility.FromJson<LifeRecord>(JsonUtility.ToJson(zero)).Snapshot();
            Assert.NotNull(zeroRoundTrip.personality);Assert.AreEqual(0,zeroRoundTrip.personality.Points);
            var legacyShell=new LifeRecord{personality=new SimsPersonality{Version=0,Neat=0,Outgoing=0,Active=0,Playful=0,Nice=0}};
            Assert.IsNull(legacyShell.Snapshot().personality);
            var family=HouseholdLibrary.ManeSix();family.ponies[0].homeLife.personality=null;
            var familyCopy=HouseholdLibrary.Copy(family);
            Assert.IsNull(familyCopy.ponies[0].homeLife.personality,"Nested family JSON must preserve a legacy opt-out.");
            Assert.AreEqual(25,familyCopy.ponies[1].homeLife.personality.Points);
        }
        [Test] public void LegacyNullStaysNullAndInvalidOptInCannotCorruptResident() {
            var holder=new GameObject("Personality fixture");holder.SetActive(false);
            try {
                var pony=holder.AddComponent<Pony>();pony.race=PonyRace.EarthPony;
                var life=new HomeLife(pony);life.Load(JsonUtility.FromJson<LifeRecord>("{\"nature\":2,\"palette\":3,\"biography\":\"A saved resident\"}"));
                Assert.IsNull(life.Personality);Assert.IsTrue(life.UsesLegacyTemperament);
                Assert.AreEqual(Temperament.Scholar,life.Nature);Assert.AreEqual("A saved resident",life.Biography);
                life.Load(JsonUtility.FromJson<LifeRecord>(JsonUtility.ToJson(life.Save())));
                Assert.IsNull(life.Personality,"Saving and reloading a legacy resident must not opt in to original traits.");
                Assert.IsFalse(life.SetPersonality(new SimsPersonality{Neat=10}));Assert.IsNull(life.Personality);
                var profile=new SimsPersonality();Assert.IsTrue(life.SetPersonality(profile));profile.Nice=0;
                Assert.AreEqual(5,life.Personality.Nice);var copy=life.Personality;copy.Neat=0;Assert.AreEqual(5,life.Personality.Neat);
                Assert.IsFalse(life.UsesLegacyTemperament);Assert.AreEqual(Temperament.Scholar,life.Nature);
                Assert.IsTrue(life.SetPersonality(null));Assert.IsTrue(life.UsesLegacyTemperament);Assert.IsNull(life.Save().personality);
            } finally {UnityEngine.Object.DestroyImmediate(holder);}
        }
        [Test] public void MalformedImportedProfileIsBoundedWithoutMutatingInput() {
            var holder=new GameObject("Imported personality fixture");holder.SetActive(false);
            try {
                var pony=holder.AddComponent<Pony>();var life=new HomeLife(pony);
                var record=new LifeRecord{personality=new SimsPersonality{Neat=int.MaxValue,Outgoing=15,Active=10,Playful=10,Nice=-7}};
                life.Load(record);Assert.IsTrue(life.Personality.IsValid);Assert.AreEqual(25,life.Personality.Points);
                Assert.AreEqual(int.MaxValue,record.personality.Neat);Assert.AreEqual(-7,record.personality.Nice);
            } finally {UnityEngine.Object.DestroyImmediate(holder);}
        }
        [Test] public void PersonalityChangesRelevantNeedDecayAndBalancedProfilePreservesBaseline() {
            Needs Need()=>new Needs(.8f,.8f,.8f,.8f,.8f,.8f,.8f,.8f);
            var legacy=Need();var balanced=Need();legacy.ApplyDecay();balanced.ApplyDecay(new SimsPersonality());
            Assert.AreEqual(JsonUtility.ToJson(legacy.GetNeedsData()),JsonUtility.ToJson(balanced.GetNeedsData()));
            var outgoing=Need();outgoing.ApplyDecay(new SimsPersonality{Neat=0,Outgoing=10});
            Assert.Less(outgoing.Social,legacy.Social);Assert.AreEqual(legacy.Fun,outgoing.Fun);Assert.AreEqual(legacy.Hunger,outgoing.Hunger);
            var playful=Need();playful.ApplyDecay(new SimsPersonality{Neat=0,Playful=10});Assert.Less(playful.Fun,legacy.Fun);
            var active=Need();active.ApplyDecay(new SimsPersonality{Neat=0,Active=10});Assert.Greater(active.Comfort,legacy.Comfort);
        }
        [Test] public void OnlyDocumentedSkillsAccelerateAndPreferencesDoNotInventTrainingAutonomy() {
            var profile=new SimsPersonality{Neat=0,Outgoing=0,Active=10,Playful=10,Nice=5};Assert.IsTrue(profile.IsValid);
            Assert.Greater(profile.SkillMultiplier(Skill.Body),1);Assert.Greater(profile.SkillMultiplier(Skill.Creativity),1);
            Assert.Less(profile.SkillMultiplier(Skill.Charisma),1);
            foreach(var skill in new[]{Skill.Cooking,Skill.Mechanical,Skill.Logic})Assert.AreEqual(1,profile.SkillMultiplier(skill));
            Assert.Greater(profile.AutonomyModifier("classic.basketball.play"),0);Assert.Less(profile.AutonomyModifier("foodCleanUp"),0);
            Assert.AreEqual(0,profile.AutonomyModifier("briar.skill.3"));Assert.AreEqual(0,profile.AutonomyModifier(ChessBoard.ActionId));
            var nice=new SimsPersonality{Neat=0,Nice=10};var grouchy=new SimsPersonality{Nice=0};
            Assert.Greater(nice.FriendlyResponse,grouchy.FriendlyResponse);
        }
        [Test] public void NewManeSixProfilesAreIndependentAndFamilyValidationRejectsOverspending() {
            var family=HouseholdLibrary.ManeSix();Assert.IsNull(HouseholdLibrary.ValidationError(family));
            Assert.AreEqual(6,family.ponies.Length);
            foreach(var pony in family.ponies){Assert.NotNull(pony.homeLife.personality);Assert.AreEqual(25,pony.homeLife.personality.Points);}
            family.ponies[0].homeLife.personality.Neat=6;Assert.NotNull(HouseholdLibrary.ValidationError(family));
            Assert.AreEqual(5,family.ponies[1].homeLife.personality.Neat);
            family.ponies[0].homeLife.personality.Neat=0;Assert.IsNull(HouseholdLibrary.ValidationError(family));
        }
    }
}

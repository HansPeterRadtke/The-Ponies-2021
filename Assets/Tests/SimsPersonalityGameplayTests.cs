using System.Collections;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Model.Actions;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ThePonies.Tests {
    public class SimsPersonalityGameplayTests {
        [UnityTest]
        public IEnumerator ResidentUsesPersonalityDecayAndFractionalSkillTrainingSurvivesActionSave() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run gameplay fixtures with an isolated, unsaved starter lot.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");yield return Scene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();yield return Scene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);
            Assert.IsTrue(actor.life.SetPersonality(new SimsPersonality{Neat=0,Outgoing=10}));Assert.IsTrue(peer.life.SetPersonality(null));
            actor.needs.SetAll(.82f);peer.needs.SetAll(.82f);actor.OnTick();peer.OnTick();
            Assert.Less(actor.needs.Social,peer.needs.Social);Assert.AreEqual(actor.needs.Hunger,peer.needs.Hunger);
            var preset=FurniturePresets.Instance.GetFurniturePreset(new System.Guid("ac5f7c09-d2c3-4013-b7ba-000000000043"));
            var machine=lot.PlacePropertyObject(lot.GetTerrainTile(20,20),ObjectRotation.NorthWest,preset);
            actor.TilePosition=new Vector2Int(20,22);actor.needs.SetAll(.82f);
            Assert.IsTrue(actor.life.SetPersonality(new SimsPersonality{Neat=4,Active=6}));
            int before=actor.skills[Skill.Body].xp;
            var training=machine.GetActions(actor,false).OfType<Lessons.Training>().Single(a=>a.Subject==Skill.Body);
            actor.QueueActionFirst(training);actor.OnTick();actor.OnTick();
            Assert.AreEqual(40,training.data.GetInt("skillFraction",0));
            var saved=actor.GetGamePonyData().actionQueue.Single();var loaded=ActionManager.LoadFromData(actor,saved,lot) as Lessons.Training;
            Assert.NotNull(loaded);Assert.AreEqual(40,loaded.data.GetInt("skillFraction",0));
            actor.CancelAction(training);actor.OnTick();actor.QueueActionFirst(loaded);
            for(int i=0;i<3;i++)actor.OnTick();
            Assert.AreEqual(11,actor.skills[Skill.Body].xp-before);Assert.AreEqual(0,loaded.data.GetInt("skillFraction",-1));
            Assert.AreEqual(25,actor.GetGamePonyData().homeLife.personality.Points);
            actor.CancelAction(loaded);actor.OnTick();Assert.IsEmpty(machine.users);
        }
        [UnityTest]
        public IEnumerator SewingRespectsMoodAndPlayfulnessAndRetainsFractionalExperienceAcrossSave() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run gameplay fixtures with an isolated, unsaved starter lot.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");yield return Scene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();yield return Scene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var preset=FurniturePresets.Instance.GetFurniturePreset(new System.Guid("ac5f7c09-d2c3-4013-b7ba-000000000101"));
            var machine=lot.PlacePropertyObject(lot.GetTerrainTile(20,20),ObjectRotation.NorthWest,preset);
            actor.TilePosition=new Vector2Int(20,21);actor.needs.SetAll(.82f);
            Assert.IsTrue(actor.life.SetPersonality(new SimsPersonality{Neat=4,Playful=6}));
            int before=actor.skills[Skill.Creativity].xp;
            var sewing=machine.GetActions(actor,false).OfType<PonyActivities.Use>().Single(a=>a.identifier==PonyActivities.Sew);
            actor.QueueActionFirst(sewing);actor.OnTick();actor.OnTick();
            Assert.AreEqual(2,actor.skills[Skill.Creativity].xp-before);Assert.AreEqual(20,sewing.data.GetInt("skillFraction",0));
            var saved=actor.GetGamePonyData().actionQueue.Single();
            var resumed=ActionManager.LoadFromData(actor,saved,lot) as PonyActivities.Use;
            Assert.NotNull(resumed);Assert.AreEqual(20,resumed.data.GetInt("skillFraction",0));
            actor.CancelAction(sewing);actor.OnTick();actor.QueueActionFirst(resumed);
            for(int i=0;i<3;i++)actor.OnTick();
            Assert.AreEqual(5,actor.skills[Skill.Creativity].xp-before);Assert.AreEqual(50,resumed.data.GetInt("skillFraction",0));
            actor.needs.SetAll(.20f);actor.OnTick();actor.OnTick();
            Assert.IsFalse(resumed.finished);Assert.Less(actor.needs.GetMood(),.25f);
            Assert.AreEqual(5,actor.skills[Skill.Creativity].xp-before,"A bad mood must pause sewing skill gain.");
            Assert.AreEqual(50,resumed.data.GetInt("skillFraction",0),"A bad mood must retain previously earned fractions.");
            actor.needs.SetAll(.82f);for(int i=0;i<5;i++)actor.OnTick();
            Assert.AreEqual(11,actor.skills[Skill.Creativity].xp-before);Assert.AreEqual(0,resumed.data.GetInt("skillFraction",-1));
            actor.CancelAction(resumed);actor.OnTick();Assert.IsEmpty(machine.users);
        }
        private static IEnumerator Scene(string name) {
            float until=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!=name && Time.realtimeSinceStartup<until)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);yield return null;
        }
    }
}

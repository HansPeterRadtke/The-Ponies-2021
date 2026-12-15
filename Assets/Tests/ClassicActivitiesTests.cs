using System.Collections;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Controllers.Global;
using Controllers.Global.Settings;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ThePonies.Tests {
    public class ClassicActivitiesTests {
        private static IEnumerator OpenLot() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run gameplay fixtures with an isolated, unsaved starter lot.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");yield return Scene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();yield return Scene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
        }
        private static IEnumerator Scene(string name) {
            float until=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!=name && Time.realtimeSinceStartup<until)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);yield return null;
        }
        private static FurniturePreset Preset(int id) => FurniturePresets.Instance.GetFurniturePreset(new System.Guid("ac5f7c09-d2c3-4013-b7ba-"+id.ToString("D12")));
        private static PropertyObject Place(int id,int x,int y,ObjectRotation direction=ObjectRotation.NorthWest) =>
            PropertyController.Property.PlacePropertyObject(PropertyController.Property.GetTerrainTile(x,y),direction,Preset(id));
        private static ClassicActivities.Use Action(Pony p,PropertyObject target,string id) => target.GetActions(p,false).OfType<ClassicActivities.Use>().Single(a=>a.identifier==id);
        private static void Cancel(Pony p,PonyAction action) {p.CancelAction(action);p.OnTick();Assert.IsTrue(action.finished);}

        [UnityTest] public IEnumerator TelevisionSupportsTwoSeatedViewersAndTurnOffReleasesBoth() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);actor.needs.SetAll(.65f);peer.needs.SetAll(.65f);
            var television=Place(44,20,20);var first=Place(1,20,22,ObjectRotation.SouthEast);var second=Place(1,22,22,ObjectRotation.SouthEast);
            actor.TilePosition=new Vector2Int(19,22);peer.TilePosition=new Vector2Int(23,22);
            var watch=Action(actor,television,ClassicActivities.Watch);actor.QueueActionFirst(watch);actor.OnTick();
            Assert.IsTrue(watch.Seated);Assert.Contains(actor,first.users.ToArray());Assert.IsTrue(television.data.GetBool("classic.tv.on",false));
            var join=Action(peer,television,ClassicActivities.Watch);Assert.AreEqual("Join",join.name);peer.QueueActionFirst(join);peer.OnTick();
            Assert.IsTrue(join.Seated);Assert.AreEqual(2,television.users.Count);Assert.Contains(peer,second.users.ToArray());
            // A new order ends only this viewer's watch action before operating the set.
            var off=Action(actor,television,ClassicActivities.TelevisionOff);actor.QueueAction(off,PonyActionTrigger.Player);actor.OnTick();
            Assert.IsTrue(watch.finished);Assert.IsEmpty(first.users);Assert.Contains(peer,television.users.ToArray());
            actor.TilePosition=new Vector2Int(19,20);actor.OnTick();Assert.IsTrue(off.finished);Assert.IsFalse(television.data.GetBool("classic.tv.on",true));
            peer.OnTick();Assert.IsTrue(join.finished);Assert.IsEmpty(television.users);Assert.IsEmpty(second.users);
        }
        [UnityTest] public IEnumerator PlayerOrderedTelevisionKeepsOriginalChairsDespitePriorIdleTicksAndFullAutonomy() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);var settings=SettingsController.Instance;
            const string selectedKey="FreeWillSelectedPony",householdKey="FreeWillHousehold";
            var selectedBefore=settings.freeWillSelectedPony.Value;var householdBefore=settings.freeWillHousehold.Value;
            bool selectedPresent=PlayerPrefs.HasKey(selectedKey),householdPresent=PlayerPrefs.HasKey(householdKey);
            int selectedStored=PlayerPrefs.GetInt(selectedKey,0),householdStored=PlayerPrefs.GetInt(householdKey,0);
            try {
                // Setting.Value saves immediately. Change only the cached preferences and reload.
                PlayerPrefs.SetInt(selectedKey,(int)FreeWillOption.Full);PlayerPrefs.SetInt(householdKey,(int)FreeWillOption.Full);
                settings.freeWillSelectedPony.Load();settings.freeWillHousehold.Load();
                var television=Place(47,20,20);
                var first=Place(53,20,22,ObjectRotation.SouthEast);var second=Place(53,22,22,ObjectRotation.SouthEast);
                Place(53,26,22,ObjectRotation.SouthEast); // An available comfort alternative.
                actor.needs.SetAll(.98f);peer.needs.SetAll(.98f);
                for(int i=0;i<4;i++){actor.OnTick();peer.OnTick();}
                Assert.IsEmpty(actor.queuedActions);Assert.IsEmpty(peer.queuedActions);
                actor.TilePosition=new Vector2Int(19,22);peer.TilePosition=new Vector2Int(23,22);
                actor.needs.SetAll(.65f);peer.needs.SetAll(.65f);
                var watch=Action(actor,television,ClassicActivities.Watch);actor.QueueAction(watch,PonyActionTrigger.Player);actor.OnTick();
                var join=Action(peer,television,ClassicActivities.Watch);Assert.AreEqual("Join",join.name);
                peer.QueueAction(join,PonyActionTrigger.Player);peer.OnTick();
                for(int i=0;i<6;i++){actor.OnTick();peer.OnTick();}
                Assert.IsFalse(watch.finished);Assert.IsFalse(join.finished);
                Assert.IsTrue(watch.Seated);Assert.IsTrue(join.Seated);Assert.GreaterOrEqual(watch.Minutes,6);Assert.GreaterOrEqual(join.Minutes,6);
                Assert.AreSame(watch,actor.currentAction);Assert.AreSame(join,peer.currentAction);
                CollectionAssert.AreEqual(new PonyAction[]{watch},actor.queuedActions);
                CollectionAssert.AreEqual(new PonyAction[]{join},peer.queuedActions);
                Assert.Contains(actor,first.users.ToArray());Assert.Contains(peer,second.users.ToArray());Assert.AreEqual(2,television.users.Count);
                var off=Action(actor,television,ClassicActivities.TelevisionOff);actor.QueueAction(off,PonyActionTrigger.Player);actor.OnTick();
                Assert.IsTrue(watch.finished);Assert.IsEmpty(first.users);Assert.IsFalse(join.finished);
                actor.TilePosition=new Vector2Int(19,20);actor.OnTick();peer.OnTick();
                Assert.IsTrue(off.finished);Assert.IsTrue(join.finished);Assert.IsEmpty(television.users);Assert.IsEmpty(second.users);
            } finally {
                // Restore runtime values, then restore exact cached key presence/value; never Save().
                PlayerPrefs.SetInt(selectedKey,(int)selectedBefore);PlayerPrefs.SetInt(householdKey,(int)householdBefore);
                settings.freeWillSelectedPony.Load();settings.freeWillHousehold.Load();
                if(selectedPresent)PlayerPrefs.SetInt(selectedKey,selectedStored);else PlayerPrefs.DeleteKey(selectedKey);
                if(householdPresent)PlayerPrefs.SetInt(householdKey,householdStored);else PlayerPrefs.DeleteKey(householdKey);
            }
        }
        [UnityTest] public IEnumerator ComputerChairReservationSurvivesLoadAndCancellationWithoutGrantingSkill() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var table=Place(54,20,20);var computer=lot.PlacePropertyObject(table.SurfaceSlots[0],ObjectRotation.NorthWest,Preset(45));
            var seat=Place(1,20,21,ObjectRotation.SouthEast);actor.TilePosition=new Vector2Int(19,21);actor.needs.SetAll(.6f);
            int[] skills=actor.skills.Save().courses.Select(c=>c.xp).ToArray();
            var play=Action(actor,computer,ClassicActivities.Computer);actor.QueueActionFirst(play);actor.OnTick();
            Assert.IsTrue(play.Seated);Assert.Contains(actor,seat.users.ToArray());Assert.AreEqual(seat.TilePosition,actor.TilePosition);
            Assert.IsEmpty(table.users);Assert.IsFalse(table.Pickupable,"An occupied computer must keep its table in place.");
            var saved=actor.GetGamePonyData().actionQueue.Single();var loaded=ActionManager.LoadFromData(actor,saved,lot) as ClassicActivities.Use;
            Assert.NotNull(loaded);Assert.IsTrue(loaded.Seated);Assert.AreSame(computer,loaded.target);Assert.AreEqual(play.Minutes,loaded.Minutes);
            for(int i=0;i<5;i++)actor.OnTick();CollectionAssert.AreEqual(skills,actor.skills.Save().courses.Select(c=>c.xp));
            Cancel(actor,play);Assert.IsEmpty(seat.users);Assert.IsEmpty(computer.users);Assert.AreNotEqual(seat.TilePosition,actor.TilePosition);
            Assert.IsTrue(table.Pickupable,"The table becomes movable again after the computer is released.");
        }
        [UnityTest] public IEnumerator CountertopCoffeeRaisesEnergyLowersBladderAndRetainsNoSkillGain() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var counter=Place(56,20,20);var coffee=lot.PlacePropertyObject(counter.SurfaceSlots[0],ObjectRotation.NorthWest,Preset(46));
            actor.TilePosition=new Vector2Int(19,20);actor.needs.SetAll(.6f);float energy=actor.needs.Energy,bladder=actor.needs.Bladder;
            var use=Action(actor,coffee,ClassicActivities.Coffee);actor.QueueActionFirst(use);actor.OnTick();
            Assert.IsFalse(counter.Pickupable,"Brewing coffee must keep the supporting counter in place.");
            var saved=actor.GetGamePonyData().actionQueue.Single();var loaded=ActionManager.LoadFromData(actor,saved,lot) as ClassicActivities.Use;
            Assert.NotNull(loaded);Assert.AreSame(coffee,loaded.target);Assert.AreEqual(use.Minutes,loaded.Minutes);
            for(int i=1;i<8;i++)actor.OnTick();
            Assert.IsTrue(use.finished);Assert.Greater(actor.needs.Energy,energy);Assert.Less(actor.needs.Bladder,bladder);Assert.AreEqual(0,actor.skills.Total);
            Assert.IsEmpty(coffee.users);Assert.IsEmpty(counter.users);Assert.IsTrue(counter.Pickupable);
        }
        [UnityTest] public IEnumerator BasketballImprovesFunWithoutTrainingBodyAndStopsForQueuedOrder() {
            yield return OpenLot();var actor=HouseholdController.Instance.selectedPony;var basket=Place(49,20,20);
            actor.TilePosition=new Vector2Int(19,20);actor.needs.SetAll(.6f);float fun=actor.needs.Fun;int body=actor.skills[Skill.Body].xp;
            var use=Action(actor,basket,ClassicActivities.Basketball);actor.QueueActionFirst(use);
            for(int i=0;i<5;i++)actor.OnTick();Assert.Greater(actor.needs.Fun,fun);Assert.AreEqual(body,actor.skills[Skill.Body].xp);
            var next=Action(actor,basket,ClassicActivities.Basketball);actor.QueueAction(next,PonyActionTrigger.Player);actor.OnTick();
            Assert.IsTrue(use.finished);Assert.IsEmpty(basket.users);actor.CancelAction(next);
        }
        [UnityTest] public IEnumerator CanceledAndMissingObjectsReleaseChairsAndDoNotAwardConsumption() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var table=Place(54,20,20);var computer=lot.PlacePropertyObject(table.SurfaceSlots[0],ObjectRotation.NorthWest,Preset(45));
            var seat=Place(1,20,21,ObjectRotation.SouthEast);actor.TilePosition=new Vector2Int(19,21);actor.needs.SetAll(.6f);
            var play=Action(actor,computer,ClassicActivities.Computer);actor.QueueActionFirst(play);actor.OnTick();Assert.IsTrue(play.Seated);
            lot.RemovePropertyObject(computer);actor.OnTick();
            Assert.IsTrue(play.finished);Assert.IsEmpty(seat.users);Assert.AreNotEqual(seat.TilePosition,actor.TilePosition);
            yield return null;
            var counter=Place(56,24,20);var coffee=lot.PlacePropertyObject(counter.SurfaceSlots[0],ObjectRotation.NorthWest,Preset(46));
            actor.TilePosition=new Vector2Int(23,20);var drink=Action(actor,coffee,ClassicActivities.Coffee);
            actor.QueueActionFirst(drink);actor.OnTick();float energy=actor.needs.Energy;
            Cancel(actor,drink);Assert.LessOrEqual(actor.needs.Energy,energy);Assert.IsEmpty(coffee.users);
        }
    }
}

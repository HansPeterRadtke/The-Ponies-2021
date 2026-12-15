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
    public class ClassicCleanupTests {
        [UnityTest]
        public IEnumerator SavedDishCleanupRevalidatesBusyCountertopSinkAndReleasesItOnCancelAndCompletion() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run gameplay fixtures with an isolated, unsaved starter lot.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");yield return Scene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();yield return Scene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);actor.needs.SetAll(.65f);peer.needs.SetAll(.65f);
            FurniturePreset Preset(int id)=>FurniturePresets.Instance.GetFurniturePreset(new System.Guid("ac5f7c09-d2c3-4013-b7ba-"+id.ToString("D12")));
            var counter=lot.PlacePropertyObject(lot.GetTerrainTile(20,20),ObjectRotation.NorthWest,Preset(56));
            var sink=lot.PlacePropertyObject(counter.SurfaceSlots[0],ObjectRotation.NorthWest,Preset(59));
            var food=FurniturePresets.Instance.GetFurniturePresets(ObjectCategory.None).Single(p=>p.Type=="food");
            var plate=lot.PlacePropertyObject(lot.GetTerrainTile(19,21),ObjectRotation.NorthWest,food);
            plate.data.Put("foodLeft",0f);int plateId=plate.id;
            actor.TilePosition=new Vector2Int(20,21);peer.TilePosition=new Vector2Int(20,21);
            var cleanup=plate.GetActions(actor,true).Single(a=>a.identifier=="foodCleanUp");
            cleanup.data.Put("destination",sink);actor.PickUp(plate);
            var restored=ActionManager.LoadFromData(actor,cleanup.GetData(),lot);
            var washing=sink.GetActions(peer,false).Single(a=>a.identifier==ClassicActivities.Wash);
            peer.QueueActionFirst(washing);peer.OnTick();Assert.Contains(peer,sink.users.ToArray());
            actor.QueueActionFirst(restored);actor.OnTick();
            Assert.IsFalse(restored.finished);Assert.AreSame(plate,actor.HoofSlot.SlotObject);
            Assert.IsNull(restored.data.GetPropertyObjectOrNull("destination"));
            Assert.IsFalse(sink.users.Contains(actor));Assert.Contains(peer,sink.users.ToArray());
            Assert.IsTrue(lot.propertyObjects.ContainsKey(plateId));
            peer.CancelAction(washing);peer.OnTick();Assert.IsEmpty(sink.users);
            actor.OnTick();actor.OnTick();
            Assert.Contains(actor,sink.users.ToArray());Assert.IsEmpty(counter.users);
            Assert.AreEqual(2,restored.data.GetInt("washTicks",0));Assert.IsFalse(counter.Pickupable);
            // Build mode can block the front while the dish is being washed.
            var wall=lot.PlaceWall(20,21,WallDirection.NorthEast,false);
            actor.OnTick();
            Assert.IsEmpty(sink.users,"An abandoned sink must release its reservation.");
            Assert.IsNull(restored.data.GetPropertyObjectOrNull("destination"));
            Assert.AreSame(plate,actor.HoofSlot.SlotObject);Assert.IsTrue(counter.Pickupable);
            lot.RemoveWall(wall,false);actor.OnTick();actor.OnTick();
            Assert.Contains(actor,sink.users.ToArray());Assert.AreEqual(2,restored.data.GetInt("washTicks",0));
            var saved=actor.GetGamePonyData().actionQueue.Single();
            var resumed=ActionManager.LoadFromData(actor,saved,lot);
            Assert.AreSame(sink,resumed.data.GetPropertyObjectOrNull("destination"));Assert.AreEqual(2,resumed.data.GetInt("washTicks",0));
            actor.CancelAction(restored);actor.OnTick();
            Assert.IsTrue(restored.finished);Assert.IsEmpty(sink.users);Assert.IsNull(actor.HoofSlot.SlotObject);
            Assert.IsTrue(lot.propertyObjects.ContainsKey(plateId),"Cancel must keep the unwashed dish.");
            actor.PickUp(plate);actor.QueueActionFirst(resumed);
            for(int i=0;i<3;i++)actor.OnTick();
            Assert.IsTrue(resumed.finished);Assert.IsFalse(lot.propertyObjects.ContainsKey(plateId));
            Assert.IsNull(actor.HoofSlot.SlotObject);Assert.IsEmpty(sink.users);Assert.IsEmpty(counter.users);
            yield return null;Assert.IsTrue(plate==null);
        }
        private static IEnumerator Scene(string name) {
            float until=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!=name && Time.realtimeSinceStartup<until)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);yield return null;
        }
    }
}

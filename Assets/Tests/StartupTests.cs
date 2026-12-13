using System.Collections;
using System.Linq;
using Model.Actions;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ThePonies.Tests {
    public class StartupTests {
        [UnityTest]
        public IEnumerator LoadFirstLotAndWalk() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }

            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            var menu = Object.FindAnyObjectByType<PropertyMenuController>();
            Assert.IsNotNull(menu);
            Assert.IsTrue(menu.lotButtons[0].IsInteractable());
            menu.lotButtons[0].onClick.Invoke();

            yield return WaitForScene("GameSceneTest");
            var lot = PropertyController.Property;
            Assert.AreEqual(0, lot.id);
            Assert.IsNotNull(lot.household);
            Assert.AreEqual(2, lot.ponies.Count);

            var pony = lot.ponies.Values.First();
            var target = pony.TilePosition + Vector2Int.right;
            var actions = ActionManager.GetActionsForTile(pony, lot.GetTerrainTile(target));
            var move = actions.Single(a => a.identifier == "goHere");
            long start = lot.GameTime;
            pony.QueueActionFirst(move);

            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline && pony.TilePosition != target) {
                yield return null;
            }
            Assert.Greater(lot.GameTime, start);
            Assert.AreEqual(target, pony.TilePosition);
        }

        private static IEnumerator WaitForScene(string name) {
            float deadline = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < deadline && SceneManager.GetActiveScene().name != name) {
                yield return null;
            }
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null; // Let the new scene run Start before interacting with it.
        }
    }
}

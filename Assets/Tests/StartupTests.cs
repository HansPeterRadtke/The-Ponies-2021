using System.Collections;
using System.Linq;
using Controllers.Playmode;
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

        [UnityTest]
        public IEnumerator WallBlocksFollowVisibilityAndDirection() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }

            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            var lot = PropertyController.Property;
            var east = lot.PlaceWall(6, 6, WallDirection.NorthEast, false);
            var west = lot.PlaceWall(6, 6, WallDirection.NorthWest, true);
            yield return null;
            var view = WallVisibilityController.Instance;
            view.SetWallVisibility(WallVisibility.Full);
            CheckWall(east, new Vector3(1f, 2.5f, 0.1f));
            CheckWall(west, new Vector3(0.1f, 2.5f, 1f));
            Assert.AreSame(east.meshFilter.sharedMesh, west.meshFilter.sharedMesh);
            view.SetWallVisibility(WallVisibility.Low);
            CheckWall(east, new Vector3(1f, 0.3f, 0.1f));
            CheckWall(west, new Vector3(0.1f, 0.3f, 1f));
            view.SetWallVisibility(WallVisibility.Full);
            CheckWall(east, new Vector3(1f, 2.5f, 0.1f));
            lot.RemoveWall(east, false);
            lot.RemoveWall(west, true);
            yield return null;
            Assert.IsEmpty(lot.walls);
        }

        private static void CheckWall(Wall wall, Vector3 size) {
            var mesh = wall.meshFilter.sharedMesh;
            Assert.IsNotNull(mesh);
            Assert.AreEqual(3, mesh.subMeshCount);
            for (int i = 0; i < 3; i++) Assert.Greater(mesh.GetIndexCount(i), 0u);
            Bounds bounds = wall.meshRenderer.bounds;
            Assert.Less(Vector3.Distance(size, bounds.size), 0.001f);
            Assert.AreEqual(0f, bounds.min.y, 0.001f);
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

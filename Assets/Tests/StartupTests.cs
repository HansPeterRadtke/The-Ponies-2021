using System.Collections;
using Briar;
using System.Linq;
using Controllers.Playmode;
using Model.Actions;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
            int initialWallCount = lot.walls.Count;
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
            Assert.AreEqual(initialWallCount, lot.walls.Count);
        }

        [UnityTest]
        public IEnumerator PublicControlsOpenTheWallTool() {
            yield return OpenFreshCottage();
            yield return null;
            var lot = PropertyController.Property;
            var ground = lot.terrainTiles[0, 0].model.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsNotNull(ground.mainTexture);
            Assert.AreSame(ground, lot.terrainTiles[0, 1].model.GetComponent<MeshRenderer>().sharedMaterial);
            var hud = HUDController.Instance;
            Button Find(string id) => hud.GetComponentsInChildren<Button>().Single(b => b.name == id);
            var build = Find("Go build");
            Assert.IsTrue(build.IsInteractable());
            build.onClick.Invoke();
            yield return null;
            Assert.AreEqual(HudPanel.Build, ModeController.Instance.CurrentMode);
            var walls = Find("cat_walls");
            Assert.IsTrue(walls.IsInteractable());
            walls.onClick.Invoke();
            yield return null;
            var catalog = CatalogController.Instance;
            Assert.IsTrue(catalog.catalogBar.gameObject.activeInHierarchy);
            var item = catalog.catalogBar.GetComponentsInChildren<Button>().First(b =>
                b.transform.parent == catalog.catalogBar && b != catalog.catalogPreviousButton && b != catalog.catalogNextButton);
            Assert.IsTrue(item.IsInteractable());
            item.onClick.Invoke();
            Assert.AreSame(catalog.toolController.wallTool, catalog.toolController.ActiveTool);
            Assert.AreEqual("Wall", catalog.objectInfoPanel.titleText.text);
            Find("Go live").onClick.Invoke();
            yield return null;
            Assert.IsFalse(catalog.objectInfoPanel.gameObject.activeSelf);
            var household = HouseholdController.Instance;
            var before = household.selectedPony;
            Find("Resident 1").onClick.Invoke();
            Assert.AreNotSame(before, household.selectedPony);
            Find("Resident 1").onClick.Invoke();
            var centre = CameraController.Instance.holder.position;
            Assert.AreEqual(household.selectedPony.transform.position.x, centre.x, .01f);
            Assert.AreEqual(household.selectedPony.transform.position.z, centre.z, .01f);
        }

        [UnityTest]
        public IEnumerator EmptyBuildingPlotsUseTheSameClassicControls() {
            if (new PropertyLoader().PropertyExists(1)) Assert.Ignore("Empty plot has a saved property; do not replace it.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[1].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            yield return null;
            yield return null;
            var lot = PropertyController.Property;
            Assert.IsNull(lot.household);
            var rail = lot.GetComponent<HearthHud>();
            Assert.IsTrue(rail.enabled);
            Assert.NotNull(rail.ClassicModeContent);
            var hud = HUDController.Instance;
            Button Find(string id) => hud.GetComponentsInChildren<Button>().Single(b => b.name == id);
            Assert.IsFalse(Find("Go live").IsInteractable());
            Find("Go build").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(HudPanel.Build, ModeController.Instance.CurrentMode);
            Assert.IsTrue(Find("cat_walls").IsInteractable());
            Find("cat_walls").onClick.Invoke();
            yield return null;
            Assert.IsTrue(CatalogController.Instance.catalogBar.gameObject.activeInHierarchy);
            Assert.IsFalse(rail.ClassicLiveVisible);
            Find("Go options").onClick.Invoke();
            yield return null;
            Assert.IsTrue(Find("opt_quit").IsInteractable());
            Assert.IsFalse(new PropertyLoader().PropertyExists(1));
        }

        [UnityTest]
        public IEnumerator CottageContentAndLayoutSurviveSerialization() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }

            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");

            var lot = PropertyController.Property;
            Assert.AreEqual("Briar Cottage", lot.propertyName);
            Assert.AreEqual(HudPanel.Live, ModeController.Instance.CurrentMode);
            foreach (var pony in lot.ponies.Values) {
                Assert.IsNotNull(pony.GetComponent<Briar.MeadowPony>());
                Assert.IsTrue(pony.model.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled));
                Assert.IsTrue(lot.IsTilePassable(pony.TilePosition));
            }
            var occupied = lot.propertyObjects.Values.SelectMany(o => o.GetOccupiedTiles()).ToArray();
            Assert.AreEqual(occupied.Length, occupied.Distinct().Count());
            var furniture = Enumerable.Range(1, 13)
                .SelectMany(c => FurniturePresets.Instance.GetFurniturePresets((ObjectCategory)c))
                .Where(p => p.BuiltIn).ToArray();
            Assert.AreEqual(78, furniture.Select(p => p.guid).Distinct().Count());
            Assert.GreaterOrEqual(CatalogItemProvider.GetCatalogItems(ObjectCategory.Floors).Count, 6);
            Assert.GreaterOrEqual(CatalogItemProvider.GetCatalogItems(ObjectCategory.WallCover).Count, 6);
            // Full walls show the complete opening; low walls retain the lower frame.
            WallVisibilityController.Instance.SetWallVisibility(WallVisibility.Full);
            yield return null;
            foreach (var obj in lot.propertyObjects.Values) {
                var renderers = obj.Model.GetComponentsInChildren<MeshRenderer>();
                Assert.IsTrue(renderers.Any(r => r.enabled && r.sharedMaterial.shader.isSupported), obj.preset.name+" at "+obj.TilePosition);
                Assert.IsNotNull(obj.Model.GetComponentInChildren<Collider>());
            }

            var chair = furniture.Single(p => p.guid == new System.Guid("ac5f7c09-d2c3-4013-b7ba-000000000001"));
            var placed = lot.PlacePropertyObject(lot.GetTerrainTile(18, 18), ObjectRotation.NorthWest, chair);
            placed.Rotation = placed.Rotation.RotateCounterClockwise();
            Assert.AreEqual(ObjectRotation.SouthWest, placed.Rotation);
            Assert.AreEqual(ObjectRotation.NorthWest, placed.Rotation.RotateClockwise());
            var data = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            Assert.AreEqual(70, data.propertyObjectDatas.Length);
            Assert.AreEqual(36, data.wallDatas.Length);
            Assert.AreEqual(100, data.floorTileDatas.Length);
            var saved = data.propertyObjectDatas.Single(o => o.id == placed.id);
            Assert.AreEqual(chair.guid.ToString(), saved.furnitureGuid);
            Assert.AreEqual(placed.Rotation, saved.GetObjectRotation());
            lot.RemovePropertyObject(placed);
            Assert.AreEqual(69, lot.propertyObjects.Count);

            var doors=lot.propertyObjects.Values.Where(o=>o.Type=="door").ToList();
            Assert.AreEqual(3,doors.Count);
            foreach(var passage in doors) Assert.IsTrue(lot.walls.ContainsKey(passage.GetRequiredWallBorders().Single()));
            var door = doors.Single(o=>o.TilePosition==new Vector2Int(10,5));
            var border = door.GetRequiredWallBorders().Single();
            Assert.IsTrue(lot.walls.ContainsKey(border));
            Assert.IsTrue(lot.IsBorderPassable(border));
            Assert.IsFalse(lot.GetImpassableBorders().Contains(border));
            var span = lot.walls[border];
            var view = WallVisibilityController.Instance;
            view.SetWallVisibility(WallVisibility.Full);
            yield return null;
            Assert.IsFalse(span.meshRenderer.enabled);
            view.SetWallVisibility(WallVisibility.Low);
            yield return null;
            Assert.IsFalse(span.meshRenderer.enabled, "The low wall must not fill the doorway gap.");
            Assert.IsTrue(door.Model.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled));
            view.SetWallVisibility(WallVisibility.Full);
            lot.RemovePropertyObject(door);
            yield return null;
            Assert.IsTrue(span.meshRenderer.enabled);
            Assert.IsFalse(lot.IsBorderPassable(border));
        }

        [UnityTest]
        public IEnumerator DiningChairAndKitchenAreReachable() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }

            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");

            var lot = PropertyController.Property;
            var pony = HouseholdController.Instance.selectedPony;
            var chair = lot.propertyObjects.Values.First(o => o.Type == "chair");
            var sit = chair.GetActions(pony, false).Single(a => a.identifier == "seatSit");
            pony.QueueActionFirst(sit);
            float deadline = Time.realtimeSinceStartup + 20;
            while (!chair.users.Contains(pony) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(chair.TilePosition, pony.TilePosition);
            Assert.IsTrue(chair.users.Contains(pony));

            var fridge = lot.propertyObjects.Values.First(o => o.Type == "fridge");
            int cookingBefore=pony.skills[Skill.Cooking].xp;
            pony.QueueActionFirst(fridge.GetActions(pony, false).Single(a => a.identifier == "fridgePrepare"));
            deadline = Time.realtimeSinceStartup + 30;
            long minute = -1;
            var trace = new System.Text.StringBuilder();
            while (pony.HoofSlot.SlotObject?.Type != "food" && Time.realtimeSinceStartup < deadline) {
                if (lot.GameTime != minute) {
                    minute = lot.GameTime;
                    trace.AppendLine($"{minute} {pony.TilePosition} {pony.currentAction?.identifier} " +
                        $"to {pony.WalkTarget}, failed={pony.WalkingFailed}, holding={pony.HoofSlot.SlotObject?.Type}");
                }
                yield return null;
            }
            Assert.IsFalse(chair.users.Contains(pony));
            Assert.AreEqual("food", pony.HoofSlot.SlotObject?.Type, trace.ToString());
            Assert.AreEqual(cookingBefore,pony.skills[Skill.Cooking].xp,"Preparing food does not train Cooking.");
            Assert.GreaterOrEqual(pony.HoofSlot.SlotObject.data.GetFloat("nutrition", 0), .60f);
        }

        [UnityTest]
        public IEnumerator PointerUsesSystemArrowAndTransparentActionIcons() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            var cursors = Controllers.CursorController.Instance;
            Assert.IsNull(cursors.Resolve(Controllers.CursorType.Normal).texture);
            foreach (Controllers.CursorType kind in System.Enum.GetValues(typeof(Controllers.CursorType))) {
                if (kind == Controllers.CursorType.Normal) continue;
                var icon = cursors.Resolve(kind);
                var pixels = icon.texture.GetPixels32();
                Assert.AreEqual(Vector2Int.one, icon.hotspot);
                Assert.Greater(icon.texture.GetPixel(1, 30).a, .7f, kind.ToString());
                Assert.Greater(pixels.Count(p => p.a == 0), pixels.Length / 2);
                Assert.Greater(pixels.Count(p => p.a == 255), 100);
                Assert.AreSame(icon.texture, cursors.Resolve(kind).texture);
            }
        }

        [UnityTest]
        public IEnumerator LandscapeToolsPreserveRoutesFundsAndSaveData() {
            if (new PropertyLoader().PropertyExists(0)) {
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            }

            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");

            var lot = PropertyController.Property;
            var garden = lot.GetComponent<Briar.Landscape>();
            var hud = HUDController.Instance;
            var catalog = CatalogController.Instance;
            var wallet = Controllers.Singletons.MoneyController.Instance;
            foreach (var tile in lot.propertyObjects.Values.SelectMany(o => o.GetOccupiedTiles()))
                Assert.IsFalse(Briar.Landscape.IsWater(lot.GetTerrainTile(tile).type), "Object in pond at " + tile);
            Assert.IsTrue(lot.IsTilePassable(new Vector2Int(3, 4)));
            Assert.IsFalse(garden.RoofsVisible);
            Assert.AreEqual(1, lot.roofs.Count);
            Assert.GreaterOrEqual(CatalogItemProvider.GetCatalogItems(ObjectCategory.WallCover).Count, 10);
            ModeController.Instance.SwitchMode(HudPanel.Build);
            yield return null;
            yield return null;
            foreach (var category in new[] {"cat_water", "cat_terrain", "cat_roof"}) {
                hud.GetComponentsInChildren<Button>().Single(b => b.name == category).onClick.Invoke();
                yield return null;
                Assert.AreSame(garden, catalog.toolController.ActiveTool);
                Assert.IsTrue(catalog.catalogBar.GetComponentsInChildren<Button>().Any(b =>
                    b.transform.parent == catalog.catalogBar && b != catalog.catalogPreviousButton && b != catalog.catalogNextButton));
                Assert.AreEqual(category == "cat_water" ? ObjectCategory.Water : category == "cat_terrain" ? ObjectCategory.Terrain : ObjectCategory.Roofs, catalog.CurrentCategory);
            }
            var water = CatalogItemProvider.GetCatalogItems(ObjectCategory.Water)[0];
            var roof = CatalogItemProvider.GetCatalogItems(ObjectCategory.Roofs)[1];
            var ground = CatalogItemProvider.GetCatalogItems(ObjectCategory.Terrain)[0];
            var plot = new RectInt(15, 15, 3, 2);
            int balance = wallet.Funds;
            Assert.IsFalse(garden.Apply(water, new RectInt(6, 6, 1, 1), false));
            Assert.IsFalse(garden.Apply(water, new RectInt(-1, 0, 1, 1), false));
            Assert.AreEqual(balance, wallet.Funds);
            Assert.IsTrue(garden.Apply(water, plot, false));
            Assert.IsFalse(lot.IsTilePassable(plot.min));
            Assert.AreEqual(-1, lot.GetTileOccupancyMap()[15, 15]);
            var approach = new Vector2Int(14, 15);
            Assert.IsNull(Model.Ponies.Pathfinding.PathToTile(approach, plot.min));
            var detour = Model.Ponies.Pathfinding.PathToTile(approach, new Vector2Int(18, 15));
            Assert.IsNotNull(detour);
            while (detour.HasNext()) Assert.IsFalse(plot.Contains(detour.NextTile()));
            Assert.AreEqual(balance - 6 * water.price, wallet.Funds);
            Assert.IsTrue(garden.Apply(water, plot, false));
            Assert.AreEqual(balance - 6 * water.price, wallet.Funds);
            Assert.IsFalse(garden.Apply(roof, new RectInt(5, 5, 3, 3), false));
            var house = new RectInt(22, 16, 5, 4);
            Assert.IsTrue(garden.Apply(roof, house, false));
            Assert.IsTrue(garden.RoofsVisible);
            var saved = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            Assert.AreEqual(2, saved.roofDatas.Length);
            Assert.AreEqual(Briar.Landscape.Pool, saved.terrainTileDatas.Single(t => t.x == 15 && t.y == 15).type);
            Assert.IsTrue(garden.Apply(roof, house, true));
            Assert.IsTrue(garden.Apply(water, plot, true));
            Assert.AreEqual(1, lot.roofs.Count);
            Assert.IsTrue(lot.IsTilePassable(plot.min));
            Assert.IsTrue(garden.Apply(ground, plot, false));
            Assert.AreEqual(Briar.Landscape.Soil, lot.GetTerrainTile(plot.min).type);
            ModeController.Instance.SwitchMode(HudPanel.Live);
            Assert.IsFalse(garden.RoofsVisible);
        }

        [UnityTest]
        public IEnumerator OriginalShortcutsSelectResidentsAndPreserveClockSpeed() {
            yield return OpenFreshCottage();
            yield return null;
            var mode = ModeController.Instance;
            var family = HouseholdController.Instance;
            var first = family.selectedPony;
            Assert.IsTrue(mode.ApplyClassicShortcut(KeyCode.Space));
            Assert.AreNotSame(first, family.selectedPony);
            mode.ApplyClassicShortcut(KeyCode.Return);
            var centre = CameraController.Instance.holder.position;
            Assert.AreEqual(family.selectedPony.transform.position.x, centre.x, .01f);
            Assert.AreEqual(family.selectedPony.transform.position.z, centre.z, .01f);
            mode.ApplyClassicShortcut(KeyCode.N);
            Assert.AreSame(first, family.selectedPony);
            Assert.IsFalse(PropertyController.Property.GetComponent<HearthHud>().AtMarket);
            var clock = Assets.Scripts.Controllers.TimeController.Instance;
            mode.ApplyClassicShortcut(KeyCode.Alpha2);
            Assert.AreEqual(2, clock.GetCurrentSpeed().GetIndex());
            mode.ApplyClassicShortcut(KeyCode.P);
            Assert.IsTrue(clock.IsPaused());
            mode.ApplyClassicShortcut(KeyCode.P);
            Assert.AreEqual(2, clock.GetCurrentSpeed().GetIndex());
            mode.ApplyClassicShortcut(KeyCode.Alpha1);
            mode.ApplyClassicShortcut(KeyCode.F5);
            yield return null;
            Assert.AreEqual(HudPanel.Options, mode.CurrentMode);
            Assert.IsFalse(new PropertyLoader().PropertyExists(0), "F5 opens Options; it must not save.");
            mode.ApplyClassicShortcut(KeyCode.F1);
            yield return null;
            Assert.AreEqual(HudPanel.Live, mode.CurrentMode);
            Assert.AreEqual(1, clock.GetCurrentSpeed().GetIndex());
            var view = WallVisibilityController.Instance;
            view.SetWallVisibility(WallVisibility.Low);
            mode.ApplyClassicShortcut(KeyCode.Home);
            Assert.AreEqual(WallVisibility.Partially, view.wallVisibility);
            mode.ApplyClassicShortcut(KeyCode.Home);
            Assert.AreEqual(WallVisibility.Full, view.wallVisibility);
            mode.ApplyClassicShortcut(KeyCode.End);
            Assert.AreEqual(WallVisibility.Partially, view.wallVisibility);
        }

        private static IEnumerator OpenFreshCottage() {
            if (new PropertyLoader().PropertyExists(0))
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
        }

        [UnityTest]
        public IEnumerator ConversationsAreMutualCancelableAndSaved() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var peer = lot.ponies.Values.First(p => p != actor);
            actor.TilePosition = new Vector2Int(6, 6);
            peer.TilePosition = new Vector2Int(8, 6);
            PonyAction Choose(string id) => peer.GetActions(actor, false).Single(a => a.identifier == "briar." + id);
            void Perform(string id) {
                var visit = Choose(id);
                actor.QueueActionFirst(visit);
                for (int i = 0; i < 7; i++) actor.OnTick();
                Assert.IsTrue(visit.finished);
            }
            Assert.IsFalse(actor.GetActions(actor, false).Any(a => a is SocialAction));
            var chat = Choose("chat");
            actor.QueueActionFirst(chat);
            actor.OnTick();
            var savedAction = actor.GetGamePonyData().actionQueue.Single();
            var restored = (SocialAction) ActionManager.LoadFromData(actor, savedAction, lot);
            Assert.AreSame(peer, restored.target);
            Assert.AreEqual(1, restored.data.GetInt("exchange", -1));
            actor.CancelAction(chat);
            actor.OnTick();
            Assert.AreEqual(0, actor.friends.Score(peer));
            float before = peer.needs.Fun;
            Perform("joke");
            Assert.Greater(peer.needs.Fun, before);
            Assert.AreEqual(6, actor.friends.Score(peer));
            Assert.AreEqual(8, peer.friends.Score(actor));
            Perform("argue");
            Assert.Less(peer.friends.Score(actor), 0);
            Perform("amends");
            Perform("praise");
            Perform("chat");
            Assert.IsNotNull(Choose("trust"));
            var data = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            var ledger = new Briar.Friendship();
            ledger.Load(data.ponies.Single(p => p.uuid == actor.uuid.ToString()).relationships);
            Assert.AreEqual(actor.friends.Score(peer), ledger.Score(peer));
            ledger.Load(null);
            Assert.AreEqual(0, ledger.Score(peer));
        }

        [UnityTest]
        public IEnumerator OrchardPaysOnceAndRegrowsAtSix() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var pony = HouseholdController.Instance.selectedPony;
            var tree = lot.propertyObjects.Values.Single(o => o.TilePosition == new Vector2Int(12, 3));
            pony.TilePosition = new Vector2Int(12, 2);
            var wallet = Controllers.Singletons.MoneyController.Instance;
            var start = wallet.Funds;
            var price = Briar.OrchardWork.Price(pony);
            PonyAction Sale() => tree.GetActions(pony, false).Single(a => a.identifier == "briar.harvest");
            var abort = Sale();
            pony.QueueActionFirst(abort);
            pony.OnTick();
            pony.CancelAction(abort);
            pony.OnTick();
            Assert.AreEqual(start, wallet.Funds);
            Assert.IsTrue(Briar.OrchardWork.Ripe(tree));
            Assert.IsEmpty(tree.users);
            int mechanicalBefore=pony.skills[Skill.Mechanical].xp;
            var first = Sale();
            var second = Sale();
            pony.QueueActionFirst(first);
            for (int i = 0; i < 12; i++) pony.OnTick();
            Assert.IsTrue(first.finished);
            pony.QueueActionFirst(second);
            pony.OnTick();
            Assert.AreEqual(start + price, wallet.Funds);
            Assert.AreEqual(1, pony.GetGamePonyData().basketsSold);
            Assert.AreEqual(mechanicalBefore,pony.skills[Skill.Mechanical].xp,"Harvesting does not train Mechanical.");
            Assert.IsFalse(Briar.OrchardWork.Ripe(tree));
            var saved = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            Assert.IsTrue(saved.propertyObjectDatas.Single(o => o.id == tree.id).data.Any(d => d.key == "briar.lastHarvest"));
            lot.GameTime = 1440 + 359;
            Assert.IsFalse(Briar.OrchardWork.Ripe(tree));
            lot.GameTime++;
            Assert.IsTrue(Briar.OrchardWork.Ripe(tree));
            var hunger = pony.needs.Hunger;
            pony.QueueActionFirst(tree.GetActions(pony, false).Single(a => a.identifier == "briar.apple"));
            for (int i = 0; i < 4; i++) pony.OnTick();
            Assert.Greater(pony.needs.Hunger, hunger);
            Assert.AreEqual(start + price, wallet.Funds);
        }

        [UnityTest]
        public IEnumerator LightPreviewLeavesHouseholdTimeAlone() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var clock = Assets.Scripts.Controllers.DayCycleController.Instance;
            lot.GetComponent<HearthHud>().OpenClassicTab(4);
            var button = HUDController.Instance.GetComponentsInChildren<Button>().Single(b => b.name == "Clock  L");
            var initial = lot.GameTime;
            button.onClick.Invoke();
            button.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(0, clock.Daylight, .01);
            Assert.GreaterOrEqual(lot.GetComponent<Briar.Firelight>().ActiveLights, 4);
            button.onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, clock.Daylight, .01);
            button.onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, clock.Preview);
            Assert.AreEqual(initial, lot.GameTime);
        }

        [UnityTest]
        public IEnumerator NeedsGuideFreeWillAndMood() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var pony = HouseholdController.Instance.selectedPony;
            var radio = lot.propertyObjects.Values.First(p => p.Type == "stereo");
            var play = radio.GetActions(pony, false).Single(a => a.identifier == "stereoTurnOn");
            pony.needs.SetAll(.5f);
            pony.needs.Hygiene = 1;
            Assert.AreEqual(.5625f, pony.needs.GetMood(), .0001f);
            pony.needs.Bladder = 0;
            pony.needs.Fun = 1;
            Assert.LessOrEqual(play.AutonomyScore, 0);
            pony.needs.Fun = .1f;
            Assert.Greater(play.AutonomyScore, 75);
            Assert.Greater(Briar.RoomComfort.At(pony), .5f);
            pony.TilePosition = new Vector2Int(38, 38);
            Assert.Less(Briar.RoomComfort.At(pony), .5f);
        }

        [UnityTest]
        public IEnumerator SixSpeechBanksDecodeAndPreviewWithoutSpendingTime() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            lot.GetComponent<HearthHud>().OpenClassicTab(1);
            var button = HUDController.Instance.GetComponentsInChildren<Button>().Single(b => b.name == "Voice preview");
            long before = lot.GameTime;
            Assert.AreEqual(0, Briar.OrchardVoice.Available(-1));
            Assert.AreEqual(0, Briar.OrchardVoice.Available(6));
            for(int bank=0;bank<6;bank++) Assert.AreEqual(48, Briar.OrchardVoice.Available(bank));
            var selected = HouseholdController.Instance.selectedPony;
            foreach (var actor in lot.ponies.Values) {
                HouseholdController.Instance.SetSelectedPony(actor);
                var voice = actor.GetComponent<Briar.OrchardVoice>();
                Assert.NotNull(voice);
                button.onClick.Invoke();
                var first = actor.GetComponents<AudioSource>().Single(s => s.clip != null);
                Assert.IsTrue(first.clip.name.StartsWith(actor.ponyName));
                Assert.AreEqual(actor.ponyName,voice.VoiceName);
                Assert.That(first.pitch,Is.InRange(.99f,1.01f));
                Assert.Greater(first.clip.length, .45f);
                var samples = new float[first.clip.samples];
                Assert.IsTrue(first.clip.GetData(samples, 0));
                Assert.Greater(samples.Max(), .1f);
                Assert.Less(samples.Max(v => Mathf.Abs(v)), 1f);
                string name = first.clip.name;
                button.onClick.Invoke();
                Assert.AreNotEqual(name, first.clip.name);
                Assert.AreEqual(2, voice.LinesSpoken);
            }
            HouseholdController.Instance.SetSelectedPony(selected);
            Assert.AreEqual(before, lot.GameTime);
        }

        [UnityTest]
        public IEnumerator ClassicSoundOptionsSeparateEffectsMusicAndVoices() {
            yield return OpenFreshCottage();
            yield return null;
            var previous = Enumerable.Range(0, 3).Select(ClassicSoundMix.GetVolume).ToArray();
            try {
                for (int i = 0; i < 3; i++) ClassicSoundMix.SetVolume(i, 1, false);
                var actor = HouseholdController.Instance.selectedPony;
                Assert.IsTrue(actor.GetComponent<OrchardVoice>().Greet());
                MusicController.Instance.SwitchMusic(MusicType.BuyMode);
                yield return null;
                var speech = actor.GetComponents<AudioSource>().Single(a => a.clip && a.clip.name.StartsWith(actor.ponyName));
                var music = Camera.main.GetComponents<AudioSource>().Single(a => a.clip);
                var wind = PropertyController.Property.GetComponents<AudioSource>().Single(a => a.clip && a.clip.name == "Briar Breeze");
                float voiceGain = ClassicSoundMix.SourceGain(speech);
                float musicGain = ClassicSoundMix.SourceGain(music);
                Assert.Greater(voiceGain, 0);
                Assert.Greater(musicGain, 0);
                ClassicSoundMix.SetVolume(2, 0, false);
                Assert.AreEqual(0, speech.volume);
                Assert.AreEqual(musicGain, music.volume, .0001f);
                ClassicSoundMix.SetVolume(2, .25f, false);
                ClassicSoundMix.SetVolume(1, .4f, false);
                ClassicSoundMix.SetVolume(0, .2f, false);
                yield return null;
                Assert.AreEqual(ClassicSoundMix.SourceGain(speech) * .25f, speech.volume, .0001f);
                Assert.AreEqual(ClassicSoundMix.SourceGain(music) * .4f, music.volume, .0001f);
                Assert.AreEqual(ClassicSoundMix.SourceGain(wind) * .2f, wind.volume, .0001f);
                ClassicSoundMix.SetVolume(0, 0, false);
                Assert.AreEqual(0, wind.volume);
                Assert.Greater(speech.volume, 0);
                Assert.Greater(music.volume, 0);
            } finally {
                for (int i = 0; i < 3; i++) ClassicSoundMix.SetVolume(i, previous[i], false);
                MusicController.Instance.SwitchMusic(MusicType.NoMusic);
            }
        }

        [UnityTest]
        public IEnumerator OriginalSoundSlidersKeepFillAndHandleWithinTheirTracks() {
            yield return OpenFreshCottage();
            yield return null;
            ModeController.Instance.ApplyClassicShortcut(KeyCode.F5);
            yield return null;
            yield return null;
            var hud = HUDController.Instance;
            hud.GetComponentsInChildren<Button>().Single(b => b.name == "opt_audio").onClick.Invoke();
            yield return null;
            var sliders = hud.GetComponentsInChildren<Slider>();
            Assert.AreEqual(3, sliders.Length);
            foreach (var slider in sliders) {
                float previous = slider.value;
                var root = (RectTransform)slider.transform;
                var track = (RectTransform)slider.transform.Find("Track");
                try {
                    foreach (float value in new[] { 0f, .5f, 1f }) {
                        slider.SetValueWithoutNotify(value);
                        Canvas.ForceUpdateCanvases();
                        Assert.AreEqual(track.rect.width * value, slider.fillRect.rect.width, .01f);
                        Assert.AreEqual(track.rect.height, slider.fillRect.rect.height, .01f);
                        var corners = new Vector3[4];
                        slider.handleRect.GetWorldCorners(corners);
                        foreach (var corner in corners) {
                            var point = root.InverseTransformPoint(corner);
                            Assert.That(point.x, Is.InRange(root.rect.xMin - .01f, root.rect.xMax + .01f));
                            Assert.That(point.y, Is.InRange(root.rect.yMin - .01f, root.rect.yMax + .01f));
                        }
                    }
                } finally { slider.SetValueWithoutNotify(previous); }
            }
        }

        [UnityTest]
        public IEnumerator ClassicClockTracksTheActualTwelveHourOption() {
            yield return OpenFreshCottage();
            yield return null;
            ModeController.Instance.ApplyClassicShortcut(KeyCode.F5);
            yield return null;
            yield return null;
            var hud = HUDController.Instance;
            hud.GetComponentsInChildren<Button>().Single(b => b.name == "opt_miscoptions").onClick.Invoke();
            yield return null;
            var panel = hud.GetComponentInChildren<UI.Playmode.SettingsPanel>();
            Assert.IsNotNull(panel);
            var toggle = panel.twelveHourClockToggle;
            var clock = hud.GetComponentsInChildren<Text>().Single(t => t.name == "Household clock");
            var setting = Controllers.Global.SettingsController.Instance.twelveHourClock;
            var lot = PropertyController.Property;
            const string key = "TwelveHourClock";
            bool hadPreference = PlayerPrefs.HasKey(key);
            int rawPreference = PlayerPrefs.GetInt(key);
            bool originalSetting = setting.Value, originalToggle = toggle.isOn;
            var originalTime = lot.GameTime;
            try {
                lot.GameTime = 13 * 60 + 7;
                toggle.isOn = false;
                yield return null;
                yield return null;
                Assert.IsFalse(setting.Value);
                Assert.AreEqual("13:07", clock.text);
                toggle.isOn = true;
                yield return null;
                yield return null;
                Assert.IsTrue(setting.Value);
                Assert.AreEqual("PM 1:07", clock.text);
                lot.GameTime = 0;
                yield return null;
                yield return null;
                Assert.AreEqual("AM 12:00", clock.text);
                lot.GameTime = 12 * 60;
                yield return null;
                yield return null;
                Assert.AreEqual("PM 12:00", clock.text);
                toggle.isOn = false;
                yield return null;
                yield return null;
                Assert.AreEqual("12:00", clock.text);
            } finally {
                toggle.SetIsOnWithoutNotify(originalToggle);
                setting.Value = originalSetting;
                if (hadPreference) PlayerPrefs.SetInt(key, rawPreference);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                lot.GameTime = originalTime;
            }
        }

        [UnityTest]
        public IEnumerator ConversationVoicesFollowTurnsAndCancel() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var peer = lot.ponies.Values.First(p => p != actor);
            actor.TilePosition = new Vector2Int(6, 6);
            peer.TilePosition = new Vector2Int(8, 6);
            var first = actor.GetComponent<Briar.OrchardVoice>();
            var second = peer.GetComponent<Briar.OrchardVoice>();
            var joke = peer.GetActions(actor,false).Single(a => a.identifier == "briar.joke");
            actor.QueueActionFirst(joke);
            var clock = Assets.Scripts.Controllers.TimeController.Instance;
            clock.SetSpeed(1);
            float limit = Time.realtimeSinceStartup+9f;
            while (Time.realtimeSinceStartup < limit && second.LinesSpoken == 0) yield return null;
            Assert.AreEqual(1, first.LinesSpoken);
            Assert.AreEqual(1, second.LinesSpoken);
            actor.CancelAction(joke);
            actor.OnTick();
            yield return null;
            yield return null;
            Assert.AreEqual("", second.CurrentLine);
            Assert.AreEqual(0, actor.friends.Score(peer));
            clock.SetSpeed(0);
        }

        [UnityTest]
        public IEnumerator MarketKeepersUseThreeDistinctNaturalVoices() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var clock=Assets.Scripts.Controllers.TimeController.Instance;
            actor.needs.SetAll(.9f);
            for(int n=0;n<3;n++) {
                actor.TilePosition=new Vector2Int(Market.Centre(n),0);
                Assert.IsTrue(Market.Queue(actor,n,Errand.Chat));
                for(int tick=0;tick<5;tick++) actor.OnTick();
                var host=GameObject.Find(Market.Hosts[n]);
                Assert.NotNull(host);
                var voice=host.GetComponent<OrchardVoice>();
                Assert.NotNull(voice);
                Assert.AreEqual(Market.Hosts[n],voice.VoiceName);
                var source=host.GetComponents<AudioSource>().Single(a=>a.clip!=null);
                StringAssert.StartsWith(Market.Hosts[n]+" Trade ",source.clip.name);
                Assert.That(source.pitch,Is.InRange(.99f,1.01f));
                Assert.Greater(source.clip.length,.25f);
                foreach(var queued in actor.queuedActions.ToArray()) actor.CancelAction(queued);
                actor.OnTick();
                yield return null;
            }
            clock.SetSpeed(0);
        }

        [UnityTest]
        public IEnumerator DialoguePausesAndResumesWithoutChangingVocalPitch() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);
            actor.TilePosition=new Vector2Int(6,6);
            peer.TilePosition=new Vector2Int(8,6);
            var voice=actor.GetComponent<OrchardVoice>();
            var joke=peer.GetActions(actor,false).Single(a=>a.identifier=="briar.joke");
            actor.QueueActionFirst(joke);
            var clock=Assets.Scripts.Controllers.TimeController.Instance;
            clock.SetSpeed(1);
            float limit=Time.realtimeSinceStartup+9f;
            while(Time.realtimeSinceStartup<limit && voice.LinesSpoken==0) yield return null;
            Assert.AreEqual(1,voice.LinesSpoken);
            var source=actor.GetComponents<AudioSource>().Single(a=>a.clip!=null);
            Assert.That(source.pitch,Is.InRange(.99f,1.01f));
            float pitch=source.pitch;
            clock.SetSpeed(0);
            yield return null;
            float stopped=source.time;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(stopped,source.time,.03f);
            Assert.IsFalse(source.isPlaying);
            Assert.IsNotEmpty(voice.CurrentLine);
            clock.SetSpeed(2);
            yield return null;
            Assert.IsTrue(source.isPlaying);
            Assert.AreEqual(pitch,source.pitch);
            clock.SetSpeed(0);
            yield return null;
            long beforeCancel=lot.GameTime;
            actor.CancelAction(joke);
            yield return null;
            yield return null;
            Assert.IsEmpty(voice.CurrentLine);
            Assert.IsEmpty(peer.GetComponent<OrchardVoice>().CurrentLine);
            Assert.IsFalse(source.isPlaying);
            Assert.AreEqual(beforeCancel,lot.GameTime,"Cancellation must not require a simulation tick");
            Assert.IsTrue(voice.Greet(),"A canceled conversation must not block a paused greeting");
            StringAssert.Contains(" Hello ",source.clip.name);
            Assert.AreEqual(beforeCancel,lot.GameTime);
            actor.OnTick();
        }

        [UnityTest]
        public IEnumerator ClassicShellKeepsLegacyControlsHiddenInEveryMode() {
            yield return OpenFreshCottage();
            yield return null;
            yield return null;
            var hud = HUDController.Instance;
            var rail = PropertyController.Property.GetComponent<HearthHud>();
            var menu = hud.transform.Find("GUI/Menu").GetComponent<CanvasGroup>();
            Assert.NotNull(menu);
            Assert.NotNull(rail.ClassicModeContent);
            foreach (var mode in new[] { HudPanel.Live, HudPanel.Buy, HudPanel.Build, HudPanel.Options, HudPanel.Camera, HudPanel.Live }) {
                if (ModeController.Instance.CurrentMode != mode) hud.ActivatePanel((int)mode);
                yield return null;
                yield return null;
                Assert.AreEqual(mode, ModeController.Instance.CurrentMode);
                Assert.AreEqual(0, menu.alpha);
                Assert.IsFalse(menu.interactable);
                Assert.IsFalse(menu.blocksRaycasts);
                Assert.IsTrue(menu.gameObject.activeSelf, "Clock and funds data bindings must continue updating.");
                Assert.AreEqual(mode == HudPanel.Live, rail.ClassicLiveVisible);
                Assert.IsTrue(rail.ClassicModeContent.parent.gameObject.activeInHierarchy);
            }
        }

        [UnityTest]
        public IEnumerator GardenAndSoundRespondToNight() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var ground = lot.GetTerrainTile(6,1).model.GetComponent<MeshRenderer>().sharedMaterial;
            var pond = lot.GetTerrainTile(2,4).model.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreEqual("Briar/Meadow", ground.shader.name);
            Assert.IsTrue(ground.shader.isSupported);
            Assert.AreEqual(0f, ground.GetFloat("_Brook"));
            Assert.AreEqual(1f, pond.GetFloat("_Brook"));
            var sound = lot.GetComponent<Briar.Soundscape>();
            lot.GetComponent<HearthHud>().OpenClassicTab(4);
            var button = HUDController.Instance.GetComponentsInChildren<Button>().Single(b => b.name == "Clock  L");
            button.onClick.Invoke();
            button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.8f);
            var visitors = lot.GetComponent<Briar.GardenFlight>();
            Assert.AreEqual(0, visitors.Visitors);
            float dark = sound.NightLevel;
            Assert.Greater(dark, .005f);
            Assert.Greater(sound.HearthLevel, 0f);
            button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.8f);
            Assert.Less(sound.NightLevel, dark * .5f);
            Assert.Greater(visitors.Visitors, 0);
            button.onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator EveryCourseHasAReachableStationAndDeskControls() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            PropertyObject Place(int id,int x,int y,ObjectRotation rotation=ObjectRotation.NorthWest) =>
                lot.PlacePropertyObject(lot.GetTerrainTile(x,y),rotation,FurniturePresets.Instance.GetFurniturePreset(
                    new System.Guid("ac5f7c09-d2c3-4013-b7ba-"+id.ToString("D12"))));
            Place(52,18,22);Place(43,21,22);Place(31,24,22);Place(1,24,21);Place(1,24,23,ObjectRotation.SouthEast);Place(32,27,22);
            Button Find(string name) => HUDController.Instance.GetComponentsInChildren<Button>().Single(b=>b.name==name);
            lot.GetComponent<HearthHud>().OpenClassicTab(3);
            Find("Study book").onClick.Invoke();
            for(int i=0;i<Academy.Count;i++) {
                var subject=(Skill)i;
                Find("Course "+subject).onClick.Invoke();
                Assert.AreEqual(subject,actor.skills.Focus);
                var action=Lessons.FindSkill(actor,subject);
                Assert.NotNull(action,subject.ToString());
                Assert.IsTrue(Lessons.Supports(action.target,subject));
                Assert.IsTrue(subject==Skill.Logic?action is ChessBoard.Play:action is Lessons.Training);
            }
            Assert.AreEqual(60,HUDController.Instance.GetComponentsInChildren<Image>().Count(i=>i.name.StartsWith("Skill point ")));
            Assert.IsFalse(HUDController.Instance.GetComponentsInChildren<Button>().Any(b=>b.name=="Auto study" || b.name=="Tab School" || b.name=="Tab Work"));
            Find("Study").onClick.Invoke();
            Assert.IsInstanceOf<Lessons.Training>(actor.queuedActions.Single());
            Find("Close journal").onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator StudyAndPracticeSurviveQueueSaveAndCancellation() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var book = actor.skills;
            actor.needs.SetAll(.82f);
            // Stand beside the bookcase. The new floor plan has a clear reading tile.
            actor.TilePosition = new Vector2Int(4, 9);
            book.Focus = Skill.Logic;
            Assert.IsTrue(Lessons.Queue(actor, Skill.Logic, Session.Study));
            Assert.IsFalse(Lessons.Queue(actor, Skill.Logic, Session.Study));
            for (int i = 0; i < 5; i++) actor.OnTick();
            var save = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            var student = save.ponies.Single(p => p.uuid == actor.uuid.ToString());
            var loaded = (Lessons.Lesson)ActionManager.LoadFromData(actor, student.actionQueue.Single(), lot);
            Assert.AreEqual(Skill.Logic, loaded.Subject);
            Assert.AreEqual(5, loaded.Minutes);
            Assert.AreEqual(20, loaded.Gained);
            actor.CancelAction(actor.currentAction);
            actor.OnTick();
            Assert.IsEmpty(loaded.target.users);
            Assert.AreEqual(0, book[Skill.Logic].lessons);
            Assert.AreEqual(20, book[Skill.Logic].xp);
            book.Load(null);
            Assert.AreEqual(0, book.Total);
            Assert.AreEqual(0, book[Skill.Logic].xp);
            book.Load(student.transcript);
            Assert.AreEqual(Skill.Logic, book.Focus);
            actor.QueueActionFirst(loaded);
            for (int i = 5; i < loaded.Duration; i++) actor.OnTick();
            Assert.AreEqual(1, book[Skill.Logic].lessons);
            Assert.AreEqual(56, book[Skill.Logic].xp);
            Assert.AreEqual(20, student.transcript.courses[(int)Skill.Logic].xp);
            Assert.IsFalse(book.Answer(Skill.Logic, 1));
            actor.TilePosition = new Vector2Int(5, 6);
            Assert.IsTrue(Lessons.Queue(actor, Skill.Logic, Session.Practice));
            for (int i = 0; i < 16; i++) actor.OnTick();
            Assert.IsTrue(book[Skill.Logic].Ready);
            Assert.IsFalse(book.Answer(Skill.Logic, 0));
            Assert.IsTrue(book.Answer(Skill.Logic, 1));
            Assert.AreEqual("B", book[Skill.Logic].Grade);
            Assert.AreEqual(1, book.Credits);
        }

        [UnityTest]
        public IEnumerator WeekdayLessonsRespectNeedsPlayerOrdersAndDailyLimit() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            actor.needs.SetAll(.82f);
            actor.TilePosition = new Vector2Int(4, 9);
            var choices = new System.Collections.Generic.List<PonyAction>();
            actor.skills.Focus = Skill.Charisma;
            lot.GameTime = 480;
            Lessons.Consider(actor, choices);
            Assert.IsEmpty(choices);
            actor.skills.AutoStudy = true;
            lot.GameTime = 479;
            Lessons.Consider(actor, choices);
            lot.GameTime = 900;
            Lessons.Consider(actor, choices);
            lot.GameTime = 5 * 1440 + 480;
            Lessons.Consider(actor, choices);
            lot.GameTime = 7 * 1440 + 480;
            actor.needs.Hunger = .14f;
            Lessons.Consider(actor, choices);
            Assert.IsEmpty(choices);
            actor.needs.SetAll(.82f);
            for (int i = 0; i < 2; i++) {
                Lessons.Consider(actor, choices);
                var lesson = (Lessons.Lesson)choices.Single();
                Assert.AreEqual(i == 0 ? Session.Study : Session.Practice, lesson.Mode);
                Assert.AreEqual(Skill.Charisma, lesson.Subject);
                actor.QueueAction(lesson, PonyActionTrigger.FreeWill);
                choices.Clear();
                lot.GameTime += 20;
                Lessons.Consider(actor, choices);
                Assert.IsEmpty(choices);
                for (int t = 0; t < lesson.Duration; t++) actor.OnTick();
                Assert.IsTrue(lesson.finished);
            }
            Assert.AreEqual(2, actor.skills.Today);
            Lessons.Consider(actor, choices);
            Assert.IsEmpty(choices);
            lot.GameTime += 1440;
            Assert.AreEqual(0, actor.skills.Today);
            Assert.IsTrue(Lessons.Queue(actor, Skill.Body, Session.Study));
            Lessons.Consider(actor, choices);
            Assert.IsEmpty(choices);
        }

        [UnityTest]
        public IEnumerator CoachingRequiresAnExperiencedTeacherAndImprovesTheStudent() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var peer = lot.ponies.Values.First(p => p != actor);
            actor.TilePosition = new Vector2Int(6, 6);
            peer.TilePosition = new Vector2Int(8, 6);
            actor.skills.Focus = Skill.Logic;
            PonyAction Offer() => peer.GetActions(actor,false).SingleOrDefault(a => a.identifier == "briar.tutor4");
            actor.skills.Learn(Skill.Logic, 95);
            Assert.IsNull(Offer());
            actor.skills.Learn(Skill.Logic, 1);
            int charismaBefore=actor.skills[Skill.Charisma].xp;
            actor.QueueActionFirst(Offer());
            for (int i = 0; i < 7; i++) actor.OnTick();
            Assert.AreEqual(30, peer.skills[Skill.Logic].xp);
            Assert.AreEqual(charismaBefore,actor.skills[Skill.Charisma].xp,"Talking does not train Charisma.");
            Assert.Greater(peer.friends.Score(actor), 0);
            peer.skills.Learn(Skill.Logic, 10);
            Assert.IsNull(Offer());
        }

        [UnityTest]
        public IEnumerator GraduationAndPromotionsRequireRealCreditsAndMutualFriends() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var peer = lot.ponies.Values.First(p => p != actor);
            var wallet = Controllers.Singletons.MoneyController.Instance;
            var start = wallet.Funds;
            var book = actor.skills;
            var answers = new[] {1, 2, 0, 2, 1, 2};
            for (int i = 0; i < Academy.Count; i++) {
                var skill = (Skill)i;
                book.Learn(skill, int.MaxValue);
                Assert.AreEqual(10, book.Level(skill));
                Assert.AreEqual(1f, book[skill].Progress);
                Assert.IsFalse(book.Answer(skill, answers[i]));
                book[skill].practice = book[skill].lessons = 1;
                Assert.IsTrue(book.Answer(skill, answers[i]));
                Assert.AreEqual("A", book[skill].Grade);
                Assert.IsFalse(book.Answer(skill, answers[i]));
                Assert.AreEqual(start + (i == 5 ? 300 : 0), wallet.Funds);
            }
            Assert.IsTrue(book.Graduated);
            actor.TilePosition = new Vector2Int(5, 6);
            actor.friends.Load(new[] {new Bond { other = peer.uuid.ToString(), affinity = 60 }});
            for (int day = 0; day < 5; day++) {
                if (day == 2) peer.friends.Load(new[] {new Bond { other = actor.uuid.ToString(), affinity = 56 }});
                actor.needs.SetAll(.85f);
                int pay = book.Pay(Skill.Logic);
                int before = wallet.Funds;
                Assert.IsTrue(Lessons.Queue(actor, Skill.Logic, Session.Job));
                Assert.IsFalse(Lessons.Queue(actor, Skill.Body, Session.Job));
                for (int i = 0; i < 30; i++) actor.OnTick();
                Assert.AreEqual(before + pay, wallet.Funds);
                Assert.AreEqual(day < 2 ? 0 : day < 4 ? 1 : 2, book[Skill.Logic].rank);
                book.Load(JsonUtility.FromJson<Transcript>(JsonUtility.ToJson(book.Save())));
                Assert.IsTrue(book.Worked);
                Assert.IsFalse(Lessons.Queue(actor, Skill.Cooking, Session.Job));
                lot.GameTime += 1440;
            }
            Assert.AreEqual(5, book[Skill.Logic].orders);
            Assert.AreEqual(start + 300 + book.Earnings, wallet.Funds);
        }

        [UnityTest]
        public IEnumerator StudioToolsGiveFasterPracticeAndLowNeedsStopIt() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            // Bookcase, mirror, exercise machine and easel train their documented skill.
            int[] ids={51,51,52,43,32};
            Skill[] subjects={Skill.Cooking,Skill.Mechanical,Skill.Charisma,Skill.Body,Skill.Creativity};
            for(int i=0;i<subjects.Length;i++) {
                var station=FurniturePresets.Instance.GetFurniturePreset(new System.Guid("ac5f7c09-d2c3-4013-b7ba-"+ids[i].ToString("D12")));
                var item=lot.PlacePropertyObject(lot.GetTerrainTile(18+i*2,22),ObjectRotation.NorthWest,station);
                actor.TilePosition=new Vector2Int(18+i*2,ids[i]==43?24:23);
                actor.needs.SetAll(.82f);
                var practice=item.GetActions(actor,false).OfType<Lessons.Training>().Single(a=>a.Subject==subjects[i]);
                actor.QueueActionFirst(practice);actor.OnTick();
                Assert.IsTrue(practice.Started,subjects[i].ToString());Assert.Greater(practice.Gained,0);
                int earned=actor.skills[subjects[i]].xp;
                actor.needs.Energy=.03f;actor.OnTick();
                Assert.IsTrue(practice.finished);Assert.IsEmpty(item.users);
                Assert.AreEqual(earned,actor.skills[subjects[i]].xp);Assert.AreEqual(0,actor.skills.Credits);
            }
        }

        [UnityTest]
        public IEnumerator ClassicCharacterPanelsKeepNeedsInformationalAndActionsExplicit() {
            yield return OpenFreshCottage();
            yield return null;
            var actor = HouseholdController.Instance.selectedPony;
            var lot = PropertyController.Property;
            var rail = lot.GetComponent<HearthHud>();
            var hud = HUDController.Instance;
            var clock = Assets.Scripts.Controllers.TimeController.Instance;
            Button Find(string id) => hud.GetComponentsInChildren<Button>().Single(b => b.name == id);
            Assert.IsNotNull(rail);
            Assert.IsTrue(clock.IsPaused());
            Assert.IsEmpty(actor.queuedActions);
            rail.OpenClassicTab(0);
            Find("Care Hunger").onClick.Invoke();
            Assert.IsEmpty(actor.queuedActions, "Opening the original need information must not issue an order.");
            Find("Close need information").onClick.Invoke();
            rail.OpenClassicTab(4);
            Find("Open journal").onClick.Invoke();
            Assert.IsTrue(rail.Open);
            Find("Journal page 1").onClick.Invoke();
            Find("Wear 3").onClick.Invoke();
            Find("Palette 2").onClick.Invoke();
            Find("Next trait").onClick.Invoke();
            Assert.AreEqual(Temperament.Gardener, actor.life.Nature);
            Assert.AreEqual(2, actor.life.Palette);
            Assert.AreEqual(3, actor.life.Accessory);
            rail.CloseBook();
            rail.OpenClassicTab(3);
            Find("Study book").onClick.Invoke();
            Assert.IsFalse(rail.Open);
            Assert.IsTrue(lot.GetComponent<SkillsDesk>().IsOpen);
            Find("Close journal").onClick.Invoke();
            rail.ToggleFollow();
            Assert.IsTrue(rail.Following);
            Find("Photo mode").onClick.Invoke();
            yield return null;
            Assert.AreEqual(HudPanel.Camera, ModeController.Instance.CurrentMode);
            Find("Go live").onClick.Invoke();
            yield return null;
            Assert.AreEqual(HudPanel.Live, ModeController.Instance.CurrentMode);
            Assert.IsTrue(actor.indicator.activeSelf);
            Assert.IsTrue(clock.IsPaused());
            rail.OpenClassicTab(4);
            Find("Open journal").onClick.Invoke();
            Find("Journal page 3").onClick.Invoke();
            Find("Help Social").onClick.Invoke();
            Assert.AreEqual("briar.chat", actor.queuedActions.Single().identifier);
            Assert.IsFalse(Care.Help(actor, 5));
            actor.CancelAction(actor.queuedActions.Single());
            Find("Help Hunger").onClick.Invoke();
            Assert.AreEqual("briar.apple", actor.queuedActions.Single().identifier);
            Assert.IsTrue(Care.Help(actor, 1));
            Assert.AreEqual("singleBedSleep", actor.queuedActions.Last().identifier);
            Assert.IsFalse(Care.Help(actor, 1), "Do not duplicate a bed order.");
            Assert.IsFalse(Care.Help(actor, -1));
        }

        [UnityTest]
        public IEnumerator NewLooksAndWishesAreIndividualAndPersisted() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var other = lot.ponies.Values.First(p => p != actor);
            var life = actor.life;
            life.Dress(4,5);
            life.AutoTend = true;
            life.Nature = Temperament.Scholar;
            int better = actor.skills.Rate(true,false);
            life.Nature = Temperament.Easygoing;
            Assert.AreEqual(better-1,actor.skills.Rate(true,false));
            Assert.AreEqual(0,other.life.Accessory);
            Assert.AreEqual(0,other.life.Palette);
            Assert.IsTrue(life.Finish(HomeLife.Kind));
            Assert.IsFalse(life.Finish(HomeLife.Kind));
            Assert.IsFalse(life.Claim());
            life.Finish(HomeLife.Learn);
            life.Harvest();
            var wallet = Controllers.Singletons.MoneyController.Instance;
            int cash = wallet.Funds;
            Assert.IsTrue(life.Claim());
            Assert.AreEqual(cash+70,wallet.Funds);
            Assert.IsFalse(life.Claim());
            Assert.AreEqual(3,life.Stars);
            var saved = JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData()));
            var transcript = saved.ponies.Single(p=>p.uuid==actor.uuid.ToString()).homeLife;
            life.Load(null);
            Assert.AreEqual(0,life.Stars);
            life.Load(transcript);
            Assert.AreEqual(5,life.Accessory);
            Assert.AreEqual(4,life.Palette);
            Assert.IsTrue(life.AutoTend);
            Assert.IsTrue(life.Claimed);
            Assert.IsFalse(life.Claim());
            Assert.AreEqual(1,life.Harvests);
            Assert.AreEqual(0,other.life.Stars);
            lot.GameTime+=1440;
            Assert.AreEqual(0,life.Count);
            Assert.AreEqual(75,life.Reward);
            Assert.IsFalse(life.Claim());
            lot.GameTime+=1440;
            Assert.AreEqual(0,life.Streak);
            Assert.AreEqual(70,life.Reward);
        }

        private static PropertyObject GardenItem(string name,int x,int y) {
            var preset=FurniturePresets.Instance.GetFurniturePresets(ObjectCategory.Gardening).Single(o=>o.name==name);
            var lot=PropertyController.Property;
            return lot.PlacePropertyObject(lot.GetTerrainTile(x,y), ObjectRotation.SouthWest,preset);
        }

        [UnityTest]
        public IEnumerator PlantWaterHarvestAndSellOnlyOnce() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var box = GardenItem("Kitchen box",18,18);
            var wallet = Controllers.Singletons.MoneyController.Instance;
            actor.TilePosition=new Vector2Int(18,17);
            actor.needs.SetAll(.82f);
            lot.GameTime=480;
            actor.life.Nature=Temperament.Gardener;
            PonyAction Choose(string id) => box.GetActions(actor,false).Single(a=>a.identifier=="briar.garden."+id);
            void Play(PonyAction action) {
                actor.QueueActionFirst(action);
                for(int i=0;i<6;i++) actor.OnTick();
                Assert.IsTrue(action.finished);
                Assert.IsEmpty(box.users);
            }
            Assert.AreEqual(0,Choose("berry").AutonomyScore);
            actor.life.AutoTend=true;
            Assert.Greater(Choose("berry").AutonomyScore,0);
            Play(Choose("tomato"));
            Assert.AreEqual(1,KitchenGarden.Stage(box));
            var water = Choose("water");
            actor.QueueActionFirst(water);
            actor.OnTick();
            actor.CancelAction(water);
            actor.OnTick();
            Assert.IsEmpty(box.users);
            Assert.AreEqual(-1,KitchenGarden.Remaining(box));
            Play(Choose("water"));
            Assert.AreEqual(90,KitchenGarden.Remaining(box));
            Assert.AreEqual(2,KitchenGarden.Stage(box));
            lot.GameTime+=60;
            Assert.AreEqual(3,KitchenGarden.Stage(box));
            lot.GameTime+=30;
            Assert.AreEqual(4,KitchenGarden.Stage(box));
            int cash = wallet.Funds;
            var stale=Choose("sell");
            var valid=Choose("sell");
            actor.QueueActionFirst(valid);
            actor.OnTick();
            var saved=actor.GetGamePonyData().actionQueue.Single();
            var resumed=ActionManager.LoadFromData(actor,saved,lot);
            Assert.AreEqual(1,resumed.data.GetInt("garden.time",0));
            actor.CancelAction(valid);
            actor.OnTick();
            actor.QueueActionFirst(resumed);
            for(int i=1;i<6;i++) actor.OnTick();
            Assert.AreEqual(0,KitchenGarden.Stage(box));
            Assert.AreEqual(cash+60,wallet.Funds);
            Assert.AreEqual(1,actor.life.Harvests);
            Assert.AreEqual(HomeLife.Grow,actor.life.Done);
            actor.QueueActionFirst(stale);
            actor.OnTick();
            Assert.AreEqual(cash+60,wallet.Funds);
            Play(Choose("berry"));
            Play(Choose("water"));
            lot.GameTime+=65;
            actor.needs.Hunger=.24f;
            Play(Choose("eat"));
            Assert.Greater(actor.needs.Hunger,.5f);
            Assert.AreEqual(2,actor.life.Harvests);
            Assert.AreEqual(cash+60,wallet.Funds);
        }

        [UnityTest]
        public IEnumerator OnlyRealRainWatersExposedPlanters() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var actor = HouseholdController.Instance.selectedPony;
            var sky=lot.GetComponent<Skies>();
            var box=GardenItem("Kitchen box",18,18);
            actor.TilePosition=new Vector2Int(18,17);
            lot.GameTime=810;
            var action=box.GetActions(actor,false).Single(a=>a.identifier=="briar.garden.squash");
            actor.QueueActionFirst(action);
            for(int i=0;i<6;i++) actor.OnTick();
            sky.Cycle();
            yield return new WaitForSecondsRealtime(1.37f);
            Assert.Greater(sky.Rain,.75f);
            Assert.AreEqual(810,lot.GameTime);
            Assert.IsFalse(sky.Wet);
            Assert.AreEqual(-1,KitchenGarden.Remaining(box));
            sky.Cycle();
            lot.GameTime=820;
            Assert.IsTrue(sky.Wet);
            Assert.IsTrue(Skies.Exposed(box.TilePosition));
            Assert.IsFalse(Skies.Exposed(new Vector2Int(7,7)));
            Assert.AreEqual(125,KitchenGarden.Remaining(box));
            lot.GameTime=945;
            Assert.IsFalse(sky.Wet);
            Assert.AreEqual(4,KitchenGarden.Stage(box));
            Assert.AreEqual(-1,Skies.FirstShower(2880,4319));
            Assert.AreEqual(5311,Skies.FirstShower(2880,5760));
            Assert.AreEqual(820,Skies.FirstShower(0,1440));
            Assert.AreEqual(-1,Skies.FirstShower(915,1440));
        }

        [UnityTest]
        public IEnumerator NewGardenCatalogAndRestImproveComfort() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var hud=HUDController.Instance;
            var bar=CatalogController.Instance;
            ModeController.Instance.SwitchMode(HudPanel.Build);
            yield return null;
            var browse=hud.GetComponentsInChildren<Button>().Single(b=>b.name=="cat_flora");
            browse.onClick.Invoke();
            yield return null;
            Assert.IsTrue(bar.catalogBar.gameObject.activeSelf);
            Assert.IsTrue(CatalogItemProvider.GetCatalogItems(ObjectCategory.Gardening).Any(c=>c.name=="Rose trellis"));
            ModeController.Instance.SwitchMode(HudPanel.Live);
            var fountain=GardenItem("Song fountain",18,18);
            actor.TilePosition=new Vector2Int(18,17);
            actor.needs.SetAll(.42f);
            actor.QueueActionFirst(fountain.GetActions(actor,false).Single(a=>a.identifier=="briar.pause"));
            for(int i=0;i<18;i++) actor.OnTick();
            Assert.IsEmpty(fountain.users);
            Assert.Greater(actor.needs.Comfort,.7f);
            Assert.Greater(actor.needs.Fun,.6f);
            Assert.AreEqual(0,actor.life.Stars);
        }

        [UnityTest]
        public IEnumerator SavedCleanupRaceReleasesOnePonyAndDisposesThePlateOnce() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var holder=lot.ponies.Values.First(p=>p!=actor);
            var preset=FurniturePresets.Instance.GetFurniturePresets(ObjectCategory.None).Single(p=>p.Type=="food");
            var plate=lot.PlacePropertyObject(lot.GetTerrainTile(8,7),ObjectRotation.NorthWest,preset);
            var dishId=plate.id;
            PonyAction Cleanup(Model.Ponies.Pony p) => plate.GetActions(p,true).Single(a=>a.identifier=="foodCleanUp");
            actor.needs.SetAll(0);
            holder.needs.SetAll(0);
            Assert.Greater(Care.Priority(actor,"toiletUse"),Care.Priority(actor,"fridgePrepare"));
            Assert.Greater(Care.Priority(actor,"fridgePrepare"),Care.Priority(actor,"stereoDance"));
            Assert.AreEqual(0,Cleanup(actor).AutonomyScore,"A fresh breakfast is not rubbish.");
            plate.data.Put("foodLeft",0f);
            var duplicate=Cleanup(actor).GetData();
            var primary=Cleanup(holder).GetData();
            duplicate.tickCount=primary.tickCount=4043;
            duplicate.trigger=(int)PonyActionTrigger.FreeWill;
            holder.PickUp(plate);
            actor.TilePosition=new Vector2Int(9,8);
            holder.TilePosition=new Vector2Int(9,7);
            Assert.IsEmpty(plate.GetActions(actor,true));
            var stale=ActionManager.LoadFromData(actor,duplicate,lot);
            var use=ActionManager.LoadFromData(holder,primary,lot);
            actor.QueueAction(stale,PonyActionTrigger.FreeWill);
            holder.QueueActionFirst(use);
            actor.OnTick();
            Assert.IsTrue(stale.finished);
            Assert.IsEmpty(actor.queuedActions);
            Assert.AreSame(plate,holder.HoofSlot.SlotObject);
            Assert.IsNull(actor.HoofSlot.SlotObject);
            holder.OnTick();
            Assert.IsTrue(use.finished);
            Assert.IsEmpty(holder.queuedActions);
            Assert.IsNull(holder.HoofSlot.SlotObject);
            Assert.IsFalse(lot.propertyObjects.ContainsKey(dishId));
            Assert.AreEqual(0,holder.GetGamePonyData().hoofObject?.id??0);
            yield return null;
            Assert.IsTrue(plate==null);
        }

        [UnityTest]
        public IEnumerator BreakfastCannotTakeTheLastCoinsTwice() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var wallet=Controllers.Singletons.MoneyController.Instance;
            var fridge=lot.propertyObjects.Values.Single(item=>item.Type=="fridge");
            var order=fridge.GetActions(actor,false).Single(a=>a.identifier=="fridgePrepare");
            actor.needs.SetAll(.1f);
            actor.TilePosition=new Vector2Int(9,10);
            wallet.SetFunds(9);
            Assert.AreEqual(0,order.AutonomyScore);
            actor.QueueActionFirst(order);
            actor.OnTick();
            Assert.AreEqual(9,wallet.Funds);
            Assert.IsNull(actor.HoofSlot.SlotObject);
            Assert.IsTrue(order.finished);
        }

        [UnityTest]
        public IEnumerator MarketControlsFrameTheStreetAndRestoreTheCamera() {
            yield return OpenFreshCottage();
            yield return null;
            var lot=PropertyController.Property;
            var rail=lot.GetComponent<HearthHud>();
            var camera=Camera.main;
            var holder=CameraController.Instance.holder;
            var at=holder.position;
            var angle=holder.rotation;
            float size=camera.orthographicSize;
            int objects=lot.propertyObjects.Count;
            Button Find(string id) => HUDController.Instance.GetComponentsInChildren<Button>().Single(b=>b.name==id);
            rail.OpenClassicTab(4);
            Find("Market  N").onClick.Invoke();
            yield return null;
            Assert.IsTrue(rail.AtMarket);
            Assert.AreEqual(3,lot.GetComponent<MarketStreet>().transform.Find("Lantern Market").GetComponentsInChildren<MeadowPony>().Length);
            var streetPosition=holder.position;
            var streetAngle=holder.rotation;
            for(int i=0;i<3;i++) {
                Find("Stall "+i).onClick.Invoke();
                yield return null;
                var point=camera.WorldToViewportPoint(new Vector3(Market.Centre(i)+.5f,1.3f,-1.67f));
                Assert.That(point.x,Is.InRange(.07f,.63f));
                Assert.Less(Vector3.Distance(holder.position,streetPosition),.001f);
                Assert.Less(Quaternion.Angle(holder.rotation,streetAngle),.05f);
                Assert.That(point.y,Is.InRange(.44f,.72f));
            }
            Find("Switch destination").onClick.Invoke();
            Assert.IsTrue(Find("Pack from garden"));
            Assert.Less(Vector3.Distance(holder.position,at),.01f);
            Assert.Less(Quaternion.Angle(holder.rotation,angle),.05f);
            Assert.AreEqual(size,camera.orthographicSize);
            PropertyController.Property.GetComponent<HearthHud>().OpenClassicTab(3);
            Find("Study book").onClick.Invoke();
            Assert.IsFalse(rail.AtMarket);
            Assert.IsTrue(lot.GetComponent<SkillsDesk>().IsOpen);
            Assert.AreEqual(objects,lot.GetPropertyData().propertyObjectDatas.Length);
            Assert.AreEqual(2,lot.ponies.Count);
            Assert.IsTrue(Assets.Scripts.Controllers.TimeController.Instance.IsPaused());
        }

        [UnityTest]
        public IEnumerator MarketJobPromotesOnlyAfterTrainingAndPaysOncePerDay() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var wallet=Controllers.Singletons.MoneyController.Instance;
            var file=p.life.Market;
            p.TilePosition=new Vector2Int(Market.Centre(2),0);
            p.needs.SetAll(.88f);
            lot.GameTime=480;
            void Run(Errand kind,int length) {
                Assert.IsTrue(Market.Queue(p,2,kind));
                for(int i=0;i<length;i++) p.OnTick();
                Assert.IsEmpty(p.queuedActions);
            }
            int cash=wallet.Funds;
            Run(Errand.Chat,8);
            Run(Errand.Learn,20);
            Assert.AreEqual(1,p.skills[Skill.Mechanical].practice);
            Assert.AreEqual(1,p.skills.Level(Skill.Mechanical));
            int first=Market.Wage(p,2);
            Run(Errand.Shift,50);
            Assert.AreEqual(cash+first,wallet.Funds);
            Assert.IsTrue(file.Worked);
            Assert.IsFalse(Market.Queue(p,1,Errand.Shift));
            Assert.AreEqual(0,file[2].rank);
            Assert.AreEqual(2,p.skills.Level(Skill.Mechanical));
            Assert.AreEqual(0,file[0].shifts);
            lot.GameTime+=1440;
            int second=Market.Wage(p,2);
            Run(Errand.Shift,50);
            Assert.AreEqual(first+second,file.pay);
            Assert.AreEqual(cash+first+second,wallet.Funds);
            Assert.AreEqual(1,file[2].rank);
            Assert.Greater(Market.Wage(p,2),second);
            Assert.Less(Market.Cost(p,2),24);
            Assert.AreEqual(0,lot.ponies.Values.First(q=>q!=p).life.Market.pay);
        }

        [UnityTest]
        public IEnumerator CanceledOrBlockedShiftsNeverPayAndAutomaticShiftsRespectOrders() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            int x=Market.Centre(1);
            p.TilePosition=new Vector2Int(x,0);
            p.needs.SetAll(.8f);
            var choices=new System.Collections.Generic.List<PonyAction>();
            lot.GameTime=600;
            Market.Consider(p,choices);
            Assert.IsEmpty(choices);
            p.life.Market.autoStall=2;
            Market.Consider(p,choices);
            var shift=choices.Single();
            Assert.AreEqual(47,shift.AutonomyScore);
            p.QueueAction(shift,PonyActionTrigger.FreeWill);
            for(int i=0;i<43;i++) p.OnTick();
            Assert.IsTrue(Market.Queue(p,1,Errand.Chat));
            p.OnTick();
            Assert.IsTrue(shift.canceled);
            Assert.IsFalse(p.life.Market.Worked);
            choices.Clear();
            Market.Consider(p,choices);
            Assert.IsEmpty(choices);
            for(int i=0;i<8;i++) p.OnTick();
            p.TilePosition=new Vector2Int(x,1);
            for(int d=-1;d<=1;d++) GardenItem("Kitchen box",x+d,0);
            Assert.IsTrue(Market.Queue(p,1,Errand.Shift));
            p.OnTick();
            Assert.IsEmpty(p.queuedActions);
            Assert.AreEqual(0,p.life.Market.pay);
            lot.GameTime=1200;
            Assert.IsFalse(Market.Queue(p,1,Errand.Shift));
            lot.GameTime=540;
            p.needs.Hunger=.1f;
            Assert.IsFalse(Market.Queue(p,1,Errand.Shift));
            Market.Consider(p,choices);
            Assert.IsEmpty(choices);
        }

        [UnityTest]
        public IEnumerator MarketDeliveryResumesFromSnapshotWithoutDoubleSpending() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            p.TilePosition=new Vector2Int(Market.Centre(0),0);
            p.life.Market[0].portions=2;
            int price=Market.Payout(p,0);
            var wallet=Controllers.Singletons.MoneyController.Instance;
            int cash=wallet.Funds;
            Assert.IsTrue(Market.Queue(p,0,Errand.Deliver));
            Assert.IsFalse(Market.Queue(p,0,Errand.Deliver));
            p.OnTick();p.OnTick();
            var save=JsonUtility.FromJson<PropertyData>(JsonUtility.ToJson(lot.GetPropertyData())).ponies.Single(d=>d.uuid==p.uuid.ToString());
            p.CancelAction(p.currentAction);
            p.OnTick();
            Assert.AreEqual(2,p.life.Market[0].portions);
            Assert.AreEqual(cash,wallet.Funds);
            p.life.Load(save.homeLife);
            var order=save.actionQueue.Single();
            var restored=ActionManager.LoadFromData(p,order,lot);
            Assert.AreEqual(2,((Market.Visit)restored).Minutes);
            p.QueueActionFirst(restored);
            for(int j=0;j<4;j++) p.OnTick();
            Assert.AreEqual(1,p.life.Market[0].portions);
            Assert.AreEqual(2,save.homeLife.market[0].portions);
            Assert.AreEqual(price+cash,wallet.Funds);
            p.QueueActionFirst(ActionManager.LoadFromData(p,order,lot));
            p.OnTick();
            Assert.AreEqual(1,p.life.Market[0].portions);
            Assert.AreEqual(price+cash,wallet.Funds);
            Assert.IsEmpty(p.queuedActions);
            lot.GameTime+=1440;
            Assert.IsTrue(Market.Queue(p,0,Errand.Deliver));
        }

        [UnityTest]
        public IEnumerator KitchenGardenProvidesDinnerAndAnInterruptedCookKeepsIngredients() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            p.TilePosition=new Vector2Int(16,17);
            var box=GardenItem("Kitchen box",16,18);
            var basket=p.life.Market[2];
            void Garden(string id) {
                p.QueueActionFirst(box.GetActions(p,false).Single(a=>a.identifier=="briar.garden."+id));
                for(int j=0;j<6;j++) p.OnTick();
            }
            Garden("tomato");
            Garden("water");
            lot.GameTime+=91;
            Assert.IsTrue(Kitchen.Pack(p,2));
            for(int j=0;j<6;j++) p.OnTick();
            Assert.AreEqual(0,KitchenGarden.Stage(box));
            Assert.AreEqual(1,basket.ingredients);
            Assert.AreEqual(1,p.life.Harvests);
            Assert.IsFalse(Kitchen.Pack(p,2));
            p.TilePosition=new Vector2Int(9,9);
            Assert.IsTrue(Kitchen.Prepare(p,2));
            p.OnTick();p.OnTick();
            var cook=(Kitchen.Cook)p.currentAction;
            Assert.AreEqual(2,cook.Minutes);
            var save=p.GetGamePonyData().actionQueue.Single();
            p.CancelAction(cook);
            p.OnTick();
            Assert.AreEqual(1,basket.ingredients);
            Assert.IsEmpty(cook.target.users);
            var resume=(Kitchen.Cook)ActionManager.LoadFromData(p,save,lot);
            p.QueueActionFirst(resume);
            for(int j=2;j<resume.Duration;j++) p.OnTick();
            Assert.AreEqual(0,basket.ingredients);
            Assert.AreEqual(2,basket.portions);
            Assert.IsFalse(Kitchen.Prepare(p,2));
            Assert.IsEmpty(p.queuedActions);
            p.needs.SetAll(.1f);
            Assert.IsTrue(Care.Help(p,0));
            for(int j=0;j<7;j++) p.OnTick();
            Assert.AreEqual(1,basket.portions);
            Assert.Greater(p.needs.Hunger,.5f);
            Assert.Greater(p.needs.Energy,.2f);
        }

        [UnityTest]
        public IEnumerator SharingSoupRequiresTwoServingsAndAFriendWhoCanJoin() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var q=lot.ponies.Values.First(other=>other!=p);
            p.TilePosition=new Vector2Int(6,6);
            q.TilePosition=new Vector2Int(8,6);
            p.needs.SetAll(.26f);q.needs.SetAll(.22f);
            var basket=p.life.Market[1];
            basket.portions=1;
            Assert.IsFalse(Kitchen.Invite(p,1));
            basket.portions=2;
            Assert.IsTrue(Kitchen.Invite(p,1));
            p.OnTick();
            p.CancelAction(p.currentAction);
            p.OnTick();
            Assert.AreEqual(2,basket.portions);
            Assert.IsTrue(Kitchen.Invite(p,1));
            for(int j=0;j<7;j++) p.OnTick();
            Assert.AreEqual(0,basket.portions);
            Assert.Greater(q.needs.Hunger,.8f);
            Assert.Greater(p.needs.Comfort,.5f);
            Assert.Greater(p.friends.Score(q),10);
            Assert.Greater(q.friends.Score(p),10);
            Assert.IsFalse(Kitchen.Invite(p,1));
        }

        [UnityTest]
        public IEnumerator TwoShoppersCannotSpendTheSameLastCoins() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var q=lot.ponies.Values.First(other=>other!=p);
            var wallet=Controllers.Singletons.MoneyController.Instance;
            wallet.ChangeFunds(Market.Cost(p,0)-wallet.Funds);
            p.TilePosition=new Vector2Int(20,0);
            q.TilePosition=new Vector2Int(19,0);
            Assert.IsTrue(Market.Queue(p,0,Errand.Shop));
            Assert.IsTrue(Market.Queue(q,0,Errand.Shop));
            for(int i=0;i<5;i++) {p.OnTick();q.OnTick();}
            Assert.AreEqual(0,wallet.Funds);
            Assert.AreEqual(1,p.life.Market[0].ingredients);
            Assert.AreEqual(0,q.life.Market[0].ingredients);
            Assert.IsEmpty(q.queuedActions);
            Assert.IsFalse(Market.Queue(q,0,Errand.Shop));
        }

        [UnityTest]
        public IEnumerator OlderHomesAndDamagedBasketCountsRecoverWithoutSharingState() {
            yield return OpenFreshCottage();
            var p=HouseholdController.Instance.selectedPony;
            p.life.Load(new LifeRecord {nature=1,stars=6,market=null});
            Assert.AreEqual(6,p.life.Stars);
            Assert.AreEqual(Temperament.Gardener,p.life.Nature);
            Assert.AreEqual(0,p.life.Market[2].rank);
            p.life.Load(new LifeRecord {market=new MarketRecord {
                autoStall=20,stalls=new[]{new StallRecord{affinity=999,portions=-4,rank=19,ingredients=300},null}
            }});
            Assert.AreEqual(100,p.life.Market[0].affinity);
            Assert.AreEqual(0,p.life.Market[0].portions);
            Assert.AreEqual(2,p.life.Market[0].rank);
            Assert.AreEqual(12,p.life.Market[0].ingredients);
            Assert.AreEqual(0,p.life.Market[1].shifts);
            Assert.AreEqual(0,p.life.Market[2].portions);
            var saved=p.life.Save();
            p.life.Market[2].portions=2;
            Assert.AreEqual(0,saved.market[2].portions);
        }

        [UnityTest]
        public IEnumerator NewCottageBedroomsHaveClearRoutesAndPrivateRooms() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var start=new Vector2Int(6,7);
            Assert.IsTrue(lot.IsInsideRoom(new Vector2Int(5,13)));
            Assert.IsTrue(lot.IsInsideRoom(new Vector2Int(9,13)));
            Assert.AreNotSame(lot.GetRoom(new Vector2Int(5,13)),lot.GetRoom(new Vector2Int(9,13)));
            Assert.AreEqual(2,lot.propertyObjects.Values.Count(o=>o.Type=="singleBed"));
            foreach(var type in new[]{"shower","bathtub","briarBasin","briarFish","briarWardrobe","toilet"})
                Assert.AreEqual(1,lot.propertyObjects.Values.Count(o=>o.Type==type));
            foreach(var to in new[]{new Vector2Int(5,15),new Vector2Int(6,15),new Vector2Int(8,14),new Vector2Int(10,14),
                new Vector2Int(9,12),new Vector2Int(9,13),new Vector2Int(5,8),new Vector2Int(6,12)})
                Assert.NotNull(Model.Ponies.Pathfinding.PathToTile(start,to),"No path to "+to);
            Assert.NotNull(Model.Ponies.Pathfinding.PathToTile(start,new Vector2Int(Market.Centre(0),0)));
        }

        [UnityTest]
        public IEnumerator HouseholdCreatorValidatesNamesAndKeepsOriginalLotsSeparate() {
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            yield return null;
            var loader=new PropertyLoader();
            if(loader.PropertyExists(TownHomes.Willow) || loader.PropertyExists(TownHomes.Maple))
                Assert.Ignore("The additional houses already have saves.");
            Assert.IsFalse(TownHomes.IsNewAddress(0));
            Assert.IsFalse(TownHomes.ValidNames("  ", "Bea"));
            Assert.IsFalse(TownHomes.ValidNames("Rose", " rose "));
            Assert.IsTrue(TownHomes.ValidNames("Rose", "Ada"));
            Button Find(string id) => GameObject.Find(id).GetComponent<Button>();
            Find("Address 101").onClick.Invoke();
            Find("Choose resident 1").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();
            var nameBox=GameObject.Find("Pony name").GetComponent<InputField>();
            string secondName=nameBox.text;Find("Finish pony").onClick.Invoke();
            Find("Choose resident 0").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();
            nameBox=GameObject.Find("Pony name").GetComponent<InputField>();
            nameBox.text=secondName;
            Assert.IsFalse(Find("Finish pony").IsInteractable());
            nameBox.text="Bluebell";Find("Next Kind").onClick.Invoke();Find("Next Accessory").onClick.Invoke();
            Find("Finish pony").onClick.Invoke();
            Find("Choose resident 1").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();
            Assert.AreEqual(secondName,GameObject.Find("Pony name").GetComponent<InputField>().text);
            Find("Finish pony").onClick.Invoke();
            Find("Choose resident 0").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();
            Assert.AreEqual("Bluebell",GameObject.Find("Pony name").GetComponent<InputField>().text);
            Find("Finish pony").onClick.Invoke();Assert.IsTrue(Find("Save family").IsInteractable());
            Find("Cancel family").onClick.Invoke();
            Assert.IsFalse(loader.PropertyExists(TownHomes.Willow));
            var design=loader.LoadOrCreateProperty(TownHomes.Maple);
            Assert.AreEqual("Maple Lodge",design.name);Assert.AreEqual(2,design.householdData.ponies.Length);
            Assert.IsFalse(loader.PropertyExists(TownHomes.Maple));
            var empty=loader.LoadOrCreateProperty(1);Assert.IsNull(empty.householdData);
            Assert.Throws<System.ArgumentException>(()=>loader.StartHousehold(empty));
        }

        [UnityTest]
        public IEnumerator SecondHomeHasGardenStallsAndPassableDoors() {
            yield return OpenFreshCottage();
            if(new PropertyLoader().PropertyExists(TownHomes.Willow)) Assert.Ignore("Willow House already saved.");
            GameController.Instance.EnterLot(TownHomes.Willow);
            yield return null;yield return null;yield return null;
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            var lot=PropertyController.Property;
            Assert.AreEqual(TownHomes.Willow,lot.id);
            Assert.NotNull(lot.GetComponent<MarketStreet>());
            Assert.IsTrue(lot.IsInsideRoom(new Vector2Int(6,7)));
            var tiles=lot.propertyObjects.Values.SelectMany(o=>o.GetOccupiedTiles()).ToArray();
            Assert.AreEqual(tiles.Length,tiles.Distinct().Count());
            var doors=lot.propertyObjects.Values.Where(o=>o.Type=="door").ToArray();
            Assert.AreEqual(5,doors.Length);
            foreach(var door in doors) {
                var border=door.GetRequiredWallBorders().Single();
                Assert.IsTrue(lot.walls.ContainsKey(border));
                Assert.IsTrue(lot.IsBorderPassable(border));
            }
            var home=new Vector2Int(6,7);
            foreach(var spot in new[]{new Vector2Int(10,2),new Vector2Int(5,15),new Vector2Int(9,14),
                new Vector2Int(20,0),new Vector2Int(12,5),new Vector2Int(5,6),new Vector2Int(6,4),new Vector2Int(4,9)})
                Assert.NotNull(Model.Ponies.Pathfinding.PathToTile(home,spot),"Unreachable "+spot);
            var actor=HouseholdController.Instance.selectedPony;
            foreach(var skill in new[]{Skill.Creativity,Skill.Charisma})
                Assert.NotNull(Lessons.Find(actor,skill,Session.Practice));
        }

        [UnityTest]
        public IEnumerator NightAlarmSurvivesMidnightAndReleasesTheBedAtWakeTime() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var bed=lot.propertyObjects.Values.Single(o=>o.Type=="singleBed" && o.TilePosition.x==4);
            p.needs.SetAll(.85f);
            lot.GameTime=22*60;
            p.life.Routine=true;
            p.life.Bedtime=22;
            p.life.Wakeup=7;
            Assert.IsTrue(AtHome.Due(p));
            p.TilePosition=new Vector2Int(5,15);
            AtHome.Choose(p,bed);
            Assert.IsTrue(AtHome.Queue(p,"singleBedSleep"));
            p.OnTick();
            Assert.IsTrue(bed.users.Contains(p));
            var order=p.GetGamePonyData().actionQueue.Single();
            var restored=ActionManager.LoadFromData(p,order,lot);
            Assert.AreEqual(1860,restored.data.GetInt("sleep.alarm",0));
            lot.GameTime=1859;
            p.needs.Energy=1;
            p.OnTick();
            Assert.AreEqual(bed.TilePosition,p.TilePosition);
            Assert.IsFalse(AtHome.Morning(p));
            lot.GameTime++;
            p.OnTick();
            Assert.IsEmpty(bed.users);
            Assert.IsEmpty(p.queuedActions);
            Assert.AreEqual(1860,p.life.RestedUntil);
            Assert.IsTrue(AtHome.Morning(p));
            Assert.IsFalse(AtHome.Due(p));
            var state=p.life.Save();
            p.life.Load(new LifeRecord());
            Assert.IsFalse(p.life.Routine);
            p.life.Load(state);
            Assert.IsTrue(p.life.Routine);
            Assert.AreSame(bed,AtHome.Bed(p));
        }

        [UnityTest]
        public IEnumerator NapEndsAfterThirtyMinutesAndDoesNotSetAnAlarm() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(other=>other!=p);
            var bed=lot.propertyObjects.Values.Single(o=>o.Type=="singleBed" && o.TilePosition.x==7);
            AtHome.Choose(peer,bed);
            AtHome.Choose(p,bed);
            Assert.IsNull(AtHome.Bed(peer));
            p.needs.SetAll(.5f);
            p.TilePosition=new Vector2Int(6,15);
            Assert.IsTrue(AtHome.Queue(p,AtHome.Nap));
            Assert.IsFalse(AtHome.Queue(p,AtHome.Nap));
            p.OnTick();
            for(int i=0;i<29;i++) p.OnTick();
            Assert.AreEqual(29,p.currentAction.data.GetInt("sleep.minutes",0));
            Assert.AreEqual(0,p.currentAction.data.GetInt("sleep.alarm",0));
            Assert.IsTrue(bed.users.Contains(p));
            GardenItem("Kitchen box",6,15);
            p.OnTick();
            Assert.Greater(p.needs.Energy,.5f);
            Assert.IsEmpty(p.queuedActions);
            Assert.IsEmpty(bed.users);
            Assert.IsTrue(lot.IsTilePassable(p.TilePosition));
            Assert.AreEqual(14,p.TilePosition.y);
        }

        [UnityTest]
        public IEnumerator RoutineCareTracksDaysAndReleasesObjects() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var tank=lot.propertyObjects.Values.Single(o=>o.Type=="briarFish");
            p.needs.SetAll(.55f);
            p.life.Routine=true;
            p.life.Wakeup=7;
            p.life.FeedFish=true;
            lot.GameTime=480;
            p.TilePosition=new Vector2Int(9,13);
            Assert.IsTrue(AtHome.Morning(p));
            Assert.IsTrue(AtHome.Queue(p,AtHome.Brush));
            for(int i=0;i<6;i++) p.OnTick();
            Assert.AreEqual(AtHome.Day,p.life.Brushed);
            Assert.IsFalse(AtHome.Morning(p));
            Assert.Greater(p.needs.Hygiene,.65f);
            p.TilePosition=new Vector2Int(5,8);
            Assert.IsTrue(AtHome.Queue(p,AtHome.Feed));
            for(int i=0;i<5;i++) p.OnTick();
            Assert.AreEqual(AtHome.Day,tank.data.GetInt("fedDay",0));
            Assert.IsEmpty(tank.users);
            Assert.IsFalse(AtHome.Queue(p,AtHome.Feed));
            lot.GameTime+=1440;
            Assert.IsTrue(AtHome.Morning(p));
            var feed=tank.GetActions(p,false).Single(a=>a.identifier==AtHome.Feed);
            Assert.Greater(feed.AutonomyScore,0);
            p.life.FeedFish=false;
            Assert.AreEqual(0,feed.AutonomyScore);
        }

        [UnityTest]
        public IEnumerator PlayerOrderWakesAnAutonomousSleeperAndShowerCanBeInterrupted() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var bed=lot.propertyObjects.Values.Single(o=>o.Type=="singleBed" && o.TilePosition.x==4);
            var shower=lot.propertyObjects.Values.Single(o=>o.Type=="shower");
            p.needs.SetAll(.6f);
            lot.GameTime=23*60;
            p.life.Routine=true;
            p.TilePosition=new Vector2Int(5,15);
            p.QueueAction(bed.GetActions(p,false).Single(a=>a.identifier=="singleBedSleep"),PonyActionTrigger.FreeWill);
            p.OnTick();
            Assert.IsTrue(bed.users.Contains(p));
            Assert.IsTrue(Care.Help(p,4));
            p.OnTick();
            Assert.IsEmpty(bed.users);
            Assert.IsFalse(AtHome.Due(p));
            p.TilePosition=new Vector2Int(8,14);
            p.OnTick();
            Assert.AreEqual("shower",p.currentAction.identifier);
            Assert.IsTrue(shower.users.Contains(p));
            Assert.Greater(p.needs.Hygiene,.6f);
            p.CancelAction(p.currentAction);
            p.OnTick();
            Assert.IsEmpty(shower.users);
            Assert.IsEmpty(p.queuedActions);
            Assert.IsTrue(lot.IsTilePassable(p.TilePosition));
        }

        [Test]
        public void SavedPortionsKeepTheirDecimalPointAcrossLocales() {
            var thread=System.Threading.Thread.CurrentThread;
            var previous=thread.CurrentCulture;
            try {
                foreach(string locale in new[]{"de-DE","fr-FR","en-US"}) {
                    thread.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo(locale);
                    foreach(float fraction in new[]{.60f,.7999998f,-.175f,2e-6f}) {
                        var pair=Model.Data.DataPair.FromValues("foodLeft",fraction);
                        var copy=JsonUtility.FromJson<Model.Data.DataPair>(JsonUtility.ToJson(pair));
                        Assert.AreEqual(fraction,(float)copy.GetValue(null),1e-7f,locale);
                    }
                }
            } finally {thread.CurrentCulture=previous;}
        }

        [UnityTest]
        public IEnumerator DamagedMealOnAnOlderLotCannotHoldUpThePlayersQueue() {
            yield return OpenFreshCottage();
            var lot=PropertyController.Property;
            var p=HouseholdController.Instance.selectedPony;
            var preset=FurniturePresets.Instance.GetFurniturePresets(ObjectCategory.None).Single(s=>s.Type=="food");
            var plate=lot.PlacePropertyObject(lot.GetTerrainTile(8,7),ObjectRotation.NorthWest,preset);
            plate.data.Put("foodLeft",7999998f);
            plate.data.Put("nutrition",6f);
            p.needs.SetAll(.1f);
            var order=plate.GetActions(p,false).Single(a=>a.identifier=="foodEat").GetData();
            order.tickCount=6;
            p.PickUp(plate);
            plate.users.Add(p);
            var eat=ActionManager.LoadFromData(p,order,lot);
            p.QueueActionFirst(eat);
            p.OnTick();
            Assert.Less(p.needs.Hunger,.15f);
            Assert.Less(plate.data.GetFloat("foodLeft",1f),1f);
            for(int i=1;i<32 && !eat.finished;i++) p.OnTick();
            Assert.IsTrue(eat.finished);
            Assert.Greater(p.needs.Hunger,.5f);
            Assert.IsEmpty(plate.users);
            Assert.AreEqual("foodCleanUp",p.queuedActions.Single().identifier);
        }

        [UnityTest]
        public IEnumerator RoutineTabChangesOnlyTheSelectedResident() {
            yield return OpenFreshCottage();
            yield return null;
            var p=HouseholdController.Instance.selectedPony;
            var peer=PropertyController.Property.ponies.Values.First(other=>other!=p);
            var hud=HUDController.Instance;
            Button Find(string id) => hud.GetComponentsInChildren<Button>().Single(b=>b.name==id);
            PropertyController.Property.GetComponent<HearthHud>().OpenClassicTab(4);
            Find("Open journal").onClick.Invoke();
            Find("Journal page 2").onClick.Invoke();
            Find("Wake next").onClick.Invoke();
            Find("Schedule sleep").onClick.Invoke();
            Find("Cycle bed").onClick.Invoke();
            Find("Auto feed").onClick.Invoke();
            yield return null;
            Assert.IsTrue(p.life.Routine && p.life.FeedFish);
            Assert.AreEqual(8,p.life.Wakeup);
            Assert.IsNotNull(AtHome.Bed(p));
            Assert.IsFalse(peer.life.Routine || peer.life.FeedFish);
            Assert.AreEqual(7,peer.life.Wakeup);
            Assert.IsNull(AtHome.Bed(peer));
            Find("Close day book").onClick.Invoke();
            Assert.IsTrue(Assets.Scripts.Controllers.TimeController.Instance.IsPaused());
        }

        [UnityTest]
        public IEnumerator RightDragKeepsTheGrabbedPointAtThePointer() {
            yield return OpenFreshCottage();
            var view=Camera.main;
            var rig=CameraController.Instance;
            var holder=rig.holder;
            var original=holder.position;
            float sizeAtStart=view.orthographicSize;
            var centre=view.pixelRect.center;
            foreach(var turn in Enumerable.Range(0,4)) {
                foreach(float size in new[]{1f,3.8f,7.21f,16f,32f}) {
                    view.orthographicSize=size;
                    foreach(var movement in new[]{new Vector2(90,0),new Vector2(0,110),new Vector2(-64,-94)}) {
                        holder.position=new Vector3(30,original.y,30);
                        var ray=view.ScreenPointToRay(centre);
                        var ground=new Plane(Vector3.up,Vector3.zero);
                        Assert.IsTrue(ground.Raycast(ray,out var distance));
                        var grabbed=ray.GetPoint(distance);
                        var end=centre+movement;
                        holder.position+=CameraController.GroundDelta(view,centre,end);
                        Assert.Less(Vector2.Distance(end,view.WorldToScreenPoint(grabbed)),.075f,
                            "Incorrect drag at "+size+" facing "+turn+" delta "+movement);
                        Assert.AreEqual(original.y,holder.position.y);
                    }
                }
                rig.Rotate(true);
            }
            holder.position=original;
            view.orthographicSize=sizeAtStart;
        }

        [UnityTest]
        public IEnumerator WheelZoomKeepsThePointUnderThePointerAndRespectsLimits() {
            yield return OpenFreshCottage();
            var rig=CameraController.Instance;
            var view=Camera.main;
            rig.holder.position=new Vector3(31,rig.holder.position.y,31);
            view.orthographicSize=6;
            Vector2 pointer=view.pixelRect.center+new Vector2(62,-49);
            var ray=view.ScreenPointToRay(pointer);
            var point=ray.GetPoint(-ray.origin.y/ray.direction.y);
            foreach(int direction in new[]{1,1,-1,-1}) {
                rig.ZoomAt(direction,pointer);
                Assert.Less(Vector2.Distance(pointer,view.WorldToScreenPoint(point)),.075f);
            }
            Assert.AreEqual(6f,view.orthographicSize,.001f);
            for(int i=0;i<32;i++) rig.ZoomAt(1,pointer);
            Assert.AreEqual(rig.minSize,view.orthographicSize);
            for(int i=0;i<48;i++) rig.ZoomAt(-1,pointer);
            Assert.AreEqual(rig.maxSize,view.orthographicSize);
        }

        [Test]
        public void DashboardScalesWithHeightAndWidthIncluding4K() {
            foreach(var screen in new[]{new Vector2Int(1024,640),new Vector2Int(1280,720),new Vector2Int(1920,1080),
                new Vector2Int(2560,1440),new Vector2Int(3840,2160),new Vector2Int(3440,1080)}) {
                float scale=UI.UiScaler.Scale(screen.x,screen.y);
                Assert.LessOrEqual(1840*scale,screen.x+.01f);
                Assert.LessOrEqual(1010*scale,screen.y+.01f);
                Assert.Greater(scale,.5f);
            }
            Assert.Greater(UI.UiScaler.Scale(3840,2160),2f);
            Assert.Less(UI.UiScaler.Scale(1920,720),UI.UiScaler.Scale(1920,1080));
        }

        [UnityTest]
        public IEnumerator PortraitCancelsFloorObjectAndSocialMenusWithoutOrders() {
            yield return OpenFreshCottage();
            yield return null;
            var hh=HouseholdController.Instance;
            var p=hh.selectedPony;
            var lot=PropertyController.Property;
            var peer=lot.ponies.Values.First(other=>other!=p);
            var bed=lot.propertyObjects.Values.First(o=>o.Type=="singleBed");
            var point=Camera.main.pixelRect.center;
            foreach(var choices in new[]{lot.GetTerrainTile(6,7).GetActions(p,false),bed.GetActions(p,false),peer.GetActions(p,false)}) {
                Assert.IsNotEmpty(choices);
                hh.ShowChoices(choices,point);
                yield return null;
                var menu=Object.FindAnyObjectByType<PieMenu>();
                Assert.IsNotNull(menu);
                var buttons=menu.GetComponentsInChildren<Button>();
                Assert.AreEqual(choices.Count+1,buttons.Length);
                var centre=buttons.Single(b=>b.name=="Dismiss choices");
                Assert.IsNotNull(centre.image.sprite);
                Assert.IsTrue(centre.image.raycastTarget);
                Assert.IsTrue(menu.ConsumesRelease(point));
                var rect=(RectTransform)centre.transform;
                var actual=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                Assert.Less(Vector2.Distance(actual,point),1f);
                centre.onClick.Invoke();
                Assert.IsTrue(menu.ConsumesRelease(point));
                Assert.IsFalse(menu.gameObject.activeSelf);
                yield return null;
                Assert.IsTrue(menu==null);
                Assert.IsEmpty(p.queuedActions);
            }
        }

        [UnityTest]
        public IEnumerator ActionChoicesFitCornersAndCanOnlyQueueOnce() {
            yield return OpenFreshCottage();
            yield return null;
            var hh=HouseholdController.Instance;
            var actor=hh.selectedPony;
            var floor=PropertyController.Property.GetTerrainTile(6,7);
            var walk=floor.GetActions(actor,false).Single(a=>a.identifier=="goHere");
            foreach(int x in new[]{2,Screen.width-2}) foreach(int y in new[]{2,Screen.height-2}) {
                hh.ShowChoices(Enumerable.Repeat(walk,10).ToArray(),new Vector2(x,y));
                yield return null;
                var menu=Object.FindAnyObjectByType<PieMenu>();
                Assert.IsTrue(menu.RepeatAtEdge(new Vector2(x,y)));
                var hitAreas=new System.Collections.Generic.List<Rect>();
                foreach(var button in menu.GetComponentsInChildren<Button>()) {
                    var corners=new Vector3[4];
                    ((RectTransform)button.transform).GetWorldCorners(corners);
                    var r=Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
                    Assert.IsTrue(r.xMin>=0 && r.yMin>=0 && r.xMax<=Screen.width && r.yMax<=Screen.height,r.ToString());
                    Assert.IsFalse(hitAreas.Any(other=>r.Overlaps(other)),r.ToString());
                    hitAreas.Add(r);
                }
                menu.Close();
                yield return null;
            }
            hh.ShowChoices(new[]{walk},Camera.main.pixelRect.center);
            var order=Object.FindAnyObjectByType<PieMenu>().GetComponentsInChildren<Button>().Single(b=>b.name!="Dismiss choices");
            order.onClick.Invoke();
            order.onClick.Invoke();
            Assert.AreSame(walk,actor.queuedActions.Single());
        }

        [UnityTest]
        public IEnumerator QuitLotCanCancelThenReturnWithoutWriting() {
            yield return OpenFreshCottage();
            yield return null;
            Button Find(string id) => HUDController.Instance.GetComponentsInChildren<Button>().Single(b=>b.name==id);
            Find("Go options").onClick.Invoke();
            yield return null;
            Find("opt_quit").onClick.Invoke();
            var dialog=Object.FindAnyObjectByType<SaveWindowController>();
            Assert.IsTrue(dialog.IsOpen);
            dialog.cancelButton.onClick.Invoke();
            Assert.IsFalse(dialog.IsOpen);
            Find("opt_quit").onClick.Invoke();
            dialog.dontSaveButton.onClick.Invoke();
            yield return WaitForScene("PropertyScene");
            yield return null;
            Assert.IsFalse(new PropertyLoader().PropertyExists(0));
            Assert.IsNotNull(GameObject.Find("Exit to desktop"));
        }

        [UnityTest]
        public IEnumerator EachVendorOffersChatWithoutMovingTheCamera() {
            yield return OpenFreshCottage();
            yield return null;
            var hud=PropertyController.Property.GetComponent<HearthHud>();
            var p=HouseholdController.Instance.selectedPony;
            hud.VisitMarket();
            yield return null;
            var holder=CameraController.Instance.holder;
            var position=holder.position;
            var angle=holder.rotation;
            float zoom=Camera.main.orthographicSize;
            for(int n=0;n<3;n++) {
                p.TilePosition=new Vector2Int(Market.Centre(n),0);
                Vector2 pixel=Camera.main.WorldToScreenPoint(new Vector3(Market.Centre(n)+.5f,1.34f,-1.30f));
                var ray=Camera.main.ScreenPointToRay(pixel);
                Assert.AreEqual(n,hud.VendorAt(ray,float.PositiveInfinity));
                Assert.IsTrue(hud.OfferVendor(n,pixel));
                var wheel=Object.FindAnyObjectByType<PieMenu>();
                var chat=wheel.GetComponentsInChildren<Button>().Single(b=>
                    b.GetComponentInChildren<Text>()?.text=="Chat with "+Market.Hosts[n]);
                chat.onClick.Invoke();
                Assert.IsFalse(wheel.gameObject.activeSelf);
                for(int i=0;i<8;i++) p.OnTick();
                Assert.Greater(p.life.Market[n].affinity,0);
                yield return null;
                Assert.Less(Vector3.Distance(holder.position,position),.001f);
                Assert.Less(Quaternion.Angle(holder.rotation,angle),.05f);
                Assert.AreEqual(zoom,Camera.main.orthographicSize);
            }
        }

        [UnityTest]
        public IEnumerator VendorsCanBePickedFromEachSideUnlessObscured() {
            yield return OpenFreshCottage();
            yield return null;
            var hud=PropertyController.Property.GetComponent<HearthHud>();
            Assert.IsFalse(hud.AtMarket);
            for(int n=0;n<3;n++) {
                var centre=new Vector3(Market.Centre(n)+.5f,1.34f,-1.30f);
                foreach(var dir in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}) {
                    // Stalls are four tiles apart and 3.55 tiles wide. Start in
                    // the aisle so neither counter contains the ray origin.
                    var ray=new Ray(centre+dir*2f,-dir);
                    Assert.AreEqual(n,hud.VendorAt(ray,float.PositiveInfinity));
                    Assert.AreEqual(-1,hud.VendorAt(ray,.05f));
                }
            }
        }

        [UnityTest]
        public IEnumerator OriginalAngleBracketKeysTurnInPlaceByOneQuarter() {
            yield return OpenFreshCottage();
            yield return null;
            var holder=CameraController.Instance.holder;
            var position=holder.position;
            var angle=holder.rotation;
            ModeController.Instance.ApplyClassicShortcut(KeyCode.Comma);
            Assert.AreEqual(90f,Quaternion.Angle(holder.rotation,angle),.05f);
            ModeController.Instance.ApplyClassicShortcut(KeyCode.Period);
            Assert.Less(Quaternion.Angle(holder.rotation,angle),.05f);
            Assert.AreEqual(position,holder.position);
        }

        [UnityTest]
        public IEnumerator NaturalCoatsAndManesUseMatchedFrameColours() {
            yield return OpenFreshCottage();
            var residents=PropertyController.Property.ponies.Values;
            Assert.AreEqual(2,residents.Count);
            foreach(var resident in residents) {
                bool sorrel=resident.ponyName=="Sorrel";
                var life=resident.life;
                Assert.AreEqual(0,life.Palette);
                Assert.AreEqual(sorrel?0xFBC474:0xF2F3F8,life.Colour(0));
                Assert.AreEqual(sorrel?0xF7F1B5:0x7162B1,life.Colour(1));
                var meshes=resident.model.Find("Pose").GetComponentsInChildren<MeshFilter>(true);
                var head=meshes.Single(m=>m.name.EndsWith(" head"));
                Assert.AreEqual("Briar/Storybook",head.GetComponent<Renderer>().sharedMaterial.shader.name);
                var colors=head.sharedMesh.colors32;
                for(int part=0;part<2;part++) {
                    int rgb=life.Colour(part);
                    Assert.IsTrue(colors.Any(c=>((c.r<<16)|(c.g<<8)|c.b)==rgb));
                }
            }
        }

        [UnityTest]
        public IEnumerator MuzzlesStayBroadAndEyesFollowTheHead() {
            yield return OpenFreshCottage();
            foreach(var actor in PropertyController.Property.ponies.Values) {
                var meshes=actor.model.Find("Pose").GetComponentsInChildren<MeshFilter>(true);
                var skull=meshes.Single(m=>m.name.EndsWith(" head"));
                var eyes=meshes.Single(m=>m.name.EndsWith(" eyes"));
                Assert.AreSame(skull.transform,eyes.transform.parent);
                var scale=skull.transform.localScale;
                var points=skull.sharedMesh.vertices.Select(v=>Vector3.Scale(v,scale)).ToArray();
                var muzzle=points.Where(v=>v.y<-.05f && v.z>.39f).ToArray();
                Assert.IsNotEmpty(muzzle);
                Assert.Less(muzzle.Max(v=>v.z),.49f);
                Assert.Greater(muzzle.Max(v=>v.x)-muzzle.Min(v=>v.x),.285f);
                Assert.Greater(eyes.sharedMesh.bounds.size.y*scale.y,.27f);
                Assert.Greater(eyes.sharedMesh.bounds.size.z,.15f);
            }
        }

        [UnityTest]
        public IEnumerator EveryMeasuredColourIsSelectableInTheWardrobe() {
            yield return OpenFreshCottage();
            yield return null;
            var hud=HUDController.Instance;
            var life=HouseholdController.Instance.selectedPony.life;
            Button Find(string id) => hud.GetComponentsInChildren<Button>().Single(b=>b.name==id);
            PropertyController.Property.GetComponent<HearthHud>().OpenClassicTab(1);
            Find("Dress up").onClick.Invoke();
            Find("Mix colors").onClick.Invoke();
            int[] colours={
                0xE0ADF2,0x394883,0x753F99,0xFA5AA1,0xFBC474,0xF7F1B5,0xDAA969,
                0xA9E4FB,0xFA585B,0xF88045,0x71C85D,0x33A6E3,0x77429A,0xF2F3F8,
                0x7162B1,0xFAF5B4,0xF8C3DF,0xF9C4E0,0xF85AA1,0xD49ED7,0x62D166
            };
            Assert.AreEqual(colours.Length,hud.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Dye ")));
            foreach(int rgb in colours) {
                var button=Find("Dye "+rgb.ToString("X6"));
                Color32 chip=button.transform.Find("sRGB").GetComponent<Image>().color;
                Assert.AreEqual(rgb,(chip.r<<16)|(chip.g<<8)|chip.b);
                button.onClick.Invoke();
                Assert.AreEqual(rgb,life.Colour(0));
            }
            Find("Tint Scarf").onClick.Invoke();
            Find("Dye F88045").onClick.Invoke();
            Assert.AreEqual(0xF88045,life.Colour(3));
            Find("Reset one").onClick.Invoke();
            Assert.AreEqual(0,life.Paint.scarf);
            Assert.AreEqual(colours.Last(),life.Colour(0));
            Find("Reset all").onClick.Invoke();
            Assert.IsFalse(life.Paint.Custom);
            Find("Finish colors").onClick.Invoke();
            Assert.IsTrue(Find("Mix colors"));
        }

        [UnityTest]
        public IEnumerator PaintFollowsTheResidentAndSurvivesSavingAndChangingHats() {
            yield return OpenFreshCottage();
            var actor=HouseholdController.Instance.selectedPony;
            var peer=PropertyController.Property.ponies.Values.First(other=>other!=actor);
            var life=actor.life;
            int[] dyes={0xF2F3F8,0xF88045,0xFA585B,0x753F99};
            var filters=actor.model.Find("Pose").GetComponentsInChildren<MeshFilter>(true);
            var meshes=filters.Select(f=>f.sharedMesh).ToArray();
            for(int i=0;i<4;i++) life.Recolour(i,dyes[i]);
            life.Dress(life.Palette,2);
            var snapshot=life.Save();
            life.Recolour(0,0xFAF5B4);
            Assert.AreEqual(0xF2F3F8,snapshot.paint.coat);
            Assert.IsFalse(peer.life.Paint.Custom);
            life.Load(JsonUtility.FromJson<LifeRecord>(JsonUtility.ToJson(snapshot)));
            life.Dress(life.Palette,0);
            for(int i=0;i<4;i++) {
                Assert.AreEqual(dyes[i],life.Colour(i));
                Assert.IsTrue(meshes.Any(m=>m.colors32.Any(c=>((c.r<<16)|(c.g<<8)|c.b)==dyes[i])));
            }
            CollectionAssert.AreEqual(meshes,filters.Select(f=>f.sharedMesh).ToArray());
            life.Dress(4,1);
            Assert.IsFalse(life.Paint.Custom);
            Assert.AreEqual(1,life.Accessory);
        }

        [UnityTest]
        public IEnumerator ExistingAndInvalidColourRecordsUsePresetDefaults() {
            yield return OpenFreshCottage();
            var life=HouseholdController.Instance.selectedPony.life;
            life.Load(JsonUtility.FromJson<LifeRecord>("{\"palette\":2,\"accessory\":3}"));
            Assert.IsFalse(life.Paint.Custom);
            Assert.AreEqual(0xA9E4FB,life.Colour(0));
            Assert.AreEqual(3,life.Accessory);
            var record=life.Save();
            record.paint=new CoatPaint {coat=-1,mane=0x203040,stripe=0x394883,scarf=0x1000000};
            life.Load(record);
            Assert.AreEqual(0xA9E4FB,life.Colour(0));
            Assert.AreEqual(0x7162B1,life.Colour(1));
            Assert.AreEqual(0x394883,life.Colour(2));
            Assert.AreEqual(0xF88045,life.Colour(3));
            life.Recolour(2,-1);
            Assert.AreEqual(0x394883,life.Colour(2));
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

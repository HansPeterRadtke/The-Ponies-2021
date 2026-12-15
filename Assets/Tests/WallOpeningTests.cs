using System.Collections;
using System.Linq;
using Controllers.Playmode;
using Controllers.Tools;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ThePonies.Tests {
    public class WallOpeningTests {
        private const int ImageSize = 512;

        [UnityTest]
        public IEnumerator DoorsStayFullHeightAndKeepTheirGapInEveryWallModeAndOrientation() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var view = WallVisibilityController.Instance;
            foreach (ObjectRotation rotation in System.Enum.GetValues(typeof(ObjectRotation))) {
                view.SetWallVisibility(WallVisibility.Full);
                var door = PlaceOpening("Orchard doorway", ObjectCategory.Doors, rotation);
                var wall = lot.GetWalls(door.GetRequiredWallBorders()).Single();
                try {
                    yield return null;
                    var collider = door.GetComponentInChildren<BoxCollider>();
                    Assert.NotNull(collider, "A placed doorway must be selectable.");
                    Vector3 fullCenter = collider.center, fullSize = collider.size;
                    var fullMeshes = VisibleMeshes(door.Model);
                    AssertDisplayedHeight(door.Model, 2.5f);
                    AssertDoorImage(door.Model, wall);
                    Assert.IsTrue(Hits(collider, door.Model, 1.25f), "Full doorway selection volume is missing.");

                    foreach(var mode in new[]{WallVisibility.Low,WallVisibility.Partially}) {
                        view.SetWallVisibility(mode);
                        yield return null;
                        if(mode==WallVisibility.Low)Assert.IsTrue(wall.Lowered);
                        Assert.IsFalse(wall.meshRenderer.enabled, "A plain wall must not cover the doorway's gap.");
                        AssertDisplayedHeight(door.Model, 2.5f);
                        AssertDoorImage(door.Model, wall);
                        CollectionAssert.AreEqual(fullMeshes, VisibleMeshes(door.Model),
                            "Lowered walls must leave the complete door standing.");
                        Assert.IsTrue(collider.enabled, "The visible doorway must remain selectable.");
                        Assert.IsTrue(Hits(collider, door.Model, .15f), "Cannot select the lower doorway.");
                        Assert.IsTrue(Hits(collider, door.Model, 1.25f), "Cannot select the standing upper doorway.");
                        Assert.AreEqual(fullCenter, collider.center);
                        Assert.AreEqual(fullSize, collider.size);
                        Assert.IsTrue(lot.IsBorderPassable(wall.TileBorder), "Lowering a wall must not block passage.");
                    }

                    view.SetWallVisibility(WallVisibility.Full);
                    yield return null;
                    AssertDisplayedHeight(door.Model, 2.5f);
                    AssertDoorImage(door.Model, wall);
                    CollectionAssert.AreEqual(fullMeshes, VisibleMeshes(door.Model), "Full geometry did not return.");
                    Assert.AreEqual(fullCenter, collider.center);
                    Assert.AreEqual(fullSize, collider.size);
                    Assert.IsTrue(Hits(collider, door.Model, 1.25f));
                    Assert.IsTrue(lot.IsBorderPassable(wall.TileBorder));
                } finally {
                    lot.RemovePropertyObject(door);
                    lot.RemoveWall(wall, true);
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator MovingAndCancelingADoorWithLoweredWallsRestoresItsWallAndFullSelection() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var view = WallVisibilityController.Instance;
            view.SetWallVisibility(WallVisibility.Full);
            var door = PlaceOpening("Orchard doorway", ObjectCategory.Doors, ObjectRotation.NorthEast);
            var wall = lot.GetWalls(door.GetRequiredWallBorders()).Single();
            BuyToolMarker marker = null;
            try {
                yield return null;
                var collider = door.GetComponentInChildren<BoxCollider>();
                Vector3 fullCenter = collider.center, fullSize = collider.size;
                var fullMeshes = VisibleMeshes(door.Model);
                Vector2Int tile = door.TilePosition;
                ObjectRotation rotation = door.Rotation;
                view.SetWallVisibility(WallVisibility.Low);
                yield return null;
                AssertDoorImage(door.Model, wall);

                marker = Object.Instantiate(CatalogController.Instance.toolController.buyTool.buildMarkerPrefab);
                marker.TilePosition = new Vector2Int(18, 16);
                marker.InitMove(door);
                marker.OnNewSlot(lot.GetTerrainTile(18, 16));
                door.OnPickedUp();
                marker.MarkerRotation = rotation.RotateClockwise();
                yield return null;
                Assert.IsTrue(wall.meshRenderer.enabled, "Picking up the opening must reveal its old wall.");
                AssertDisplayedHeight(door.Model, 2.5f);
                AssertDoorImage(door.Model, null);
                CollectionAssert.IsSubsetOf(fullMeshes, VisibleMeshes(door.Model), "The move preview lost full geometry.");
                Assert.AreEqual(fullCenter, collider.center);
                Assert.AreEqual(fullSize, collider.size);
                Assert.IsTrue(Hits(collider, door.Model, 1.25f), "The full move preview lost its collider.");

                marker.Finish(true);
                marker = null;
                yield return null;
                Assert.AreSame(door.transform, door.Model.parent);
                Assert.AreEqual(tile, door.TilePosition);
                Assert.AreEqual(rotation, door.Rotation);
                Assert.IsFalse(wall.meshRenderer.enabled);
                AssertDisplayedHeight(door.Model, 2.5f);
                AssertDoorImage(door.Model, wall);
                Assert.IsTrue(Hits(collider, door.Model, .15f));
                Assert.IsTrue(Hits(collider, door.Model, 1.25f));
                Assert.IsTrue(lot.IsBorderPassable(wall.TileBorder));

                view.SetWallVisibility(WallVisibility.Full);
                yield return null;
                AssertDoorImage(door.Model, wall);
                Assert.AreEqual(fullCenter, collider.center);
                Assert.AreEqual(fullSize, collider.size);
            } finally {
                if (marker) marker.Finish(true);
                lot.RemovePropertyObject(door);
                lot.RemoveWall(wall, true);
            }
        }

        [UnityTest]
        public IEnumerator WindowCutawaysKeepTheirLowerPanelAndRestoreFullGeometry() {
            yield return OpenFreshCottage();
            var lot = PropertyController.Property;
            var view = WallVisibilityController.Instance;
            view.SetWallVisibility(WallVisibility.Full);
            var window = PlaceOpening("Sage casement", ObjectCategory.Windows, ObjectRotation.SouthWest);
            var wall = lot.GetWalls(window.GetRequiredWallBorders()).Single();
            try {
                yield return null;
                var fullMeshes = VisibleMeshes(window.Model);
                var collider = window.GetComponentInChildren<BoxCollider>();
                Vector3 fullCenter = collider.center, fullSize = collider.size;
                view.SetWallVisibility(WallVisibility.Low);
                yield return null;
                AssertDisplayedHeight(window.Model, .3f);
                var pixels = CaptureOpening(window.Model, wall);
                AssertPixel(pixels, -.45f, .15f, true, "Left lower window post");
                AssertPixel(pixels, .45f, .15f, true, "Right lower window post");
                AssertPixel(pixels, 0, .15f, true, "The window's lower panel");
                AssertPixel(pixels, 0, 1.6f, false, "Window above the cutaway");
                Assert.IsTrue(Hits(collider, window.Model, .15f));
                Assert.IsFalse(Hits(collider, window.Model, 1.25f));
                Assert.IsFalse(lot.IsBorderPassable(wall.TileBorder), "A window must not become a door.");
                view.SetWallVisibility(WallVisibility.Full);
                yield return null;
                AssertDisplayedHeight(window.Model, 2.5f);
                CollectionAssert.AreEqual(fullMeshes, VisibleMeshes(window.Model));
                Assert.AreEqual(fullCenter, collider.center);
                Assert.AreEqual(fullSize, collider.size);
                Assert.IsTrue(Hits(collider, window.Model, 1.25f));
            } finally {
                lot.RemovePropertyObject(window);
                lot.RemoveWall(wall, true);
            }
        }

        private static PropertyObject PlaceOpening(string name, ObjectCategory category, ObjectRotation rotation) {
            var preset = FurniturePresets.Instance.GetFurniturePresets(category).Single(p => p.name == name);
            Assert.IsTrue(preset.BuiltIn, "This regression covers the built-in cottage openings.");
            var lot = PropertyController.Property;
            var tile = new Vector2Int(18, 18);
            var border = preset.GetRequiredWallBorders(preset.GetOccupiedTiles(tile, rotation), rotation).Single();
            Assert.IsFalse(lot.WallExists(border), "The test placement must use an empty wall span.");
            lot.PlaceWall(border.x, border.y, border.wallDirection, true);
            return lot.PlacePropertyObject(lot.GetTerrainTile(tile), rotation, preset);
        }

        private static Mesh[] VisibleMeshes(Transform model) {
            return model.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy)
                .Select(r => r.GetComponent<MeshFilter>().sharedMesh).ToArray();
        }

        private static void AssertDisplayedHeight(Transform model, float height) {
            var renderers = model.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            Assert.IsNotEmpty(renderers, "The opening has disappeared completely.");
            float bottom = renderers.Min(r => r.bounds.min.y) - model.position.y;
            float top = renderers.Max(r => r.bounds.max.y) - model.position.y;
            Assert.AreEqual(0, bottom, .002f, "The opening no longer meets the floor.");
            Assert.AreEqual(height, top, .002f, "The displayed opening has the wrong wall height.");
        }

        private static bool Hits(Collider collider, Transform model, float height) {
            Physics.SyncTransforms();
            var ray = new Ray(model.TransformPoint(new Vector3(0, height, 2)), -model.forward);
            return collider.Raycast(ray, out _, 4);
        }

        private static void AssertDoorImage(Transform model, Wall wall) {
            var pixels = CaptureOpening(model, wall);
            AssertPixel(pixels, -.45f, .15f, true, "Left lower doorway post");
            AssertPixel(pixels, .45f, .15f, true, "Right lower doorway post");
            AssertPixel(pixels, 0, .016f, true, "The doorway threshold");
            AssertPixel(pixels, 0, .15f, false, "The passage above the threshold must remain open");
            AssertPixel(pixels, 0, 1.25f, false, "The central doorway must remain open");
            AssertPixel(pixels, 0, 2.3f, true, "The door lintel must remain visible above lowered walls");
            AssertPixel(pixels, -.45f, 1.25f, true, "The upper door jamb must remain visible above lowered walls");
        }

        // Render the actual enabled opening and wall meshes, including the wall behind the gap.
        // Keep the surrounding cottage out of this deterministic front-view geometry check.
        private static Color32[] CaptureOpening(Transform model, Wall wall) {
            Assert.AreNotEqual(UnityEngine.Rendering.GraphicsDeviceType.Null, SystemInfo.graphicsDeviceType,
                "The cutaway regression requires the graphics-enabled PlayMode runner.");
            const int layer = 31;
            var transforms = model.GetComponentsInChildren<Transform>()
                .Concat(wall ? wall.GetComponentsInChildren<Transform>() : new Transform[0]).Distinct().ToArray();
            var layers = transforms.Select(t => t.gameObject.layer).ToArray();
            var cameraObject = new GameObject("Opening regression camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 1.5f;
            camera.aspect = 1;
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 8;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.9f, .05f, .75f, 1);
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.cullingMask = 1 << layer;
            camera.transform.position = model.TransformPoint(new Vector3(0, 1.25f, 4));
            camera.transform.rotation = Quaternion.LookRotation(-model.forward, Vector3.up);
            var target = new RenderTexture(ImageSize, ImageSize, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(ImageSize, ImageSize, TextureFormat.RGBA32, false);
            var previous = RenderTexture.active;
            try {
                for (int i = 0; i < transforms.Length; i++) transforms[i].gameObject.layer = layer;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, ImageSize, ImageSize), 0, 0);
                image.Apply();
                return image.GetPixels32();
            } finally {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                for (int i = 0; i < transforms.Length; i++)
                    if (transforms[i]) transforms[i].gameObject.layer = layers[i];
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
                Object.Destroy(cameraObject);
            }
        }

        private static void AssertPixel(Color32[] pixels, float x, float y, bool painted, string message) {
            int px = Mathf.RoundToInt((x / 3 + .5f) * (ImageSize - 1));
            int py = Mathf.RoundToInt(((y - 1.25f) / 3 + .5f) * (ImageSize - 1));
            Color32 sample = pixels[py * ImageSize + px];
            Color32 background = pixels[ImageSize - 1];
            int difference = Mathf.Abs(sample.r - background.r) + Mathf.Abs(sample.g - background.g)
                + Mathf.Abs(sample.b - background.b);
            Assert.AreEqual(painted, difference > 50, message);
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

        private static IEnumerator WaitForScene(string name) {
            float deadline = Time.realtimeSinceStartup + 60;
            while (Time.realtimeSinceStartup < deadline && SceneManager.GetActiveScene().name != name)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}

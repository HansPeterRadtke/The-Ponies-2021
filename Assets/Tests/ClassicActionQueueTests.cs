using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Controllers.Playmode;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThePonies.Tests {
    public class ClassicActionQueueTests {
        [UnityTest]
        public IEnumerator ClassicQueueShowsRealTargetsAndCancelsTheChosenOrder() {
            if (new PropertyLoader().PropertyExists(0))
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            yield return null;

            var household = HouseholdController.Instance;
            var actor = household.selectedPony;
            var peer = PropertyController.Property.ponies.Values.First(p => p != actor);
            var bed = PropertyController.Property.propertyObjects.Values.First(p =>
                p.GetActions(actor, false).Any(a => a.identifier == "singleBedSleep"));
            actor.TilePosition = new Vector2Int(6, 6);
            peer.TilePosition = new Vector2Int(8, 6);
            actor.needs.SetAll(.82f);
            peer.needs.SetAll(.82f);
            var queue = household.actionQueue;
            var hud = HUDController.Instance;
            var pointer = new PointerEventData(EventSystem.current);
            var actions = new List<PonyAction>();
            actions.Add(peer.GetActions(actor, false).Single(a => a.identifier == "briar.chat"));
            actions.Add(bed.GetActions(actor, false).Single(a => a.identifier == "singleBedSleep"));
            for (int i = 2; i < 8; i++)
                actions.Add(peer.GetActions(actor, false).Single(a => a.identifier == "briar.chat"));
            try {
                foreach (var action in actions) actor.QueueAction(action, PonyActionTrigger.Player);
                actor.OnTick();
                yield return null;
                yield return null;
                Button[] Buttons() => queue.GetComponentsInChildren<Button>();
                var buttons = Buttons();
                Assert.AreEqual(8, buttons.Length);
                Assert.AreSame(actions[0], actor.currentAction);
                Assert.IsTrue(actions[0].active);
                Color active = buttons[0].image.color;
                Assert.Greater(active.r, .9f);
                Assert.Greater(active.g, .8f);
                Assert.Less(active.b, .3f, "The active order needs a yellow outline.");

                float priorRight = -1, firstY = 0;
                for (int i = 0; i < buttons.Length; i++) {
                    var corners = new Vector3[4];
                    ((RectTransform)buttons[i].transform).GetWorldCorners(corners);
                    float width = corners[2].x - corners[0].x, height = corners[2].y - corners[0].y;
                    Assert.AreEqual(width, height, .1f, "Original queue controls are square icons.");
                    Assert.GreaterOrEqual(corners[0].x, 0);
                    Assert.LessOrEqual(corners[2].x, Screen.width + .5f);
                    Assert.LessOrEqual(corners[2].y, Screen.height + .5f);
                    Assert.Greater(corners[0].y, Screen.height * .7f, "The action queue belongs at the top.");
                    Assert.Greater(corners[0].x, priorRight);
                    if (i == 0) firstY = corners[0].y;
                    else Assert.AreEqual(firstY, corners[0].y, .1f, "Eight queued orders form one row.");
                    priorRight = corners[2].x;
                    Assert.IsEmpty(buttons[i].GetComponentsInChildren<Text>(), "Names belong in hover descriptions.");
                }
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) {
                    var socialPreview = buttons[0].GetComponentInChildren<RawImage>().texture;
                    var objectPreview = buttons[1].GetComponentInChildren<RawImage>().texture;
                    Assert.IsNotNull(socialPreview, "A social order uses its target pony's portrait.");
                    Assert.AreEqual("Household portrait", socialPreview.name);
                    Assert.AreSame(bed.preset.GetPreviewTextures()[0], objectPreview);
                    Assert.AreNotSame(socialPreview, objectPreview);
                }

                ExecuteEvents.Execute(queue.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                ExecuteEvents.Execute(buttons[1].gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Assert.IsTrue(hud.IsMouseOverGui(), "Queue clicks must not pass through to the lot.");
                var tip = hud.transform.Find("Control tooltip");
                Assert.IsNotNull(tip);
                Assert.IsTrue(tip.gameObject.activeSelf);
                Assert.AreEqual(actions[1].name, tip.GetComponentInChildren<Text>().text);
                ExecuteEvents.Execute(buttons[1].gameObject, pointer, ExecuteEvents.pointerExitHandler);

                buttons[7].onClick.Invoke();
                yield return null;
                Assert.IsFalse(actor.queuedActions.Contains(actions[7]));
                Assert.AreEqual(7, actor.queuedActions.Count);
                Assert.IsTrue(actor.queuedActions.Contains(actions[1]), "Cancel only the chosen queued order.");
                Assert.AreEqual(7, Buttons().Length);

                Buttons()[0].onClick.Invoke();
                yield return null;
                Assert.IsTrue(actions[0].canceled, "The active order keeps the existing cancel/cleanup path.");
                Assert.AreSame(actions[0], actor.currentAction);
            } finally {
                if (queue) ExecuteEvents.Execute(queue.gameObject, pointer, ExecuteEvents.pointerExitHandler);
                if (actor) {
                    foreach (var action in actor.queuedActions.ToArray()) actor.CancelAction(action);
                    actor.OnTick();
                }
            }
        }

        private static IEnumerator WaitForScene(string name) {
            float deadline = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < deadline && SceneManager.GetActiveScene().name != name)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}

using System.Collections;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThePonies.Tests {
    public class ClassicHudFeedbackTests {
        [UnityTest]
        public IEnumerator ViewSelectionRelationshipsAndEmploymentUseActualState() {
            yield return OpenCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var peer=lot.ponies.Values.First(p=>p!=actor);
            var hud=HUDController.Instance;
            var rail=lot.GetComponent<HearthHud>();
            Button FindButton(string id)=>hud.GetComponentsInChildren<Button>(true).Single(b=>b.name==id);
            Sprite VisibleSprite(string id) {
                var image=FindButton(id).image;
                Assert.IsTrue(image.enabled && image.gameObject.activeInHierarchy,id+" must display its state on a visible image.");
                Assert.Greater(image.color.a,0,id+" must not hide its state image.");
                Assert.IsNotNull(image.sprite,id+" must have a visible state sprite.");
                return image.sprite;
            }
            Text FindText(string id)=>hud.GetComponentsInChildren<Text>(true).Single(t=>t.name==id);

            FindButton("Cutaway").onClick.Invoke();
            yield return null;
            var upIdle=VisibleSprite("Walls up");
            var downIdle=VisibleSprite("Walls down");
            var roofIdle=VisibleSprite("Roof view");
            var cutawaySelected=VisibleSprite("Cutaway");
            FindButton("Walls up").onClick.Invoke();
            yield return null;
            Assert.AreEqual(WallVisibility.Full,WallVisibilityController.Instance.wallVisibility);
            Assert.AreNotSame(upIdle,VisibleSprite("Walls up"),"Selecting walls up must change the displayed bitmap.");
            Assert.AreSame(downIdle,VisibleSprite("Walls down"));
            FindButton("Walls down").onClick.Invoke();
            yield return null;
            Assert.AreEqual(WallVisibility.Low,WallVisibilityController.Instance.wallVisibility);
            Assert.AreNotSame(downIdle,VisibleSprite("Walls down"),"Selecting walls down must change the displayed bitmap.");
            Assert.AreSame(upIdle,VisibleSprite("Walls up"),"The previous wall selection must return to its idle bitmap.");
            Assert.IsFalse(FindButton("Second floor").IsInteractable());
            Assert.AreSame(Resources.Load<Sprite>("ClassicHud/floorup_disabled"),VisibleSprite("Second floor"),
                "An unavailable floor must use the visible disabled artwork.");

            var landscape=lot.GetComponent<Landscape>();
            landscape.ShowRoofs(true);
            yield return null;
            Assert.IsTrue(landscape.RoofsVisible);
            Assert.AreNotSame(roofIdle,VisibleSprite("Roof view"));
            FindButton("Cutaway").onClick.Invoke();
            yield return null;
            Assert.IsFalse(landscape.RoofsVisible);
            Assert.AreSame(roofIdle,VisibleSprite("Roof view"));
            Assert.AreSame(cutawaySelected,VisibleSprite("Cutaway"));

            actor.friends.Load(new[]{new Bond{other=peer.uuid.ToString(),affinity=25}});
            rail.OpenClassicTab(2);
            yield return null;
            Assert.AreEqual("+25",FindText("Relationship points 0").text);
            Assert.Greater(FindText("Relationship points 0").color.g,FindText("Relationship points 0").color.r);
            FindButton("Relationship 0").onClick.Invoke();
            var information=hud.transform.Find("Relationship information");
            Assert.IsTrue(information.gameObject.activeSelf);
            string body=string.Join("\n",information.GetComponentsInChildren<Text>().Select(t=>t.text));
            StringAssert.Contains(peer.ponyName,body);
            StringAssert.Contains("+25 relationship points",body);
            StringAssert.Contains("Friends",body);
            Assert.IsEmpty(actor.queuedActions,"Opening relationship information must not issue an order.");
            FindButton("Close relationship information").onClick.Invoke();
            Assert.IsFalse(information.gameObject.activeSelf);

            actor.friends.Load(new[]{new Bond{other=peer.uuid.ToString(),affinity=-40}});
            yield return null;
            Assert.AreEqual("-40",FindText("Relationship points 0").text);
            Assert.Greater(FindText("Relationship points 0").color.r,FindText("Relationship points 0").color.g);
            FindButton("Relationship 0").onClick.Invoke();
            body=string.Join("\n",information.GetComponentsInChildren<Text>().Select(t=>t.text));
            StringAssert.Contains("-40 relationship points",body);
            StringAssert.Contains("Rivals",body);

            actor.life.Market.autoStall=3;
            actor.life.Market[2].rank=1;
            actor.life.Market[2].shifts=3;
            rail.OpenClassicTab(3);
            yield return null;
            Assert.IsFalse(information.gameObject.activeSelf,"Changing the inspected panel closes the information dialog.");
            string job=FindText("Employment details").text;
            StringAssert.Contains("Clockmaker",job);
            StringAssert.Contains("Partner",job);
            StringAssert.Contains("§"+Market.Wage(actor,2)+" / shift",job);
            StringAssert.Contains("3 shifts",job);
            actor.life.Market.autoStall=0;
            actor.life.Market.pay=350;
            yield return null;
            StringAssert.Contains("Market work",FindText("Employment details").text);
            StringAssert.Contains("§350 earned",FindText("Employment details").text);
        }

        [UnityTest]
        public IEnumerator NeedDirectionsAndManualPauseFeedbackFollowVisibleModes() {
            yield return OpenCottage();
            var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;
            var hud=HUDController.Instance;
            var clock=Assets.Scripts.Controllers.TimeController.Instance;
            var rail=lot.GetComponent<HearthHud>();
            rail.OpenClassicTab(0);
            var hunger=hud.GetComponentsInChildren<Button>().Single(b=>b.name=="Care Hunger");
            var falling=hunger.transform.Find("Need falling").GetComponent<Image>();
            var rising=hunger.transform.Find("Need rising").GetComponent<Image>();
            var paused=hud.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Paused indicator");
            try {
                actor.needs.SetAll(.82f);
                yield return null;
                Assert.IsTrue(paused.gameObject.activeSelf);
                Assert.AreEqual("Paused",paused.text);
                Assert.IsFalse(falling.enabled);
                Assert.IsFalse(rising.enabled);

                clock.SetSpeed(1);
                actor.OnTick();
                lot.GameTime++;
                yield return null;
                Assert.IsFalse(paused.gameObject.activeSelf);
                Assert.IsTrue(falling.enabled,"A real decay tick should show the falling Hunger marker.");
                Assert.IsFalse(rising.enabled);

                actor.needs.Hunger=Mathf.Min(.99f,actor.needs.Hunger+.15f);
                actor.OnTick();
                lot.GameTime++;
                yield return null;
                Assert.IsTrue(rising.enabled,"An actual gain across simulation ticks should show the rising marker.");
                Assert.IsFalse(falling.enabled);

                clock.SetSpeed(0);
                yield return null;
                Assert.IsTrue(paused.gameObject.activeSelf);
                Assert.IsFalse(falling.enabled,"A paused need must not appear to be changing.");
                Assert.IsFalse(rising.enabled);
                hud.ActivatePanel((int)HudPanel.Options);
                yield return null;
                Assert.IsTrue(paused.gameObject.activeSelf,"A manual pause remains visible in Options, as in the original interface.");
                clock.SetSpeed(1);
                yield return null;
                Assert.IsFalse(paused.gameObject.activeSelf,"Opening Options alone must not create the manual pause label.");
                clock.SetSpeed(0);
                yield return null;
                Assert.IsTrue(paused.gameObject.activeSelf,"Pausing deliberately in Options must show the label.");
                hud.ActivatePanel((int)HudPanel.Build);
                yield return null;
                Assert.IsFalse(paused.gameObject.activeSelf,"The automatic Build pause is not the manual pause overlay.");
            } finally { clock.SetSpeed(0); }
        }

        private static IEnumerator OpenCottage() {
            if(new PropertyLoader().PropertyExists(0))
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            yield return null;
        }
        private static IEnumerator WaitForScene(string name) {
            float deadline=Time.realtimeSinceStartup+60f;
            while(Time.realtimeSinceStartup<deadline && SceneManager.GetActiveScene().name!=name)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}

using System.Collections;
using System.Linq;
using Controllers.Playmode;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThePonies.Tests {
    public class ClassicZoomTests {
        [UnityTest]
        public IEnumerator ThreeStopControlsFollowExternalFramingAndDisableEndpoints() {
            if(new PropertyLoader().PropertyExists(0))
                Assert.Ignore("The starter lot already has a save. Run in a clean checkout.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            yield return null;
            var rig=CameraController.Instance;
            var view=Camera.main;
            var position=rig.holder.position;
            var rotation=rig.holder.rotation;
            float middle=view.orthographicSize;
            var buttons=HUDController.Instance.GetComponentsInChildren<Button>();
            var closer=buttons.Single(b=>b.name=="Zoom in");
            var farther=buttons.Single(b=>b.name=="Zoom out");
            var closerIdle=closer.image.sprite;
            var fartherIdle=farther.image.sprite;
            Assert.IsNotNull(closerIdle);Assert.IsNotNull(fartherIdle);
            Assert.IsTrue(closer.image.enabled && closer.image.gameObject.activeInHierarchy);
            Assert.IsTrue(farther.image.enabled && farther.image.gameObject.activeInHierarchy);
            try {
                Assert.IsTrue(closer.IsInteractable());
                Assert.IsTrue(farther.IsInteractable());
                closer.onClick.Invoke();
                yield return null;
                float near=view.orthographicSize;
                Assert.Less(near,middle);
                Assert.IsFalse(rig.CanZoomIn);
                Assert.IsFalse(closer.IsInteractable());
                Assert.IsTrue(farther.IsInteractable());
                Assert.AreNotSame(closerIdle,closer.image.sprite,"The zoom endpoint must change the visible state sprite.");
                Assert.AreSame(Resources.Load<Sprite>("ClassicHud/button_zoomin_disabled"),closer.image.sprite);
                Assert.AreSame(fartherIdle,farther.image.sprite);
                rig.Zoom(1);
                Assert.AreEqual(near,view.orthographicSize);

                farther.onClick.Invoke();
                Assert.AreEqual(middle,view.orthographicSize,.0001f);
                farther.onClick.Invoke();
                yield return null;
                float far=view.orthographicSize;
                Assert.Greater(far,middle);
                Assert.IsFalse(rig.CanZoomOut);
                Assert.IsFalse(farther.IsInteractable());
                Assert.IsTrue(closer.IsInteractable());
                Assert.AreNotSame(fartherIdle,farther.image.sprite);
                Assert.AreSame(Resources.Load<Sprite>("ClassicHud/button_zoomout_disabled"),farther.image.sprite);
                Assert.AreSame(closerIdle,closer.image.sprite,"Leaving an endpoint must restore its available bitmap.");
                rig.Zoom(-1);
                Assert.AreEqual(far,view.orthographicSize);

                // Market/Routine framing and the wheel can set a non-preset size.
                // The next button/key step must use that value, not a stale index.
                view.orthographicSize=(near+middle)*.5f;
                yield return null;
                Assert.IsTrue(closer.IsInteractable());
                Assert.IsTrue(farther.IsInteractable());
                Assert.AreSame(closerIdle,closer.image.sprite);
                Assert.AreSame(fartherIdle,farther.image.sprite);
                closer.onClick.Invoke();
                Assert.AreEqual(near,view.orthographicSize,.0001f);

                view.orthographicSize=(middle+far)*.5f;
                yield return null;
                ModeController.Instance.ApplyClassicShortcut(KeyCode.Equals);
                Assert.AreEqual(middle,view.orthographicSize,.0001f);
                view.orthographicSize=(middle+far)*.5f;
                farther.onClick.Invoke();
                Assert.AreEqual(far,view.orthographicSize,.0001f);
                Assert.AreEqual(position,rig.holder.position);
                Assert.Less(Quaternion.Angle(rotation,rig.holder.rotation),.001f);
            } finally {
                view.orthographicSize=middle;
                rig.holder.position=position;
                rig.holder.rotation=rotation;
            }
        }

        private static IEnumerator WaitForScene(string name) {
            float deadline=Time.realtimeSinceStartup+60f;
            while(Time.realtimeSinceStartup<deadline && SceneManager.GetActiveScene().name!=name)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}

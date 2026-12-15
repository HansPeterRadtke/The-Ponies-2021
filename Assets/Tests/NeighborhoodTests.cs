using System.Collections;
using System.IO;
using System.Linq;
using Briar;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThePonies.Tests {
    public class NeighborhoodTests {
        private static IEnumerator Open() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Use a clean checkout, never an owner's saved game.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            float deadline=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!="PropertyScene"&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual("PropertyScene",SceneManager.GetActiveScene().name);
            yield return null;yield return null;
        }
        private static Button Find(string name)=>Object.FindObjectsByType<Button>().Single(b=>b.name==name);

        [UnityTest]
        public IEnumerator NeighborhoodHoverRevealsSavedGeometryAndRealHouseholdWithoutWriting() {
            yield return Open();
            var view=Object.FindAnyObjectByType<NeighborhoodView>();Assert.NotNull(view);
            Assert.NotNull(GameObject.Find("Neighborhood image").GetComponent<RawImage>().texture);
            var roof=GameObject.Find("Lot miniature 0").transform.Find("Saved property/Saved roofs");
            Assert.NotNull(roof);Assert.IsTrue(roof.gameObject.activeSelf);
            view.HoverLot(0,true);yield return null;
            Assert.AreEqual(0,view.HoveredLot);Assert.IsFalse(roof.gameObject.activeSelf);
            var tip=GameObject.Find("Lot information");Assert.NotNull(tip);
            string text=tip.GetComponentsInChildren<Text>().Single(t=>t.name=="Saved household information").text;
            StringAssert.Contains("7 Orchard Lane",text);StringAssert.Contains("Briar Cottage",text);
            var faces=tip.GetComponentsInChildren<RawImage>();Assert.AreEqual(2,faces.Length);
            Assert.IsTrue(faces.All(f=>f.texture!=null));
            view.HoverLot(0,false);Assert.AreEqual(-1,view.HoveredLot);Assert.IsTrue(roof.gameObject.activeSelf);
            Assert.IsFalse(new PropertyLoader().PropertyExists(0));
            var map=GameObject.Find("Neighborhood").GetComponent<RectTransform>();
            foreach(var button in Object.FindAnyObjectByType<PropertyMenuController>().lotButtons) {
                var r=(RectTransform)button.transform;
                Assert.AreSame(map,r.parent);Assert.IsTrue(button.IsInteractable());
                Assert.Less(Mathf.Abs(r.anchoredPosition.x)+r.rect.width*.5f,400);
                Assert.Less(Mathf.Abs(r.anchoredPosition.y)+r.rect.height*.5f,300);
            }
        }

        [UnityTest]
        public IEnumerator OriginalFamilyEntryAndCancelKeepAddressesAndSavesUnchanged() {
            yield return Open();
            var loader=new PropertyLoader();
            if(loader.PropertyExists(TownHomes.Willow)||loader.PropertyExists(TownHomes.Maple))Assert.Ignore("Do not edit saved households.");
            var view=Object.FindAnyObjectByType<NeighborhoodView>();
            Find("Select or Create Family").onClick.Invoke();yield return null;
            Assert.IsTrue(view.FamilySelectionOpen);
            Assert.IsTrue(Find("Create Family").interactable);
            Find("Create Family").onClick.Invoke();yield return null;
            Assert.AreEqual(0,Object.FindAnyObjectByType<TownHomes>().MemberCount);
            Find("Use Mane Six").onClick.Invoke();
            Assert.AreEqual(6,Object.FindAnyObjectByType<TownHomes>().MemberCount);
            Find("Choose resident 0").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();yield return null;
            Assert.IsFalse(view.FamilySelectionOpen);Assert.IsTrue(view.HouseholdEditorOpen);
            yield return null;
            var preview=GameObject.Find("Household preview camera").GetComponent<Camera>();
            var stage=GameObject.Find("Household preview stage");
            foreach(var renderer in stage.GetComponentsInChildren<Renderer>()) {
                if(!renderer.enabled)continue;
                var bounds=renderer.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                    var point=preview.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
                    Assert.That(point.x,Is.InRange(.01f,.99f),"Creator preview clips a resident horizontally.");
                    Assert.That(point.y,Is.InRange(.01f,.99f),"Creator preview clips a resident vertically.");
                }
            }
            var name=GameObject.Find("Pony name").GetComponent<InputField>();
            Assert.AreEqual("Twilight Sparkle",name.text);
            Find("Next original character").onClick.Invoke();yield return null;yield return null;
            Assert.AreEqual("Applejack",name.text);
            Assert.AreEqual("EarthPony",Object.FindAnyObjectByType<TownHomes>().SelectedPreview.name);
            Find("Next original character").onClick.Invoke();yield return null;yield return null;
            Assert.AreEqual("Rainbow Dash",name.text);
            Assert.AreEqual("Pegasus",Object.FindAnyObjectByType<TownHomes>().SelectedPreview.name);
            name.text="Unsaved preview";
            Find("Cancel pony").onClick.Invoke();yield return null;
            Find("Edit Selected Pony").onClick.Invoke();
            Assert.AreEqual("Twilight Sparkle",GameObject.Find("Pony name").GetComponent<InputField>().text);
            Find("Cancel pony").onClick.Invoke();Find("Cancel family").onClick.Invoke();yield return null;
            Assert.IsFalse(view.HouseholdEditorOpen);Assert.IsNull(GameObject.Find("Create A Family"));
            Assert.IsTrue(view.FamilySelectionOpen);Find("Close family selection").onClick.Invoke();
            Assert.IsFalse(loader.PropertyExists(TownHomes.Willow));Assert.IsFalse(loader.PropertyExists(TownHomes.Maple));
            view.HoverLot(0,true);Assert.AreEqual(0,view.HoveredLot);view.HoverLot(0,false);
            Find("Exit to desktop").onClick.Invoke();yield return null;
            Assert.NotNull(GameObject.Find("Quit neighborhood"));
            Find("Cancel exit").onClick.Invoke();yield return null;
            Assert.IsNull(GameObject.Find("Quit neighborhood"));Assert.AreEqual("PropertyScene",SceneManager.GetActiveScene().name);
            Assert.IsFalse(loader.PropertyExists(0));
        }
        [UnityTest]
        public IEnumerator MovingAcrossNeighborhoodScenesReleasesOwnedPreviewMeshes() {
            yield return Open();
            var meshes=Resources.FindObjectsOfTypeAll<Mesh>().Where(m=>m.name.StartsWith("Neighborhood preview ")).ToArray();
            var materials=Resources.FindObjectsOfTypeAll<Material>().Where(m=>m.name=="Neighborhood grass").ToArray();
            Assert.IsNotEmpty(meshes);Assert.IsNotEmpty(materials);
            yield return Open();
            Assert.IsTrue(meshes.All(m=>m==null),"The preceding menu retained its private mesh buffers.");
            Assert.IsTrue(materials.All(m=>m==null),"The preceding menu retained its private ground material.");
            Assert.IsNotEmpty(Resources.FindObjectsOfTypeAll<Mesh>().Where(m=>m.name.StartsWith("Neighborhood preview ")));
        }

        [UnityTest]
        public IEnumerator BuildingAtTheFarCornerRemainsInsideItsVisibleLotTarget() {
            var loader=new PropertyLoader();
            if(loader.PropertyExists(0)||loader.PropertyExists(1))Assert.Ignore("Do not replace an existing saved property.");
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../SaveData"));
            Assert.IsFalse((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0,"Tests require an unlinked scratch save folder.");
            string path=Path.Combine(folder,"Property/Property1");
            var fixture=loader.LoadOrCreateProperty(1);
            fixture.wallDatas=new[]{new WallData(50,51,1,"ea570515-c0fe-4485-bab6-000000000011","ea570515-c0fe-4485-bab6-000000000011")};
            string original=null;
            try {
                foreach(bool hasFloor in new[]{true,false}) {
                    fixture.floorTileDatas=hasFloor?new[]{new FloorTileData(50,50,"ea570515-c0fe-4485-bab6-000000000001")}:System.Array.Empty<FloorTileData>();
                    loader.SaveProperty(fixture);original=File.ReadAllText(path);
                    yield return Open();
                    var menu=Object.FindAnyObjectByType<PropertyMenuController>();
                    var target=(RectTransform)menu.lotButtons[1].transform;
                    var center=target.anchoredPosition;var half=target.sizeDelta*.5f;
                    Assert.Less(target.sizeDelta.x,180,"A yard-only wall must remain a bounded lot miniature.");
                    Assert.IsNull(GameObject.Find("Vacant lot plot 1"),"A saved wall is developed geometry even without flooring.");
                    foreach(var renderer in GameObject.Find("Lot miniature 1").GetComponentsInChildren<MeshRenderer>()) {
                        if(renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount==0)continue;
                        var bounds=renderer.bounds;
                        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                            var v=Camera.main.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
                            var pixel=new Vector2((v.x-.5f)*800,(v.y-.5f)*600);
                            Assert.LessOrEqual(Mathf.Abs(pixel.x-center.x),half.x+.5f);
                            Assert.LessOrEqual(Mathf.Abs(pixel.y-center.y),half.y+.5f);
                        }
                    }
                    Assert.AreEqual(original,File.ReadAllText(path),"Opening the neighborhood changed the fixture save.");
                }
            } finally {
                if(File.Exists(path)&&File.ReadAllText(path)==original)File.Delete(path);
            }
        }
        [UnityTest]
        public IEnumerator FullLegalFloorPlanUsesWideIndicesInItsNeighborhoodPreview() {
            var loader=new PropertyLoader();
            if(loader.PropertyExists(0)||loader.PropertyExists(2))Assert.Ignore("Do not replace saved properties.");
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../SaveData"));
            Assert.IsFalse((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0);
            string path=Path.Combine(folder,"Property/Property2");
            var fixture=loader.LoadOrCreateProperty(2);
            fixture.floorTileDatas=Enumerable.Range(0,4096).Select(i=>new FloorTileData(i%64,i/64,"ea570515-c0fe-4485-bab6-000000000001")).ToArray();
            loader.SaveProperty(fixture);string original=File.ReadAllText(path);
            try {
                yield return Open();
                var mesh=GameObject.Find("Lot miniature 2").GetComponentsInChildren<MeshFilter>()
                    .Single(m=>m.sharedMesh.name.EndsWith(" floors")).sharedMesh;
                Assert.Greater(mesh.vertexCount,65535);
                Assert.AreEqual(UnityEngine.Rendering.IndexFormat.UInt32,mesh.indexFormat);
                Assert.AreEqual(original,File.ReadAllText(path));
            } finally {if(File.Exists(path)&&File.ReadAllText(path)==original)File.Delete(path);}
        }
    }
}

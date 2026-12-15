using Path=System.IO.Path;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Model.Data;
using Model.Ponies;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace ThePonies.Tests {
    public class FamilyCreationTests {
        private static Button Find(string name)=>Object.FindObjectsByType<Button>().Single(b=>b.name==name);
        private static FamilyRecord CustomFamily(int count) {
            var original=HouseholdLibrary.ManeSix();
            var family=new FamilyRecord {id=Guid.NewGuid().ToString("N"),
                household=new HouseholdData("Fixture family",20000,new PonyInfoData[count]),ponies=new GamePonyData[count]};
            for(int i=0;i<count;i++) {
                string id=Guid.NewGuid().ToString();int character=i%6+1;
                family.household.ponies[i]=new PonyInfoData(id,"Fixture pony "+i,(int)OriginalPonies.Race(character),1,1);
                family.ponies[i]=new GamePonyData(id,0,0){homeLife=new LifeRecord {appearance=character,biography="Literal biography Äß"}};
            }
            return family;
        }
        private static string ScratchSaveRoot() {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../SaveData"));
            Directory.CreateDirectory(root);
            Assert.IsFalse((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0,"Use an unlinked scratch save folder.");
            return root;
        }
        private static IEnumerator Open() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Never use an owner's saved game.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            float deadline=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!="PropertyScene"&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual("PropertyScene",SceneManager.GetActiveScene().name);
            Loc.SetLanguage("en",false);
            yield return null;yield return null;
        }
        [Test]
        public void FamilyBinPersistsOneToEightMembersAndKeepsRecoverableDeletes() {
            string root=Path.Combine(Application.temporaryCachePath,"FamilyLibrary-"+Guid.NewGuid().ToString("N"));
            var library=new HouseholdLibrary(root);
            try {
                var original=library.ListAvailable().Single();
                Assert.AreEqual(HouseholdLibrary.ManeSixId,original.id);
                CollectionAssert.AreEqual(OriginalPonies.Names.Skip(1),original.household.ponies.Select(p=>p.ponyName));
                Assert.AreEqual(6,original.ponies.Select(p=>p.uuid).Distinct().Count());
                Assert.IsFalse(Directory.Exists(root),"Opening the bin must not write a save.");
                foreach(int count in new[]{1,8}) {
                    var family=CustomFamily(count);library.Create(family);
                    var loaded=new HouseholdLibrary(root).ListAvailable().Single(f=>f.id==family.id);
                    Assert.AreEqual(count,loaded.ponies.Length);
                    Assert.AreEqual(JsonUtility.ToJson(family),JsonUtility.ToJson(loaded));
                    Assert.Throws<IOException>(()=>library.Create(family));
                    library.Delete(loaded);
                    Assert.IsFalse(library.ListAvailable().Any(f=>f.id==family.id));
                    Assert.IsTrue(File.Exists(library.PathFor(family.id)+".bak"));
                    Assert.IsFalse(JsonUtility.FromJson<FamilyRecord>(File.ReadAllText(library.PathFor(family.id)+".bak")).deleted);
                }
                Assert.Throws<ArgumentException>(()=>library.Create(CustomFamily(0)));
                Assert.Throws<ArgumentException>(()=>library.Create(CustomFamily(9)));
                var duplicate=CustomFamily(2);duplicate.household.ponies[1].ponyName=duplicate.household.ponies[0].ponyName;
                Assert.Throws<ArgumentException>(()=>library.Create(duplicate));
                string bad=Path.Combine(library.DirectoryPath,"Family-"+Guid.NewGuid().ToString("N")+".json");
                File.WriteAllText(bad,"{ incomplete");
                Assert.IsTrue(library.ListAvailable().Any(f=>f.id==HouseholdLibrary.ManeSixId));
                Assert.AreEqual(1,library.ReadErrors);Assert.AreEqual("{ incomplete",File.ReadAllText(bad));
            } finally {if(Directory.Exists(root))Directory.Delete(root,true);}
        }
        [UnityTest]
        public IEnumerator CreateFamilyRemainsAvailableWhenEveryHomeHasResidents() {
            var loader=new PropertyLoader();
            int[] addresses={1,2,3,4,TownHomes.Willow,TownHomes.Maple};
            if(loader.PropertyExists(0)||addresses.Any(loader.PropertyExists))Assert.Ignore("Use unoccupied scratch saves only.");
            string root=ScratchSaveRoot();
            var writes=new System.Collections.Generic.Dictionary<string,string>();
            var library=new HouseholdLibrary();
            var before=library.ListAvailable().Select(f=>f.id).ToArray();
            try {
                foreach(int id in addresses) {
                    var target=loader.LoadOrCreateProperty(id);var family=CustomFamily(1);
                    target.householdData=family.household;target.ponies=family.ponies;
                    loader.SaveProperty(target);
                    string path=Path.Combine(root,"Property/Property"+id);writes.Add(path,File.ReadAllText(path));
                }
                yield return Open();
                Find("Select or Create Family").onClick.Invoke();
                Assert.IsTrue(Find("Create Family").IsInteractable());Find("Create Family").onClick.Invoke();
                GameObject.Find("Family name").GetComponent<InputField>().text="One pony family";
                Find("Add New Pony").onClick.Invoke();
                GameObject.Find("Pony name").GetComponent<InputField>().text="One custom pony";
                Find("Finish pony").onClick.Invoke();
                Assert.AreEqual(1,Object.FindAnyObjectByType<TownHomes>().MemberCount);
                Assert.IsTrue(Find("Save family").IsInteractable());Find("Cancel family").onClick.Invoke();
                CollectionAssert.AreEquivalent(before,library.ListAvailable().Select(f=>f.id));
                foreach(var file in writes)Assert.AreEqual(file.Value,File.ReadAllText(file.Key));
            } finally {
                foreach(var file in writes)
                    if(File.Exists(file.Key)&&File.ReadAllText(file.Key)==file.Value)File.Delete(file.Key);
            }
        }
        [UnityTest]
        public IEnumerator MoveInRejectsInsufficientFundsAndAnOccupiedTargetWithoutChangingEitherSave() {
            yield return Open();
            var loader=new PropertyLoader();
            const int id=2;
            if(loader.PropertyExists(id))Assert.Ignore("Do not replace an existing saved property.");
            string root=ScratchSaveRoot(),path=Path.Combine(root,"Property/Property"+id),written=null;
            var family=CustomFamily(8);string beforeFamily=JsonUtility.ToJson(family);
            var expensive=loader.LoadOrCreateProperty(id);
            expensive.propertyObjectDatas=new[]{new PropertyObjectData(1,5,5,0,Guid.NewGuid().ToString(),0,20001,
                Array.Empty<DataPair>(),"",Array.Empty<string>(),Array.Empty<ChildObjectData>())};
            string beforeHome=JsonUtility.ToJson(expensive);
            Assert.Throws<InvalidOperationException>(()=>HouseholdLibrary.PrepareMove(family,expensive,false));
            Assert.AreEqual(beforeFamily,JsonUtility.ToJson(family));Assert.AreEqual(beforeHome,JsonUtility.ToJson(expensive));
            var target=loader.LoadOrCreateProperty(id);
            var planned=HouseholdLibrary.PrepareMove(family,target,false);
            Assert.AreEqual(8,planned.ponies.Select(p=>new Vector2(p.x,p.y)).Distinct().Count());
            var occupant=CustomFamily(1);
            target.householdData=occupant.household;target.ponies=occupant.ponies;
            try {
                loader.SaveProperty(target);written=File.ReadAllText(path);
                Assert.Throws<InvalidOperationException>(()=>loader.StartHousehold(planned));
                Assert.AreEqual(written,File.ReadAllText(path));
                Assert.AreEqual(beforeFamily,JsonUtility.ToJson(family));
            } finally {if(written!=null&&File.Exists(path)&&File.ReadAllText(path)==written)File.Delete(path);}
        }
        [UnityTest]
        public IEnumerator EightMemberFamilyCanBeSavedReopenedAndMovedIntoAnExistingVacantHouse() {
            yield return Open();
            var loader=new PropertyLoader();
            const int id=1;
            if(loader.PropertyExists(id))Assert.Ignore("Do not replace an existing saved property.");
            string root=ScratchSaveRoot(),path=Path.Combine(root,"Property/Property"+id);
            var library=new HouseholdLibrary();var existing=library.ListAvailable().Select(f=>f.id).ToArray();
            FamilyRecord created=null;string propertyWritten=null;string backupWritten=null;
            try {
                Find("Select or Create Family").onClick.Invoke();
                Assert.IsTrue(Find("Create Family").IsInteractable());Find("Create Family").onClick.Invoke();
                Assert.IsFalse(Find("Save family").IsInteractable());Assert.IsFalse(Find("Add New Pony").IsInteractable());
                GameObject.Find("Family name").GetComponent<InputField>().text="Family test Äß";
                Find("Use Mane Six").onClick.Invoke();
                for(int member=6;member<8;member++) {
                    Find("Add New Pony").onClick.Invoke();
                    Assert.IsFalse(Find("Finish pony").IsInteractable());
                    GameObject.Find("Pony name").GetComponent<InputField>().text="Custom pony "+member;
                    GameObject.Find("Pony biography").GetComponent<InputField>().text="Biography Äß "+member;
                    Find("Next Kind").onClick.Invoke();Find("Next Accessory").onClick.Invoke();
                    Find("Finish pony").onClick.Invoke();
                }
                var editor=Object.FindAnyObjectByType<TownHomes>();Assert.AreEqual(8,editor.MemberCount);
                Assert.IsFalse(Find("Add New Pony").IsInteractable());
                Find("Choose resident 7").onClick.Invoke();Find("Edit Selected Pony").onClick.Invoke();
                Loc.SetLanguage("de",false);
                Assert.AreEqual("Custom pony 7",GameObject.Find("Pony name").GetComponent<InputField>().text);
                Assert.AreEqual("Biography Äß 7",GameObject.Find("Pony biography").GetComponent<InputField>().text);
                Loc.SetLanguage("en",false);Find("Cancel pony").onClick.Invoke();
                Find("Save family").onClick.Invoke();yield return null;
                created=library.ListAvailable().Single(f=>!existing.Contains(f.id));
                Assert.AreEqual(8,created.ponies.Length);Assert.AreEqual("Family test Äß",created.household.householdName);
                Assert.IsFalse(loader.PropertyExists(id));
                Find("Close family selection").onClick.Invoke();
                Find("Select or Create Family").onClick.Invoke();
                Find("Family "+created.id).onClick.Invoke();Find("Enter selected family").onClick.Invoke();
                Assert.NotNull(GameObject.Find("Move family to a home"));
                Find("Cancel move in").onClick.Invoke();
                Assert.AreEqual(20000,library.ListAvailable().Single(f=>f.id==created.id).household.money);
                var target=loader.LoadOrCreateProperty(id);
                target.name="Kept build";target.description="Kept description";target.streetName="Kept address";
                target.floorTileDatas=new[]{new FloorTileData(12,13,"ea570515-c0fe-4485-bab6-000000000001")};
                target.wallDatas=new[]{new WallData(12,14,1,"ea570515-c0fe-4485-bab6-000000000011","ea570515-c0fe-4485-bab6-000000000011")};
                target.terrainTileDatas.Single(t=>t.x==20&&t.y==20).type=Landscape.Soil;
                loader.SaveProperty(target);propertyWritten=File.ReadAllText(path);
                int price=HouseholdLibrary.AskingPrice(target);Assert.Greater(price,0);
                Find("Enter selected family").onClick.Invoke();
                Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[id].onClick.Invoke();
                Assert.NotNull(GameObject.Find("Family confirmation"));
                string question=GameObject.Find("Family confirmation").transform.Find("Question").GetComponent<Text>().text;
                StringAssert.Contains("§"+price.ToString("N0",System.Globalization.CultureInfo.InvariantCulture),question);
                Find("Cancel family action").onClick.Invoke();
                Assert.AreEqual(propertyWritten,File.ReadAllText(path));
                Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[id].onClick.Invoke();
                Find("Confirm family action").onClick.Invoke();
                propertyWritten=File.ReadAllText(path);backupWritten=File.ReadAllText(path+".bak");
                float deadline=Time.realtimeSinceStartup+60;
                while(SceneManager.GetActiveScene().name!="GameSceneTest"&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.AreEqual("GameSceneTest",SceneManager.GetActiveScene().name);yield return null;yield return null;
                Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
                var saved=loader.LoadProperty(id);
                Assert.AreEqual(8,saved.householdData.ponies.Length);Assert.AreEqual(8,saved.ponies.Length);
                Assert.AreEqual(20000-price,saved.householdData.money);
                Assert.AreEqual(target.name,saved.name);Assert.AreEqual(target.description,saved.description);Assert.AreEqual(target.streetName,saved.streetName);
                Assert.AreEqual(JsonUtility.ToJson(target.floorTileDatas[0]),JsonUtility.ToJson(saved.floorTileDatas[0]));
                Assert.AreEqual(JsonUtility.ToJson(target.wallDatas[0]),JsonUtility.ToJson(saved.wallDatas[0]));
                Assert.AreEqual(Landscape.Soil,saved.terrainTileDatas.Single(t=>t.x==20&&t.y==20).type);
                CollectionAssert.AreEqual(created.ponies.Select(p=>p.uuid),saved.ponies.Select(p=>p.uuid));
                Assert.AreEqual(8,PropertyController.Property.ponies.Count);
                Assert.AreEqual(8,PropertyController.Property.ponies.Values.Select(p=>p.TilePosition).Distinct().Count());
                Assert.IsFalse(library.ListAvailable().Any(f=>f.id==created.id));
                Assert.Throws<InvalidOperationException>(()=>library.MoveIn(created,3,loader));
                Assert.AreEqual(propertyWritten,File.ReadAllText(path));
                Assert.AreEqual("Custom pony 7",saved.householdData.ponies[7].ponyName);
                Assert.AreEqual("Biography Äß 7",saved.ponies[7].homeLife.biography);
            } finally {
                Loc.SetLanguage("en",false);
                if(created!=null) {
                    string file=library.PathFor(created.id);
                    if(File.Exists(file)&&JsonUtility.FromJson<FamilyRecord>(File.ReadAllText(file)).id==created.id)File.Delete(file);
                }
                if(propertyWritten!=null&&File.Exists(path)&&File.ReadAllText(path)==propertyWritten)File.Delete(path);
                if(backupWritten!=null&&File.Exists(path+".bak")&&File.ReadAllText(path+".bak")==backupWritten)File.Delete(path+".bak");
            }
        }
    }
}

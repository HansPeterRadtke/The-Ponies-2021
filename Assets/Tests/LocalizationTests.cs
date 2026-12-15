using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace ThePonies.Tests {
    // These checks exercise reversible presentation changes, not gameplay identifiers.
    public class LocalizationTests {
        private bool hadPreference;
        private string savedPreference,previousLanguage;
        [SetUp]
        public void SetUp() {
            hadPreference=PlayerPrefs.HasKey(Loc.PreferenceKey);
            savedPreference=PlayerPrefs.GetString(Loc.PreferenceKey,"en");
            previousLanguage=Loc.Language;
            Loc.SetLanguage("en",false);
        }
        [TearDown]
        public void TearDown() {
            if(hadPreference)PlayerPrefs.SetString(Loc.PreferenceKey,savedPreference);
            else PlayerPrefs.DeleteKey(Loc.PreferenceKey);
            PlayerPrefs.Save();
            Loc.SetLanguage(previousLanguage,false);
            Loc.ClearMissingTranslations();
        }
        [Test]
        public void BoundLabelsSwitchImmediatelyAndRetainTheirEnglishSource() {
            var go=new GameObject("Localized caption",typeof(RectTransform));
            try {
                Text label=go.AddComponent<LocalizedText>();
                label.text="Mechanical";
                Assert.AreEqual("Mechanical",label.text);
                Loc.SetLanguage("de",false);
                Assert.AreEqual("Mechanik",label.text);
                Assert.AreEqual("Mechanical",((LocalizedText)label).EnglishSource);
                label.text="Practice Speech";
                Assert.AreEqual("Rede üben",label.text);
                Loc.SetLanguage("en",false);
                Assert.AreEqual("Practice Speech",label.text);
                go.SetActive(false);
                Loc.SetLanguage("de",false);
                go.SetActive(true);
                Assert.AreEqual("Rede üben",label.text,"A previously hidden panel must use the current language when reopened.");
            } finally {Object.DestroyImmediate(go);}
        }
        [Test]
        public void LiteralNamesAndBiographiesRemainExactEvenWhenTheyMatchTerms() {
            var go=new GameObject("Player name",typeof(RectTransform));
            try {
                Text label=go.AddComponent<LocalizedText>();
                const string biography="Cooking\nMy name is Room; I like Study. ÄÖÜ ß {0}";
                Loc.Literal(label,biography);
                Loc.SetLanguage("de",false);
                Assert.AreEqual(biography,label.text);
                Loc.Literal(label,"Cooking");
                Assert.AreEqual("Cooking",label.text);
                Loc.SetLanguage("en",false);
                Loc.SetLanguage("de",false);
                Assert.AreEqual("Cooking",label.text);
                label.text="Cooking";
                Assert.AreEqual("Kochen",label.text,"Assigning a fresh source caption must leave literal-name mode.");
                Loc.ApplyFormat(label,"{0}   /   {1}","Cooking",Loc.Term("Cooking"));
                Assert.AreEqual("Cooking   /   Kochen",label.text);
                Loc.SetLanguage("en",false);
                Assert.AreEqual("Cooking   /   Cooking",label.text);
            } finally {Object.DestroyImmediate(go);}
        }
        [Test]
        public void SavedLanguageReloadsWithoutChangingSaveNumberCulture() {
            string culture=CultureInfo.CurrentCulture.Name;
            Loc.SetLanguage("de");
            Assert.AreEqual("de",PlayerPrefs.GetString(Loc.PreferenceKey));
            Loc.SetLanguage("en",false);
            Loc.ReloadLanguage();
            Assert.AreEqual("de",Loc.Language);
            Assert.AreEqual("Preis: 20.000 §",Loc.Format("Price: §{0:N0}",20000));
            Assert.AreEqual(culture,CultureInfo.CurrentCulture.Name,"Localization must not change serialization culture.");
            Assert.Throws<ArgumentException>(()=>Loc.SetLanguage("xx",false));
            Assert.AreEqual("de",Loc.Language);
        }
        [UnityTest]
        public IEnumerator ExistingPrefabTextBindingsFollowUpdatesAndInactivePanels() {
            var go=new GameObject("Serialized caption",typeof(RectTransform));
            Text label=go.AddComponent<Text>();
            Loc.Apply(label,"Save");
            Loc.SetLanguage("de",false);
            Assert.AreEqual("Speichern",label.text);
            label.text="Wash hands";
            yield return null;
            yield return null;
            Assert.AreEqual("Hände waschen",label.text);
            go.SetActive(false);
            Loc.SetLanguage("en",false);
            go.SetActive(true);
            Assert.AreEqual("Wash hands",label.text);
            Loc.ApplyFormat(label,"Delete the {0} family?","Cooking");
            Loc.SetLanguage("de",false);
            Assert.AreEqual("Die Familie Cooking löschen?",label.text);
            Loc.SetLanguage("en",false);
            Assert.AreEqual("Delete the Cooking family?",label.text);
            Object.DestroyImmediate(go);
        }
        [Test]
        public void OriginalSkillsNeedsAndCatalogNamesHaveGermanLabels() {
            Loc.SetLanguage("de",false);
            string[] skills={"Cooking","Mechanical","Charisma","Body","Logic","Creativity"};
            string[] german={"Kochen","Mechanik","Charisma","Körper","Logik","Kreativität"};
            for(int i=0;i<skills.Length;i++)Assert.AreEqual(german[i],Loc.Text(skills[i]));
            foreach(var need in new[]{"Hunger","Energy","Comfort","Fun","Hygiene","Social","Bladder","Room"})
                Assert.IsTrue(Loc.HasTranslation(need),need);
            Assert.AreEqual("Steinweg & Töchter-Klavier",Loc.Text("Chimeway & Daughters Piano"));
            Assert.AreEqual("Schalk Matt-Schachspiel",Loc.Text("Chuck Matewell Chess Set"));
            Assert.AreEqual("Faltstaffelei \"Dimanche\"",Loc.Text("Dimanche Folding Easel"));
            Assert.AreEqual("Weniggeld-Computer",Loc.Text("Moneywell Computer"));
            Assert.AreEqual("Lernen",Loc.Text("Study"));
            Assert.AreEqual("Arbeitszimmer",Loc.Text("Study","room"));
            Assert.Greater(Loc.TranslationCount,1000);
        }
        [TestCase("Paused     Play Chess   /   Walking","Pause     Schach spielen   /   Geht")]
        [TestCase("Cooking   +5     /     Friends","Cooking   +5     /     Freunde")]
        [TestCase("Saved   /   Kitchen","Gespeichert   /   Kitchen")]
        [TestCase("Queued   /   Study Cooking","Eingereiht   /   Kochen lernen")]
        [TestCase("Prefer Patchwork bed   /   #7   >","Bevorzugt: Patchworkbett   /   Nr. 7   >")]
        [TestCase("Switch to Romance","Zu Liebesfilm wechseln")]
        [TestCase("Cooking   Lv 5   /   +30 XP    /    10 of 30 min","Kochen   Stufe 5   /   +30 EP    /    10 von 30 Min.")]
        [TestCase("Taught Cooking   /   +30 Logic XP","Cooking unterrichtet   /   +30 EP in Logik")]
        [TestCase("Next   /   1 of 2 shifts, Cooking 2, bond 15","Nächster Rang   /   1 von 2 Schichten, Kochen 2, Freundschaft 15")]
        public void DynamicActionsAndStatusTranslateWithNamesPreserved(string source,string expected) {
            Loc.SetLanguage("de",false);
            Assert.AreEqual(expected,Loc.Text(source));
            Loc.SetLanguage("en",false);
            Assert.AreEqual(source,Loc.Text(source));
        }
        [UnityTest]
        public IEnumerator VisibleOptionsSelectorSwitchesLiveNeedsAndSavesTheChoice() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run UI integration in a clean test profile.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return WaitForScene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
            var hud=HUDController.Instance;
            Button Find(string id)=>hud.GetComponentsInChildren<Button>(true).Single(b=>b.name==id);
            Text Need(string source)=>Find("Care "+source).GetComponentInChildren<Text>(true);
            hud.ActivatePanel((int)HudPanel.Options);
            yield return null;
            var german=Find("Language de");var english=Find("Language en");
            Assert.IsTrue(german.gameObject.activeInHierarchy && german.IsInteractable());
            Assert.IsTrue(english.gameObject.activeInHierarchy && english.IsInteractable());
            german.onClick.Invoke();
            Assert.AreEqual("de",Loc.Language);
            Assert.AreEqual("de",PlayerPrefs.GetString(Loc.PreferenceKey));
            Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(t=>t.text=="Sprache"));
            hud.ActivatePanel((int)HudPanel.Live);
            yield return null;
            Assert.AreEqual("Energie",Need("Energy").text);
            Assert.AreEqual("Soziales Leben",Need("Social").text);
            hud.ActivatePanel((int)HudPanel.Options);
            yield return null;
            english.onClick.Invoke();
            hud.ActivatePanel((int)HudPanel.Live);
            yield return null;
            Assert.AreEqual("Energy",Need("Energy").text);
            Assert.AreEqual("Social",Need("Social").text);
        }
        [UnityTest]
        public IEnumerator FamilyPersonalityEditorCapsPointsAndPreservesUnspentEdits() {
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return WaitForScene("PropertyScene");
            var neighborhood=Object.FindAnyObjectByType<NeighborhoodView>();
            neighborhood.OpenFamilies();
            Button Find(string id)=>Object.FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(b=>b.name==id);
            Find("Create Family").onClick.Invoke();
            var creator=Object.FindAnyObjectByType<TownHomes>();
            InputField Input(string id)=>Object.FindObjectsByType<InputField>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(i=>i.name==id);
            Input("Family name").text="Personality test";
            Find("Add New Pony").onClick.Invoke();
            Input("Pony name").text="Cooking";
            Assert.AreEqual(25,creator.SelectedPersonality.Points);
            Assert.AreEqual(5,creator.SelectedPersonality.Neat);
            Assert.IsFalse(Find("Personality Outgoing point 6").interactable);
            Find("Personality Neat point 3").onClick.Invoke();
            Assert.AreEqual(23,creator.SelectedPersonality.Points);
            Assert.AreEqual(2,creator.SelectedPersonality.Remaining);
            Assert.IsTrue(Find("Finish pony").interactable,"The original point system permits unspent points.");
            Assert.IsTrue(Find("Personality Outgoing point 7").interactable);
            Find("Personality Outgoing point 7").onClick.Invoke();
            Assert.AreEqual(25,creator.SelectedPersonality.Points);
            Assert.AreEqual(7,creator.SelectedPersonality.Outgoing);
            Find("Personality Active point 10").onClick.Invoke();
            Assert.AreEqual(5,creator.SelectedPersonality.Active,"The handler must reject overspending even when invoked directly.");
            Find("Personality Neat point 1").onClick.Invoke();
            Find("Personality Neat point 1").onClick.Invoke();
            Assert.AreEqual(0,creator.SelectedPersonality.Neat);
            Loc.SetLanguage("de",false);
            Assert.AreEqual("Cooking",Input("Pony name").text);
            var remaining=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(t=>t.name=="Personality remaining").GetComponentInChildren<Text>(true);
            Assert.AreEqual("Verbleibende Punkte: 3",remaining.text);
            Find("Finish pony").onClick.Invoke();
            Find("Edit Selected Pony").onClick.Invoke();
            Find("Personality Neat point 3").onClick.Invoke();
            Assert.AreEqual(3,creator.SelectedPersonality.Neat);
            Find("Cancel pony").onClick.Invoke();
            Assert.AreEqual(0,creator.SelectedPersonality.Neat,"Cancel must restore the edited pony's previous allocation.");
            Assert.AreEqual(7,creator.SelectedPersonality.Outgoing);
            Find("Cancel family").onClick.Invoke();
            Loc.SetLanguage("en",false);
        }
        private static IEnumerator WaitForScene(string name) {
            float deadline=Time.realtimeSinceStartup+60f;
            while(Time.realtimeSinceStartup<deadline && SceneManager.GetActiveScene().name!=name)yield return null;
            Assert.AreEqual(name,SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}

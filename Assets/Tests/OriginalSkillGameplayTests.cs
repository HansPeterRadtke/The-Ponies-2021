using System.Collections;
using System.Linq;
using Briar;
using Controllers.Playmode;
using Model.Actions;
using Model.Property;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ThePonies.Tests {
    public class OriginalSkillGameplayTests {
        private static IEnumerator OpenLot() {
            if(new PropertyLoader().PropertyExists(0))Assert.Ignore("Run gameplay fixtures with an isolated, unsaved starter lot.");
            yield return SceneManager.LoadSceneAsync("LoadScreen");
            yield return Scene("PropertyScene");
            Object.FindAnyObjectByType<PropertyMenuController>().lotButtons[0].onClick.Invoke();
            yield return Scene("GameSceneTest");
            Assets.Scripts.Controllers.TimeController.Instance.SetSpeed(0);
        }
        private static IEnumerator Scene(string scene) {
            float until=Time.realtimeSinceStartup+60;
            while(SceneManager.GetActiveScene().name!=scene && Time.realtimeSinceStartup<until)yield return null;
            Assert.AreEqual(scene,SceneManager.GetActiveScene().name);yield return null;
        }
        private static System.Guid Key(int item) => new System.Guid("ac5f7c09-d2c3-4013-b7ba-"+item.ToString("D12"));
        private static PropertyObject Place(int item,int x,int y,ObjectRotation direction=ObjectRotation.NorthWest) {
            var lot=PropertyController.Property;
            var preset=FurniturePresets.Instance.GetFurniturePreset(Key(item));
            return lot.PlacePropertyObject(lot.GetTerrainTile(x,y),direction,preset);
        }
        [UnityTest] public IEnumerator BookcaseOffersOnlyOriginalStudySkillsAndReadingIsForFun() {
            yield return OpenLot();
            var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            var books=lot.propertyObjects.Values.First(p=>p.preset.guid==Key(9));
            var actions=new Lessons().GetActions(actor,books).OfType<Lessons.Training>().ToArray();
            CollectionAssert.AreEquivalent(new[]{Skill.Cooking,Skill.Mechanical},actions.Select(a=>a.Subject));
            var table=lot.propertyObjects.Values.First(p=>p.preset.guid==Key(3));
            var stereo=lot.propertyObjects.Values.First(p=>p.Type=="stereo");
            Assert.IsEmpty(new Lessons().GetActions(actor,table));Assert.IsEmpty(new Lessons().GetActions(actor,stereo));
            actor.needs.SetAll(.82f);actor.TilePosition=new Vector2Int(4,9);
            int before=actor.skills[Skill.Logic].xp;float fun=actor.needs.Fun;
            var read=books.GetActions(actor,false).Single(a=>a.identifier=="briar.read");actor.QueueActionFirst(read);
            for(int i=0;i<5;i++)actor.OnTick();
            Assert.AreEqual(before,actor.skills[Skill.Logic].xp);Assert.Greater(actor.needs.Fun,fun);
            actor.CancelAction(read);actor.OnTick();Assert.IsEmpty(books.users);
        }
        [UnityTest] public IEnumerator OriginalTrainingPersistsWithoutGrantingSchoolCreditsAndStopsForNeeds() {
            yield return OpenLot();var lot=PropertyController.Property;var actor=HouseholdController.Instance.selectedPony;
            actor.TilePosition=new Vector2Int(4,9);actor.needs.SetAll(.82f);
            Assert.IsTrue(Lessons.QueueSkill(actor,Skill.Cooking));Assert.IsFalse(Lessons.QueueSkill(actor,Skill.Cooking));
            for(int i=0;i<5;i++)actor.OnTick();
            var original=actor.currentAction as Lessons.Training;Assert.NotNull(original);Assert.IsTrue(original.Started);Assert.Greater(original.Gained,0);
            var serialized=actor.GetGamePonyData().actionQueue.Single();
            var restored=ActionManager.LoadFromData(actor,serialized,lot) as Lessons.Training;
            Assert.NotNull(restored);Assert.AreEqual(original.Minutes,restored.Minutes);Assert.AreEqual(original.Gained,restored.Gained);
            Assert.AreEqual(0,actor.skills.Credits);Assert.AreEqual(0,actor.skills[Skill.Cooking].lessons);
            int earned=actor.skills[Skill.Cooking].xp;actor.needs.Energy=.03f;actor.OnTick();
            Assert.IsTrue(original.finished);Assert.IsEmpty(original.target.users);Assert.AreEqual(earned,actor.skills[Skill.Cooking].xp);
        }
        [UnityTest] public IEnumerator ChessUsesThirtyTwoPiecesSeatedPlayersLegalTurnsAndPersistentBoard() {
            yield return OpenLot();var lot=PropertyController.Property;
            var actor=HouseholdController.Instance.selectedPony;var peer=lot.ponies.Values.First(p=>p!=actor);
            var table=Place(31,20,20);
            var whiteChair=Place(1,20,19,ObjectRotation.NorthWest);
            var blackChair=Place(1,20,21,ObjectRotation.SouthEast);
            var board=ChessBoard.For(table);Assert.AreEqual(32,board.VisiblePieces);Assert.AreEqual(ChessGame.InitialFen,board.Game.ToFen());
            actor.needs.SetAll(.75f);peer.needs.SetAll(.75f);actor.TilePosition=new Vector2Int(19,19);peer.TilePosition=new Vector2Int(19,21);
            var play=table.GetActions(actor,false).OfType<ChessBoard.Play>().Single();Assert.AreEqual("Play",play.name);
            actor.QueueActionFirst(play);actor.OnTick();Assert.IsTrue(play.Seated);Assert.Contains(actor,whiteChair.users.ToArray());
            var join=table.GetActions(peer,false).OfType<ChessBoard.Play>().Single();Assert.AreEqual("Join",join.name);
            peer.QueueActionFirst(join);peer.OnTick();Assert.IsTrue(join.Seated);Assert.AreNotEqual(play.White,join.White);
            float social=actor.needs.Social;int logic=actor.skills[Skill.Logic].xp;
            for(int i=0;i<20;i++){lot.GameTime++;actor.OnTick();peer.OnTick();}
            Assert.Greater(board.Game.Ply,1);Assert.Greater(actor.skills[Skill.Logic].xp,logic);Assert.Greater(actor.needs.Social,social);
            string fen=board.Game.ToFen();Assert.AreNotEqual(ChessGame.InitialFen,fen);
            Assert.AreEqual(fen,table.data.GetString("briar.chess.fen",null));Assert.IsTrue(ChessGame.TryParse(fen,out _));
            var saved=actor.GetGamePonyData().actionQueue.Single();var loaded=ActionManager.LoadFromData(actor,saved,lot) as ChessBoard.Play;
            Assert.NotNull(loaded);Assert.AreEqual(play.White,loaded.White);Assert.AreSame(whiteChair,loaded.Chair);
            actor.CancelAction(play);actor.OnTick();peer.CancelAction(join);peer.OnTick();
            Assert.IsEmpty(table.users);Assert.IsEmpty(whiteChair.users);Assert.IsEmpty(blackChair.users);
            Assert.AreEqual(fen,board.Game.ToFen());Assert.AreEqual(board.Game.PieceCount,board.VisiblePieces);
        }
    }
}

using System.Linq;
using Briar;
using NUnit.Framework;

namespace ThePonies.Tests {
    public class OriginalChessTests {
        private static ChessGame Position(string fen) {Assert.IsTrue(ChessGame.TryParse(fen,out var game),fen);return game;}
        private static bool Play(ChessGame game,string from,string to,int promotion=0) => game.Play(ChessGame.Square(from),ChessGame.Square(to),promotion);
        private static long Nodes(ChessGame game,int depth) {
            if(depth==0)return 1;
            long total=0;
            foreach(var move in game.LegalMoves()) {
                var child=Position(game.ToFen());Assert.IsTrue(child.Play(move));total+=Nodes(child,depth-1);
            }
            return total;
        }
        [Test] public void StandardPositionHasThirtyTwoPiecesAndReferenceLegalMoveCounts() {
            var game=new ChessGame();
            Assert.AreEqual(ChessGame.InitialFen,game.ToFen());Assert.AreEqual(32,game.PieceCount);
            Assert.AreEqual(20,Nodes(game,1));Assert.AreEqual(400,Nodes(game,2));Assert.AreEqual(8902,Nodes(game,3));
        }
        [Test] public void IllegalMovesDoNotAlterTurnBoardOrHistory() {
            var game=new ChessGame();string fen=game.ToFen(),history=game.RepetitionHistory;
            Assert.IsFalse(Play(game,"a1","a5"));Assert.IsFalse(Play(game,"a7","a6"));
            Assert.IsFalse(game.Play(-1,64));Assert.AreEqual(fen,game.ToFen());Assert.AreEqual(history,game.RepetitionHistory);
        }
        [Test] public void CheckmateEndsWithKingOnBoardRatherThanCapturingIt() {
            var game=new ChessGame();
            Assert.IsTrue(Play(game,"f2","f3"));Assert.IsTrue(Play(game,"e7","e5"));
            Assert.IsTrue(Play(game,"g2","g4"));Assert.IsTrue(Play(game,"d8","h4"));
            Assert.AreEqual(ChessGame.Result.BlackWins,game.Outcome);Assert.IsTrue(game.InCheck(true));
            Assert.IsEmpty(game.LegalMoves());Assert.AreEqual(ChessGame.King,game.PieceAt(ChessGame.Square("e1")));
        }
        [Test] public void CastlingMovesBothPiecesAndCannotPassThroughCheck() {
            var game=Position("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            Assert.IsTrue(Play(game,"e1","g1"));
            Assert.AreEqual(ChessGame.King,game.PieceAt(6));Assert.AreEqual(ChessGame.Rook,game.PieceAt(5));Assert.AreEqual(0,game.PieceAt(7));
            var blocked=Position("4kr2/8/8/8/8/8/8/4K2R w K - 0 1");Assert.IsFalse(Play(blocked,"e1","g1"));
        }
        [Test] public void EnPassantRemovesCapturedPawnButCannotExposeItsOwnKing() {
            var game=Position("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 2");
            Assert.IsTrue(Play(game,"e5","d6"));Assert.AreEqual(0,game.PieceAt(ChessGame.Square("d5")));
            Assert.AreEqual(ChessGame.Pawn,game.PieceAt(ChessGame.Square("d6")));
            var pinned=Position("k3r3/8/8/3pP3/8/8/8/4K3 w - d6 0 2");Assert.IsFalse(Play(pinned,"e5","d6"));
        }
        [Test] public void PromotionOffersFourChoicesAndRequiresAChoice() {
            var game=Position("7k/P7/8/8/8/8/8/7K w - - 0 1");
            Assert.AreEqual(4,game.LegalMoves().Count(m=>m.From==48 && m.To==56));
            Assert.IsFalse(game.Play(48,56));Assert.IsTrue(game.Play(48,56,ChessGame.Knight));Assert.AreEqual(ChessGame.Knight,game.PieceAt(56));
        }
        [Test] public void StalemateFiftyMovesAndInsufficientMaterialAreDraws() {
            Assert.AreEqual(ChessGame.Result.Stalemate,Position("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1").Outcome);
            Assert.AreEqual(ChessGame.Result.FiftyMoves,Position("4k3/8/8/8/8/8/8/R3K3 w - - 100 51").Outcome);
            Assert.AreEqual(ChessGame.Result.InsufficientMaterial,Position("4k3/8/8/8/8/8/8/4K3 w - - 0 1").Outcome);
        }
        [Test] public void SaveAndReloadPreserveLegalPositionAndThreefoldRepetition() {
            var game=new ChessGame();
            for(int round=0;round<2;round++) {
                Assert.IsTrue(Play(game,"g1","f3"));Assert.IsTrue(Play(game,"g8","f6"));
                Assert.IsTrue(Play(game,"f3","g1"));Assert.IsTrue(Play(game,"f6","g8"));
                var restored=Position(game.ToFen());restored.RestoreHistory(game.RepetitionHistory);game=restored;
            }
            Assert.AreEqual(ChessGame.Result.Repetition,game.Outcome);
            Assert.AreEqual(32,game.PieceCount);Assert.AreEqual(8,game.Ply);
        }
        [Test] public void ComputerPlayersOnlyChooseLegalMovesAndGamesRemainReloadable() {
            var game=new ChessGame();
            for(int i=0;i<80 && game.Outcome==ChessGame.Result.Playing;i++) {
                var move=game.ChooseMove(i%11);Assert.IsTrue(move.HasValue);Assert.Contains(move.Value,game.LegalMoves());
                Assert.IsTrue(game.Play(move.Value));var restored=Position(game.ToFen());
                CollectionAssert.AreEquivalent(game.LegalMoves(),restored.LegalMoves());
            }
        }
        [TestCase("")]
        [TestCase("8/8/8/8/8/8/8/8 w - - 0 1")]
        [TestCase("4k3/8/8/8/8/8/8/4K3 x - - 0 1")]
        [TestCase("4k3/8/8/8/8/8/8/P3K3 w - - 0 1")]
        public void InvalidSavedBoardIsRejected(string fen) {Assert.IsFalse(ChessGame.TryParse(fen,out _));}
    }
}

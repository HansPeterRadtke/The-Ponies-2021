using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Controllers;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;
using static Briar.Carve;

namespace Briar {
    // The table owns the game. Both players, previews, saves and reloads see one position.
    public sealed class ChessBoard : MonoBehaviour {
        public const string ActionId="briar.chess.play";
        private const string FenKey="briar.chess.fen", HistoryKey="briar.chess.history";
        private readonly Transform[] pieces=new Transform[64];
        private readonly Vector3[] from=new Vector3[64];
        private ChessGame game=new ChessGame();
        private PropertyObject owner;
        private string displayed,observed;
        private float transition=1;
        private long nextMove;
        private Pony mover;
        public ChessGame Game => game;
        public int VisiblePieces => pieces.Count(p=>p);
        public float Reach(Pony actor) => actor==mover && transition<1?Mathf.Sin(transition*Mathf.PI):0;

        public static ChessBoard Prepare(GameObject model) {
            var board=model.GetComponent<ChessBoard>()??model.AddComponent<ChessBoard>();
            if(board.displayed==null)board.Rebuild();
            return board;
        }
        public static bool IsChess(PropertyObject item) => item && !item.IsChild &&
            (item.Type=="chess" || item.preset.guid==CottageKit.Key(CottageKit.Item.Chess));
        public static ChessBoard For(PropertyObject item) {
            var board=Prepare(item.Model.gameObject);
            board.owner=item;board.ReadSaved();return board;
        }
        private static Vector3 Cell(int square) => V((square%8-3.5f)*.096f,.866f,(square/8-3.5f)*.096f);
        private void ReadSaved() {
            if(!owner)return;
            string fen=owner.data.GetString(FenKey,ChessGame.InitialFen);
            if(fen==observed)return;
            observed=fen;
            if(fen==displayed) {game.RestoreHistory(owner.data.GetString(HistoryKey,null));return;}
            if(!ChessGame.TryParse(fen,out game))game=new ChessGame();
            game.RestoreHistory(owner.data.GetString(HistoryKey,null));
            Rebuild();
        }
        private void Persist() {
            displayed=game.ToFen();
            observed=displayed;
            if(!owner)return;
            owner.data.Put(FenKey,displayed);
            owner.data.Put(HistoryKey,game.RepetitionHistory);
        }
        private void Rebuild() {
            for(int s=0;s<64;s++) {
                if(pieces[s])Destroy(pieces[s].gameObject);
                pieces[s]=null;
                int piece=game.PieceAt(s);
                if(piece!=0)pieces[s]=MakePiece(piece,s);
            }
            displayed=game.ToFen();transition=1;
        }
        private Transform MakePiece(int piece,int square) {
            var part=Part(transform,"Chess "+(piece>0?"white ":"black ")+Math.Abs(piece),Cell(square),b=>DrawPiece(b,piece));
            part.name=(piece>0?"White ":"Black ")+new[]{"","pawn","knight","bishop","rook","queen","king"}[Math.Abs(piece)]+" "+ChessGame.SquareName(square);
            if(piece<0)part.localRotation=Quaternion.Euler(0,180,0);
            return part;
        }
        private static void DrawPiece(Carve b,int piece) {
            int kind=Math.Abs(piece),colour=piece>0?0xf0e3c9:0x302b29,edge=piece>0?0xcbb99c:0x514238;
            float height=kind==ChessGame.Pawn?.085f:kind==ChessGame.King?.16f:kind==ChessGame.Queen?.145f:.125f;
            b.Post(edge,V(0,0,0),V(0,.014f,0),.035f,.035f);
            b.Post(colour,V(0,.012f,0),V(0,.032f,0),.031f,.019f);
            b.Post(colour,V(0,.028f,0),V(0,height*.72f,0),.022f,.012f);
            b.Post(edge,V(0,height*.64f,0),V(0,height*.72f,0),.024f,.024f);
            switch(kind) {
                case ChessGame.Pawn:
                    b.Oval(colour,V(0,height,0),Vector3.one*.024f,sides:10);break;
                case ChessGame.Knight:
                    b.Oval(colour,V(0,height*.89f,0),V(.019f,.035f,.021f),pitch:-19,sides:10);
                    b.Box(colour,V(0,height*.99f,.022f),V(.032f,.029f,.05f),pitch:18);
                    b.Post(colour,V(-.011f,height*1.1f,-.006f),V(-.011f,height*1.28f,-.006f),.009f,.001f,6);
                    b.Post(colour,V(.011f,height*1.1f,-.006f),V(.011f,height*1.28f,-.006f),.009f,.001f,6);break;
                case ChessGame.Bishop:
                    b.Oval(colour,V(0,height*.94f,0),V(.024f,.033f,.021f),pitch:14,sides:10);
                    b.Post(edge,V(-.017f,height*.99f,.017f),V(.009f,height*1.16f,.017f),.003f,.003f,6);break;
                case ChessGame.Rook:
                    b.Post(colour,V(0,height*.72f,0),V(0,height,0),.027f,.032f,12);
                    for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;b.Box(colour,V(Mathf.Cos(a)*.021f,height+.009f,Mathf.Sin(a)*.021f),V(.018f,.019f,.018f));}break;
                case ChessGame.Queen:
                    b.Post(colour,V(0,height*.74f,0),V(0,height,0),.019f,.032f,12);
                    for(int i=0;i<6;i++){float a=i*Mathf.PI/3;b.Oval(colour,V(Mathf.Cos(a)*.026f,height+.008f,Mathf.Sin(a)*.026f),Vector3.one*.008f,sides:8);}
                    b.Oval(colour,V(0,height+.025f,0),Vector3.one*.011f,sides:8);break;
                case ChessGame.King:
                    b.Post(colour,V(0,height*.72f,0),V(0,height*.91f,0),.025f,.027f,12);
                    b.Box(colour,V(0,height+.013f,0),V(.012f,.056f,.012f));
                    b.Box(colour,V(0,height+.02f,0),V(.039f,.012f,.012f));break;
            }
        }
        private void AnimateMove(ChessGame.Move move,int oldPiece,int oldDestination) {
            if(pieces[move.To])Destroy(pieces[move.To].gameObject);
            if(Math.Abs(oldPiece)==ChessGame.Pawn && oldDestination==0 && move.From%8!=move.To%8) {
                int captured=move.To-Math.Sign(oldPiece)*8;
                if(pieces[captured])Destroy(pieces[captured].gameObject);
                pieces[captured]=null;
            }
            pieces[move.To]=pieces[move.From];pieces[move.From]=null;
            if(Math.Abs(oldPiece)==ChessGame.King && Math.Abs(move.To-move.From)==2) {
                int rookFrom=move.To>move.From?move.From+3:move.From-4,rookTo=(move.From+move.To)/2;
                pieces[rookTo]=pieces[rookFrom];pieces[rookFrom]=null;
            }
            if(move.Promotion!=0) {
                if(pieces[move.To])Destroy(pieces[move.To].gameObject);
                pieces[move.To]=MakePiece(Math.Sign(oldPiece)*move.Promotion,move.From);
            }
            for(int s=0;s<64;s++)if(pieces[s])from[s]=pieces[s].localPosition;
            transition=0;
        }
        internal bool TakeTurn(Pony actor,bool white,bool alone) {
            long now=PropertyController.Property.GameTime;
            if(now<nextMove || !alone && game.WhiteToMove!=white || game.Outcome!=ChessGame.Result.Playing)return false;
            var move=game.ChooseMove(actor.skills.Level(Skill.Logic));if(!move.HasValue)return false;
            int piece=game.PieceAt(move.Value.From),destination=game.PieceAt(move.Value.To);
            if(!game.Play(move.Value))return false;
            mover=actor;nextMove=now+4;
            AnimateMove(move.Value,piece,destination);Persist();return true;
        }
        internal void Begin() {
            ReadSaved();
            if(game.Outcome!=ChessGame.Result.Playing) {game=new ChessGame();Rebuild();Persist();}
            nextMove=PropertyController.Property.GameTime+2;
        }
        void LateUpdate() {
            if(!owner)owner=GetComponentInParent<PropertyObject>();
            ReadSaved();
            if(transition>=1 || PropertyController.HasInstance && TimeController.Instance.IsPaused())return;
            transition=Mathf.Min(1,transition+Time.deltaTime*2);
            float smooth=Mathf.SmoothStep(0,1,transition);
            for(int s=0;s<64;s++)if(pieces[s]) {
                Vector3 end=Cell(s);
                pieces[s].localPosition=Vector3.Lerp(from[s],end,smooth)+Vector3.up*(Mathf.Sin(transition*Mathf.PI)*.11f*(from[s]==end?0:1));
            }
        }
        public static IEnumerable<PropertyObject> Chairs(PropertyObject table,Pony actor) {
            var lot=PropertyController.Property;
            var other=table.users.FirstOrDefault(p=>p && p!=actor && p.currentAction is Play);
            foreach(var chair in lot.propertyObjects.Values) {
                if(chair.IsChild || chair.Type!="chair" || chair.users.Any(p=>p!=actor))continue;
                Vector2Int delta=chair.TilePosition-table.TilePosition;
                if(delta.sqrMagnitude!=1 || lot.WallExists(chair.TilePosition,table.TilePosition))continue;
                if(chair.Rotation!=chair.TilePosition.GetDirectionTo(table.TilePosition))continue;
                if(other && chair.TilePosition!=2*table.TilePosition-other.TilePosition)continue;
                if(Approach(chair).Any())yield return chair;
            }
        }
        internal static IEnumerable<Vector2Int> Approach(PropertyObject chair) {
            var lot=PropertyController.Property;
            foreach(var tile in chair.TilePosition.GetNeighbourTiles())
                if(tile.x>=0 && tile.y>=0 && tile.x<lot.TerrainWidth && tile.y<lot.TerrainHeight && lot.CanPassBorder(chair.TilePosition,tile))yield return tile;
        }
        public sealed class Play : ObjectAction {
            public bool Started => target && target.users.Contains(pony);
            public PropertyObject Chair => data.GetPropertyObjectOrNull("chair");
            public bool Seated => Started && Chair && Chair.users.Contains(pony);
            public bool White => data.GetBool("white",true);
            public int Minutes => data.GetInt("minutes",0);
            public int Gained => data.GetInt("earned",0);
            public float Reaching => Started?For(target).Reach(pony):0;
            public Play(Pony actor,PropertyObject table,string savedId=ActionId) : base(savedId,actor,table,table.users.Any(p=>p && p!=actor)?"Join":"Play") {}
            private bool Stop(string message) {if(trigger!=PonyActionTrigger.FreeWill)pony.skills.Report(message);return true;}
            public override bool Tick() {
                var needs=pony.needs;
                if(canceled || pony.GetActionAfter(this)!=null || needs.Hunger<.095f || needs.Energy<.085f || needs.Bladder<.07f)return true;
                // Old saved chess lessons did not have chair reservations. Re-seat them on first tick.
                if(Started && !Chair)target.users.Remove(pony);
                if(!Started) {
                    if(target.users.Count>=2)return Stop("Both chess seats are in use.");
                    var candidates=Chairs(target,pony).ToArray();
                    var chair=Chair;
                    if(!chair || !candidates.Contains(chair)) {
                        chair=pony.GetClosestObjectWhere(item=>candidates.Contains(item),item=>Approach(item).ToArray());
                        data.Put("chair",chair);
                    }
                    if(!chair)return Stop("Place a reachable chair facing the chess table.");
                    if(!pony.WalkToClosest(Approach(chair).ToList())) {
                        if(pony.WalkingFailed || tickCount>120)return Stop("Cannot reach the chess table.");
                        return false;
                    }
                    var other=target.users.Select(p=>p.currentAction).OfType<Play>().FirstOrDefault();
                    data.Put("white",other==null || !other.White);
                    chair.users.Add(pony);target.users.Add(pony);
                    pony.TilePosition=chair.TilePosition;pony.Rotation=chair.TilePosition.GetDirectionTo(target.TilePosition);
                    if(other==null)For(target).Begin();
                }
                if(!Chair || !Chair.users.Contains(pony))return true;
                var board=For(target);
                var result=board.Game.Outcome;
                if(result!=ChessGame.Result.Playing)return Stop(ResultText(result));
                int before=pony.skills[Skill.Logic].xp;
                pony.skills.Learn(Skill.Logic,2);
                data.Put("earned",Gained+pony.skills[Skill.Logic].xp-before);
                data.Put("minutes",Minutes+1);
                // Training rates remain the project's tuning; the verified original mapping is chess -> Logic.
                needs.Fun+=.008f;needs.Comfort+=.1f*Chair.preset.needStats.comfort/60f;
                needs.Energy-=.001f;
                bool alone=target.users.Count<2;
                if(!alone)needs.Social+=.004f;
                board.TakeTurn(pony,White,alone);
                return false;
            }
            public static string ResultText(ChessGame.Result result) => result==ChessGame.Result.WhiteWins?"Checkmate. White wins.":
                result==ChessGame.Result.BlackWins?"Checkmate. Black wins.":result==ChessGame.Result.Stalemate?"Draw by stalemate.":
                result==ChessGame.Result.FiftyMoves?"Draw by the fifty-move rule.":result==ChessGame.Result.Repetition?"Draw by repetition.":"Draw. Insufficient material.";
            protected override void OnFinish() {
                var chair=Chair;
                if(chair && chair.users.Contains(pony)) {
                    var exits=Approach(chair).ToArray();
                    if(exits.Length>0)pony.TilePosition=exits[0];
                    chair.users.Remove(pony);
                }
                if(target)target.users.Remove(pony);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Briar {
    // Independent of rendering and simulation time. Squares are a1=0 through h8=63.
    // Positive pieces are white; negative pieces are black. Only legal moves mutate a game.
    public sealed class ChessGame {
        public const int Pawn=1, Knight=2, Bishop=3, Rook=4, Queen=5, King=6;
        public const string InitialFen="rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        public enum Result { Playing, WhiteWins, BlackWins, Stalemate, FiftyMoves, InsufficientMaterial, Repetition }
        public struct Move : IEquatable<Move> {
            public readonly int From, To, Promotion;
            public Move(int from,int to,int promotion=0) { From=from;To=to;Promotion=promotion; }
            public bool Equals(Move other) => From==other.From && To==other.To && Promotion==other.Promotion;
            public override bool Equals(object obj) => obj is Move other && Equals(other);
            public override int GetHashCode() => From|(To<<6)|(Promotion<<12);
            public override string ToString() => SquareName(From)+SquareName(To)+(Promotion==0?"":" pnbrqk"[Promotion].ToString());
        }
        private readonly int[] board=new int[64];
        private readonly List<string> history=new List<string>();
        private int rights=15, enPassant=-1, halfMoves, fullMove=1;
        public bool WhiteToMove { get; private set; }=true;
        public int Ply => (fullMove-1)*2+(WhiteToMove?0:1);
        public int PieceAt(int square) => square>=0 && square<64?board[square]:0;
        public int PieceCount { get {int count=0;foreach(int p in board)if(p!=0)count++;return count;} }

        public ChessGame() {
            int[] back={Rook,Knight,Bishop,Queen,King,Bishop,Knight,Rook};
            for(int i=0;i<8;i++){board[i]=back[i];board[8+i]=Pawn;board[48+i]=-Pawn;board[56+i]=-back[i];}
            history.Add(PositionKey());
        }
        private ChessGame(bool empty) {}
        private ChessGame Copy() {
            var copy=new ChessGame(true){rights=rights,enPassant=enPassant,halfMoves=halfMoves,fullMove=fullMove,WhiteToMove=WhiteToMove};
            Array.Copy(board,copy.board,64);
            return copy;
        }
        public static string SquareName(int square) => square<0 || square>63?"-":((char)('a'+square%8)).ToString()+(1+square/8);
        public static int Square(string text) => text!=null && text.Length==2 && text[0]>='a' && text[0]<='h' && text[1]>='1' && text[1]<='8'
            ?text[0]-'a'+8*(text[1]-'1'):-1;

        public bool InCheck(bool white) {
            int king=Array.IndexOf(board,white?King:-King);
            return king<0 || Attacked(king,!white);
        }
        private bool Attacked(int target,bool white) {
            int x=target%8,y=target/8,sign=white?1:-1;
            int pawnY=y-(white?1:-1);
            for(int dx=-1;dx<=1;dx+=2)if(Inside(x+dx,pawnY) && board[(pawnY)*8+x+dx]==sign*Pawn)return true;
            int[] knightX={1,2,2,1,-1,-2,-2,-1},knightY={2,1,-1,-2,-2,-1,1,2};
            for(int i=0;i<8;i++)if(Inside(x+knightX[i],y+knightY[i]) && board[(y+knightY[i])*8+x+knightX[i]]==sign*Knight)return true;
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                if(dx==0 && dy==0)continue;
                int xx=x+dx,yy=y+dy,step=1;
                while(Inside(xx,yy)) {
                    int piece=board[yy*8+xx];
                    if(piece!=0) {
                        if(Math.Sign(piece)==sign) {
                            int kind=Math.Abs(piece);
                            if(kind==Queen || kind==King && step==1 || kind==Rook && (dx==0 || dy==0) || kind==Bishop && dx!=0 && dy!=0)return true;
                        }
                        break;
                    }
                    xx+=dx;yy+=dy;step++;
                }
            }
            return false;
        }
        private static bool Inside(int x,int y) => x>=0 && x<8 && y>=0 && y<8;
        private bool Available(int square,int sign) => board[square]==0 || Math.Sign(board[square])!=sign && Math.Abs(board[square])!=King;
        private static void PawnMove(List<Move> moves,int from,int to) {
            if(to/8==0 || to/8==7)for(int kind=Knight;kind<=Queen;kind++)moves.Add(new Move(from,to,kind));
            else moves.Add(new Move(from,to));
        }
        private List<Move> PseudoMoves() {
            var moves=new List<Move>(48);int sign=WhiteToMove?1:-1;
            for(int from=0;from<64;from++) {
                int piece=board[from];if(piece==0 || Math.Sign(piece)!=sign)continue;
                int x=from%8,y=from/8,kind=Math.Abs(piece);
                if(kind==Pawn) {
                    int yy=y+sign;
                    if(!Inside(x,yy))continue;
                    if(board[yy*8+x]==0) {
                        PawnMove(moves,from,yy*8+x);
                        if(y==(WhiteToMove?1:6) && board[(y+2*sign)*8+x]==0)moves.Add(new Move(from,(y+2*sign)*8+x));
                    }
                    for(int dx=-1;dx<=1;dx+=2)if(Inside(x+dx,yy)) {
                        int to=yy*8+x+dx;
                        bool capture=board[to]!=0 && Available(to,sign);
                        bool ep=to==enPassant && board[to]==0 && board[to-sign*8]==-sign*Pawn;
                        if(capture || ep)PawnMove(moves,from,to);
                    }
                } else if(kind==Knight) {
                    int[] xx={1,2,2,1,-1,-2,-2,-1},yy={2,1,-1,-2,-2,-1,1,2};
                    for(int i=0;i<8;i++)if(Inside(x+xx[i],y+yy[i])) {
                        int to=(y+yy[i])*8+x+xx[i];if(Available(to,sign))moves.Add(new Move(from,to));
                    }
                } else {
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                        if(dx==0 && dy==0 || kind==Bishop && (dx==0 || dy==0) || kind==Rook && dx!=0 && dy!=0)continue;
                        int xx=x+dx,yy=y+dy;
                        while(Inside(xx,yy)) {
                            int to=yy*8+xx;if(Available(to,sign))moves.Add(new Move(from,to));
                            if(board[to]!=0 || kind==King)break;
                            xx+=dx;yy+=dy;
                        }
                    }
                    if(kind==King && from==(WhiteToMove?4:60) && !InCheck(WhiteToMove)) {
                        int kingside=WhiteToMove?1:4,queenside=WhiteToMove?2:8;
                        if((rights&kingside)!=0 && board[from+3]==sign*Rook && board[from+1]==0 && board[from+2]==0 &&
                            !Attacked(from+1,!WhiteToMove) && !Attacked(from+2,!WhiteToMove))moves.Add(new Move(from,from+2));
                        if((rights&queenside)!=0 && board[from-4]==sign*Rook && board[from-1]==0 && board[from-2]==0 && board[from-3]==0 &&
                            !Attacked(from-1,!WhiteToMove) && !Attacked(from-2,!WhiteToMove))moves.Add(new Move(from,from-2));
                    }
                }
            }
            return moves;
        }
        public List<Move> LegalMoves() {
            var legal=new List<Move>();
            foreach(var move in PseudoMoves()) { var next=Copy();next.ApplyUnchecked(move);if(!next.InCheck(WhiteToMove))legal.Add(move); }
            return legal;
        }
        public bool Play(int from,int to,int promotion=0) => Play(new Move(from,to,promotion));
        public bool Play(Move move) {
            if(!LegalMoves().Contains(move))return false;
            ApplyUnchecked(move);
            // An irreversible move makes all earlier positions irrelevant for threefold repetition.
            if(halfMoves==0)history.Clear();
            history.Add(PositionKey());
            return true;
        }
        private void ApplyUnchecked(Move move) {
            int piece=board[move.From],captured=board[move.To],kind=Math.Abs(piece),sign=Math.Sign(piece);
            if(kind==Pawn && move.To==enPassant && captured==0)board[move.To-8*sign]=0;
            board[move.From]=0;board[move.To]=move.Promotion==0?piece:sign*move.Promotion;
            if(kind==King) {
                rights&=sign>0?12:3;
                if(Math.Abs(move.To-move.From)==2) {
                    int rookFrom=move.To>move.From?move.From+3:move.From-4,rookTo=(move.From+move.To)/2;
                    board[rookTo]=board[rookFrom];board[rookFrom]=0;
                }
            }
            if(move.From==0 || move.To==0)rights&=~2;
            if(move.From==7 || move.To==7)rights&=~1;
            if(move.From==56 || move.To==56)rights&=~8;
            if(move.From==63 || move.To==63)rights&=~4;
            enPassant=kind==Pawn && Math.Abs(move.To-move.From)==16?(move.From+move.To)/2:-1;
            halfMoves=kind==Pawn || captured!=0?0:halfMoves+1;
            if(!WhiteToMove)fullMove++;
            WhiteToMove=!WhiteToMove;
        }
        private string PositionKey() {
            string fen=ToFen();int split=fen.LastIndexOf(' ');split=fen.LastIndexOf(' ',split-1);
            string key=fen.Substring(0,split);
            // En-passant only changes a repetition position if a legal capture exists.
            if(enPassant>=0) {
                bool legal=false;
                foreach(var move in LegalMoves())if(move.To==enPassant && Math.Abs(board[move.From])==Pawn && move.From%8!=move.To%8){legal=true;break;}
                if(!legal)key=key.Substring(0,key.LastIndexOf(' '))+" -";
            }
            return key;
        }
        public Result Outcome {
            get {
                var moves=LegalMoves();
                if(moves.Count==0)return InCheck(WhiteToMove)?(WhiteToMove?Result.BlackWins:Result.WhiteWins):Result.Stalemate;
                if(halfMoves>=100)return Result.FiftyMoves;
                int minor=0,bishops=0,squareColour=-1;bool sameColour=true;
                for(int s=0;s<64;s++) {
                    int p=Math.Abs(board[s]);
                    if(p==Pawn || p==Rook || p==Queen){minor=100;break;}
                    if(p==Knight || p==Bishop)minor++;
                    if(p==Bishop) {bishops++;int colour=(s%8+s/8)%2;if(squareColour>=0 && colour!=squareColour)sameColour=false;squareColour=colour;}
                }
                if(minor<=1 || minor==bishops && sameColour)return Result.InsufficientMaterial;
                string key=PositionKey();int occurrences=0;foreach(string old in history)if(old==key)occurrences++;
                return occurrences>=3?Result.Repetition:Result.Playing;
            }
        }
        public Move? ChooseMove(int logic) {
            var legal=LegalMoves();if(legal.Count==0)return null;
            int[] value={0,100,320,330,500,900,20000};
            Move choice=legal[0];int best=int.MinValue;
            foreach(var move in legal) {
                int captured=Math.Abs(board[move.To]);
                if(Math.Abs(board[move.From])==Pawn && move.To==enPassant)captured=Pawn;
                int score=value[captured]*10+(move.Promotion==0?0:value[move.Promotion]-100);
                var next=Copy();next.ApplyUnchecked(move);
                if(next.InCheck(next.WhiteToMove))score+=35;
                if(next.LegalMoves().Count==0 && next.InCheck(next.WhiteToMove))score+=100000;
                if(logic>1 && next.Attacked(move.To,next.WhiteToMove))score-=value[Math.Abs(next.board[move.To])]*(logic>5?9:5);
                int centre=7-Math.Abs(7-2*(move.To%8))-Math.Abs(7-2*(move.To/8));
                score+=centre*3+((move.From*17+move.To*13+Ply*7)%17);
                if(score>best){best=score;choice=move;}
            }
            return choice;
        }
        public string ToFen() {
            var b=new StringBuilder();const string symbols=" pnbrqk";
            for(int y=7;y>=0;y--) {
                int empty=0;
                for(int x=0;x<8;x++) {
                    int p=board[y*8+x];if(p==0){empty++;continue;}
                    if(empty>0){b.Append(empty);empty=0;}
                    char c=symbols[Math.Abs(p)];b.Append(p>0?char.ToUpperInvariant(c):c);
                }
                if(empty>0)b.Append(empty);if(y>0)b.Append('/');
            }
            b.Append(WhiteToMove?" w ":" b ");
            if(rights==0)b.Append('-');else {if((rights&1)!=0)b.Append('K');if((rights&2)!=0)b.Append('Q');if((rights&4)!=0)b.Append('k');if((rights&8)!=0)b.Append('q');}
            b.Append(' ').Append(SquareName(enPassant)).Append(' ').Append(halfMoves).Append(' ').Append(fullMove);
            return b.ToString();
        }
        public string RepetitionHistory => string.Join("|",history);
        public void RestoreHistory(string saved) {
            history.Clear();
            if(!string.IsNullOrEmpty(saved) && saved.Length<=24000) {
                var values=saved.Split('|');
                if(values.Length<=101)foreach(string value in values)if(value.Length>0 && value.Length<128)history.Add(value);
            }
            string key=PositionKey();if(history.Count==0 || history[history.Count-1]!=key){history.Clear();history.Add(key);}
        }
        public static bool TryParse(string fen,out ChessGame game) {
            game=null;if(string.IsNullOrEmpty(fen) || fen.Length>160)return false;
            var fields=fen.Split(' ');if(fields.Length!=6 || fields[1]!="w" && fields[1]!="b")return false;
            var rows=fields[0].Split('/');if(rows.Length!=8)return false;
            var next=new ChessGame(true){WhiteToMove=fields[1]=="w",rights=0};
            const string symbols="pnbrqk";int whiteKing=0,blackKing=0;
            for(int r=0;r<8;r++) {
                int x=0;
                foreach(char c in rows[r]) {
                    if(c>='1' && c<='8'){x+=c-'0';if(x>8)return false;continue;}
                    int kind=symbols.IndexOf(char.ToLowerInvariant(c))+1;if(kind<1 || x>=8)return false;
                    if(kind==Pawn && (r==0 || r==7))return false;
                    bool white=char.IsUpper(c);next.board[(7-r)*8+x++]=kind*(white?1:-1);
                    if(kind==King){if(white)whiteKing++;else blackKing++;}
                }
                if(x!=8)return false;
            }
            if(whiteKing!=1 || blackKing!=1)return false;
            if(fields[2]!="-")foreach(char c in fields[2]) {
                int bit=c=='K'?1:c=='Q'?2:c=='k'?4:c=='q'?8:0;
                if(bit==0 || (next.rights&bit)!=0)return false;next.rights|=bit;
            }
            next.enPassant=fields[3]=="-"?-1:Square(fields[3]);
            if(fields[3]!="-" && (next.enPassant<0 || next.enPassant/8!=(next.WhiteToMove?5:2)))return false;
            if(!int.TryParse(fields[4],NumberStyles.None,CultureInfo.InvariantCulture,out next.halfMoves) || next.halfMoves<0 || next.halfMoves>100000 ||
                !int.TryParse(fields[5],NumberStyles.None,CultureInfo.InvariantCulture,out next.fullMove) || next.fullMove<1 || next.fullMove>100000)return false;
            // A legal saved position cannot leave the player who just moved in check.
            if(next.InCheck(!next.WhiteToMove))return false;
            next.history.Add(next.PositionKey());game=next;return true;
        }
    }
}

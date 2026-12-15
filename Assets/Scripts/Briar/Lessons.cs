using System.Collections.Generic;
using System.Linq;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using PoneCrafter.Model;
using UnityEngine;
using Util;
using Item = Briar.CottageKit.Item;

namespace Briar {
    public enum Session { Study, Practice, Job }

    public sealed class Lessons : IObjectActionProvider {
        private static readonly Item[] Basics={Item.Range,Item.Stereo,Item.Books,Item.Stereo,Item.OakTable,Item.OakTable};
        private static readonly System.Guid Shelf=CottageKit.Key(Item.Books);
        private static readonly System.Guid[] Everyday=Basics.Select(CottageKit.Key).ToArray();
        private static readonly System.Guid[] Tools=Enumerable.Range(0,Academy.Count)
            .Select(i=>CottageKit.Key((Item)((int)Item.Cart+i))).ToArray();
        private const string Prefix="briar.learn.";
        private const string TrainingPrefix="briar.skill.";

        internal static SkillStats Stats(Item item) {
            var stats=new SkillStats();
            var id=CottageKit.Key(item);
            int Rate(int n) => n<2 && (id==Shelf || item==Item.PineBookcase || item==Item.LibraryLectern) ? 2 :
                n==2 && (item==Item.Mirror || item==Item.ClassicMirror) || n==3 && (item==Item.Barre || item==Item.Exercise) ||
                n==4 && item==Item.Chess || n==5 && (item==Item.Easel || item==Item.Piano) ? 2 : 0;
            stats.cooking=Rate(0); stats.mechanical=Rate(1); stats.charisma=Rate(2);
            stats.body=Rate(3); stats.logic=Rate(4); stats.creativity=Rate(5);
            return stats;
        }

        public static bool Specialist(PropertyObject item,Skill subject) =>
            item && item.preset.guid==Tools[(int)subject];

        private static bool Fits(PropertyObject item,Skill subject,Session mode) {
            if(!item || item.IsChild || !item.preset.BuiltIn) return false;
            var id=item.preset.guid;
            return mode==Session.Study ? id==Shelf || id==Everyday[(int)Skill.Logic] :
                id==Everyday[(int)subject] || id==Tools[(int)subject];
        }
        public IEnumerable<ObjectAction> GetActions(Pony pony,PropertyObject target) {
            if(!target || !target.preset.BuiltIn || target.IsChild) yield break;
            if(ChessBoard.IsChess(target)) {
                yield return new ChessBoard.Play(pony,target);
                yield break;
            }
            for(int i=0;i<Academy.Count;i++) {
                var subject=(Skill)i;
                if(Supports(target,subject))yield return new Training(pony,target,subject);
            }
        }

        public ObjectAction LoadAction(string id,Pony pony,PropertyObject target) {
            if(id==ChessBoard.ActionId)return ChessBoard.IsChess(target)?new ChessBoard.Play(pony,target):null;
            if(id!=null && id.StartsWith(TrainingPrefix,System.StringComparison.Ordinal) &&
                int.TryParse(id.Substring(TrainingPrefix.Length),out int saved) && saved>=0 && saved<Academy.Count &&
                Supports(target,(Skill)saved))return new Training(pony,target,(Skill)saved);
            if(id==null || !id.StartsWith(Prefix,System.StringComparison.Ordinal) ||
                !int.TryParse(id.Substring(Prefix.Length),out int value) || value<0 || value>=3*Academy.Count) return null;
            var skill=(Skill)(value%Academy.Count);
            var mode=(Session)(value/Academy.Count);
            if(skill==Skill.Logic && mode==Session.Practice && ChessBoard.IsChess(target))return new ChessBoard.Play(pony,target,id);
            return Fits(target,skill,mode) ? new Lesson(pony,target,skill,mode) : null;
        }

        // The six object sources listed in the original 2000 PC manual, Skills table.
        // Old lesson IDs and transcripts remain loadable below, but no longer define default skill training.
        public static bool Supports(PropertyObject item,Skill subject) {
            if(!item || item.IsChild)return false;
            string type=item.Type;var id=item.preset.guid;
            switch(subject) {
                case Skill.Cooking: case Skill.Mechanical:return type=="bookcase" || id==Shelf;
                case Skill.Charisma:return type=="mirror" || id==CottageKit.Key(Item.Mirror);
                case Skill.Body:return type=="exercise" || id==CottageKit.Key(Item.Barre);
                case Skill.Logic:return ChessBoard.IsChess(item);
                case Skill.Creativity:return type=="piano" || type=="easel" || id==CottageKit.Key(Item.Easel);
                default:return false;
            }
        }
        public static string ActionName(Skill skill,PropertyObject target=null) {
            switch(skill) {
                case Skill.Cooking:return "Study Cooking";
                case Skill.Mechanical:return "Study Mechanical";
                case Skill.Charisma:return "Practice Speech";
                case Skill.Body:return "Work Out";
                case Skill.Logic:return "Play";
                default:return target && target.Type=="piano"?"Play":"Paint";
            }
        }
        public static ObjectAction FindSkill(Pony actor,Skill subject) {
            var site=actor.GetClosestObjectWhere(item=>Supports(item,subject) &&
                (subject==Skill.Logic?item.users.Count<2:item.users.Count==0 || item.users.Contains(actor)),
                item=>subject==Skill.Logic?ChessBoard.Chairs(item,actor).SelectMany(ChessBoard.Approach).ToArray():TrainingPlaces(item).ToArray());
            if(!site)return null;
            return subject==Skill.Logic?(ObjectAction)new ChessBoard.Play(actor,site):new Training(actor,site,subject);
        }
        public static bool QueueSkill(Pony actor,Skill skill) {
            if(actor.queuedActions.Any(a=>!a.canceled && (a is Training t && t.Subject==skill || skill==Skill.Logic && a is ChessBoard.Play))) {
                actor.skills.Report("Already in the queue.");return false;
            }
            var action=FindSkill(actor,skill);
            if(action==null) {
                actor.skills.Report(skill==Skill.Logic?"Place a reachable chair facing the chess table.":"Need a free path to "+Academy.Equipment[(int)skill]+".");
                return false;
            }
            actor.QueueAction(action,PonyActionTrigger.Player);return true;
        }

        public sealed class Training : ObjectAction {
            public Skill Subject { get; }
            public bool Reading => Subject==Skill.Cooking || Subject==Skill.Mechanical;
            public bool Started => target && target.users.Contains(pony);
            public int Minutes => data.GetInt("minutes",0);
            public int Gained => data.GetInt("earned",0);
            public Training(Pony actor,PropertyObject item,Skill subject)
                :base(TrainingPrefix+(int)subject,actor,item,ActionName(subject,item)){Subject=subject;}
            public override bool Tick() {
                var needs=pony.needs;
                if(canceled || pony.GetActionAfter(this)!=null || needs.Hunger<.095f || needs.Energy<.085f || needs.Bladder<.07f)return true;
                if(!Supports(target,Subject))return true;
                if(!Started) {
                    if(target.users.Count>0)return true;
                    var places=TrainingPlaces(target).ToList();
                    if(places.Count==0 || tickCount>120)return true;
                    if(!pony.WalkToClosest(places))return pony.WalkingFailed;
                    target.users.Add(pony);pony.Rotation=Face(target,pony.TilePosition);
                }
                int before=pony.skills[Subject].xp;
                // Preserve the saved XP scale, while restricting gains to the original object sources.
                // Exact retail elapsed-time tuning is not documented in the manual.
                if(needs.GetMood()>=.25f) {
                    int units=data.GetInt("skillFraction",0)+Mathf.RoundToInt(200*(pony.life.Personality?.SkillMultiplier(Subject)??1f));
                    pony.skills.Learn(Subject,units/100);
                    data.Put("skillFraction",units%100);
                }
                data.Put("earned",Gained+pony.skills[Subject].xp-before);
                data.Put("minutes",Minutes+1);
                needs.Energy-=Subject==Skill.Body?.0054f:.0011f;
                if(Subject==Skill.Body)needs.Hygiene-=.003f;
                if(Subject==Skill.Creativity)needs.Fun+=.006f;
                return false;
            }
            protected override void OnFinish() {
                if(target)target.users.Remove(pony);
                if(Minutes>0)pony.life.Finish(HomeLife.Learn);
            }
        }

        internal static IEnumerable<Vector2Int> TrainingPlaces(PropertyObject item) {
            var places=Places(item).Distinct();
            if(item.Type!="piano" && item.Type!="exercise")return places;
            // Both the upright piano bench and the exercise bench open toward model-local +Z.
            // Route to that clear front edge, never through the piano or the weight stack.
            return places.Where(tile=>item.Model.InverseTransformPoint(tile.ToWorldPosition()+new Vector3(.5f,0,.5f)).z>.7f);
        }

        // Each side of a multi-tile station can have a different wall or obstacle.
        internal static IEnumerable<Vector2Int> Places(PropertyObject item) {
            var lot=PropertyController.Property;
            bool clear=false;
            foreach(var tile in item.GetOccupiedTiles())
                for(int d=1;d<=4;d++) {
                    var p=tile.GetNeighbourTile((ObjectRotation)d);
                    if(!lot.CanPassBorder(tile,p)) continue;
                    clear=true;
                    yield return p;
                }
            // In older cottages the shelf is between the sofa and a small potted plant.
            // A reader can reach round the pot, but never through a wall.
            if(clear || item.preset.guid!=Shelf) yield break;
            var center=item.TilePosition;
            var pot=CottageKit.Key(Item.Pot);
            foreach(var decor in lot.propertyObjects.Values) {
                if(decor.IsChild || decor.preset.guid!=pot) continue;
                var side=decor.TilePosition;
                var delta=side-center;
                if(delta.sqrMagnitude!=1 || lot.WallExists(center,side)) continue;
                var corner=new Vector2Int(delta.y,-delta.x);
                for(int sign=-1;sign<=1;sign+=2) {
                    var end=side+corner*sign;
                    var other=center+corner*sign;
                    if(lot.CanPassBorder(side,end) && !lot.WallExists(center,other) && !lot.WallExists(other,end))
                        yield return end;
                }
            }
        }

        internal static ObjectRotation Face(PropertyObject item,Vector2Int here) {
            var lot=PropertyController.Property;
            foreach(var tile in item.GetOccupiedTiles())
                if((tile-here).sqrMagnitude==1 && lot.CanPassBorder(tile,here)) return here.GetDirectionTo(tile);
            // Diagonal reading spot. Face the bookcase along its front axis.
            return here.GetDirectionTo(new Vector2Int(here.x,item.TilePosition.y));
        }
        public static Lesson Find(Pony actor,Skill subject,Session mode) {
            if(mode==Session.Job && (!actor.skills[subject].Passed || actor.skills.Worked)) return null;
            PropertyObject FindSite(bool dedicated) => actor.GetClosestObjectWhere(
                item=>Fits(item,subject,mode) && (item.users.Count==0 || item.users.Contains(actor)) &&
                    (mode==Session.Study ? item.preset.guid==Shelf : Specialist(item,subject))==dedicated,
                item=>Places(item).ToArray());
            PropertyObject site=FindSite(true);
            if(!site) site=FindSite(false);
            return site ? new Lesson(actor,site,subject,mode) : null;
        }

        public static bool Queue(Pony actor,Skill skill,Session mode) {
            var book=actor.skills;
            if(mode==Session.Job && !book[skill].Passed) { book.Report("Pass the "+skill+" test in School first."); return false; }
            if(mode==Session.Job && book.Worked) { book.Report("One paid project per day. Come back tomorrow."); return false; }
            if(actor.queuedActions.OfType<Lesson>().Any(a=>!a.canceled && a.Mode==mode && (a.Subject==skill || mode==Session.Job))) {
                book.Report("Already in the queue.");
                return false;
            }
            var lesson=Find(actor,skill,mode);
            if(lesson==null) {
                book.Report("Need a free path to "+(mode==Session.Study?"a bookcase or table":Academy.Equipment[(int)skill])+".");
                return false;
            }
            actor.QueueAction(lesson,PonyActionTrigger.Player);
            book.Report("Queued "+lesson.name+"   /   "+lesson.target.preset.name,3);
            return true;
        }

        // An optional school day never changes free will, starts paid work or takes a test.
        public static void Consider(Pony actor,List<PonyAction> choices) {
            var book=actor.skills;
            if(!book.AutoStudy || !book.SchoolHours || book.Today>=2 || actor.IsWalking ||
                actor.queuedActions.Exists(a=>!a.IsIdle || a.trigger!=PonyActionTrigger.FreeWill) ||
                PropertyController.Property.GameTime<book.nextTry ||
                actor.needs.Energy<.3f || actor.needs.Hunger<.28f || actor.needs.Bladder<.24f) return;
            book.nextTry=PropertyController.Property.GameTime+12;
            for(int offset=0;offset<Academy.Count;offset++) {
                var subject=(Skill)(((int)book.Focus+offset)%Academy.Count);
                var course=book[subject];
                if(course.Passed || course.Ready) continue;
                var lesson=Find(actor,subject,course.lessons==0?Session.Study:Session.Practice);
                if(lesson==null) continue;
                lesson.automatic=true;
                choices.Add(lesson);
                break;
            }
        }

        public sealed class Lesson : ObjectAction {
            public Skill Subject { get; }
            public Session Mode { get; }
            public int Duration => Mode==Session.Job?30:Mode==Session.Study?14:16;
            public int Minutes => data.GetInt("worked",0);
            public bool Started => target && target.users.Contains(pony);
            public int Gained => data.GetInt("earned",0);
            public int Quote => data.GetInt("quote",pony.skills.Pay(Subject));
            internal bool automatic;
            public override int AutonomyScore => automatic?24:0;

            internal Lesson(Pony actor,PropertyObject item,Skill subject,Session mode)
                : base(Prefix+((int)subject+Academy.Count*(int)mode),actor,item,
                    mode==Session.Job?Academy.Jobs[(int)subject]:
                    mode==Session.Study?"Study "+subject:Academy.Activities[(int)subject]) {
                Subject=subject;
                Mode=mode;
                if(mode==Session.Job) data.Put("quote",actor.skills.Pay(subject));
            }
            private bool Stop(string message) {
                if(trigger!=PonyActionTrigger.FreeWill) pony.skills.Report(message);
                return true;
            }
            public override bool Tick() {
                if(canceled) return true;
                var book=pony.skills;
                var needs=pony.needs;
                if(Mode==Session.Job && (!book[Subject].Passed || book.Worked))
                    return Stop("No more paid projects available today.");
                if(trigger==PonyActionTrigger.FreeWill && !book.AutoStudy) return true;
                if(needs.Hunger<.095f || needs.Energy<.085f || needs.Bladder<.07f)
                    return Stop("Take a break for food, rest or the bathroom. XP kept.");
                if(!Started) {
                    if(target.users.Count>0) return Stop("That spot is already in use.");
                    var places=Places(target).ToList();
                    if(places.Count==0 || tickCount-Minutes>110) return Stop("Leave a clear space beside the station.");
                    if(!pony.WalkToClosest(places)) {
                        if(pony.WalkingFailed) return Stop("Cannot reach the station.");
                        return false;
                    }
                    pony.Rotation=Face(target,pony.TilePosition);
                    target.users.Add(pony);
                }

                bool study=Mode==Session.Study;
                int minutes=Minutes+1;
                data.Put("worked",minutes);
                int rate=book.Rate(study,Specialist(target,Subject));
                if(!study && Subject==Skill.Creativity && pony.life.UsesLegacyTemperament && pony.life.Nature==Temperament.Creative) rate++;
                var entry=book[Subject];
                int before=entry.xp;
                book.Learn(Subject,Mode==Session.Job?2:rate);
                data.Put("earned",Gained+entry.xp-before);
                needs.Energy-=(study?.0011f:Subject==Skill.Body?.0054f:.0025f)*(1-.05f*book.Level(Skill.Body));
                needs.Fun+=study?.0015f:Subject==Skill.Creativity?.006f:.003f;
                if(!study && Subject==Skill.Body) needs.Hygiene-=.003f;
                if(minutes<Duration) return false;
                if(Mode==Session.Job) book.PayOnce(Subject,Quote);
                else book.Finish(Subject,study,trigger==PonyActionTrigger.FreeWill);
                return true;
            }
            protected override void OnFinish() {
                if(target) target.users.Remove(pony);
                if(canceled && Minutes>0) pony.skills.Report(Subject+" stopped. Earned XP kept.");
            }
        }
    }
}

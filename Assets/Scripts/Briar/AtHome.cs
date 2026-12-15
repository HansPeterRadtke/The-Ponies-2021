using System.Collections.Generic;
using System.Linq;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace Briar {
    public sealed class AtHome : IObjectActionProvider {
        private const string Prefix="briar.home.";
        public const string Brush=Prefix+"brush", Wash=Prefix+"wash", Feed=Prefix+"feed", Watch=Prefix+"fish",
            Dress=Prefix+"style", Claim=Prefix+"bed", Nap=Prefix+"nap";
        public static int Day => 1+(int)(PropertyController.Property.GameTime/1440);
        public static int Minute => (int)(PropertyController.Property.GameTime%1440);
        public static bool Night(Pony p) => p.life.Routine && (Minute>=p.life.Bedtime*60 || Minute<p.life.Wakeup*60);
        public static int NightEnd(Pony p) => (Day-1+(Minute>=p.life.Bedtime*60?1:0))*1440+p.life.Wakeup*60;
        public static bool Due(Pony p) => Night(p) && p.life.RestedUntil<NightEnd(p) && p.needs.Hunger>.24f &&
            p.needs.Bladder>.26f && !p.HoofSlot.SlotObject;
        public static bool Morning(Pony p) => p.life.Routine && p.life.Brushed!=Day && Minute>=p.life.Wakeup*60 &&
            Minute<(p.life.Wakeup+3)*60 && p.needs.Hunger>.23f && p.needs.Bladder>.22f && p.needs.Energy>.23f;
        public static PropertyObject Bed(Pony p) {
            PropertyController.Property.propertyObjects.TryGetValue(p.life.Bed,out var bed);
            return bed && bed.Type=="singleBed"?bed:null;
        }
        public static void Choose(Pony p,PropertyObject target) {
            if(target && target.Type!="singleBed") return;
            if(target) foreach(var q in PropertyController.Property.ponies.Values)
                if(q!=p && q.life.Bed==target.id) q.life.Bed=0;
            p.life.Bed=target?target.id:0;
            p.friends.Say(target?"Preferred   /   "+target.preset.name:"Any available bed");
        }
        public static void CycleBed(Pony p) {
            var current=Bed(p);
            var next=PropertyController.Property.propertyObjects.Values.Where(o=>o && o.Type=="singleBed" &&
                (!current || o.id>current.id)).OrderBy(o=>o.id).FirstOrDefault();
            Choose(p,next);
        }
        public static bool Queue(Pony p,string id) {
            if(p.queuedActions.Any(a=>a.identifier==id && !a.canceled)) {p.friends.Say("Already in the queue.");return false;}
            bool Match(PropertyObject o) => o && o.users.Count==0 && !o.IsChild && o.GetActions(p,false).Any(a=>a.identifier==id);
            var site=(id==Nap || id=="singleBedSleep")?Bed(p):null;
            if(!Match(site)) site=p.GetClosestObjectWhere(Match,o=>Lessons.Places(o).ToArray());
            if(!site) {
                p.friends.Say(id==Brush || id==Wash?"Add a free basin in Buy > Plumbing.":id==Feed?"Find an unfed aquarium.":"Add a free bed in Buy > Seating.");
                return false;
            }
            var use=site.GetActions(p,false).First(a=>a.identifier==id);
            p.QueueAction(use,PonyActionTrigger.Player);
            p.friends.Say("Queued   /   "+use.name);
            return true;
        }

        public IEnumerable<ObjectAction> GetActions(Pony p,PropertyObject target) {
            if(!target || target.IsChild) yield break;
            switch(target.Type) {
                case "singleBed":
                    yield return new Chore(Claim,p,target,p.life.Bed==target.id?"Forget preference":"Choose as my bed");
                    break;
                case "briarBasin":
                    yield return new Chore(Brush,p,target,"Brush teeth");
                    yield return new Chore(Wash,p,target,"Wash up");
                    break;
                case "briarFish":
                    if(target.data.GetInt("fedDay",0)!=Day) yield return new Chore(Feed,p,target,"Feed fish");
                    yield return new Chore(Watch,p,target,"Watch fish");
                    break;
                case "briarWardrobe":
                    yield return new Chore(Dress,p,target,"Change outfit");
                    break;
            }
        }
        public ObjectAction LoadAction(string id,Pony p,PropertyObject target) {
            if(!target || id==null || !id.StartsWith(Prefix,System.StringComparison.Ordinal)) return null;
            // Do not inspect other objects or the clock while restoring a saved queue.
            if(id==Feed && target.Type=="briarFish") return new Chore(id,p,target,"Feed fish");
            if(id==Watch && target.Type=="briarFish") return new Chore(id,p,target,"Watch fish");
            return GetActions(p,target).FirstOrDefault(a=>a.identifier==id);
        }

        // Try the usual exit first. Alternative exits must be reachable across a free border.
        public static bool Leave(Pony p,PropertyObject site,ObjectRotation first) {
            var lot=PropertyController.Property;
            foreach(var dir in new[]{first,first.Inverse(),first.RotateClockwise(),first.RotateCounterClockwise()}) {
                var outTile=p.TilePosition.GetNeighbourTile(dir);
                if(!lot.CanPassBorder(p.TilePosition,outTile)) continue;
                p.TilePosition=outTile;
                return true;
            }
            if(site.Type=="singleBed") {
                var foot=site.TilePosition.GetNeighbourTile(site.Rotation);
                if(lot.IsBorderPassable(p.TilePosition.GetBorderBetweenTiles(foot)))
                    foreach(var dir in new[]{first,first.Inverse(),site.Rotation}) {
                        var outTile=foot.GetNeighbourTile(dir);
                        if(!lot.CanPassBorder(foot,outTile)) continue;
                        p.TilePosition=outTile;
                        return true;
                    }
            }
            p.friends.Say("Clear a space beside the "+site.preset.name+".");
            return false;
        }

        private sealed class Chore : ObjectAction {
            public Chore(string id,Pony p,PropertyObject site,string label):base(id,p,site,label) {}
            public override int AutonomyScore {
                get {
                    if(target.users.Count>0) return 0;
                    if(identifier==Brush && Morning(pony)) return 46;
                    if(identifier==Wash && pony.needs.Hygiene<.35f) return 25;
                    if(identifier==Watch && pony.needs.Fun<.38f) return 21;
                    if(identifier==Feed && pony.life.FeedFish && Minute>=420 && Minute<1140 && pony.needs.GetMood()>.44f) return 35;
                    return 0;
                }
            }
            public override bool Tick() {
                if(canceled) return true;
                if(identifier==Claim) {Choose(pony,pony.life.Bed==target.id?null:target);return true;}
                bool fed=target.data.GetInt("fedDay",0)==Day;
                if(identifier==Feed && fed) return true;
                if(trigger==PonyActionTrigger.FreeWill && (identifier==Feed && !pony.life.FeedFish || identifier==Brush && !Morning(pony)))
                    return true;
                if(!target.users.Contains(pony)) {
                    if(target.users.Count>0 || tickCount>95) return true;
                    var places=Lessons.Places(target).ToList();
                    if(places.Count==0) {pony.friends.Say("Clear a tile beside the "+target.preset.name+".");return true;}
                    if(!pony.WalkToClosest(places)) return pony.WalkingFailed;
                    pony.Rotation=Lessons.Face(target,pony.TilePosition);
                    target.users.Add(pony);
                }
                int t=data.GetInt("habit.time",0)+1;
                data.Put("habit.time",t);
                switch(identifier) {
                    case Brush:
                        if(t<6) return false;
                        pony.needs.Hygiene+=.17f;
                        if(pony.life.Brushed!=Day) pony.needs.Comfort+=.1f;
                        pony.life.Brushed=Day;
                        pony.friends.Say("Fresh breath");
                        break;
                    case Wash:
                        pony.needs.Hygiene+=.027f;
                        return t>=12 || pony.needs.Hygiene>=1;
                    case Feed:
                        if(t<5) return false;
                        target.data.Put("fedDay",Day);
                        pony.needs.Fun+=.14f;
                        pony.life.Finish(HomeLife.Grow);
                        pony.friends.Say("Fish fed for today");
                        break;
                    case Watch:
                        pony.needs.Fun+=target.preset.guid==CottageKit.Key(CottageKit.Item.ClassicAquarium) ? ClassicActivities.FunPerMinute(target)*(fed?1f:.65f) : fed?.019f:.012f;
                        pony.needs.Comfort+=.009f;
                        return t>=16;
                    case Dress:
                        if(t<3) return false;
                        if(pony.IsSelected) PropertyController.Property.GetComponent<HearthHud>()?.OpenWardrobe();
                        break;
                }
                return true;
            }
            protected override void OnFinish() {if(target) target.users.Remove(pony);}
        }
    }
}

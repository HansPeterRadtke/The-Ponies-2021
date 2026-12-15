using System;
using System.Collections.Generic;
using System.Linq;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace Briar {
    // New catalog actions use stable identifiers and the existing action/save queue.
    // Recreational objects never award unrelated skill points.
    public sealed class ClassicActivities : IObjectActionProvider {
        public const string Watch="classic.tv.watch", TelevisionOff="classic.tv.off", Channel="classic.tv.channel.",
            Computer="classic.computer.play", Coffee="classic.coffee.drink", Espresso="classic.espresso.drink",
            Basketball="classic.basketball.play", Pinball="classic.pinball.play", Wash="classic.sink.wash",
            Nap="classic.couch.nap";
        public static readonly string[] Channels={"Action","Horror","Romance","Cartoon"};
        public IEnumerable<ObjectAction> GetActions(Pony p,PropertyObject target) {
            if(!target || target.ParentSlot is HoofSlot) yield break;
            switch(target.Type) {
                case "television":
                    yield return new Use(Watch,p,target,target.users.Count>0?"Join":"Watch TV");
                    if(target.data.GetBool("classic.tv.on",false)) {
                        yield return new Use(TelevisionOff,p,target,"Turn off");
                        for(int i=0;i<Channels.Length;i++)yield return new Use(Channel+i,p,target,"Switch to "+Channels[i]);
                    }
                    break;
                case "computer":yield return new Use(Computer,p,target,"Play");break;
                case "coffee":yield return new Use(Coffee,p,target,"Drink coffee");break;
                case "espresso":yield return new Use(Espresso,p,target,"Drink espresso");break;
                case "basketball":yield return new Use(Basketball,p,target,"Play basketball");break;
                case "pinball":yield return new Use(Pinball,p,target,"Play pinball");break;
                case "sink":yield return new Use(Wash,p,target,"Wash hands");break;
                case "couch":if(target.preset.needStats.energy>0)yield return new Use(Nap,p,target,"Nap");break;
            }
        }
        public ObjectAction LoadAction(string id,Pony p,PropertyObject target) {
            if(!target || id==null) return null;
            if(id.StartsWith(Channel,StringComparison.Ordinal) && target.Type=="television" &&
                int.TryParse(id.Substring(Channel.Length),out int n) && n>=0 && n<Channels.Length)
                return new Use(id,p,target,"Switch to "+Channels[n]);
            if(id==TelevisionOff && target.Type=="television")return new Use(id,p,target,"Turn off");
            return GetActions(p,target).FirstOrDefault(a=>a.identifier==id);
        }
        internal static float FunPerMinute(PropertyObject site) => Mathf.Max(0,site.preset.needStats.fun)*.1f/60f;
        private static IEnumerable<Vector2Int> Approach(PropertyObject site) {
            // A countertop object is addressed through the surface underneath it.
            var support=site.IsChild?site.GetComponentsInParent<PropertyObject>().FirstOrDefault(o=>o!=site):null;
            return Lessons.Places(support? support:site).Distinct();
        }
        private static bool ClearView(PropertyObject seat,PropertyObject site) {
            var support=site.ParentSlot is SurfaceSlot slot && slot.SlotOwner?slot.SlotOwner:site;
            var here=seat.TilePosition;var end=support.TilePosition;var lot=PropertyController.Property;
            for(int step=0;step<16 && here!=end;step++) {
                var delta=end-here;
                var next=here+(Mathf.Abs(delta.x)>=Mathf.Abs(delta.y)?new Vector2Int(System.Math.Sign(delta.x),0):new Vector2Int(0,System.Math.Sign(delta.y)));
                if(lot.WallExists(here,next))return false;
                here=next;
            }
            return here==end;
        }
        private static PropertyObject Chair(Pony p,PropertyObject site,bool near) {
            var lot=PropertyController.Property;
            return lot.propertyObjects.Values.Where(o=>o && o.Type=="chair" && !o.IsChild &&
                (o.users.Count==0 || o.users.Contains(p)) &&
                (near?(o.TilePosition-site.TilePosition).sqrMagnitude<=16:(o.TilePosition-site.TilePosition).sqrMagnitude==1))
                .OrderBy(o=>(o.TilePosition-p.TilePosition).sqrMagnitude)
                .FirstOrDefault(o=>ClearView(o,site) && Lessons.Places(o).Any());
        }
        public sealed class Use : ObjectAction {
            public Use(string id,Pony p,PropertyObject site,string label):base(id,p,site,label) {}
            public int Minutes=>data.GetInt("classic.minutes",0);
            public bool Seated=>data.GetInt("classic.seat",0)>0;
            // A deliberate Watch/Join order remains active until its own stop conditions.
            public override bool IsIdle=>trigger==PonyActionTrigger.FreeWill && identifier==Watch && Minutes>0 && pony.needs.Fun>.5f;
            public override int AutonomyScore {
                get {
                    if(!target || target.users.Count>0 && identifier!=Watch)return 0;
                    if(identifier==Watch || identifier==Computer || identifier==Pinball || identifier==Basketball)
                        return Mathf.Clamp(70-Mathf.RoundToInt(pony.needs.Fun*110),0,45);
                    if(identifier==Wash)return pony.needs.Hygiene<.24f?20:0;
                    if(identifier==Coffee || identifier==Espresso)return pony.needs.Energy<.30f && pony.needs.Energy>.12f && pony.needs.Bladder>.4f?12:0;
                    return 0;
                }
            }
            private PropertyObject SavedSeat {
                get {
                    PropertyController.Property.propertyObjects.TryGetValue(data.GetInt("classic.seat",0),out var seat);
                    return seat;
                }
            }
            private bool Enter() {
                if(target.users.Contains(pony))return true;
                if(target.users.Count>0 && identifier!=Watch && identifier!=TelevisionOff && !identifier.StartsWith(Channel,StringComparison.Ordinal))return false;
                var seat=SavedSeat;
                if(identifier==Computer || identifier==Watch) {
                    if(!seat)seat=Chair(pony,target,identifier==Watch);
                    if(identifier==Computer && !seat){pony.friends.Say("Place a free chair beside the computer table.");canceled=true;return false;}
                } else if(identifier==Nap)seat=target;
                if(seat) {
                    if(seat.users.Count>0 && !seat.users.Contains(pony)){canceled=true;return false;}
                    var positions=Lessons.Places(seat).Distinct().ToList();
                    if(positions.Count==0){canceled=true;return false;}
                    if(!pony.WalkToClosest(positions)){if(pony.WalkingFailed)canceled=true;return false;}
                    seat.users.Add(pony);data.Put("classic.seat",seat.id);
                    pony.TilePosition=seat.TilePosition;
                    pony.Rotation=identifier==Nap?seat.Rotation:Lessons.Face(target,seat.TilePosition);
                } else {
                    var places=Approach(target).ToList();
                    if(places.Count==0){pony.friends.Say("Clear a tile beside the "+target.preset.name+".");canceled=true;return false;}
                    if(!pony.WalkToClosest(places)){if(pony.WalkingFailed)canceled=true;return false;}
                    pony.Rotation=Lessons.Face(target,pony.TilePosition);
                }
                target.users.Add(pony);
                return true;
            }
            public override bool Tick() {
                if(canceled || !target)return FinishSeated();
                if(target.users.Contains(pony) && (identifier==Computer || identifier==Nap || identifier==Watch && Seated)) {
                    var required=SavedSeat;
                    if(!required || !required.users.Contains(pony) || !required.GetOccupiedTiles().Contains(pony.TilePosition))
                        return FinishSeated();
                }
                if(!target.users.Contains(pony)) {
                    if(tickCount>120)return true;
                    if(!Enter())return canceled;
                }
                data.Put("classic.minutes",Minutes+1);
                if(identifier.StartsWith(Channel,StringComparison.Ordinal)) {
                    if(int.TryParse(identifier.Substring(Channel.Length),out int n))target.data.Put("classic.tv.channel",Mathf.Clamp(n,0,Channels.Length-1));
                    return true;
                }
                switch(identifier) {
                    case TelevisionOff:target.data.Put("classic.tv.on",false);return true;
                    case Watch:
                        if(Minutes==1)target.data.Put("classic.tv.on",true);
                        if(!target.data.GetBool("classic.tv.on",false))return FinishSeated();
                        pony.needs.Fun+=FunPerMinute(target);
                        if(target.users.Count>1)pony.needs.Social+=.0015f;
                        if(SavedSeat)pony.needs.Comfort+=SavedSeat.preset.needStats.comfort*.1f/60;
                        return pony.needs.Fun>=.98f || ShouldStop() ? FinishSeated():false;
                    case Computer:
                        pony.needs.Fun+=FunPerMinute(target);
                        if(SavedSeat)pony.needs.Comfort+=SavedSeat.preset.needStats.comfort*.1f/60;
                        return pony.needs.Fun>=.98f || ShouldStop() ? FinishSeated():false;
                    case Coffee:case Espresso:
                        if(Minutes<8)return false;
                        pony.needs.Energy+=target.preset.needStats.energy*.1f;
                        pony.needs.Bladder+=target.preset.needStats.bladder*.1f;
                        pony.needs.Fun+=target.preset.needStats.fun*.1f;
                        return true;
                    case Wash:
                        pony.needs.Hygiene+=target.preset.needStats.hygiene*.1f/60f;
                        return Minutes>=12 || pony.needs.Hygiene>=.98f;
                    case Basketball:case Pinball:
                        pony.needs.Fun+=FunPerMinute(target);
                        if(identifier==Basketball){pony.needs.Energy-=.0015f;pony.needs.Hygiene-=.001f;}
                        return pony.needs.Fun>=.98f || ShouldStop();
                    case Nap:
                        pony.needs.Energy+=target.preset.needStats.energy*.1f/60f;
                        pony.needs.Comfort+=target.preset.needStats.comfort*.1f/60f;
                        return pony.needs.Energy>=.95f || ShouldStop(true) ? FinishSeated():false;
                }
                return true;
            }
            private bool ShouldStop(bool sleeping=false) => pony.GetActionAfter(this)!=null ||
                pony.needs.Hunger<.12f || pony.needs.Bladder<.12f || (!sleeping && pony.needs.Energy<.12f);
            private bool FinishSeated() {
                var seat=SavedSeat;
                if(!seat || !seat.users.Contains(pony))return true;
                if(!AtHome.Leave(pony,seat,seat.Rotation))return false;
                seat.users.Remove(pony);data.Put("classic.seat",0);
                return true;
            }
            protected override void OnForceCancel() { FinishSeated();OnFinish(); }
            protected override void OnTargetLost() { FinishSeated();OnFinish(); }
            protected override void OnFinish() {
                var seat=SavedSeat;
                if(seat)seat.users.Remove(pony);
                if(target)target.users.Remove(pony);
                pony.ClearWalkTarget();
            }
        }
    }
}

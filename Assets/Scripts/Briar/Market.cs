using System;
using System.Collections.Generic;
using System.Linq;
using Controllers.Singletons;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace Briar {
    [Serializable]
    public sealed class StallRecord {
        public int affinity, shifts, rank, servedDay, ingredients, portions;
        internal StallRecord Copy() => new StallRecord {
            affinity=Mathf.Clamp(affinity,0,100), shifts=Math.Max(0,shifts), rank=Mathf.Clamp(rank,0,2),
            servedDay=Math.Max(0,servedDay), ingredients=Mathf.Clamp(ingredients,0,12), portions=Mathf.Clamp(portions,0,24)
        };
    }

    // One basket per resident. No references to scene objects are saved here.
    [Serializable]
    public sealed class MarketRecord {
        public int shiftDay, autoStall, pay;
        public StallRecord[] stalls={new StallRecord(),new StallRecord(),new StallRecord()};
        public StallRecord this[int n] => stalls[n];
        public bool Worked => shiftDay==Market.Day;
        public MarketRecord Copy() {
            var next=new MarketRecord { shiftDay=shiftDay, autoStall=Mathf.Clamp(autoStall,0,3), pay=Math.Max(0,pay) };
            for(int n=0;n<3;n++) if(stalls!=null && stalls.Length>n && stalls[n]!=null)
                next.stalls[n]=stalls[n].Copy();
            return next;
        }
    }

    public enum Errand { Chat, Shop, Shift, Deliver, Learn }

    public sealed class Market : ITileActionProvider {
        public static readonly string[] Shops={"Bakery","Flowers","Clocks"};
        public static readonly string[] Hosts={"Pip","Marigold","Chime"};
        public static readonly string[] Jobs={"Baker","Florist","Clockmaker"};
        public static readonly string[] Grades={"Apprentice","Partner","Master"};
        public static readonly string[] Talks={"Ask about sourdough","Talk about wildflowers","Ask how clocks tick"};
        public static readonly string[] Tips={
            "See those bubbles? That's how I know my starter is ready.",
            "Pick blossoms early in the morning, before the sun gets warm.",
            "Each tick lets the next tooth of a gear slip through."
        };
        public static readonly string[] Crafts={"Bake bread","Arrange flowers","Set a clock"};
        public static readonly Skill[] Subjects={Skill.Cooking,Skill.Creativity,Skill.Mechanical};
        private static readonly int[] Centres={20,16,24};
        private static readonly int[] Prices={18,30,24},Orders={78,118,92};
        private static readonly int[] Duration={8,5,50,6,20};
        private const string Prefix="briar.fair.";
        public static int Day => (int)(PropertyController.Property.GameTime/1440)+1;
        private static int Minute => (int)(PropertyController.Property.GameTime%1440);
        public static bool Hiring => Minute>=420 && Minute<1200;
        public static bool Present(Property lot) => lot && (lot.id==0 || TownHomes.IsNewAddress(lot.id)) && lot.TerrainWidth>=27 && lot.TerrainHeight>=3;
        public static int Centre(int stall) => Centres[stall];
        private static int Site(Vector2Int p) {
            if(p.y==0) for(int i=0;i<3;i++) if(Math.Abs(p.x-Centres[i])<=1) return i;
            return -1;
        }
        public static int Cost(Pony p,int n) => Prices[n]*(p.life.Market[n].affinity>=25?3:4)/4;
        public static int Payout(Pony p,int n) => Orders[n]+3*p.skills.Level(Skill.Cooking)+(p.life.Market[n].affinity>=55?20:0);
        public static int Wage(Pony p,int n) => 105+70*p.life.Market[n].rank+5*p.skills.Level(Subjects[n])+(p.skills[Subjects[n]].Passed?30:0);
        private static bool Fit(Pony p) => p.needs.Energy>.21f && p.needs.Bladder>.19f && p.needs.Hunger>.2f;
        public static string Block(Pony p,int n,Errand kind) {
            var file=p.life.Market;
            var shop=file[n];
            switch(kind) {
                case Errand.Shift:
                    if(file.Worked) return "Shift complete today";
                    if(!Hiring) return "Start a shift from 07:00 to 20:00";
                    if(!Fit(p)) return "Rest, eat or visit the bathroom first";
                    break;
                case Errand.Shop:
                    if(shop.ingredients>=12) return "Basket full";
                    if(MoneyController.Instance.Funds<Cost(p,n)) return "Need $"+Cost(p,n);
                    break;
                case Errand.Deliver:
                    if(shop.servedDay==Day) return "Lunch delivered today";
                    if(shop.portions<1) return "Cook "+Kitchen.Dishes[n]+" first";
                    break;
                case Errand.Learn:
                    if(!Fit(p)) return "Take care of urgent needs first";
                    if(p.skills.Level(Subjects[n])>=10) return "Skill mastered";
                    break;
            }
            return null;
        }
        public static string Name(int n,Errand kind) {
            switch(kind) {
                case Errand.Shift: return Jobs[n]+" shift";
                case Errand.Deliver: return "Deliver "+Kitchen.Dishes[n];
                case Errand.Learn: return Crafts[n];
                case Errand.Shop: return "Buy "+Kitchen.Foods[n];
                default: return "Chat with "+Hosts[n];
            }
        }
        internal static Visit Make(Pony pony,int n,Errand kind) =>
            new Visit(pony,PropertyController.Property.GetTerrainTile(Centre(n),0),n,kind);
        public static bool Queue(Pony p,int n,Errand kind) {
            if(!p || n<0 || n>=3 || (uint)kind>=Duration.Length || !Present(PropertyController.Property)) return false;
            string reason=Block(p,n,kind);
            if(reason==null && p.queuedActions.OfType<Visit>().Any(a=>!a.canceled && a.Kind==kind &&
                (kind==Errand.Shift || a.Stall==n))) reason="Already in the queue";
            if(reason!=null) {p.friends.Say(reason);return false;}
            p.QueueAction(Make(p,n,kind),PonyActionTrigger.Player);
            bool paused=Assets.Scripts.Controllers.TimeController.Instance.IsPaused();
            p.friends.Say((paused?"Paused   /   P to resume   /   ":"Queued   /   ")+Name(n,kind));
            return true;
        }
        public IEnumerable<TileAction> GetActions(Pony p,TerrainTile tile) {
            if(!tile || !Present(PropertyController.Property)) yield break;
            int n=Site(tile.TilePosition);
            if(n<0) yield break;
            foreach(Errand kind in Enum.GetValues(typeof(Errand)))
                if(Block(p,n,kind)==null) yield return new Visit(p,tile,n,kind);
        }
        public TileAction LoadAction(string id,Pony p,TerrainTile tile) {
            if(!tile || id==null || !id.StartsWith(Prefix,StringComparison.Ordinal) ||
                !int.TryParse(id.Substring(Prefix.Length),out int value) || value<0 || value>=15 ||
                Site(tile.TilePosition)!=value/5) return null;
            return new Visit(p,tile,value/5,(Errand)(value%5));
        }
        public static void Consider(Pony p,List<PonyAction> choices) {
            int n=p.life.Market.autoStall-1;
            if(n<0 || !Present(PropertyController.Property) || Minute<540 || Minute>=1080 ||
                PropertyController.Property.GameTime<p.life.tryAfter || Block(p,n,Errand.Shift)!=null ||
                p.needs.GetMood()<.55f || p.needs.Hunger<.45f || p.needs.Energy<.46f || p.needs.Bladder<.42f ||
                p.IsWalking || p.queuedActions.Any(a=>!a.IsIdle || a.trigger!=PonyActionTrigger.FreeWill) || p.HoofSlot.SlotObject) return;
            choices.Add(Make(p,n,Errand.Shift));
        }
        public static bool WalkHome(Pony p) {
            var lot=PropertyController.Property;
            for(int radius=0;radius<=3;radius++)
                for(int x=7-radius;x<=7+radius;x++)
                    for(int z=7-radius;z<=7+radius;z++) {
                        var tile=new Vector2Int(x,z);
                        if(!lot.IsTilePassable(tile) || !lot.GetFloorTile(x,z) ||
                            lot.ponies.Values.Any(other=>other!=p && other.TilePosition==tile)) continue;
                        var go=lot.GetTerrainTile(tile).GetActions(p,false).FirstOrDefault(a=>a.identifier=="goHere");
                        if(go==null) continue;
                        p.QueueAction(go,PonyActionTrigger.Player);
                        p.friends.Say("Heading back to the cottage.");
                        return true;
                    }
            p.friends.Say("Choose a clear tile at home.");
            return false;
        }
        public static string Next(Pony p,int n) {
            var s=p.life.Market[n];
            if(s.rank==2) return "Top rank   /   "+s.shifts+" shifts";
            return "Next   /   "+s.shifts+" of "+(s.rank==0?2:5)+" shifts, "+Subjects[n]+" "+(s.rank==0?2:5)+", bond "+(s.rank==0?15:45);
        }
        public sealed class Visit : TileAction {
            public readonly int Stall;
            public readonly Errand Kind;
            public int Minutes => data.GetInt("market.time",0);
            public int Length => Duration[(int)Kind];
            public override int AutonomyScore => Kind==Errand.Shift?47:0;
            internal Visit(Pony actor,TerrainTile tile,int stall,Errand kind) :
                base(Prefix+(5*stall+(int)kind),actor,tile,Name(stall,kind)) {
                Stall=stall;
                Kind=kind;
            }
            private bool Stop(string message) {
                if(trigger==PonyActionTrigger.FreeWill) pony.life.tryAfter=PropertyController.Property.GameTime+45;
                else pony.friends.Say(message);
                return true;
            }
            public override bool Tick() {
                if(canceled || !Present(PropertyController.Property)) return true;
                var file=pony.life.Market;
                if(trigger==PonyActionTrigger.FreeWill && (Kind!=Errand.Shift || file.autoStall!=Stall+1)) return true;
                bool starting=Minutes==0;
                if(Kind!=Errand.Shift || starting) {
                    var reason=Block(pony,Stall,Kind);
                    if(reason!=null) return Stop(reason);
                } else if(file.Worked || pony.needs.Energy<.065f || pony.needs.Hunger<.075f || pony.needs.Bladder<.06f)
                    return Stop("Shift ended early. Take care of urgent needs.");
                var lot=PropertyController.Property;
                if(tickCount>Length+105) return Stop("Leave room beside the stall.");
                int x=Centre(Stall);
                // Each visitor stands on a real, reachable tile. Never move a resident or the player's furniture to fit.
                var places=new List<Vector2Int>(3);
                for(int d=-1;d<=1;d++) {
                    var tile=new Vector2Int(x+d,0);
                    if(lot.IsTilePassable(tile) && lot.IsBorderPassable(tile.GetBorderBetweenTiles(tile+Vector2Int.down))
                        && !lot.ponies.Values.Any(q=>q && q!=pony && q.TilePosition==tile))
                        places.Add(tile);
                }
                if(places.Count==0) return Stop("Clear the path in front of "+Shops[Stall]+".");
                if(!pony.WalkToClosest(places)) return pony.WalkingFailed && Stop("No path to "+Shops[Stall]+".");
                if(pony.IsWalking) return false;
                pony.Rotation=ObjectRotation.SouthEast;
                int minutes=Minutes+1;
                data.Put("market.time",minutes);
                if(minutes==1 && pony.TryGetComponent<OrchardVoice>(out var voice)) voice.Counter(false);
                if(minutes==3) {
                    lot.GetComponent<MarketStreet>()?.Answer(Stall);
                    if(Kind==Errand.Chat && pony.IsSelected) lot.GetComponent<HearthHud>()?.Reply(Stall,Tips[Stall]);
                }
                if(minutes<Length) return false;
                Settle();
                return true;
            }
            protected override void OnFinish() {
                pony.ClearWalkTarget();
                if(canceled && trigger==PonyActionTrigger.FreeWill) pony.life.tryAfter=PropertyController.Property.GameTime+45;
            }
            // Only a completed visit changes inventory or money. The action and the ledger share one save snapshot.
            private void Settle() {
                int n=Stall;
                var file=pony.life.Market;
                var s=file[n];
                var skill=Subjects[n];
                int gain=2,coins=0;
                string result;
                switch(Kind) {
                    case Errand.Shop:
                        coins=-Cost(pony,n);
                        s.ingredients++;
                        result=Kitchen.Foods[n]+" in basket";
                        break;
                    case Errand.Deliver:
                        coins=Payout(pony,n);
                        s.portions--;
                        s.servedDay=Day;
                        gain=9;
                        result="Lunch for "+Hosts[n];
                        break;
                    case Errand.Shift:
                        coins=Wage(pony,n);
                        s.shifts++;
                        file.shiftDay=Day;
                        file.pay+=coins;
                        pony.skills.Learn(skill,40);
                        pony.needs.Energy-=.075f;
                        gain=8;
                        result=Jobs[n]+" shift";
                        int needed=s.rank==0?2:5;
                        if(s.rank<2 && s.shifts>=needed && pony.skills.Level(skill)>=needed &&
                            s.affinity+gain>=(s.rank==0?15:45)) {
                            s.rank++;
                            result="Promoted to "+Grades[s.rank];
                        }
                        break;
                    case Errand.Learn:
                        pony.skills.Learn(skill,56);
                        pony.skills[skill].practice++;
                        pony.life.Finish(HomeLife.Learn);
                        pony.needs.Fun+=.14f;
                        gain=5;
                        result=skill+" practice   /   +56 XP";
                        break;
                    default:
                        pony.skills.Learn(Skill.Charisma,12);
                        pony.life.Finish(HomeLife.Kind);
                        pony.needs.Social+=.285f;
                        pony.needs.Fun+=.075f;
                        gain=10+pony.skills.Level(Skill.Charisma)/2+(pony.life.Nature==Temperament.Outgoing?4:0);
                        result=Hosts[n]+"   /   Friendship +"+gain;
                        break;
                }
                s.affinity=Math.Min(100,s.affinity+gain);
                if(coins!=0) {
                    MoneyController.Instance.ChangeFunds(coins);
                    SoundController.Instance.PlaySound(coins>0?SoundType.Sell:SoundType.Buy);
                    result+="   /   "+(coins>0?"+$":"-$")+Math.Abs(coins);
                }
                pony.friends.Say(result);
            }
        }
    }
}

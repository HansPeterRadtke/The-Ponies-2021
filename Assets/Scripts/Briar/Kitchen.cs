using System;
using System.Collections.Generic;
using System.Linq;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;

namespace Briar {
    public sealed class Kitchen : IObjectActionProvider, ITileActionProvider {
        public static readonly string[] Foods={"berries","squash","tomatoes"};
        public static readonly string[] Dishes={"berry tart","squash soup","tomato pie"};
        private const string CookId="briar.cook.", EatId="briar.picnic.";
        internal const string ShareId="briar.share.";
        public static int FirstMeal(Pony p) => Array.FindIndex(p.life.Market.stalls,s=>s.portions>0);

        public IEnumerable<ObjectAction> GetActions(Pony p,PropertyObject target) {
            if(!target || target.Type!="stove") yield break;
            for(int i=0;i<3;i++) if(p.life.Market[i].ingredients>0) yield return new Cook(p,target,i);
        }
        public ObjectAction LoadAction(string id,Pony p,PropertyObject target) {
            int n=Index(id,CookId);
            return n<0 || !target || target.Type!="stove" ? null : new Cook(p,target,n);
        }
        private static int Index(string id,string prefix) {
            if(id==null || id.Length!=prefix.Length+1 || !id.StartsWith(prefix,StringComparison.Ordinal)) return -1;
            int n=id[prefix.Length]-'0';
            return n<0 || n>=3 ? -1 : n;
        }
        public IEnumerable<TileAction> GetActions(Pony p,TerrainTile tile) {
            if(!tile || tile.TilePosition!=p.TilePosition) yield break;
            for(int n=0;n<3;n++) if(p.life.Market[n].portions>0) yield return new Eat(p,tile,n);
        }
        public TileAction LoadAction(string id,Pony p,TerrainTile tile) {
            int n=Index(id,EatId);
            return n<0 || !tile ? null : new Eat(p,tile,n);
        }
        public static bool Pack(Pony p,int n) {
            if(p.life.Market[n].ingredients>=12) {p.friends.Say("Basket full. Cook a batch first.");return false;}
            var box=p.GetClosestObjectWhere(o=>o && o.users.Count==0 && o.preset.guid==CottageKit.Key(CottageKit.Item.Planter) &&
                KitchenGarden.Variety(o)==n+1 && KitchenGarden.Stage(o)==4,o=>Lessons.Places(o).ToArray());
            if(!box) { p.friends.Say("No ripe "+Foods[n]+". Sow some in a kitchen box.");return false; }
            var pick=box.GetActions(p,false).FirstOrDefault(a=>a.identifier=="briar.garden.pack");
            return pick!=null && Request(p,pick);
        }
        private static bool Request(Pony p,PonyAction action) {
            if(p.queuedActions.Any(a=>a.identifier==action.identifier && !a.canceled)) {
                p.friends.Say("Already in the queue.");return false;
            }
            p.QueueAction(action,PonyActionTrigger.Player);
            p.friends.Say("Queued   /   "+action.name);
            return true;
        }
        public static bool Prepare(Pony p,int n) {
            if(p.life.Market[n].ingredients<=0 || p.life.Market[n].portions>22) return false;
            var stove=p.GetClosestObjectWhere(o=>o && o.Type=="stove" && o.users.Count==0,o=>Lessons.Places(o).ToArray());
            if(!stove) {p.friends.Say("Find a free range in Buy > Appliances.");return false;}
            return Request(p,new Cook(p,stove,n));
        }
        public static bool Serve(Pony p,int n) {
            if(n<0 || p.life.Market[n].portions==0) return false;
            return Request(p,new Eat(p,PropertyController.Property.GetTerrainTile(p.TilePosition),n));
        }
        public static bool Invite(Pony p,int n) {
            var friend=PropertyController.Property.ponies.Values.FirstOrDefault(q=>q && q!=p);
            if(!friend || p.life.Market[n].portions<2) return false;
            return Request(p,new Conversation(ShareId+n,p,friend));
        }
        internal static void Enjoy(Pony p,int n,int level) {
            p.needs.Hunger+=(n==1?.66f:.53f)+.022f*level;
            if(n==0) p.needs.Fun+=.23f;
            if(n==1) p.needs.Comfort+=.32f;
            if(n==2) p.needs.Energy+=.18f;
        }
        public sealed class Cook : ObjectAction {
            public readonly int Recipe;
            public int Minutes => data.GetInt("cook.time",0);
            public int Duration => data.GetInt("cook.length",20-pony.skills.Level(Skill.Cooking));
            internal Cook(Pony p,PropertyObject target,int n):base(CookId+n,p,target,"Cook "+Dishes[n]) {Recipe=n;}
            public override bool Tick() {
                if(canceled) return true;
                var basket=pony.life.Market[Recipe];
                if(basket.ingredients<1 || basket.portions>22) {pony.friends.Say("Check your basket.");return true;}
                if(!target.users.Contains(pony)) {
                    if(target.users.Count>0) {pony.friends.Say("The range is in use.");return true;}
                    var here=Lessons.Places(target).ToList();
                    if(here.Count==0 || tickCount>105) return true;
                    if(!pony.WalkToClosest(here)) return pony.WalkingFailed;
                    pony.Rotation=Lessons.Face(target,pony.TilePosition);
                    target.users.Add(pony);
                }
                if(Minutes==0) data.Put("cook.length",Duration);
                data.Put("cook.time",Minutes+1);
                if(Minutes<Duration) return false;
                basket.ingredients--;
                basket.portions+=2;
                pony.skills.Learn(Skill.Cooking,24);
                pony.needs.Fun+=.07f;
                pony.friends.Say("Two servings of "+Dishes[Recipe]+" in your basket");
                return true;
            }
            protected override void OnFinish() {
                if(target) target.users.Remove(pony);
                pony.ClearWalkTarget();
            }
        }
        internal sealed class Eat : TileAction {
            internal readonly int Recipe;
            internal Eat(Pony p,TerrainTile tile,int n):base(EatId+n,p,tile,"Eat "+Dishes[n]) {Recipe=n;}
            public override bool Tick() {
                var basket=pony.life.Market[Recipe];
                if(canceled || basket.portions==0) return true;
                if(tickCount<7) return false;
                basket.portions--;
                Enjoy(pony,Recipe,pony.skills.Level(Skill.Cooking));
                pony.friends.Say("Enjoyed "+Dishes[Recipe]+"   /   "+basket.portions+" left");
                return true;
            }
        }
    }
}

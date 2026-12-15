using System.Collections.Generic;
using Controllers.Singletons;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace Briar {
    public sealed class OrchardWork : IObjectActionProvider {
        private static readonly System.Guid Tree=CottageKit.Key(CottageKit.Item.BerryTree);
        private static readonly System.Guid Library=CottageKit.Key(CottageKit.Item.Books);
        private const string Harvest="briar.harvest", Eat="briar.apple", Book="briar.read", Check="briar.check";
        private const string Picked="briar.lastHarvest";
        private static int Day => (int)((PropertyController.Property.GameTime+1080)/1440);
        public static bool Ripe(PropertyObject tree) => tree.data.GetInt(Picked,-1)<Day;
        public static int Level(Pony pony) => Mathf.Clamp(1+pony.basketsSold/3,1,5);
        public static int Price(Pony pony) => 22+8*Level(pony)+(pony.life.UsesLegacyTemperament && pony.life.Nature==Temperament.Gardener?12:0);

        public IEnumerable<ObjectAction> GetActions(Pony pony,PropertyObject target) {
            if(!target.preset.BuiltIn) yield break;
            if(target.preset.guid==Tree) {
                if(Ripe(target)) {
                    yield return new Work(Harvest,pony,target);
                    yield return new Work(Eat,pony,target);
                } else yield return new Work(Check,pony,target);
            }
            if(target.Type=="bookcase" || target.preset.guid==Library) yield return new Work(Book,pony,target);
        }

        public ObjectAction LoadAction(string id,Pony pony,PropertyObject target) {
            if(id==Book || id==Harvest || id==Eat || id==Check) return new Work(id,pony,target);
            return null;
        }

        private sealed class Work : ObjectAction {
            internal Work(string id,Pony actor,PropertyObject obj) : base(id,actor,obj,
                id==Harvest?"Sell crop  $"+Price(actor):id==Book?"Read":id==Eat?"Eat an apple":"Check tree") {}

            public override int AutonomyScore {
                get {
                    if(target.users.Count>0) return 0;
                    if(identifier==Book && pony.needs.Fun<.31f) return Mathf.RoundToInt(79-pony.needs.Fun*122);
                    if(identifier==Eat && pony.needs.Hunger<.24f) return Mathf.RoundToInt(94-pony.needs.Hunger*120);
                    return 0;
                }
            }

            public override bool Tick() {
                if(canceled) return true;
                if(identifier==Check || (identifier!=Book && !Ripe(target))) {
                    pony.friends.Say(Ripe(target)?"The apples are ripe.":"The next crop ripens at 6 AM.");
                    return true;
                }
                if(!target.users.Contains(pony)) {
                    if(target.users.Count>0) { pony.friends.Say("Someone is already here."); return true; }
                    var tiles=new List<Vector2Int>(Lessons.Places(target));
                    if(tiles.Count==0 || tickCount>75) { pony.friends.Say("There is no clear approach."); return true; }
                    if(!pony.WalkToClosest(tiles)) {
                        if(pony.WalkingFailed) pony.friends.Say("There is no clear path.");
                        return pony.WalkingFailed;
                    }
                    target.users.Add(pony);
                }
                pony.Rotation=Lessons.Face(target,pony.TilePosition);
                int progress=data.GetInt("minutes",0)+1;
                data.Put("minutes",progress);
                if(identifier==Book) {
                    if(pony.life.UsesLegacyTemperament && pony.life.Nature==Temperament.Easygoing) pony.needs.Comfort+=.009f;
                    pony.needs.Fun+=target.preset.needStats.fun>0 ? ClassicActivities.FunPerMinute(target) : .015f;
                    return progress>=26 || pony.needs.Fun>=.99f;
                }
                if(progress<(identifier==Eat?4:12-pony.skills.Level(Skill.Mechanical)/2)) return false;
                target.data.Put(Picked,Day);
                pony.life.Harvest();
                if(identifier==Eat) {
                    pony.needs.Hunger+=.24f;
                    pony.needs.Fun+=.042f;
                    pony.friends.Say("A crisp apple from the garden.");
                } else {
                    int pay=Price(pony);
                    MoneyController.Instance.ChangeFunds(pay);
                    pony.basketsSold++;
                    pony.needs.Energy-=.025f;
                    pony.needs.Fun+=.073f;
                    pony.friends.Say("Sold a basket for $"+pay+"     /     Grower level "+Level(pony));
                    SoundController.Instance.PlaySound(SoundType.Sell);
                }
                return true;
            }

            protected override void OnFinish() {
                if(target) target.users.Remove(pony);
            }
        }
    }
}

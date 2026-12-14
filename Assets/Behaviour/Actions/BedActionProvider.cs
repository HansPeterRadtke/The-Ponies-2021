using System.Collections.Generic;
using Briar;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace ThePoniesBehaviour.Actions {
    public class BedActionProvider : IObjectActionProvider {
        private const string Sleep="singleBedSleep";
        public IEnumerable<ObjectAction> GetActions(Pony pony,PropertyObject target) {
            if(!target || target.Type!="singleBed") yield break;
            yield return new Rest(Sleep,pony,target);
            yield return new Rest(AtHome.Nap,pony,target);
        }
        public ObjectAction LoadAction(string id,Pony pony,PropertyObject target) =>
            target && target.Type=="singleBed" && (id==Sleep || id==AtHome.Nap)?new Rest(id,pony,target):null;

        private class Rest : ObjectAction {
            private bool Nap => identifier==AtHome.Nap;
            private int Alarm => data.GetInt("sleep.alarm",0);
            public override int AutonomyScore {
                get {
                    if(Nap || (target.users.Count>0 && !target.users.Contains(pony))) return 0;
                    int score=Mathf.Max(0,100-Mathf.RoundToInt(pony.needs.Energy*150));
                    if(AtHome.Due(pony)) score=Mathf.Max(score,49);
                    if(score==0 || score>50) return score;
                    return pony.life.Bed==target.id?Mathf.Min(score+8,50):score;
                }
            }
            public Rest(string id,Pony pony,PropertyObject target):base(id,pony,target,id==Sleep?"Sleep":"Nap   30 min") {}
            public override void OnNextActionQueued(PonyAction action) {
                if(trigger==PonyActionTrigger.FreeWill && action.trigger==PonyActionTrigger.Player) Cancel();
            }
            public override bool Tick() {
                if(pony.TilePosition!=target.TilePosition || !target.users.Contains(pony)) {
                    if(canceled || target.users.Count>0 || tickCount>105) return true;
                    var lot=PropertyController.Property;
                    var near=new List<Vector2Int>();
                    foreach(var dir in new[]{target.Rotation.RotateCounterClockwise(),target.Rotation.RotateClockwise()}) {
                        var tile=target.TilePosition.GetNeighbourTile(dir);
                        if(lot.CanPassBorder(target.TilePosition,tile)) near.Add(tile);
                    }
                    if(near.Count==0) {pony.friends.Say("Leave space beside the pillow.");return true;}
                    if(!pony.WalkToClosest(near)) return pony.WalkingFailed;
                    target.users.Add(pony);
                    pony.TilePosition=target.TilePosition;
                    if(!Nap && AtHome.Due(pony)) data.Put("sleep.alarm",AtHome.NightEnd(pony));
                    return false;
                }
                int t=data.GetInt("sleep.minutes",0);
                bool clock=Alarm>0;
                bool untilMorning=clock && pony.life.Routine && PropertyController.Property.GameTime<Alarm;
                bool urgent=pony.needs.Bladder<.085f || pony.needs.Hunger<.09f;
                bool waking=canceled || clock && !untilMorning ||
                    (t>=18 && urgent && pony.needs.Energy>.23f) || (Nap && t>=30) ||
                    (!untilMorning && !Nap && pony.needs.Energy>=.999f);
                if(!waking) {
                    pony.needs.Energy+=target.preset.needStats.energy/(Nap?850f:1200f);
                    pony.needs.Comfort+=target.preset.needStats.comfort/1150f;
                    data.Put("sleep.minutes",++t);
                    if(Nap?t<30:untilMorning || pony.needs.Energy<1f) return false;
                }
                if(!AtHome.Leave(pony,target,target.Rotation.RotateCounterClockwise())) return false;
                if(clock && (canceled || !untilMorning)) pony.life.RestedUntil=Alarm;
                if(!canceled && clock && !untilMorning) pony.friends.Say("Good morning!");
                return true;
            }
            protected override void OnFinish() {if(target) target.users.Remove(pony);}
        }
    }
}

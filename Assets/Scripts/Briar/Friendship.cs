using System;
using System.Collections.Generic;
using System.Linq;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using Util;

namespace Briar {
    [Serializable]
    public sealed class Bond {
        public string other;
        public int affinity;
        public long lastVisit;
    }

    // Each pony remembers its own opinion. Both sides can respond differently.
    public sealed class Friendship {
        private readonly Dictionary<Guid,Bond> bonds = new Dictionary<Guid,Bond>();
        internal Conversation incoming;
        internal Conversation speaking;
        private string message;
        private float expires;
        private long retryAt;

        public Bond[] Save() => bonds.Values.Select(b=>new Bond {
            other=b.other, affinity=b.affinity, lastVisit=b.lastVisit
        }).ToArray();

        public void Load(Bond[] records) {
            bonds.Clear();
            if(records==null) return;
            foreach(var entry in records) {
                if(entry==null || !Guid.TryParse(entry.other,out var id)) continue;
                bonds[id]=new Bond {other=id.ToString(),affinity=Mathf.Clamp(entry.affinity,-100,100),
                    lastVisit=entry.lastVisit};
            }
        }

        public int Score(Pony other) => bonds.TryGetValue(other.uuid,out var bond) ? bond.affinity : 0;
        public string Status(Pony other) {
            int value=Score(other);
            return value>=55 ? "Close friends" : value>=20 ? "Friends" : value< -24 ? "Rivals" :
                value<0 ? "Uneasy" : value>0 ? "Getting closer" : "Housemates";
        }

        public string Feedback => Time.unscaledTime<expires ? message : null;
        public void Say(string text) { message=text; expires=Time.unscaledTime+4f; }

        internal void Remember(Pony other,int amount) {
            bonds[other.uuid]=new Bond { other=other.uuid.ToString(),
                affinity=Mathf.Clamp(Score(other)+amount,-100,100),lastVisit=PropertyController.Property.GameTime };
            Say(other.ponyName+"   "+(amount>0?"+":"")+amount+"     /     "+Status(other));
        }

        internal bool Listening => incoming!=null && !incoming.finished && !incoming.canceled && incoming.pony;
        internal void Delay() { retryAt=PropertyController.Property.GameTime+20; }
        internal bool MayVisit(Pony friend) {
            var now=PropertyController.Property.GameTime;
            return now>=retryAt && (!bonds.TryGetValue(friend.uuid,out var b) || now-b.lastVisit>=75);
        }

        private static bool Available(Pony p) => p.queuedActions.Count==0 ||
            (p.queuedActions.Count==1 && p.currentAction?.identifier=="seatSit" &&
             p.currentAction.trigger==PonyActionTrigger.FreeWill && p.currentAction.IsIdle);
        internal void ConsiderVisits(Pony pony,List<PonyAction> actions) {
            if(pony.needs.Social>(pony.life.Personality?.SocialThreshold??.38f) || pony.IsWalking || !Available(pony) || Listening) return;
            foreach(var friend in PropertyController.Property.ponies.Values) {
                if(friend!=pony && MayVisit(friend) && friend.friends.MayVisit(pony) && !friend.IsWalking &&
                    !friend.friends.Listening && Available(friend) && friend.needs.Energy>.14f && friend.needs.Bladder>.14f && friend.needs.Hunger>.16f)
                    actions.Add(new Conversation("briar.chat",pony,friend));
            }
        }
    }

    public sealed class VisitProvider : ISocialActionProvider {
        public IEnumerable<SocialAction> GetActions(Pony pony,Pony target) {
            if(!pony || !target || pony==target) yield break;
            yield return new Conversation("briar.chat",pony,target);
            yield return new Conversation("briar.joke",pony,target);
            yield return new Conversation("briar.praise",pony,target);
            yield return new Conversation("briar.argue",pony,target);
            for(int i=0;i<3;i++) if(pony.life.Market[i].portions>=2)
                yield return new Conversation(Kitchen.ShareId+i,pony,target);
            var chosen=pony.skills.Focus;
            if(pony.skills.Level(chosen)>=target.skills.Level(chosen)+2)
                yield return new Conversation("briar.tutor"+(int)chosen,pony,target);
            if(target.friends.Score(pony)<0 || pony.friends.Score(target)<0)
                yield return new Conversation("briar.amends",pony,target);
            else if(Math.Min(target.friends.Score(pony),pony.friends.Score(target))>=20)
                yield return new Conversation("briar.trust",pony,target);
        }
        public SocialAction LoadAction(string id,Pony pony,Pony target) =>
            Conversation.Titles.ContainsKey(id) ? new Conversation(id,pony,target) : null;
    }

    internal sealed class Conversation : SocialAction {
        internal static readonly Dictionary<string,string> Titles = new Dictionary<string,string> {
            {"briar.chat","Chat"}, {"briar.joke","Tell a joke"}, {"briar.praise","Compliment"},
            {"briar.argue","Disagree"}, {"briar.amends","Apologize"}, {"briar.trust","Confide"}
        };

        static Conversation() {
            for(int i=0;i<3;i++) Titles.Add(Kitchen.ShareId+i,"Share "+Kitchen.Dishes[i]);
            for(int i=0;i<Academy.Count;i++) Titles.Add("briar.tutor"+i,"Teach "+Academy.Titles[i]);
        }

        internal Conversation(string id,Pony from,Pony to) : base(id,from,to,Titles[id]) {}
        public override int AutonomyScore => identifier=="briar.chat" ?
            Mathf.RoundToInt((.5f-pony.needs.Social)*150) : 0;

        private bool Stop(string reason) {
            if(trigger!=PonyActionTrigger.FreeWill) pony.friends.Say(reason);
            pony.friends.Delay();
            return true;
        }

        public override bool Tick() {
            if(canceled || pony==target) return true;
            int meal=identifier.StartsWith(Kitchen.ShareId,StringComparison.Ordinal)?identifier[identifier.Length-1]-'0':-1;
            if(meal>=0 && pony.life.Market[meal].portions<2) return Stop("You need two servings to share.");
            if(tickCount>65) return Stop("Try again when there is more space.");
            var listener=target.friends;
            if(target.currentAction?.identifier=="seatSit" &&
                target.currentAction.trigger==PonyActionTrigger.FreeWill && target.queuedActions.Count==1 &&
                target.currentAction.IsIdle) {
                target.currentAction.Cancel();
                return false;
            }
            if((listener.Listening && listener.incoming!=this) || target.IsWalking || target.queuedActions.Count!=0) {
                if(listener.incoming==this || trigger==PonyActionTrigger.FreeWill || tickCount>=7)
                    return Stop(target.ponyName+" is busy. Try again in a moment.");
                return false;
            }
            // Reserve an idle listener only. A new player order always takes precedence.
            listener.incoming=this;
            var lot=PropertyController.Property;
            var choices=new List<Vector2Int>(4);
            var there=target.TilePosition;
            for(int i=1;i<=4;i++) {
                var dir=(ObjectRotation)i;
                var gap=there.GetNeighbourTile(dir);
                var tile=gap.GetNeighbourTile(dir);
                if(lot.CanPassBorder(there,gap) && lot.CanPassBorder(gap,tile)) choices.Add(tile);
            }
            if(choices.Count==0) return Stop("Leave two clear tiles beside "+target.ponyName+".");
            if(!pony.WalkToClosest(choices)) {
                if(pony.WalkingFailed) return Stop("No clear path to "+target.ponyName+".");
                return false;
            }
            if(pony.IsWalking) return false;
            target.Rotation=there.GetDirectionTo(there+(pony.TilePosition-there)/2);
            pony.Rotation=target.Rotation.Inverse();
            pony.friends.speaking=listener.speaking=this;
            int stage=data.GetInt("exchange",0)+1;
            data.Put("exchange",stage);
            if(stage<7) return false;
            bool disagreement=identifier=="briar.argue";
            bool trust=identifier=="briar.trust";
            int first=disagreement?-7:trust?14:identifier=="briar.amends"?10:6;
            int second=disagreement?-14:identifier=="briar.praise"?12:trust?16:identifier=="briar.amends"?15:8;
            if(meal>=0) {
                pony.life.Market[meal].portions-=2;
                Kitchen.Enjoy(pony,meal,pony.skills.Level(Skill.Cooking));
                Kitchen.Enjoy(target,meal,pony.skills.Level(Skill.Cooking));
                first+=6;second+=8;
            }
            if(!disagreement) {
                second+=pony.skills.Level(Skill.Charisma)/2+(pony.life.UsesLegacyTemperament && pony.life.Nature==Temperament.Outgoing?3:0);
                first+=pony.life.Personality?.FriendlyResponse??0;
                second+=target.life.Personality?.FriendlyResponse??0;
                pony.life.Finish(HomeLife.Kind);
                target.life.Finish(HomeLife.Kind);
            }
            pony.friends.Remember(target,first);
            listener.Remember(pony,second);
            pony.needs.Social+=disagreement?.035f:trust?.26f:.16f;
            target.needs.Social+=disagreement?-.09f:trust?.25f:.14f;
            if(identifier=="briar.joke") { pony.needs.Fun+=.11f; target.needs.Fun+=.14f; }
            if(disagreement) target.needs.Fun-=.06f;
            else {
                if(identifier.StartsWith("briar.tutor",StringComparison.Ordinal)) {
                    var course=(Skill)(identifier[identifier.Length-1]-'0');
                    if(pony.skills.Level(course)>=target.skills.Level(course)+2) {
                        target.skills.Learn(course,30);
                        pony.skills.Report("Taught "+target.ponyName+"   /   +30 "+course+" XP");
                        target.skills.Report("Learned from "+pony.ponyName+"   /   +30 "+course+" XP");
                    }
                }
            }
            return true;
        }

        protected override void OnFinish() {
            if(pony && pony.friends.speaking==this) pony.friends.speaking=null;
            if(!target) return;
            if(target.friends.speaking==this) target.friends.speaking=null;
            if(target.friends.incoming==this) target.friends.incoming=null;
        }
    }
}

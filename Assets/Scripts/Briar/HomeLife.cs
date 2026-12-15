using System;
using System.Linq;
using Controllers.Singletons;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;

namespace Briar {
    public enum Temperament { Easygoing, Gardener, Scholar, Outgoing, Creative }

    [Serializable]
    public sealed class LifeRecord : ISerializationCallbackReceiver {
        public int nature, palette, accessory, day, wishes, stars, lastClaim, streak, harvests;
        public int appearance;
        public SimsPersonality personality;
        [SerializeField] private bool hasPersonality;
        // Missing inline classes may be constructed with their field initializers by
        // JsonUtility. Store presence on the owner so legacy saves remain opted out.
        public void OnBeforeSerialize() {hasPersonality=personality!=null && personality.Version==1;}
        public void OnAfterDeserialize() {if(!hasPersonality)personality=null;}
        public string biography="";
        public CoatPaint paint;
        public bool tend, routine, feedFish;
        public int bed, sleep, wake, restedUntil, brushed;
        public MarketRecord market=new MarketRecord();
        public LifeRecord Snapshot() {
            var copy=(LifeRecord)MemberwiseClone();
            copy.market=market?.Copy()??new MarketRecord();
            copy.personality=personality!=null && personality.Version==1?personality.Copy():null;
            return copy;
        }
    }

    // One record per resident. Changes of outfit or temperament never reset today's wishes.
    public sealed class HomeLife {
        public const int Kind=1, Learn=2, Grow=4;
        public const int BiographyLimit=1024;
        public static readonly string[] Names={"Easygoing","Gardener","Scholar","Outgoing","Creative"};
        public static readonly string[] Descriptions={
            "Regains comfort while reading and resting by the fire.",
            "Harvests earn 12 extra coins. Garden work restores more fun.",
            "Earns an extra point of XP each minute of study.",
            "Builds stronger friendships through kind conversations.",
            "Earns extra XP while practising creative skills."
        };
        public static readonly string[] Wishes={"Talk to a friend","Finish a lesson","Tend or harvest"};
        private readonly Pony owner;
        private LifeRecord record=new LifeRecord();
        public HomeLife(Pony pony) { owner=pony; }
        public void Load(LifeRecord previous) {
            record=previous?.Snapshot()??new LifeRecord();
            record.personality=record.personality?.Sanitized();
            record.biography=NormalizeBiography(record.biography);
            record.paint.Validate();
            record.nature=Mathf.Clamp(record.nature,0,Names.Length-1);
            record.palette=Mathf.Clamp(record.palette,0,Outfits.Colours.Length-1);
            record.accessory=Mathf.Clamp(record.accessory,0,Outfits.Hats.Length-1);
            if(!OriginalPonies.Compatible(record.appearance,owner.race)) record.appearance=OriginalPonies.Custom;
            record.wishes&=7;
            record.harvests=Mathf.Max(0,record.harvests);
            record.stars=Mathf.Max(0,record.stars);
            record.streak=Mathf.Max(0,record.streak);
        }
        public LifeRecord Save() => record.Snapshot();
        public SimsPersonality Personality=>record.personality?.Copy();
        public bool UsesLegacyTemperament=>record.personality==null;
        public bool SetPersonality(SimsPersonality value) {
            if(value!=null && !value.IsValid)return false;
            record.personality=value?.Copy();return true;
        }
        public Temperament Nature {
            get => (Temperament)record.nature;
            set => record.nature=Mathf.Clamp((int)value,0,Names.Length-1);
        }
        public int Palette => record.palette;
        public int Appearance => record.appearance;
        public string Biography {
            get=>record.biography??"";
            set=>record.biography=NormalizeBiography(value);
        }
        public static string NormalizeBiography(string text) {
            string clean=new string((text??"").Replace("\r\n","\n").Replace('\r','\n')
                .Where(c=>!char.IsControl(c) || c=='\n' || c=='\t').Take(BiographyLimit).ToArray());
            if(clean.Length>0 && char.IsHighSurrogate(clean[clean.Length-1])) clean=clean.Substring(0,clean.Length-1);
            return clean;
        }
        public CoatPaint Paint => record.paint;
        public int Colour(int channel) => Outfits.Colour(Palette,owner.race==PonyRace.Pegasus,Paint,channel,Appearance);
        // Selection is deliberate. Reading an old save never infers an original
        // identity, changes its species or replaces its custom colours.
        public bool DressOriginal(int appearance) {
            if(!OriginalPonies.Compatible(appearance,owner.race)) return false;
            if(appearance==OriginalPonies.Custom && Appearance!=OriginalPonies.Custom)
                record.paint=new CoatPaint{coat=Colour(0),mane=Colour(1),stripe=Colour(2),scarf=Colour(3)};
            record.appearance=appearance;
            if(appearance!=OriginalPonies.Custom) {
                record.paint=default;
                record.accessory=0;
            }
            RefreshLook();
            return true;
        }
        public void Recolour(int channel,int rgb) {
            if(channel<0 || channel>3 || (rgb!=0 && Outfits.Valid(rgb)==0)) return;
            record.paint.Set(channel,rgb);
            RefreshLook();
        }
        public void ResetColours() {
            record.paint=default;
            RefreshLook();
        }
        private void RefreshLook() {
            if(owner.TryGetComponent<MeadowPony>(out var rig)) rig.Dress();
        }
        public int Accessory => record.accessory;
        public bool AutoTend { get=>record.tend; set=>record.tend=value; }
        public bool Routine {get=>record.routine;set=>record.routine=value;}
        public bool FeedFish {get=>record.feedFish;set=>record.feedFish=value;}
        public int Bed {get=>record.bed;set=>record.bed=Mathf.Max(0,value);}
        public int Bedtime {get=>record.sleep>=20 && record.sleep<=23?record.sleep:22;set=>record.sleep=Mathf.Clamp(value,20,23);}
        public int Wakeup {get=>record.wake>=5 && record.wake<=9?record.wake:7;set=>record.wake=Mathf.Clamp(value,5,9);}
        public int RestedUntil {get=>record.restedUntil;set=>record.restedUntil=value;}
        public int Brushed {get=>record.brushed;set=>record.brushed=value;}
        public int Harvests => record.harvests;
        public MarketRecord Market => record.market;
        internal long tryAfter;
        public int Stars => record.stars;
        public int Streak => record.lastClaim>=Day-1 ? record.streak : 0;
        private static int Day => 1+(int)(PropertyController.Property.GameTime/1440);
        public bool Claimed => record.lastClaim==Day;
        public int Done => record.day==Day ? record.wishes : 0;
        public int Count => (Done&1)+((Done>>1)&1)+((Done>>2)&1);
        public int Reward => 65+5*Mathf.Min(5,Claimed?Streak:Streak+1);
        public bool Finish(int goal) {
            if(goal!=Kind && goal!=Learn && goal!=Grow) return false;
            if((Done&goal)!=0) return false;
            record.wishes=Done|goal;
            record.day=Day;
            record.stars++;
            owner.needs.Fun+=.045f;
            return true;
        }
        public void Harvest() {
            record.harvests++;
            Finish(Grow);
        }
        public bool Claim() {
            if(Claimed || Done!=7) return false;
            int pay=Reward;
            record.streak=Streak+1;
            record.lastClaim=Day;
            MoneyController.Instance.ChangeFunds(pay);
            owner.friends.Say("Three wishes fulfilled   /   +$"+pay);
            SoundController.Instance.PlaySound(SoundType.Sell);
            return true;
        }
        public void Dress(int palette,int accessory) {
            if(palette!=Palette) {
                record.paint=default;
                record.appearance=OriginalPonies.Custom;
            }
            record.palette=Mathf.Clamp(palette,0,Outfits.Colours.Length-1);
            record.accessory=Mathf.Clamp(accessory,0,Outfits.Hats.Length-1);
            RefreshLook();
        }
    }

    public static class Care {
        public static readonly string[] Names={"Hunger","Energy","Comfort","Fun","Hygiene","Social","Bladder","Room"};
        private static readonly string[][] Choices={
            new[]{"foodEat","briar.garden.eat","briar.apple","fridgePrepare"},
            new[]{"singleBedSleep"},new[]{"seatSit","briar.pause"},
            new[]{"stereoDance","briar.read","briar.pause"},
            new[]{"shower","bathUse",AtHome.Wash},new[]{"briar.chat"},new[]{"toiletUse"},
            new[]{"foodCleanUp","briar.pause"}
        };
        private static readonly string[] Advice={
            "Plant an apple tree or buy an icebox and a range.",
            "Add a bed in Buy > Seating.","Add a chair or a couch in Buy > Seating.",
            "Try a bookcase or a radio.","Add a bath in Buy > Plumbing.",
            "A housemate needs to be free to talk.","Add a toilet in Buy > Plumbing.",
            "Place a fountain, apple tree or fireplace nearby."
        };
        public static float Value(Pony pony,int index) {
            var n=pony.needs;
            switch(index) {
                case 0:return n.Hunger; case 1:return n.Energy; case 2:return n.Comfort;
                case 3:return n.Fun; case 4:return n.Hygiene; case 5:return n.Social;
                case 6:return n.Bladder; default:return n.Room;
            }
        }
        public static int Priority(Pony actor,string id) {
            var n=actor.needs;
            switch(id) {
                case "toiletUse": return n.Bladder<.14f?130:0;
                case "foodEat": return n.Hunger<.16f?116:0;
                case "fridgePrepare": return n.Hunger<.16f?112:0;
                case "briar.apple": return n.Hunger<.16f?108:0;
                case "singleBedSleep": return n.Energy<.12f?82:AtHome.Due(actor)?18:0;
                case "bathUse": case "shower": return n.Hygiene<.1f?44:0;
                case "briar.chat": return n.Social<.08f?36:0;
                default: return 0;
            }
        }
        private static PonyAction Find(Pony actor,string id) {
            if(id=="briar.chat") {
                var peer=PropertyController.Property.ponies.Values
                    .Where(p=>p && p!=actor && !p.IsWalking && !p.friends.Listening &&
                        (p.queuedActions.Count==0 || p.currentAction?.IsIdle==true))
                    .OrderBy(p=>(p.TilePosition-actor.TilePosition).sqrMagnitude).FirstOrDefault();
                return peer ? peer.GetActions(actor,false).FirstOrDefault(a=>a.identifier==id) : null;
            }
            if(id=="fridgePrepare" && (MoneyController.Instance.Funds<10 ||
                !PropertyController.Property.propertyObjects.Values.Any(p=>p.Type=="stove"))) return null;
            if(id=="foodEat" && actor.HoofSlot.SlotObject) {
                var eat=actor.HoofSlot.SlotObject.GetActions(actor,false).FirstOrDefault(a=>a.identifier==id);
                if(eat!=null) return eat;
            }
            bool Matches(PropertyObject o) => o && !o.IsChild && o.users.Count==0 &&
                !(id=="foodCleanUp" && o.data.GetFloat("foodLeft",1)>.001f) &&
                o.GetActions(actor,false).Any(a=>a.identifier==id);
            var site=actor.GetClosestObjectWhere(Matches,o=>Lessons.Places(o).ToArray());
            return site ? site.GetActions(actor,false).FirstOrDefault(a=>a.identifier==id) : null;
        }
        private static bool Request(Pony actor,string[] ids,string advice) {
            if(actor.queuedActions.Any(a=>!a.canceled && ids.Contains(a.identifier))) {
                actor.friends.Say("Already in the queue.");
                return false;
            }
            foreach(string id in ids) {
                var action=Find(actor,id);
                if(action==null) continue;
                actor.QueueAction(action,PonyActionTrigger.Player);
                actor.friends.Say("Queued   /   "+action.name+(id=="fridgePrepare"?"   $10":""));
                return true;
            }
            actor.friends.Say(advice);
            return false;
        }
        public static bool Help(Pony actor,int index) {
            if(index==1) return AtHome.Queue(actor,"singleBedSleep");
            if(index==0 && !actor.HoofSlot.SlotObject && Kitchen.FirstMeal(actor)>=0)
                return Kitchen.Serve(actor,Kitchen.FirstMeal(actor));
            return index>=0 && index<8 && Request(actor,Choices[index],Advice[index]);
        }
        public static bool Wish(Pony actor,int index) {
            if(index==0) return Help(actor,5);
            if(index==1) return Lessons.QueueSkill(actor,actor.skills.Focus);
            return Request(actor,new[]{"briar.garden.water","briar.garden.sell","briar.harvest","briar.garden.berry"},
                "Plant a kitchen box in Buy > Garden or wait for ripe apples.");
        }
    }
}

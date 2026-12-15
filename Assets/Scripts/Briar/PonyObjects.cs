using System;
using System.Collections.Generic;
using System.Linq;
using Controllers.Singletons;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using PoneCrafter.Model;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    // Episode objects are optional additions to the original-style household catalog.
    // Reference episodes and mesh comparisons are documented in the project README.
    internal static class PonyObjects {
        internal static readonly ClassicObjects.Entry[] Items={
            new ClassicObjects.Entry(Item.PartyCannon,"Pinkie Pie's Party Cannon",ObjectCategory.Misc,450,"Pinkie's blue cannon with flower wheels. Fire a burst of confetti and celebrate with nearby friends.","ponyCannon",1,2,needs:new NeedStats{fun=4}),
            new ClassicObjects.Entry(Item.SewingMachine,"Rarity's Sewing Machine",ObjectCategory.Misc,550,"A red sewing machine with a blue handwheel. Practice sewing to develop Creativity.","ponySewing",needs:new NeedStats{fun=2}),
            new ClassicObjects.Entry(Item.LibraryLectern,"Twilight's Library Lectern",ObjectCategory.Misc,300,"An open reference book on a wooden stand. Read for fun, or study Cooking and Mechanical.","bookcase",needs:new NeedStats{fun=2}),
            new ClassicObjects.Entry(Item.DressForm,"Carousel Boutique Dress Form",ObjectCategory.Misc,225,"A white pony-shaped dress form with a blue and purple outfit. Change your outfit as you would at a dresser.","briarWardrobe",needs:new NeedStats{room=2}),
            new ClassicObjects.Entry(Item.AppleBarrel,"Sweet Apple Acres Apple Barrel",ObjectCategory.Misc,120,"Eight apples in a wooden barrel. Eat an apple or refill the barrel for §20.","ponyApples",needs:new NeedStats{hunger=2}),
            new ClassicObjects.Entry(Item.DaringDoBook,"Daring Do and the Quest for the Sapphire Stone",ObjectCategory.Misc,40,"Rainbow Dash's first Daring Do adventure. Read for fun.","ponyBook",placement:PlacementType.Surface,needs:new NeedStats{fun=3}),
            new ClassicObjects.Entry(Item.BirdPerch,"Fluttershy's Bird Choir",ObjectCategory.Gardening,175,"A branch for a small choir of songbirds. Listen to the birds or leave them some seed.","ponyBirds",needs:new NeedStats{fun=2,room=2})
        };
        internal static bool Contains(Item id) => Array.Exists(Items,e=>e.id==id);
        internal static void Draw(Carve b,Item id) {
            switch(id) {
                case Item.PartyCannon:
                    b.Box(0x5b72b1,V(0,.35f,0),V(.63f,.19f,1.15f));
                    b.Post(0x78bfcf,V(0,.63f,-.64f),V(0,.90f,.64f),.21f,.31f,16);
                    b.Post(0x8ed6e0,V(0,.89f,.61f),V(0,.92f,.74f),.34f,.34f,16);
                    b.Post(0x254967,V(0,.92f,.746f),V(0,.921f,.751f),.27f,.27f,16);
                    foreach(int s in new[]{-1,1}){
                        b.Post(0xb5529a,V(s*.36f,.35f,-.15f),V(s*.44f,.35f,-.15f),.33f,.33f,18);
                        b.Post(0xefbd4c,V(s*.445f,.35f,-.15f),V(s*.452f,.35f,-.15f),.075f,.075f,14);
                        for(int i=0;i<6;i++)b.Oval(0xf1d36b,V(s*.455f,.35f+Mathf.Sin(i*Mathf.PI/3)*.14f,-.15f+Mathf.Cos(i*Mathf.PI/3)*.14f),V(.012f,.092f,.057f),pitch:i*60);
                    }
                    b.Post(0xb28972,V(0,.84f,-.47f),V(.05f,1.02f,-.5f),.013f,.009f);break;
                case Item.SewingMachine:
                    for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2)b.Post(0x9a6f42,V(s*.40f,0,t*.32f),V(s*.40f,.91f,t*.32f),.033f,.033f);
                    b.Box(0xd8af65,V(0,.94f,0),V(.96f,.09f,.82f));
                    b.Box(0xb42d21,V(0,1.02f,0),V(.72f,.06f,.34f));
                    b.Box(0xb42d21,V(.21f,1.23f,0),V(.18f,.43f,.28f));
                    b.Box(0xb42d21,V(-.03f,1.45f,0),V(.64f,.18f,.28f));
                    b.Post(0x99d6e5,V(-.32f,1.42f,-.13f),V(-.32f,1.42f,.15f),.105f,.105f);
                    b.Post(0xbfcbd0,V(-.32f,1.06f,.12f),V(-.32f,1.36f,.12f),.009f,.009f);
                    b.Post(0xe4c352,V(.10f,1.54f,0),V(.10f,1.70f,0),.052f,.052f);
                    b.Box(0xef7c39,V(-.24f,.997f,.19f),V(.45f,.019f,.53f));
                    b.Oval(0xf4d16f,V(.20f,1.42f,.145f),V(.05f,.07f,.007f));break;
                case Item.LibraryLectern:
                    b.Box(0x8b593b,V(0,.06f,0),V(.68f,.12f,.62f));
                    b.Post(0xa76d42,V(0,.1f,0),V(0,1.09f,0),.11f,.08f);
                    b.Box(0x9b6240,V(0,1.10f,0),V(.87f,.07f,.64f),pitch:20);
                    Book(b,V(0,1.17f,.015f),true);break;
                case Item.DressForm:
                    // Pony-shaped display from The Ticket Master: four legs, blue support, floral dais.
                    b.Post(0x9b347c,V(0,0,0),V(0,.15f,0),.40f,.44f,24);
                    b.Post(0xdb67b3,V(0,.15f,0),V(0,.20f,0),.46f,.46f,24);
                    b.Post(0xf1c953,V(0,.20f,0),V(0,.215f,0),.425f,.425f,24);
                    for(int i=0;i<8;i++){float a=i*Mathf.PI/4;b.Oval(0xf8e59e,V(Mathf.Sin(a)*.28f,.22f,Mathf.Cos(a)*.28f),V(.11f,.008f,.13f),yaw:i*45);}
                    b.Post(0x6bb2d6,V(0,.22f,0),V(0,.24f,0),.18f,.18f,20);
                    b.Post(0x6bb2d6,V(0,.24f,0),V(0,.98f,0),.022f,.022f);
                    b.Oval(0xf1eee2,V(0,1.05f,0),V(.17f,.20f,.34f));
                    foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                        b.Post(0xf1eee2,V(x*.115f,1.03f,z*.23f),V(x*.15f,.64f,z*.31f),.055f,.042f);
                    b.Oval(0xf1eee2,V(0,1.27f,.26f),V(.13f,.29f,.16f),pitch:-19);
                    b.Oval(0xf1eee2,V(0,1.51f,.38f),V(.145f,.19f,.17f));
                    b.Oval(0xf1eee2,V(0,1.43f,.50f),V(.12f,.10f,.12f));
                    foreach(int x in new[]{-1,1})b.Post(0xf1eee2,V(x*.095f,1.60f,.33f),V(x*.105f,1.79f,.31f),.059f,.008f);
                    b.Oval(0x4788c1,V(0,1.10f,0),V(.19f,.14f,.29f));
                    foreach(int x in new[]{-1,1}) {
                        b.Box(0x6fc8d1,V(x*.18f,1.05f,-.04f),V(.035f,.25f,.40f),pitch:-12,roll:x*12);
                        for(int i=0;i<4;i++)b.Oval(0x65529c,V(x*.19f,.93f,-.20f+i*.105f),V(.038f,.045f,.06f));
                    }
                    b.Oval(0x4ca3ba,V(0,1.22f,.24f),V(.16f,.055f,.12f));
                    b.Oval(0xc5c943,V(0,1.21f,.355f),V(.035f,.04f,.012f));break;
                case Item.AppleBarrel:
                    for(int i=0;i<16;i++){
                        float a=i*Mathf.PI/8;
                        b.Box(i%2==0?0xb37c4a:0xc49257,V(Mathf.Sin(a)*.34f,.41f,Mathf.Cos(a)*.34f),V(.14f,.79f,.06f),yaw:i*22.5f);
                    }
                    foreach(float y in new[]{.10f,.65f})for(int i=0;i<24;i++){
                        float a=i*Mathf.PI/12,aa=(i+1)*Mathf.PI/12;
                        b.Post(0x656371,V(Mathf.Sin(a)*.38f,y,Mathf.Cos(a)*.38f),V(Mathf.Sin(aa)*.38f,y,Mathf.Cos(aa)*.38f),.025f,.025f);
                    }
                    b.Post(0x5a402a,V(0,.69f,0),V(0,.72f,0),.35f,.35f);break;
                case Item.DaringDoBook:Book(b,Vector3.zero,false);break;
                case Item.BirdPerch:
                    b.Post(0x96623e,V(0,0,0),V(.03f,1.47f,0),.09f,.045f);
                    b.Post(0x96623e,V(-.42f,1.35f,0),V(.43f,1.47f,0),.035f,.025f);
                    b.Post(0x96623e,V(0,.2f,0),V(-.32f,0,.22f),.04f,.05f);
                    b.Post(0x96623e,V(0,.2f,0),V(.31f,0,.18f),.04f,.05f);
                    b.Post(0x96623e,V(0,.2f,0),V(0,0,-.32f),.04f,.05f);
                    b.Post(0xd4aa6b,V(.3f,1.40f,.13f),V(.3f,1.46f,.13f),.10f,.12f);break;
            }
        }
        private static void Book(Carve b,Vector3 at,bool open) {
            if(open)foreach(int s in new[]{-1,1}){
                b.Box(0x694e77,at+V(s*.19f,0,0),V(.39f,.043f,.44f),roll:s*8,pitch:20);
                b.Box(0xe8dcbb,at+V(s*.19f,.033f,0),V(.35f,.030f,.40f),roll:s*8,pitch:20);
                for(int i=0;i<5;i++)b.Box(0x866e5c,at+V(s*.20f,.062f-i*.013f,-.11f+i*.052f),V(.26f,.003f,.006f),roll:s*8);
            }else{
                b.Box(0x597630,at+V(0,.035f,0),V(.39f,.07f,.53f));
                b.Box(0xe4ddbb,at+V(.012f,.036f,0),V(.34f,.040f,.48f));
                b.Box(0x6d8b38,at+V(0,.075f,0),V(.40f,.015f,.54f));
                b.Box(0x28313c,at+V(0,.085f,.02f),V(.30f,.007f,.40f));
                // White title scroll and the ochre adventurer with a pale safari hat on the cover.
                b.Box(0xe7e2cc,at+V(0,.092f,-.10f),V(.285f,.006f,.13f),yaw:-7);
                for(int i=0;i<3;i++)b.Box(0x5b4744,at+V(0,.096f,-.14f+i*.035f),V(.22f-i*.025f,.003f,.009f),yaw:-7);
                b.Oval(0xb7a04d,at+V(.02f,.093f,.12f),V(.060f,.004f,.055f));
                b.Oval(0xb7a04d,at+V(.055f,.093f,.06f),V(.044f,.004f,.042f));
                b.Oval(0xe0e0ca,at+V(.056f,.099f,.031f),V(.064f,.004f,.018f));
                b.Box(0xced0bd,at+V(.055f,.098f,.012f),V(.065f,.005f,.036f),yaw:-8);
                for(int i=0;i<2;i++)b.Box(0xb7a04d,at+V(-.004f+i*.050f,.094f,.177f),V(.019f,.004f,.055f),yaw:i==0?14:-9);
                b.Oval(0x4b8ca5,at+V(-.09f,.094f,.17f),V(.025f,.005f,.04f));
            }
        }
    }
    public sealed class PonyActivities : IObjectActionProvider {
        public const string Fire="pony.object.cannon",Sew="pony.object.sew",Apple="pony.object.apple",
            Refill="pony.object.refill",Read="pony.object.read",Listen="pony.object.birds",Feed="pony.object.seed";
        public IEnumerable<ObjectAction> GetActions(Pony p,PropertyObject target) {
            if(!target || target.ParentSlot is HoofSlot)yield break;
            switch(target.Type) {
                case "ponyCannon":yield return new Use(Fire,p,target,"Fire party cannon");break;
                case "ponySewing":yield return new Use(Sew,p,target,"Practice sewing");break;
                case "ponyApples":
                    if(target.data.GetInt("pony.apples",8)>0)yield return new Use(Apple,p,target,"Eat an apple");
                    if(target.data.GetInt("pony.apples",8)<8)yield return new Use(Refill,p,target,"Refill apples (§20)");
                    break;
                case "ponyBook":yield return new Use(Read,p,target,"Read");break;
                case "ponyBirds":yield return new Use(Listen,p,target,"Listen to birds");yield return new Use(Feed,p,target,"Feed birds");break;
            }
        }
        public ObjectAction LoadAction(string id,Pony p,PropertyObject target) {
            if(!target || id==null)return null;
            // A queued refill is still loadable if someone already refilled it.
            if(id==Refill && target.Type=="ponyApples")return new Use(id,p,target,"Refill apples (§20)");
            if(id==Apple && target.Type=="ponyApples")return new Use(id,p,target,"Eat an apple");
            return GetActions(p,target).FirstOrDefault(a=>a.identifier==id);
        }
        public sealed class Use : ObjectAction {
            public Use(string id,Pony p,PropertyObject target,string label):base(id,p,target,label){}
            public override int AutonomyScore=>target.users.Count>0?0:identifier==Apple && target.data.GetInt("pony.apples",8)>0
                ?Mathf.Clamp(95-Mathf.RoundToInt(pony.needs.Hunger*150),0,65)
                :identifier==Read || identifier==Listen ? Mathf.Clamp(60-Mathf.RoundToInt(pony.needs.Fun*100),0,35):0;
            public override bool Tick() {
                if(canceled || !target)return true;
                if(!target.users.Contains(pony)) {
                    if(target.users.Count>0 || tickCount>120)return true;
                    var support=target.IsChild?target.GetComponentsInParent<PropertyObject>().FirstOrDefault(o=>o!=target):null;
                    var places=Lessons.Places(support?support:target).Distinct().ToList();
                    if(places.Count==0)return true;
                    if(!pony.WalkToClosest(places))return pony.WalkingFailed;
                    pony.Rotation=Lessons.Face(target,pony.TilePosition);target.users.Add(pony);
                }
                int t=data.GetInt("pony.minutes",0)+1;data.Put("pony.minutes",t);
                switch(identifier) {
                    case Fire:
                        if(t<4)return false;
                        target.data.Put("pony.confetti.until",(int)PropertyController.Property.GameTime+8);
                        foreach(var p in PropertyController.Property.ponies.Values.Where(p=>p && (p.TilePosition-target.TilePosition).sqrMagnitude<=16)){
                            p.needs.Fun+=.12f;if(p!=pony){p.needs.Social+=.04f;pony.needs.Social+=.02f;}
                        }
                        return true;
                    case Sew:
                        if(pony.needs.GetMood()>=.25f) {
                            int units=data.GetInt("skillFraction",0)+Mathf.RoundToInt(100*(pony.life.Personality?.SkillMultiplier(Skill.Creativity)??1f));
                            pony.skills.Learn(Skill.Creativity,units/100);
                            data.Put("skillFraction",units%100);
                        }
                        pony.needs.Fun+=.0033f;
                        return ShouldStop();
                    case Apple:
                        if(target.data.GetInt("pony.apples",8)<=0)return true;
                        if(t<7)return false;
                        target.data.Put("pony.apples",target.data.GetInt("pony.apples",8)-1);pony.needs.Hunger+=.20f;return true;
                    case Refill:
                        if(target.data.GetInt("pony.apples",8)>=8)return true;
                        if(!MoneyController.Instance.CanAfford(20)){pony.friends.Say("Not enough money.");return true;}
                        if(t<5)return false;
                        MoneyController.Instance.ChangeFunds(-20);target.data.Put("pony.apples",8);return true;
                    case Read:case Listen:
                        pony.needs.Fun+=ClassicActivities.FunPerMinute(target);
                        return pony.needs.Fun>=.98f || ShouldStop();
                    case Feed:
                        if(t<5)return false;
                        target.data.Put("pony.seed.day",AtHome.Day);pony.needs.Fun+=.06f;return true;
                }
                return true;
            }
            private bool ShouldStop()=>pony.GetActionAfter(this)!=null || pony.needs.Energy<.12f || pony.needs.Hunger<.12f || pony.needs.Bladder<.12f;
            protected override void OnFinish(){if(target)target.users.Remove(pony);pony.ClearWalkTarget();}
        }
    }
}

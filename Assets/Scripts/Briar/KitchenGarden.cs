using System.Collections.Generic;
using System.Linq;
using Controllers.Singletons;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using static Briar.Carve;
using Item=Briar.CottageKit.Item;

namespace Briar {
    public sealed class KitchenGarden : IObjectActionProvider {
        private const string Crop="garden.crop", Water="garden.water", Sown="garden.sown";
        private const string Prefix="briar.garden.", Pause="briar.pause";
        private static readonly System.Guid Box=CottageKit.Key(Item.Planter), Pool=CottageKit.Key(Item.Spring),
            Fire=CottageKit.Key(Item.Hearth), Tree=CottageKit.Key(Item.BerryTree);
        private static readonly string[] Plants={"","berries","squash","tomatoes"};
        private static readonly int[] GrowTime={0,65,125,90};
        private static readonly int[] Prices={0,34,72,48};
        private static readonly int[] Hues={0,0xe74163,0xff9637,0xee4e32};
        private static int Now => (int)PropertyController.Property.GameTime;
        public static int Variety(PropertyObject item) => Mathf.Clamp(item.data.GetInt(Crop,0),0,3);
        private static int Planted(PropertyObject item) => item.data.GetInt(Sown,Now);
        private static int Watered(PropertyObject item) {
            int watered=item.data.GetInt(Water,-1);
            if(watered>=0 || Variety(item)==0) return watered;
            if(!Skies.Exposed(item.TilePosition)) return -1;
            return Skies.FirstShower(Planted(item),Now);
        }
        public static int Remaining(PropertyObject item) {
            int water=Watered(item);
            return water<0?-1:Mathf.Max(0,water+GrowTime[Variety(item)]-Now);
        }
        public static int Stage(PropertyObject item) {
            int seed=Variety(item);
            if(seed==0) return 0;
            int left=Remaining(item);
            return left<0?1:left==0?4:left>GrowTime[seed]/2?2:3;
        }
        public static string Describe(PropertyObject item) {
            int seed=Variety(item);
            if(seed==0) return "Ready for seeds";
            int left=Remaining(item);
            string title=Plants[seed];
            return left<0?"Water the "+title:left==0?"Ripe "+title:title+" in "+left+" min";
        }
        private static int Price(Pony pony,PropertyObject item) =>
            Prices[Variety(item)]+(pony.life.Nature==Temperament.Gardener?12:0)+2*pony.skills.Level(Skill.Mechanical);

        public IEnumerable<ObjectAction> GetActions(Pony pony,PropertyObject target) {
            if(!target || !target.preset.BuiltIn || target.IsChild) yield break;
            var id=target.preset.guid;
            if(id==Pool || id==Fire || id==Tree) {
                yield return new Task(Pause,pony,target,id==Pool?"Watch the water":id==Tree?"Rest in the shade":"Warm up");
                yield break;
            }
            if(id!=Box) yield break;
            switch(Stage(target)) {
                case 0:
                    yield return new Task(Prefix+"berry",pony,target,"Sow berries");
                    yield return new Task(Prefix+"squash",pony,target,"Sow squash");
                    yield return new Task(Prefix+"tomato",pony,target,"Sow tomatoes");
                    break;
                case 1:
                    yield return new Task(Prefix+"water",pony,target,"Water "+Plants[Variety(target)]);
                    break;
                case 4:
                    yield return new Task(Prefix+"sell",pony,target,"Sell crop  $"+Price(pony,target));
                    yield return new Task(Prefix+"eat",pony,target,"Eat "+Plants[Variety(target)]);
                    yield return new Task(Prefix+"pack",pony,target,"Pack "+Plants[Variety(target)]);
                    break;
                default:
                    yield return new Task(Prefix+"check",pony,target,Describe(target));
                    break;
            }
        }
        public ObjectAction LoadAction(string id,Pony pony,PropertyObject target) {
            if(!target || id==null || (id!=Pause && !id.StartsWith(Prefix,System.StringComparison.Ordinal))) return null;
            // Queues are restored before the planter receives its crop data. Validate the stage in Tick.
            if(id==Pause) return GetActions(pony,target).FirstOrDefault(a=>a.identifier==id);
            if(target.preset.guid!=Box) return null;
            switch(id.Substring(Prefix.Length)) {
                case "berry": return new Task(id,pony,target,"Sow berries");
                case "squash": return new Task(id,pony,target,"Sow squash");
                case "tomato": return new Task(id,pony,target,"Sow tomatoes");
                case "water": return new Task(id,pony,target,"Water crop");
                case "sell": return new Task(id,pony,target,"Sell crop");
                case "eat": return new Task(id,pony,target,"Eat crop");
                case "pack": return new Task(id,pony,target,"Pack crop");
                case "check": return new Task(id,pony,target,"Check crop");
                default: return null;
            }
        }

        private sealed class Task : ObjectAction {
            private bool Relax => identifier==Pause;
            public override int AutonomyScore {
                get {
                    if(target.users.Count!=0 || pony.needs.Energy<.3f || pony.needs.Bladder<.27f || pony.needs.Hunger<.25f) return 0;
                    if(Relax) return pony.needs.Comfort<.46f && pony.needs.Fun<.55f ? 18 : 0;
                    if(!pony.life.AutoTend || Now%1440<420 || Now%1440>=1140) return 0;
                    return identifier==Prefix+"water"?27:identifier==Prefix+"berry"?14:0;
                }
            }
            public Task(string id,Pony pony,PropertyObject target,string title):base(id,pony,target,title) {
                data.Put("garden.stamp",Planted(target));
            }
            private bool Valid() {
                if(Relax || identifier==Prefix+"check") return true;
                if(identifier==Prefix+"water") return Stage(target)==1;
                if(identifier==Prefix+"sell" || identifier==Prefix+"eat" || identifier==Prefix+"pack")
                    return Stage(target)==4 && data.GetInt("garden.stamp",-1)==Planted(target);
                return Stage(target)==0;
            }
            public override bool Tick() {
                if(canceled || !Valid()) return true;
                if(identifier==Prefix+"check") { pony.friends.Say(Describe(target)); return true; }
                if(!Relax && trigger==PonyActionTrigger.FreeWill && !pony.life.AutoTend) return true;
                if(!target.users.Contains(pony)) {
                    if(target.users.Count>0) return true;
                    var near=Lessons.Places(target).ToList();
                    if(near.Count==0 || tickCount>115) { pony.friends.Say("Leave room beside the "+target.preset.name+"."); return true; }
                    if(!pony.WalkToClosest(near)) return pony.WalkingFailed;
                    pony.Rotation=Lessons.Face(target,pony.TilePosition);
                    target.users.Add(pony);
                }
                int ticks=data.GetInt("garden.time",0)+1;
                data.Put("garden.time",ticks);
                if(Relax) {
                    pony.needs.Comfort+=pony.life.Nature==Temperament.Easygoing?.021f:.015f;
                    pony.needs.Fun+=.012f;
                    pony.needs.Room+=.024f;
                    return ticks>=18;
                }
                if(ticks<6) return false;
                if(identifier==Prefix+"water") target.data.Put(Water,Now);
                else if(identifier==Prefix+"sell" || identifier==Prefix+"eat" || identifier==Prefix+"pack") {
                    string crop=Plants[Variety(target)];
                    if(identifier==Prefix+"pack") {
                        var basket=pony.life.Market[Variety(target)-1];
                        if(basket.ingredients>=12) {pony.friends.Say("Basket full. Cook a batch first.");return true;}
                        basket.ingredients++;
                        pony.friends.Say("Packed "+crop+"   /   Open Kitchen to cook");
                    } else if(identifier==Prefix+"sell") {
                        int price=Price(pony,target);
                        MoneyController.Instance.ChangeFunds(price);
                        pony.friends.Say("Sold "+crop+"   /   +$"+price);
                        SoundController.Instance.PlaySound(SoundType.Sell);
                    } else {
                        pony.needs.Hunger+=Variety(target)==2?.49f:.33f;
                        pony.friends.Say("Fresh "+crop+" from the garden");
                    }
                    pony.life.Harvest();
                    pony.skills.Learn(Skill.Cooking,12);
                    target.data.Put(Crop,0);
                    target.data.Put(Water,-1);
                } else {
                    target.data.Put(Crop,identifier==Prefix+"berry"?1:identifier==Prefix+"squash"?2:3);
                    target.data.Put(Sown,Now);
                    target.data.Put(Water,-1);
                }
                pony.life.Finish(HomeLife.Grow);
                pony.skills.Learn(Skill.Mechanical,5);
                pony.needs.Fun+=pony.life.Nature==Temperament.Gardener?.12f:.065f;
                if(Variety(target)!=0) pony.friends.Say(Describe(target));
                return true;
            }
            protected override void OnFinish() { if(target) target.users.Remove(pony); }
        }

        internal static void PlantModel(Carve b,int seed,int phase) {
            for(int j=-1;j<=1;j++) {
                float x=j*.267f, z=j==0?-.117f:.1f;
                float high=phase==1?.086f:phase==2?.186f:seed==2?.31f:.425f;
                var basePoint=V(x,.407f,z);
                b.Post(0x35694a,basePoint,basePoint+Vector3.up*high,.021f,.014f,8);
                for(int k=0;k<phase+2;k++) {
                    var q=Quaternion.Euler(0,137*k+57*j,0);
                    b.Oval(k%2==0?0x43894f:0x93bd48,basePoint+Vector3.up*high*(.43f+.089f*k)+q*V(0,.026f,.066f),
                        V(.056f,.025f,phase==1?.068f:.12f),-32,137*k+57*j,0,10);
                }
                if(phase==3) for(int i=0;i<5;i++)
                    b.Oval(0xffebc3,basePoint+V(.049f*Mathf.Sin(1.2566f*i),high+.015f,.049f*Mathf.Cos(1.2566f*i)),V(.037f,.031f,.037f),sides:8);
                if(phase!=4) continue;
                float scale=seed==2?.141f:seed==1?.064f:.092f;
                int count=seed==2?1:seed==1?4:2;
                for(int i=0;i<count;i++) {
                    var p=basePoint+V(seed==2?0:i%2==0?-.071f:.071f,high-i*.057f-.041f,i>=2?-.077f:.079f);
                    b.Oval(Hues[seed],p,V(scale,scale*.93f,scale),sides:14);
                    for(int k=0;k<5;k++) b.Oval(0x5c963c,p+Vector3.up*(scale*.87f),V(.016f,.017f,scale*.58f),0,k*36,0,8);
                    b.Post(0x547b39,p+Vector3.up*.03f,p+Vector3.up*(scale+.046f),.018f,.012f,8);
                }
            }
        }

        internal static void Draw(Carve b,Item item) {
            if(item==Item.Planter) {
                for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2) {
                    var pos=V(x*.381f,0,z*.312f);
                    b.Box(0x75503a,pos+Vector3.up*.19f,V(.105f,.379f,.106f));
                }
                b.Box(0xad5939,V(0,.26f,0),V(.897f,.255f,.748f));
                b.Box(0x784235,V(0,.387f,0),V(.879f,.044f,.715f));
                for(int s=-1;s<=1;s+=2) {
                    b.Box(0xffbf76,V(0,.39f,.379f*s),V(.973f,.095f,.074f));
                    b.Box(0xe38b53,V(.451f*s,.389f,0),V(.07f,.093f,.751f));
                    for(int k=-1;k<=1;k++) b.Box(0x258880,V(.327f*k,.26f,s*.38f),V(.055f,.216f,.032f));
                    b.Oval(0xf6b347,V(0,.261f,s*.407f),V(.047f,.047f,.014f),sides:10);
                }
            } else if(item==Item.Spring) {
                b.Post(0x756977,V(0,0,0),V(0,.128f,0),.431f,.364f,18);
                b.Post(0xd9ab90,V(0,.116f,0),V(0,.37f,0),.239f,.132f,16);
                b.Post(0xf0cd99,V(0,.36f,0),V(0,.58f,0),.144f,.491f,24);
                b.Post(0x54b8bf,V(0,.577f,0),V(0,.613f,0),.429f,.44f,24);
                b.Post(0x42777c,V(0,.61f,0),V(0,.876f,0),.135f,.059f);
                b.Oval(0xf4af4b,V(0,.902f,0),V(.091f,.091f,.091f));
                for(int i=0;i<6;i++) {
                    var q=Quaternion.Euler(0,60*i,0);
                    b.Sweep(0x19ce6e6,V(0,.937f,0),q*V(0,1.184f,.18f),q*V(0,.862f,.29f),q*V(0,.591f,.33f),q*Vector3.right,.014f,.016f);
                }
            } else {
                for(int sign=-1;sign<=1;sign+=2) b.Box(0x855044,V(.399f*sign,.883f,0),V(.093f,1.79f,.092f));
                for(int j=0;j<6;j++) b.Box(0xdca067,V(0,.17f+.29f*j,0),V(.867f,.042f,.048f));
                for(int k=0;k<38;k++) {
                    float f=k*.55f;
                    var p=V(.345f*Mathf.Sin(f),.155f+k*.044f,.091f*Mathf.Cos(f));
                    b.Oval(k%2==0?0x3e8351:0x81b54e,p,V(.147f,.072f,.096f),k*13,0,k*37,9);
                    if(k%3==0) {
                        var center=p+V(.053f,.047f,.063f);
                        for(int i=0;i<5;i++) b.Oval(k%2==0?0xff94a6:0xdb3e61,center+V(.066f*Mathf.Sin(i*1.257f),.066f*Mathf.Cos(i*1.257f),0),V(.056f,.053f,.036f),sides:8);
                        b.Oval(0xffdd85,center+Vector3.forward*.025f,V(.044f,.044f,.029f),sides:10);
                    }
                }
            }
        }

        // Models can also appear in the catalog or a move preview without a registered lot object.
        internal sealed class Display : MonoBehaviour {
            private PropertyObject site;
            private Transform plant;
            private int shown=-1;
            private float refresh;
            private void LateUpdate() {
                if(Time.unscaledTime<refresh) return;
                refresh=Time.unscaledTime+.28f;
                if(!site) site=GetComponentInParent<PropertyObject>();
                if(!site || site.preset==null || site.preset.guid!=Box || !PropertyController.Property) return;
                int seed=Variety(site);
                int water=Watered(site);
                if(water>=0 && site.data.GetInt(Water,-1)<0) site.data.Put(Water,water);
                int phase=Stage(site), code=seed*10+phase;
                if(shown==code) return;
                shown=code;
                if(plant) Destroy(plant.gameObject);
                if(seed>0) plant=Part(transform,"Plot "+code,Vector3.zero,b=>PlantModel(b,seed,phase));
                var collider=GetComponentInChildren<BoxCollider>();
                if(collider) {
                    float height=phase<=1?.51f:phase==2?.65f:.938f;
                    var dim=collider.size; dim.y=height; collider.size=dim;
                    collider.center=Vector3.up*height*.5f;
                }
            }
        }
    }
}

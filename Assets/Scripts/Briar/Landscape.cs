using System.Collections.Generic;
using System.Linq;
using Controllers.Playmode;
using Controllers.Singletons;
using Model.Property;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Briar.Carve;

namespace Briar {
    public sealed class Landscape : MonoBehaviour, ITool {
        // Terrain IDs are stored directly in TerrainTileData.type.
        public const int Soil=34101, Sand=34102, Clover=34103, Pool=34104, Lilies=34105;
        private const int Slate=34106, Tile=34107, Pavilion=34108;
        private Property lot;
        private readonly Dictionary<int,Material> materials = new Dictionary<int,Material>();
        private readonly Dictionary<TerrainTile,Material> originals = new Dictionary<TerrainTile,Material>();
        private readonly Dictionary<TerrainTile,GameObject> lilies = new Dictionary<TerrainTile,GameObject>();
        private readonly Dictionary<TerrainTile,GameObject> banks = new Dictionary<TerrainTile,GameObject>();
        private readonly Dictionary<Roof,GameObject> covers = new Dictionary<Roof,GameObject>();
        private GameObject marker;
        private Button viewButton, lightButton;
        private Text notice;
        private float hideAt;
        private Brush brush;
        private Vector2Int? start;
        private bool erase;
        public bool RoofsVisible { get; private set; }
        public static bool IsWater(int type) => type==Pool || type==Lilies;

        private class Brush : CatalogItem {
            internal readonly int id;
            internal Brush(int id,string name,int price,ObjectCategory group,string description)
                : base(name,description,price,group) { this.id=id; }
            public override Texture[] GetPreviewTextures() => new Texture[] { Sample(id) };
        }

        public static List<CatalogItem> Menu(ObjectCategory category) {
            var list = new List<CatalogItem>();
            const string ground="Drag on clear grass. Ctrl and drag to restore grass.";
            const string water="Drag on open land. Ponies walk around ponds. Ctrl and drag to drain.";
            const string roof="Drag a rectangle across a building. Press R to look inside. Ctrl and click to remove.";
            if (category==ObjectCategory.Terrain) {
                list.Add(new Brush(Soil,"Garden soil",2,category,ground));
                list.Add(new Brush(Sand,"Warm sand",3,category,ground));
                list.Add(new Brush(Clover,"Clover lawn",3,category,ground));
            } else if (category==ObjectCategory.Water) {
                list.Add(new Brush(Pool,"Clear pond",8,category,water));
                list.Add(new Brush(Lilies,"Water lilies",12,category,water));
            } else if (category==ObjectCategory.Roofs) {
                list.Add(new Brush(Slate,"Slate roof",8,category,roof));
                list.Add(new Brush(Tile,"Clay roof",9,category,roof));
                list.Add(new Brush(Pavilion,"Lantern pavilion",12,category,roof));
            }
            return list;
        }

        private static readonly Dictionary<int,Texture2D> Samples = new Dictionary<int,Texture2D>();
        private static Texture2D Sample(int id) {
            if (Samples.TryGetValue(id,out var existing) && existing) return existing;
            var t=new Texture2D(96,96,TextureFormat.RGB24,true);
            var pixels=new Color32[96*96];
            var rand=new System.Random(id);
            for (int y=0;y<96;y++) for (int x=0;x<96;x++) {
                int rgb=id==Soil?0x976247:id==Sand?0xecc17a:id==Clover?0x75b448:
                    id==Slate?0x427888:id==Tile?0xd0633c:id==Pavilion?0x287a76:0x369ea9;
                int d=rand.Next(-16,17);
                if (id==Slate || id==Tile || id==Pavilion) {
                    if (y%16<2 || (x+y/16*16)%32<2) d-=35;
                    if (y%16==3) d+=29;
                    if (id==Pavilion && (x-48)*(x-48)+(y-48)*(y-48)<184) rgb=0xffd269;
                } else if (IsWater(id)) {
                    d=(int)(8*Mathf.Sin(x*.13f+y*.34f))+d/3;
                    if (y%24==4 && (x+y/24*21)%48<22) rgb=0x9fe0dd;
                    if (id==Lilies && (x-49)*(x-49)+(y-48)*(y-48)<710)
                        rgb=(x-45)*(x-45)+(y-53)*(y-53)<151?0xffabbb:0x489e56;
                } else if (rand.Next(36)==0) d+=18;
                pixels[y*96+x]=new Color32((byte)Mathf.Clamp((rgb>>16)+d,0,255),
                    (byte)Mathf.Clamp(((rgb>>8)&255)+d,0,255),(byte)Mathf.Clamp((rgb&255)+d,0,255),255);
            }
            t.SetPixels32(pixels);
            t.Apply(true,true);
            Samples[id]=t;
            return t;
        }

        internal void Load(Property property,RoofData[] roofs) {
            lot=property;
            OrchardLane.Surround(lot);
            if(Market.Present(lot)) gameObject.AddComponent<MarketStreet>().Build(lot);
            foreach(TerrainTile tile in lot.terrainTiles)
                if(tile && tile.type>=Soil && tile.type<=Lilies) Paint(tile,tile.type);
            foreach(TerrainTile tile in lot.terrainTiles)
                if(tile && IsWater(tile.type)) UpdateBank(tile);
            if(roofs!=null) foreach(var data in roofs) {
                var roof=new Roof(data);
                lot.roofs.Add(roof);
                if (Valid(Area(roof)) && roof.skin>=0 && roof.skin<=2) AddCover(roof);
            }
        }

        private void Start() {
            viewButton=Control(NeedArt.Tool.Roof,"Roof view",-182,Toggle);
            lightButton=Control(NeedArt.Tool.Clock,"Clock  L",-350,CycleLight);
            gameObject.AddComponent<Firelight>();
            gameObject.AddComponent<Atmosphere>();
            gameObject.AddComponent<Skies>();
            gameObject.AddComponent<Soundscape>();
            gameObject.AddComponent<GardenFlight>();
            Control(NeedArt.Tool.Voice,"Voice  V",-518,PreviewVoice);
            var journal=gameObject.AddComponent<SkillsDesk>();
            journal.Initialize(Control(NeedArt.Tool.Skills,"Skills  K",-686,journal.Toggle));
            Control(NeedArt.Tool.Save,"Save  F5",-14,QuickSave);
            var controls=gameObject.AddComponent<HearthHud>();
            if(Market.Present(lot)) {
                Control(NeedArt.Tool.Market,"Market  N",-854,controls.VisitMarket);
                Control(NeedArt.Tool.Kitchen,"Kitchen  U",-1022,controls.OpenKitchen);
            }
            var panel=new GameObject("Garden feedback",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(HUDController.Instance.transform,false);
            panel.color=new Color32(20,46,99,243);
            panel.raycastTarget=false;
            var rect=panel.rectTransform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(560,48);
            rect.anchoredPosition=new Vector2(0,-75);
            UI.PlaceholderHud.Label(panel,"Ready");
            notice=panel.GetComponentInChildren<Text>();
            panel.gameObject.SetActive(false);
            ShowRoofs(false);
        }

        private Button Control(NeedArt.Tool tool,string caption,float right,UnityEngine.Events.UnityAction action) {
            var button=new GameObject(caption,typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<Button>();
            button.targetGraphic=button.GetComponent<Image>();
            var rect=button.image.rectTransform;
            rect.SetParent(HUDController.Instance.transform,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
            rect.sizeDelta=new Vector2(158,46);
            rect.anchoredPosition=new Vector2(right,-14);
            UI.PlaceholderHud.Style(button);
            UI.PlaceholderHud.Label(button,caption);
            var title=button.GetComponentInChildren<Text>();
            title.rectTransform.offsetMin=new Vector2(39,1);
            title.rectTransform.offsetMax=new Vector2(-4,-1);
            title.horizontalOverflow=HorizontalWrapMode.Wrap;
            title.resizeTextMaxSize=19;
            var badge=new GameObject("Icon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            badge.transform.SetParent(rect,false);
            badge.rectTransform.anchorMin=badge.rectTransform.anchorMax=new Vector2(0,.5f);
            badge.rectTransform.sizeDelta=new Vector2(32,32);
            badge.rectTransform.anchoredPosition=new Vector2(23,0);
            badge.raycastTarget=false;
            badge.sprite=NeedArt.Badge(tool);
            button.onClick.AddListener(action);
            return button;
        }

        private void Update() {
            if (notice && Time.unscaledTime>=hideAt) notice.transform.parent.gameObject.SetActive(false);
            if (!Application.isFocused) { Cancel(); return; }
            var focus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (focus && focus.GetComponent<InputField>()) return;
            if (Input.GetKeyDown(KeyCode.V)) PreviewVoice();
            if (Input.GetKeyDown(KeyCode.L)) CycleLight();
            if (Input.GetKeyDown(KeyCode.R)) Toggle();
            if (Input.GetKeyDown(KeyCode.F5)) QuickSave();
        }

        private void PreviewVoice() {
            if(AudioListener.volume<=0) { Say("Press M to turn the sound back on."); return; }
            var actor=HouseholdController.Instance.selectedPony;
            if(!actor) { Say("Select a pony in Live mode first."); return; }
            if(actor.TryGetComponent<OrchardVoice>(out var voice) && !voice.Greet())
                Say(actor.ponyName+" is busy. Try a greeting in a moment.");
        }

        private void CycleLight() {
            var cycle=Assets.Scripts.Controllers.DayCycleController.Instance;
            if(!cycle) return;
            cycle.NextLight();
            UI.PlaceholderHud.Label(lightButton,cycle.Caption);
            Say(cycle.Preview==0 ? "Following the household clock" : "Lighting preview   /   Household time is unchanged");
        }

        private void QuickSave() {
            if(start.HasValue || Input.GetMouseButton(0) || ToolController.Instance.buyTool.IsMoving) {
                Say("Finish placing the item before saving."); return;
            }
            try {
                PropertyController.Instance.SaveProperty();
                Say("Saved   /   "+lot.propertyName);
                SoundController.Instance.PlaySound(SoundType.QueueAdded);
            } catch (System.Exception ex) {
                Debug.LogException(ex);
                Say("Save failed. Check free space and the save folder.");
            }
        }

        private void Say(string message) {
            if (!notice) return;
            notice.text=message;
            notice.transform.parent.gameObject.SetActive(true);
            hideAt=Time.unscaledTime+2.6f;
        }

        private void Toggle() {
            if (covers.Count==0) { Say("Choose Build and Roof to add a roof."); return; }
            ShowRoofs(!RoofsVisible);
        }

        public void ShowRoofs(bool show) {
            RoofsVisible = show && covers.Count>0;
            foreach(var roof in covers.Values) roof.SetActive(RoofsVisible);
            if(viewButton) UI.PlaceholderHud.Label(viewButton,RoofsVisible ? "Hide roof  R" : "Show roof  R");
        }

        private void Paint(TerrainTile tile,int id) {
            var renderer=tile.model.GetComponent<MeshRenderer>();
            if(!originals.ContainsKey(tile)) originals.Add(tile,renderer.sharedMaterial);
            tile.type=id;
            if(lilies.TryGetValue(tile,out var old)) { Destroy(old); lilies.Remove(tile); }
            if(id==0) {
                renderer.sharedMaterial=originals[tile];
                originals.Remove(tile);
                return;
            }
            int key=IsWater(id)?Pool:id;
            if(!materials.TryGetValue(key,out var mat)) {
                mat=new Material(Resources.Load<Shader>("BriarMeadow")) {mainTexture=Sample(key)};
                mat.SetFloat("_Brook",IsWater(id)?1:-1);
                materials.Add(key,mat);
            }
            renderer.sharedMaterial=mat;
            if(id==Lilies) {
                var pads=Part(tile.transform,"Pond lilies",V(.5f,.023f,.5f),b=>{
                    for (int j=0;j<3;j++) {
                        var center=V(j==0?-.148f:.193f,0,j==0?0:j==1?.175f:-.142f);
                        float r=j==0?.211f:.127f;
                        b.Post(0x67a752,center,center+Vector3.up*.016f,r,r,14);
                        if(j==0) for(int i=0;i<8;i++) {
                            var q=Quaternion.Euler(0,45*i,0);
                            b.Oval(i%2==0?0xff90a4:0xffe6df,center+q*V(0,.068f,.058f),V(.047f,.029f,.091f),-32,i*45,0,10);
                        }
                    }
                    b.Oval(0xffcc48,V(-.148f,.093f,0),V(.049f,.052f,.049f),sides:10);
                });
                pads.localRotation=Quaternion.Euler(0,(tile.TilePosition.x*75+tile.TilePosition.y*43)%360,0);
                lilies[tile]=pads.gameObject;
            }
        }

        private static RectInt Area(Roof r) => new RectInt(r.x1,r.y1,r.x2-r.x1+1,r.y2-r.y1+1);

        private void UpdateBank(TerrainTile tile) {
            if(banks.TryGetValue(tile,out var old)) { Destroy(old); banks.Remove(tile); }
            if(!IsWater(tile.type)) return;
            var p=tile.TilePosition;
            bool Dry(int x,int y) => x<0 || y<0 || x>=lot.TerrainWidth || y>=lot.TerrainHeight ||
                !IsWater(lot.GetTerrainTile(x,y).type);
            int sides=(Dry(p.x,p.y+1)?1:0) | (Dry(p.x+1,p.y)?2:0) |
                (Dry(p.x,p.y-1)?4:0) | (Dry(p.x-1,p.y)?8:0);
            if(sides==0) return;
            banks[tile]=Part(tile.transform,"Brook stones "+sides,V(.5f,.023f,.5f),b=>{
                for(int s=0;s<4;s++) {
                    if((sides&(1<<s))==0) continue;
                    var q=Quaternion.Euler(0,90*s,0);
                    for(int i=0;i<5;i++) {
                        var center=q*V(i*.2f-.402f,0,.457f+.024f*Mathf.Sin(s+32*i));
                        b.Oval(i%3==0?0xc0ad87:i%2==0?0x899e66:0x95816e,center,
                            V(.131f,.051f+.024f*(i%3),.084f),yaw:90*s,sides:8);
                    }
                    for(int j=-1;j<=1;j++) {
                        var p0=q*V(-.27f+j*.059f,0,.4f);
                        b.Post(j==0?0x477745:0x8db642,p0,p0+q*V(j*.071f,j==0?.305f:.221f,-.062f),.036f,.004f,6);
                    }
                }
            }).gameObject;
        }
        private bool Valid(RectInt r) => r.width>0 && r.height>0 && r.x>=0 && r.y>=0 &&
            r.xMax<=lot.TerrainWidth && r.yMax<=lot.TerrainHeight;

        private void AddCover(Roof roof) {
            RectInt r=Area(roof);
            var cover=Part(transform,$"Cottage roof {r.width}x{r.height}/{roof.skin}",
                V(r.center.x,2.52f,r.center.y),b=>DrawRoof(b,r.width,r.height,roof.skin));
            cover.gameObject.SetActive(RoofsVisible);
            covers[roof]=cover.gameObject;
        }

        private static void DrawRoof(Carve b,int w,int d,int skin) {
            float run=d*.5f+.18f, rise=Mathf.Clamp(d*.24f,.62f,2.44f);
            float slope=Mathf.Sqrt(run*run+rise*rise);
            float tilt=Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
            int color=skin==0?0x376779:skin==1?0xbd593f:0x286864;
            int trim=skin==0?0x5790a0:skin==1?0xea865a:0x42917f;
            int courses=Mathf.Clamp(Mathf.CeilToInt(slope/.38f),2,18);
            for(int s=-1;s<=1;s+=2) {
                for(int i=0;i<courses;i++) {
                    float t=(i+.5f)/courses;
                    var center=V(0,rise*(1-t),s*t*run);
                    b.Box(i%4==0?trim:color,center,
                        V(w+.39f,.104f,slope/courses+.05f),.021f,pitch:s*tilt);
                    // Stagger the joints, with a small lip at the foot of every course.
                    var q=Quaternion.Euler(s*tilt,0,0);
                    b.Box(trim,center+q*V(0,.053f,s*(slope/courses*.5f-.012f)),
                        V(w+.365f,.023f,.038f),.007f,pitch:s*tilt);
                    int count=Mathf.Clamp(w+1,3,11);
                    for(int j=1;j<count;j++) {
                        float x=(w+.32f)*((j-(i%2)*.5f)/count-.5f);
                        b.Box(0x244047,center+q*V(x,.052f,0),
                            V(.014f,.01f,slope/courses-.048f),.003f,pitch:s*tilt);
                    }
                }
                b.Box(0x613830,V(0,-.038f,s*run),V(w+.45f,.13f,.138f));
                for (int j=0;j<12;j++) {
                    float t=(j+.5f)/12;
                    b.Box(0xe4b67f,V(s*(w*.5f-.026f),rise*t-.025f,0),
                        V(.103f,rise/12+.012f,2*run*(1-t)),.006f);
                }
                for(int side=-1;side<=1;side+=2)
                    b.Box(0xffde9b,V(s*(w*.5f+.18f),rise*.5f-.023f,side*run*.5f),
                        V(.113f,.159f,slope+.091f),.024f,pitch:side*tilt);
                float radius=Mathf.Min(.39f,rise*.23f);
                var eye=V(s*w*.5f,rise*.389f,0);
                var outward=Vector3.right*s;
                b.Post(0x7d4639,eye,eye+outward*.086f,radius,radius,24);
                b.Post(0x1ffda79,eye+outward*.085f,eye+outward*.102f,radius*.79f,radius*.79f,24);
                b.Box(0x814537,eye+outward*.107f,V(.051f,radius*1.65f,.044f));
                b.Box(0x814537,eye+outward*.107f,V(.051f,.044f,radius*1.65f));
            }
            if(skin==2) OrchardLane.Veranda(b,w,d);
            b.Box(trim,V(0,rise+.047f,0),V(w+.482f,.133f,.255f),.06f);
            if (w>=4 && d>=4) {
                var p=V(w*.26f,rise*.7f,-.21f*run);
                b.Box(0xa6523a,p+V(0,.37f,0),V(.51f,1.3f,.53f));
                b.Box(0x643a32,p+V(0,1.048f,0),V(.623f,.131f,.641f));
                b.Box(0x30222b,p+V(0,1.115f,0),V(.392f,.019f,.399f),.006f);
            }
        }

        private bool OpenGround(RectInt region) {
            foreach(var p in region.allPositionsWithin) {
                if(lot.GetFloorTile(p.x,p.y)) return false;
                var type=lot.GetTerrainTile(p).type;
                if(type!=0 && (type<Soil || type>Lilies)) return false;
            }
            return !lot.propertyObjects.Values.Any(obj=>obj.GetOccupiedTiles().Any(region.Contains))
                && !lot.ponies.Values.Any(pony=>region.Contains(pony.TilePosition));
        }

        // Validate the entire stroke before touching the world or billing the household.
        public bool Apply(CatalogItem item, RectInt region, bool remove) {
            if(!(item is Brush choice) || !Valid(region)) return false;
            bool roof=choice.category==ObjectCategory.Roofs;
            int cost=0;
            if(roof) {
                if(remove) {
                    var existing=covers.Keys.FirstOrDefault(r=>Area(r).Contains(region.min));
                    if(existing==null) return false;
                    Destroy(covers[existing]);
                    covers.Remove(existing);
                    lot.roofs.Remove(existing);
                    ShowRoofs(RoofsVisible);
                    return true;
                }
                if(region.width<2 || region.height<2 || region.width>32 || region.height>32
                    || lot.roofs.Any(r=>Area(r).Overlaps(region))) return false;
                cost=choice.price*region.width*region.height;
            } else {
                if(!OpenGround(region)) return false;
                foreach(var p in region.allPositionsWithin)
                    if(!remove && lot.GetTerrainTile(p).type!=choice.id) cost+=choice.price;
            }
            var bank=MoneyController.Instance;
            if(!bank.CanAfford(cost)) return false;
            if (roof) {
                var cover=new Roof(region.xMin,region.yMin,region.xMax-1,region.yMax-1,2,
                    choice.id==Tile?1:choice.id==Pavilion?2:0);
                lot.roofs.Add(cover);
                AddCover(cover);
                ShowRoofs(true);
            } else {
                foreach(var p in region.allPositionsWithin) {
                    var tile=lot.GetTerrainTile(p);
                    int type=remove?0:choice.id;
                    if (tile.type!=type) Paint(tile,type);
                }
                // Refresh the changed strip of shoreline on both sides of the stroke.
                for(int y=Mathf.Max(0,region.yMin-1);y<=Mathf.Min(lot.TerrainHeight-1,region.yMax);y++)
                    for(int x=Mathf.Max(0,region.xMin-1);x<=Mathf.Min(lot.TerrainWidth-1,region.xMax);x++)
                        UpdateBank(lot.GetTerrainTile(x,y));
            }
            if(cost>0) bank.ChangeFunds(-cost);
            return true;
        }

        public void UpdateTool(Vector3 position,Vector2Int tile) {
            if(brush==null || !Application.isFocused) return;
            if(Input.GetKeyDown(KeyCode.Escape)) { Cancel(); brush=null; return; }
            if(Input.GetMouseButton(1)) { Cancel(); return; }
            if(tile.x<0 || tile.y<0) {
                if(!Input.GetMouseButton(0)) Cancel();
                if(marker) marker.SetActive(false);
                return;
            }
            if(Input.GetMouseButtonDown(0)) {
                start=tile;
                erase=Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            }
            var a=start??tile;
            var region=new RectInt(Vector2Int.Min(a,tile),Vector2Int.Max(a,tile)-Vector2Int.Min(a,tile)+Vector2Int.one);
            if(!marker) {
                marker=new GameObject("Plot preview");
                marker.transform.SetParent(transform,false);
                for(int i=0;i<4;i++) {
                    var rail=Part(marker.transform,"Plot edge",Vector3.zero,
                        b=>b.Box(0x1ffcb62,Vector3.zero,V(1,.025f,.045f),.008f));
                    rail.localRotation=Quaternion.Euler(0,90*i,0);
                }
            }
            marker.SetActive(true);
            marker.transform.position=V(region.center.x,.043f,region.center.y);
            for(int i=0;i<4;i++) {
                var rail=marker.transform.GetChild(i);
                rail.localPosition=rail.localRotation*V(0,0,(i%2==0?region.height:region.width)*.5f);
                rail.localScale=V(i%2==0?region.width:region.height,1,1);
            }
            if(!start.HasValue || !Input.GetMouseButtonUp(0)) return;
            bool ok=Apply(brush,region,erase);
            if(!ok) Say(brush.category==ObjectCategory.Roofs ?
                "Use a free area from 2 x 2 to 32 x 32. Check your funds." : "Choose clear ground and check your funds.");
            SoundController.Instance.PlaySound(ok?SoundType.PlaceFloor:SoundType.Deny);
            Cancel();
        }

        private void Cancel() { start=null; if(marker) marker.SetActive(false); }
        public void OnCatalogSelect(CatalogItem item,int skin) {
            Cancel();
            brush=item as Brush;
            if(brush!=null) {
                ShowRoofs(brush.category==ObjectCategory.Roofs);
                Say(brush.name+"   /   Drag to place   /   Ctrl to remove");
            }
        }
        public void Enable() { Cancel(); }
        public void Disable() { Cancel(); brush=null; }
        private void OnDestroy() {
            foreach(var mat in materials.Values) Destroy(mat);
        }
    }
}

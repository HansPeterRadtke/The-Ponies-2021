using System.Linq;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Controllers.Singletons;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Briar.SkillsDesk;

namespace Briar {
    public sealed partial class HearthHud : MonoBehaviour {
        private static readonly Color32 Ink=OrchardUI.Slate, Deep=OrchardUI.Rail,
            Tile=OrchardUI.Switch, Select=OrchardUI.Selected,
            Mint=OrchardUI.Green, Cream=OrchardUI.White,
            Gold=OrchardUI.Amber, Blush=new Color32(255,132,112,255), Dim=OrchardUI.Sky;
        private const float Width=1840, Height=235;
        private const TextAnchor Mid=TextAnchor.MiddleCenter;
        private HUDController hud;
        private SkillsDesk desk;
        private Skies sky;
        private RectTransform canvas,strip,basePanel,journal;
        private CanvasGroup screen;
        private Text clock,cash,weather,caption,advice,mood,summary,friend,activeName,progress;
        private Text personality,bonus,friendship,targets,closetTitle,styleName;
        private Image sun;
        private Button follow,walls,tend,prize;
        private RawImage portrait;
        private readonly Image[] bars=new Image[8];
        private readonly Text[] values=new Text[8];
        private readonly Button[] speeds=new Button[4],faces=new Button[2],plans=new Button[3];
        private readonly RawImage[] heads=new RawImage[2];
        private readonly Pony[] members=new Pony[2];
        private readonly Text[] tags=new Text[2];
        private readonly Button[] outfits=new Button[6],dyes=new Button[6],tabs=new Button[3];
        private RectTransform diary,style,shop;
        private HudPanel catalogMode=HudPanel.None;
        private Pony last;
        private float refresh;
        private int page;
        private bool capturing;
        private string photoNote;
        private float hideNote;
        public bool Photo { get; private set; }
        public bool Following { get; private set; }
        public bool Open => journal && journal.gameObject.activeSelf;
        private Pony Actor => HouseholdController.Instance.selectedPony;
        private Text T(Transform p,string s,float x,float y,float w,float h,int size,Color color,bool bold=true,TextAnchor anchor=TextAnchor.MiddleLeft)
            => desk.Label(p,s,x,y,w,h,size,color,bold,anchor);
        private Button B(Transform p,string name,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction click)
            => desk.Action(p,name,text,x,y,w,h,()=>{click();refresh=0;});
        private static RawImage Picture(Transform parent,int x,int y,int size) {
            var photo=Box(parent,"Portrait",x,y,size,size).gameObject.AddComponent<RawImage>();
            photo.raycastTarget=false;
            return photo;
        }
        private static void Portrait(RawImage dest,Pony pony) {
            if(pony && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null &&
               pony.TryGetComponent<MeadowPony>(out var rig)) dest.texture=rig.Portrait();
        }
        private static Color Gauge(float value) => value<.28f?Outfits.RGB(Outfits.Coral):value<.44f?Outfits.RGB(Outfits.Honey):Mint;
        private static void Anchored(RectTransform r,Vector2 point) { r.anchorMin=r.anchorMax=r.pivot=point; r.anchoredPosition=Vector2.zero; }
        private void Start() {
            desk=GetComponent<SkillsDesk>();
            sky=GetComponent<Skies>();
            hud=HUDController.Instance;
            canvas=(RectTransform)hud.transform;
            if(!hud.labelPlaceholderControls || PropertyController.Property.household==null) {enabled=false;return;}
            screen=hud.gameObject.AddComponent<CanvasGroup>();
            basePanel=Box(canvas,"Household dashboard",0,0,1,Height);
            Anchored(basePanel,new Vector2(.5f,0));
            var backdrop=basePanel.gameObject.AddComponent<Image>();
            backdrop.color=Deep;
            strip=Box(basePanel,"Live controls",0,0,Width,Height);
            Anchored(strip,new Vector2(.5f,0));
            Chip(strip,"Top highlight",0,1,Width,2,Outfits.Ice);
            Chip(strip,"Top rail",0,4,Width,4,Outfits.Indigo);
            Chip(strip,"Foot rail",0,227,Width,3,Outfits.Indigo);
            Paper(strip,"Time panel",12,13,300,210,Ink);
            clock=T(strip,"",24,20,147,35,25,Cream);
            cash=T(strip,"",166,20,133,35,25,Mint,true,TextAnchor.MiddleRight);
            var climate=B(strip,"Weather",null,23,60,277,42,sky.Cycle);
            sun=Paper(climate.transform,"Sky",9,4,34,34,Color.white);
            sun.type=Image.Type.Simple;
            weather=T(climate.transform,"",50,0,221,42,20,Cream);
            for(int i=0;i<4;i++) {
                int n=i;
                speeds[i]=B(strip,"Set speed "+n," ",23+i*70,110,66,42,()=>hud.SetSpeed(n));
            }
            B(strip,"Go buy","Buy",23,162,88,49,()=>hud.ActivatePanel((int)HudPanel.Buy));
            B(strip,"Go build","Build",116,162,88,49,()=>hud.ActivatePanel((int)HudPanel.Build));
            B(strip,"Go options","Options",209,162,90,49,()=>hud.ActivatePanel((int)HudPanel.Options));
            Paper(strip,"Camera panel",320,13,157,210,Ink);
            B(strip,"Zoom in","+",330,24,66,42,()=>hud.Zoom(1));
            B(strip,"Zoom out","-",400,24,66,42,()=>hud.Zoom(-1));
            B(strip,"Rotate left","<",330,72,66,42,()=>hud.Rotate(false));
            B(strip,"Rotate right",">",400,72,66,42,()=>hud.Rotate(true));
            walls=B(strip,"Cutaway"," ",330,120,136,42,()=>WallVisibilityController.Instance.ToggleWallVisibility());
            B(strip,"Photo mode","Photo   F8",330,168,136,43,()=>Photography(true));
            Paper(strip,"Residents",486,13,288,210,Ink);
            for(int i=0;i<2;i++) {
                int n=i;
                faces[i]=B(strip,"Resident "+i,null,496+136*i,23,131,141,()=>{
                    if(!members[n]) return;
                    if(members[n]==Actor) Center(); else HouseholdController.Instance.SetSelectedPony(members[n]);
                });
                heads[i]=Picture(faces[i].transform,14,2,104);
                tags[i]=T(faces[i].transform,"",4,104,123,31,20,Cream,true,Mid);
            }
            follow=B(strip,"Follow resident"," ",497,171,264,40,ToggleFollow);
            for(int i=0;i<8;i++) {
                int n=i;
                var cell=B(strip,"Care "+Care.Names[i],null,784+i%2*262,14+i/2*53,256,49,()=>Care.Help(Actor,n));
                Tint(cell,Ink);
                var sign=Paper(cell.transform,"Symbol",7,5,39,39,Color.white);
                sign.type=Image.Type.Simple;sign.sprite=NeedArt.Symbol(i);
                T(cell.transform,Care.Names[i],56,1,119,27,19,Cream);
                values[i]=T(cell.transform,"",178,1,64,27,18,Mint,true,TextAnchor.MiddleRight);
                Chip(cell.transform,"Gauge rim",54,29,189,15,0x849bcd);
                Chip(cell.transform,"Well",54,29,188,14,0x061232);
                bars[i]=Chip(cell.transform,"Value",56,31,122,10,Outfits.Green);
                for(int tick=1;tick<10;tick++)
                    Chip(cell.transform,"Mark",56+tick*18.4f,31,1,10,0x112450);
            }
            Paper(strip,"Day card",1311,13,516,210,Ink);
            Paper(strip,"Day header",1317,18,503,38,Deep);
            activeName=T(strip,"",1329,20,308,34,24,Cream);
            mood=T(strip,"",1635,21,172,33,20,Mint,true,TextAnchor.MiddleRight);
            caption=T(strip,"",1329,56,477,29,21,Gold);
            advice=T(strip,"",1329,87,477,40,19,Dim,false);
            progress=T(strip,"",1329,127,275,29,19,Cream);
            friend=T(strip,"",1573,127,233,29,18,Dim,true,TextAnchor.MiddleRight);
            var journalButton=B(strip,"Open journal","My day   J",1328,165,228,45,ToggleBook);
            Set(journalButton,"My day   J",Gold,Deep);
            B(strip,"Dress up","Style",1565,165,111,45,()=>Show(1));
            B(strip,"Study book","Skills",1685,165,124,45,desk.Toggle);
            MakeBook();
            MakeMarket();
            Layout();
        }

        // Use the unoccupied catalog area to lead into complete categories from either mode.
        private void Browse(HudPanel mode) {
            var catalog=CatalogController.Instance;
            bool available=(mode==HudPanel.Buy || mode==HudPanel.Build) && !catalog.catalogBar.gameObject.activeSelf;
            if(!available) { if(shop) shop.gameObject.SetActive(false); return; }
            if(!shop || mode!=catalogMode) {
                if(shop) Destroy(shop.gameObject);
                catalogMode=mode;
                shop=Box(canvas,"Shop collections",0,0,981,174);
                Anchored(shop,new Vector2(1,0));
                shop.anchoredPosition=new Vector2(-14,12);
                void Collection(int n,string label,string summary,ObjectCategory category,CottageKit.Item example) {
                    var item=FurniturePresets.Instance.GetFurniturePreset(CottageKit.Key(example));
                    if(item==null) return;
                    var button=B(shop,"Browse "+label,null,327*n,0,316,174,()=>catalog.OpenCatalog(category));
                    Tint(button,Ink);
                    var photo=Picture(button.transform,8,18,132);
                    if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                        photo.texture=item.GetPreviewTextures()[0];
                    T(button.transform,label,149,18,159,40,25,Gold);
                    T(button.transform,summary,149,62,155,60,18,Cream,false);
                    T(button.transform,"Browse   >",149,126,150,29,18,Mint);
                }
                Collection(0,"Garden","Grow food and sell crops",ObjectCategory.Gardening,CottageKit.Item.Planter);
                if(mode==HudPanel.Buy) {
                    Collection(1,"Studio","Explore six training tools",ObjectCategory.Misc,CottageKit.Item.Easel);
                    Collection(2,"Hearth","Make a cosy reading nook",ObjectCategory.Fireplaces,CottageKit.Item.Hearth);
                } else {
                    Collection(1,"Windows","Add light to a room",ObjectCategory.Windows,CottageKit.Item.Casement);
                    Collection(2,"Doors","Connect your rooms",ObjectCategory.Doors,CottageKit.Item.Passage);
                }
            }
            shop.gameObject.SetActive(true);
            float room=canvas.rect.width-(mode==HudPanel.Buy?719:877);
            shop.localScale=Vector3.one*Mathf.Clamp01(room/981);
        }

        private RectTransform mixer;
        private int channel;
        private readonly string[] parts={"Coat","Mane","Stripe","Scarf"};
        private readonly Button[] partButtons=new Button[4], swatches=new Button[Outfits.Swatches.Length];
        private readonly Image[] chip=new Image[4];
        private Text code;
        private Image sample;

        // Plain UI images bypass the scene's daylight, shadow and material tints.
        private static Image Chip(Transform parent,string name,float x,float y,float w,float h,int rgb) {
            var image=Box(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=Outfits.RGB(rgb);
            return image;
        }
        private void MakeMixer() {
            mixer=Box(journal,"Colour mixer",0,190,572,475);
            T(mixer,"Custom colors",21,0,320,41,23,Gold);
            B(mixer,"Back to presets","Back to style",364,0,186,41,()=>Show(1));
            for(int i=0;i<parts.Length;i++) {
                int k=i;
                int x=20+134*i;
                var b=B(mixer,"Tint "+parts[i],parts[i],x,53,128,56,()=>{channel=k;Refresh();});
                partButtons[i]=b;
                var label=b.GetComponentInChildren<Text>();
                label.rectTransform.sizeDelta=new Vector2(120,39);
                chip[i]=Chip(b.transform,"Current "+parts[i],9,38,110,10,0);
            }
            Paper(mixer,"Paint box",20,121,532,195,Deep);
            for(int i=0;i<swatches.Length;i++) {
                int rgb=Outfits.Swatches[i];
                var b=B(mixer,"Dye "+rgb.ToString("X6"),null,26+74*(i%7),127+61*(i/7),72,60,()=>{
                    Actor.life.Recolour(channel,rgb);
                    Refresh();
                });
                swatches[i]=b;
                Chip(b.transform,"sRGB",6,6,60,48,rgb);
            }
            sample=Chip(mixer,"Active color",22,332,58,43,0);
            code=T(mixer,"",96,328,280,52,22,Cream);
            B(mixer,"Reset one","Reset color",383,329,167,48,()=>Actor.life.Recolour(channel,0));
            B(mixer,"Reset all","Reset all colors",21,390,219,55,()=>Actor.life.ResetColours());
            var done=B(mixer,"Finish colors","Done",390,390,160,55,()=>Show(1));
            Set(done,"Done",Gold,Deep);
            T(mixer,"F5 saves the household, including your colors.",22,450,528,29,17,Dim,false);
            mixer.gameObject.SetActive(false);
        }

        private void RefreshMixer(HomeLife life) {
            int active=life.Colour(channel);
            for(int i=0;i<parts.Length;i++) {
                bool on=i==channel;
                Set(partButtons[i],parts[i],on?Gold:Tile,on?Deep:Cream);
                chip[i].color=Outfits.RGB(life.Colour(i));
            }
            for(int i=0;i<swatches.Length;i++)
                Tint(swatches[i],Outfits.Swatches[i]==active?Gold:Tile);
            sample.color=Outfits.RGB(active);
            code.text=parts[channel]+"     #"+active.ToString("X6");
        }

        private void MakeBook() {
            var edge=Paper(canvas,"Resident journal",0,0,572,675,Gold);
            edge.raycastTarget=true;
            journal=edge.rectTransform;
            Anchored(journal,Vector2.one);
            journal.anchoredPosition=new Vector2(-14,-78);
            Paper(journal,"Ink",2,2,568,671,Ink);
            Paper(journal,"Portrait well",16,16,104,104,Select);
            portrait=Picture(journal,17,17,102);
            closetTitle=T(journal,"",137,18,341,39,28,Cream);
            summary=T(journal,"",138,57,364,31,19,Mint);
            friendship=T(journal,"",138,87,404,28,17,Dim);
            B(journal,"Close day book","X",510,17,44,43,CloseBook);
            for(int i=0;i<3;i++) {
                int n=i;
                tabs[i]=B(journal,"Journal page "+i," ",18+i*180,134,174,46,()=>Show(n));
            }
            diary=Box(journal,"Daily wishes",0,190,572,475);
            style=Box(journal,"Wardrobe",0,190,572,475);
            T(diary,"Today's wishes",22,0,258,37,24,Gold);
            targets=T(diary,"",270,0,279,37,19,Dim,true,TextAnchor.MiddleRight);
            for(int i=0;i<3;i++) {
                int n=i;
                plans[i]=B(diary,"Wish "+i," ",20,44+i*54,532,48,()=>Care.Wish(Actor,n));
            }
            prize=B(diary,"Collect"," ",20,213,532,47,()=>Actor.life.Claim());
            T(diary,"Household",22,278,275,34,22,Gold);
            tend=B(diary,"Tend box"," ",280,274,272,42,()=>Actor.life.AutoTend=!Actor.life.AutoTend);
            T(diary,"Auto tend sows berries and waters dry boxes with full free will. You choose when to pick the crop.",23,321,523,57,18,Dim,false);
            T(diary,"Click a need to queue help. Meals at the icebox cost $10. Click the selected portrait to centre the camera.",23,382,522,56,18,Cream,false);
            T(diary,"Tab   Switch pony          P   Pause          F8   Photo",23,440,523,26,17,Mint);
            styleName=T(style,"",21,0,322,37,21,Gold);
            var custom=B(style,"Mix colors","Mix colors",364,0,186,37,()=>{channel=0;Show(3);});
            Set(custom,"Mix colors",Gold,Deep);
            MakeMixer();
            for(int i=0;i<6;i++) {
                int k=i;
                int x=20+(i%3)*179,y=i/3*48;
                dyes[i]=B(style,"Palette "+i," ",x,42+y,173,43,()=>{if(k==Actor.life.Palette) Actor.life.ResetColours(); else Actor.life.Dress(k,Actor.life.Accessory);});
                outfits[i]=B(style,"Wear "+i," ",x,186+y,173,43,()=>Actor.life.Dress(Actor.life.Palette,k));
            }
            T(style,"Accessories",21,146,532,34,23,Gold);
            T(style,"Temperament",21,291,532,33,23,Gold);
            B(style,"Previous trait","<",20,331,60,47,()=>Trait(-1));
            B(style,"Next trait",">",491,331,60,47,()=>Trait(1));
            personality=T(style,"",86,331,400,47,24,Mint,true,Mid);
            bonus=T(style,"",23,387,527,51,19,Cream,false);
            T(style,"Changes apply now. Press F5 to save your household.",22,441,529,27,17,Dim);
            MakeRoutine();
            journal.gameObject.SetActive(false);
        }

        private void Trait(int amount) {
            int n=HomeLife.Names.Length;
            Actor.life.Nature=(Temperament)(((int)Actor.life.Nature+n+amount)%n);
        }
        private void Layout() {
            float scale=Mathf.Min(canvas.rect.width/Width,canvas.rect.height/860f);
            strip.localScale=Vector3.one*scale;
            basePanel.sizeDelta=new Vector2(canvas.rect.width,Mathf.Max(230,Height*scale));
            // The whole strip is aligned to the bottom, leaving the lot clear above it.
            journal.localScale=Vector3.one*Mathf.Clamp((canvas.rect.height-97-basePanel.sizeDelta.y)/675,.48f,1);
        }
        public void CloseBook() { if(journal) journal.gameObject.SetActive(false); }
        private void ToggleBook() { if(Open) CloseBook(); else Show(0); }
        private void Show(int tab) {
            if(!Actor) return;
            CloseMarket(true);
            desk.Close();page=tab;
            journal.gameObject.SetActive(true);
            diary.gameObject.SetActive(tab==0);
            style.gameObject.SetActive(tab==1);
            mixer.gameObject.SetActive(tab==3);
            routine.gameObject.SetActive(tab==2);
            Refresh();
        }
        private void Center() {
            var holder=CameraController.Instance.holder;
            var p=Actor.transform.position;
            holder.position=new Vector3(p.x,holder.position.y,p.z);
        }
        private void ToggleFollow() {
            Following=!Following;
            if(Following) Center();
        }
        public void Photography(bool active) {
            if(Photo==active) return;
            Photo=active;
            screen.alpha=active?0:1;
            screen.blocksRaycasts=screen.interactable=!active;
            if(Actor) Actor.indicator.SetActive(!active);
            if(active) {
                CloseBook();
                desk.Close();
                photoNote="F9   Save photo      /      F8 or Esc   Back to Live";
                hideNote=Time.unscaledTime+3;
            }
        }

        private void OnGUI() {
            if(!Photo || capturing || Time.unscaledTime>=hideNote) return;
            GUI.Box(new Rect(Screen.width*.5f-222,20,444,28),photoNote);
        }

        // Capture just the rendered scene, including the current weather and camera framing.
        internal System.Collections.IEnumerator SavePhoto(string folder) {
            if(capturing || !Photo) yield break;
            capturing=true;
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try {
                if(!Photo) yield break;
                frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                frame.Apply();
                System.IO.Directory.CreateDirectory(folder);
                var name="Orchard-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png";
                var path=System.IO.Path.Combine(folder,name);
                byte[] png=frame.EncodeToPNG();
                using(var output=System.IO.File.Open(path,System.IO.FileMode.CreateNew))
                    output.Write(png,0,png.Length);
                photoNote="Saved to Pictures / Briar Cottage     •     Esc to return";
            } catch(System.Exception e) {
                Debug.LogWarning("Photo could not be saved. "+e.GetType().Name);
                photoNote="Could not save your photo. Check the Pictures folder.";
            } finally {
                if(frame) Destroy(frame);
                hideNote=Time.unscaledTime+3;
                capturing=false;
            }
        }
        private void Refresh() {
            var a=Actor;
            if(!a) return;
            var life=a.life;
            last=a;
            refresh=Time.unscaledTime+.15f;
            var time=TimeController.Instance;
            int speed=time.GetCurrentSpeed().GetIndex();
            clock.text=hud.timeText.text;
            cash.text=hud.fundsText.text;
            sun.sprite=NeedArt.Symbol(sky.Rain>.3f?9:8);
            weather.text=sky.Forecast+"     F6";
            for(int i=0;i<4;i++)
                Set(speeds[i],i==0?"II":i==1?"1x":i==2?"3x":"10x",speed==i?Mint:Tile,speed==i?Deep:Cream);
            Set(walls,"Walls   "+UI.PlaceholderHud.WallTitle(WallVisibilityController.Instance.wallVisibility),Tile,Cream);
            Set(follow,Following?"Following    F":"Follow    F",Following?Mint:Tile,Following?Deep:Cream);
            var household=PropertyController.Property.ponies.Values;
            var peer=household.FirstOrDefault(p=>p && p!=a);
            int iFace=0;
            foreach(var p in household) {
                if(iFace>=2) break;
                members[iFace]=p;
                faces[iFace].gameObject.SetActive(true);
                Tint(faces[iFace],p==a?Select:Tile);
                tags[iFace].text=p.ponyName;
                tags[iFace].color=p==a?Gold:Cream;
                Portrait(heads[iFace],p);
                iFace++;
            }
            if(iFace<2) faces[1].gameObject.SetActive(false);
            for(int i=0;i<8;i++) {
                float value=Mathf.Clamp01(Care.Value(a,i));
                values[i].text=Mathf.RoundToInt(100*value)+"%";
                bars[i].color=values[i].color=Gauge(value);
                bars[i].rectTransform.sizeDelta=new Vector2(184*value,10);
                bars[i].enabled=value>.001f;
            }
            float health=a.needs.GetMood();
            mood.text=(health<.27f?"Struggling":health<.45f?"Low":health<.61f?"Content":health<.8f?"Happy":"Thriving")+"   "+Mathf.RoundToInt(health*100)+"%";
            mood.color=Gauge(health);
            activeName.text=a.ponyName+"    /    "+HomeLife.Names[(int)life.Nature];
            var task=a.currentAction;
            caption.text=(time.IsPaused()?"Paused     ":"")+(task?.name??"Free time")+(a.IsWalking?"   /   Walking":"");
            string tip=a.friends.Feedback;
            if(task?.identifier=="singleBedSleep" && task.data.GetInt("sleep.alarm",0)>0)
                tip="Wake up at "+Hour((task.data.GetInt("sleep.alarm",0)/60)%24);
            if(task?.identifier==AtHome.Nap) tip="Resting   /   "+task.data.GetInt("sleep.minutes",0)+" of 30 min";
            if(task is Market.Visit visit && visit.Minutes>0)
                tip=Market.Hosts[visit.Stall]+"     /     "+visit.Minutes+" of "+visit.Length+" min";
            if(task is Kitchen.Cook cooking && cooking.Minutes>0)
                tip="Two portions     /     "+cooking.Minutes+" of "+cooking.Duration+" min";
            if(task is Lessons.Lesson lesson && lesson.Started)
                tip=lesson.Subject+"   Lv "+a.skills.Level(lesson.Subject)+"   /   +"+lesson.Gained+" XP    /    "+lesson.Minutes+" of "+lesson.Duration+" min";
            advice.text=tip??(life.Done==7 && !life.Claimed?"Collect your daily bonus in My day.":
                task!=null?"Click a queued activity to cancel it.":"Click any need to help. Press Tab to switch ponies.");
            progress.text=life.Count+" / 3 wishes     "+a.skills.Credits+" / 6 credits";
            friend.text=peer?peer.ponyName+"   "+a.friends.Status(peer)+"   "+a.friends.Score(peer):"";
            RefreshMarket();
            if(!Open) return;
            Portrait(portrait,a);
            closetTitle.text=a.ponyName;
            summary.text=life.Stars+" stars     /     "+life.Harvests+" harvests     /     "+life.Streak+" day streak";
            friendship.text=peer?peer.ponyName+"     "+a.friends.Status(peer)+"     Yours "+a.friends.Score(peer)+"    Theirs "+peer.friends.Score(a):"";
            Set(tabs[0],"My day",page==0?Gold:Tile,page==0?Deep:Cream);
            Set(tabs[1],"Style",page==1||page==3?Gold:Tile,page==1||page==3?Deep:Cream);
            if(page==3) { RefreshMixer(life);return; }
            Set(tabs[2],"Routine",page==2?Gold:Tile,page==2?Deep:Cream);
            if(page==2) {RefreshRoutine();return;}
            if(page==0) {
                targets.text=life.Count+" of 3    /    Resets at midnight";
                for(int i=0;i<3;i++) {
                    bool done=(life.Done&(1<<i))!=0;
                    Set(plans[i],HomeLife.Wishes[i]+(done?"     /     Done":"      >"),done?Select:Tile,done?Mint:Cream,!done);
                }
                Set(prize,life.Claimed?"Collected today":"Collect   $"+life.Reward,Gold,Deep,life.Done==7 && !life.Claimed);
                Set(tend,life.AutoTend?"Auto tend on":"Auto tend off",life.AutoTend?Mint:Tile,life.AutoTend?Deep:Cream);
            } else {
                personality.text=HomeLife.Names[(int)life.Nature];
                bonus.text=HomeLife.Descriptions[(int)life.Nature];
                styleName.text=(life.Paint.Custom?"Custom":Outfits.Colours[life.Palette])+"    /    "+Outfits.Hats[life.Accessory];
                for(int i=0;i<6;i++) {
                    Set(outfits[i],Outfits.Hats[i],i==life.Accessory?Mint:Tile,i==life.Accessory?Deep:Cream);
                    Set(dyes[i],Outfits.Colours[i],i==life.Palette?Mint:Tile,i==life.Palette?Deep:Cream);
                }
            }
        }

        private void LateUpdate() {
            bool live=ModeController.Instance.CurrentMode==HudPanel.Live && Actor;
            Browse(ModeController.Instance.CurrentMode);
            if(basePanel.gameObject.activeSelf!=live) basePanel.gameObject.SetActive(live);
            if(!live) { CloseBook(); CloseMarket(true); Photography(false); Following=false; return; }
            var focus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if(Application.isFocused && !(focus && focus.GetComponent<InputField>())) {
                if(Input.GetKeyDown(KeyCode.F8) || (Photo && Input.GetKeyDown(KeyCode.Escape))) Photography(!Photo);
                else if(Input.GetKeyDown(KeyCode.Escape)) CloseBook();
                if(Photo && Input.GetKeyDown(KeyCode.F9)) {
                    var path=System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
                    if(!string.IsNullOrEmpty(path)) StartCoroutine(SavePhoto(System.IO.Path.Combine(path,"Briar Cottage")));
                    else {photoNote="Pictures folder unavailable.";hideNote=Time.unscaledTime+3;}
                }
                if(!Photo && Input.GetKeyDown(KeyCode.J)) ToggleBook();
                if(!Photo && Input.GetKeyDown(KeyCode.T)) Show(2);
                if(!Photo) MarketInput();
                if(Input.GetKeyDown(KeyCode.F6)) sky.Cycle();
                if(Input.GetKeyDown(KeyCode.F)) ToggleFollow();
                if(Input.GetMouseButtonDown(1) || Mathf.Abs(Input.GetAxisRaw("Horizontal"))>.1f ||
                    Mathf.Abs(Input.GetAxisRaw("Vertical"))>.1f) Following=false;
            }
            if(Photo && Actor.indicator.activeSelf) Actor.indicator.SetActive(false);
            if(Following) {
                var holder=CameraController.Instance.holder;
                var target=Actor.model.position;
                target.y=holder.position.y;
                holder.position=Vector3.Lerp(holder.position,target,1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            }
            Layout();
            MarketLayout();
            if(last!=Actor || Time.unscaledTime>=refresh) Refresh();
        }
    }
}

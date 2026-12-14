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
        private const float Width=1840, Height=166;
        private const float NeedWidth=234;
        private const TextAnchor Mid=TextAnchor.MiddleCenter;
        private HUDController hud;
        private SkillsDesk desk;
        private Skies sky;
        private RectTransform canvas,strip,basePanel,journal;
        private CanvasGroup screen,legacyMenu,legacyPanels;
        private Text clock,cash,weather,caption,advice,mood,summary,activeName,progress;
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
            // Keep the prefab bindings and live text updates without exposing a
            // second taller control strip behind this compact dashboard.
            legacyMenu=LegacyGroup("GUI/Menu");
            legacyPanels=LegacyGroup("GUI/Panels");
            basePanel=Box(canvas,"Household dashboard",0,0,1,Height);
            Anchored(basePanel,new Vector2(.5f,0));
            var backdrop=basePanel.gameObject.AddComponent<Image>();
            backdrop.color=Deep;
            strip=Box(basePanel,"Live controls",0,0,Width,Height);
            Anchored(strip,new Vector2(.5f,0));
            Chip(strip,"Top highlight",0,0,Width,2,0x849bcd);
            Chip(strip,"Top rail",0,2,Width,3,0x16398b);
            Chip(strip,"Foot rail",0,Height-3,Width,3,0x16398b);
            ControlHub();
            RoundMode("Go live","Live",18,-42,74,0,()=>hud.ActivatePanel((int)HudPanel.Live));
            RoundMode("Go buy","Buy",98,-22,66,1,()=>hud.ActivatePanel((int)HudPanel.Buy));
            RoundMode("Go build","Build",170,-5,60,2,()=>hud.ActivatePanel((int)HudPanel.Build));
            RoundMode("Go options","Options",236,9,56,3,()=>hud.ActivatePanel((int)HudPanel.Options));
            var climate=B(strip,"Weather",null,300,14,123,43,sky.Cycle);
            sun=Paper(climate.transform,"Sky",6,6,30,30,Color.white);
            sun.type=Image.Type.Simple;
            weather=T(climate.transform,"",41,1,76,41,17,Cream,false,Mid);
            B(strip,"Zoom in","+",18,65,43,40,()=>hud.Zoom(1));
            B(strip,"Zoom out","-",66,65,43,40,()=>hud.Zoom(-1));
            B(strip,"Rotate left","<",18,112,43,40,()=>hud.Rotate(false));
            B(strip,"Rotate right",">",66,112,43,40,()=>hud.Rotate(true));
            walls=B(strip,"Cutaway"," ",118,65,145,38,()=>WallVisibilityController.Instance.ToggleWallVisibility());
            B(strip,"Photo mode","Photo  F8",270,65,153,38,()=>Photography(true));
            clock=T(strip,"",119,106,144,28,22,Cream);
            cash=T(strip,"",268,106,153,28,22,Mint,true,TextAnchor.MiddleRight);
            for(int i=0;i<4;i++) {
                int n=i;
                speeds[i]=B(strip,"Set speed "+n," ",118+i*78,137,71,25,()=>hud.SetSpeed(n));
            }
            Chip(strip,"Residents divider",435,10,2,146,0x526fa8);
            activeName=T(strip,"",450,8,274,25,20,Cream);
            for(int i=0;i<2;i++) {
                int n=i;
                faces[i]=B(strip,"Resident "+i,null,450+138*i,38,132,88,()=>{
                    if(!members[n]) return;
                    if(members[n]==Actor) Center(); else HouseholdController.Instance.SetSelectedPony(members[n]);
                });
                heads[i]=Picture(faces[i].transform,34,1,64);
                tags[i]=T(faces[i].transform,"",5,63,122,24,18,Cream,true,Mid);
            }
            follow=B(strip,"Follow resident"," ",450,132,270,29,ToggleFollow);
            Chip(strip,"Details divider",735,10,2,146,0x526fa8);
            var journalButton=B(strip,"Open journal","My day  J",751,18,181,42,ToggleBook);
            Set(journalButton,"My day  J",Tile,Cream);
            B(strip,"Dress up","Style",751,66,181,42,()=>Show(1));
            B(strip,"Study book","Skills",751,114,181,42,desk.Toggle);
            Chip(strip,"Needs divider",946,10,2,146,0x526fa8);
            T(strip,"Needs",967,6,145,29,23,Cream,false);
            mood=T(strip,"",1323,8,493,27,19,Mint,false,TextAnchor.MiddleRight);
            for(int i=0;i<8;i++) {
                int n=i;
                var cell=B(strip,"Care "+Care.Names[i],null,958+i%2*435,42+i/2*30,424,28,()=>Care.Help(Actor,n));
                cell.image.sprite=null;
                Tint(cell,Deep);
                var sign=Paper(cell.transform,"Symbol",0,3,23,23,Color.white);
                sign.type=Image.Type.Simple;sign.sprite=NeedArt.Symbol(i);
                T(cell.transform,Care.Names[i],29,0,94,27,18,Cream,false);
                values[i]=T(cell.transform,"",369,0,51,27,16,Mint,false,TextAnchor.MiddleRight);
                Chip(cell.transform,"Gauge rim",124,8,NeedWidth+4,13,0x526fa8);
                Chip(cell.transform,"Well",125,9,NeedWidth+2,11,0x061232);
                bars[i]=Chip(cell.transform,"Value",126,10,NeedWidth,9,0x36e544);
                for(int tick=1;tick<10;tick++)
                    Chip(cell.transform,"Mark",126+tick*NeedWidth/10f,10,2,9,0x061232);
            }
            MakeBook();
            MakeMarket();
            Layout();
        }

        private CanvasGroup LegacyGroup(string path) {
            var panel=canvas.Find(path);
            if(!panel) return null;
            var group=panel.GetComponent<CanvasGroup>();
            return group ? group : panel.gameObject.AddComponent<CanvasGroup>();
        }
        private static void LegacyVisible(CanvasGroup group,bool visible) {
            if(!group) return;
            group.alpha=visible?1:0;
            group.interactable=group.blocksRaycasts=visible;
        }

        private static Sprite modeDisc,hubSprite;
        private void RoundMode(string name,string label,float x,float y,float size,int kind,UnityEngine.Events.UnityAction click) {
            var button=B(strip,name,null,x,y,size,size,click);
            if(!modeDisc) {
                const int side=96;
                var pixels=new Texture2D(side,side,TextureFormat.RGBA32,false);
                for(int py=0;py<side;py++) for(int px=0;px<side;px++) {
                    float radius=Vector2.Distance(new Vector2(px,py),new Vector2(47.5f,47.5f));
                    var colour=radius>43?new Color(.25f,.42f,.65f):radius>40?new Color(.7f,.86f,1):Color.white;
                    colour.a=Mathf.Clamp01(46-radius);
                    pixels.SetPixel(px,py,colour);
                }
                pixels.Apply(false,true);
                modeDisc=Sprite.Create(pixels,new Rect(0,0,side,side),new Vector2(.5f,.5f),100);
            }
            button.image.sprite=modeDisc;
            button.image.type=Image.Type.Simple;
            Tint(button,kind==0?OrchardUI.Cobalt:Tile);
            var glyph=Box(button.transform,"Mode symbol",size*.28f,size*.16f,size*.44f,size*.44f);
            float unit=size*.44f/32;
            void Line(float ax,float ay,float bx,float by) {
                float length=Vector2.Distance(new Vector2(ax,ay),new Vector2(bx,by));
                var edge=Chip(glyph,"Stroke",ax*unit,ay*unit,length*unit,2.4f*unit,0xd7e9ff).rectTransform;
                edge.localEulerAngles=new Vector3(0,0,-Mathf.Atan2(by-ay,bx-ax)*Mathf.Rad2Deg);
            }
            if(kind==0) {
                Line(2,15,16,2);Line(16,2,30,15);Line(7,12,7,30);Line(7,30,25,30);Line(25,30,25,12);
                Line(13,30,13,20);Line(13,20,20,20);Line(20,20,20,30);
            } else if(kind==1) {
                Line(6,3,6,23);Line(6,23,27,23);Line(6,14,25,14);Line(25,14,25,23);
                Line(8,23,8,31);Line(25,23,25,31);
            } else if(kind==2) {
                Line(4,29,24,8);Line(8,31,27,11);Line(18,3,30,15);Line(15,6,27,18);
            } else {
                for(int i=0;i<3;i++) Chip(glyph,"Menu dot",(3+i*11)*unit,13*unit,5*unit,5*unit,0xd7e9ff);
            }
            T(button.transform,label,3,size*.61f,size-6,size*.30f,kind==3?14:17,Cream,true,Mid);
        }
        private void ControlHub() {
            const int width=440,height=216;
            if(!hubSprite) {
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
                for(int py=0;py<height;py++) for(int px=0;px<width;px++) {
                    float top=214-.001f*px*px;
                    Color colour=Deep;
                    if(py>top-3) colour=OrchardUI.Sky;
                    else if(py>top-7) colour=OrchardUI.Cobalt;
                    colour.a=Mathf.Clamp01(top-py);
                    texture.SetPixel(px,py,colour);
                }
                texture.Apply(false,true);
                hubSprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),100);
            }
            var hub=Box(strip,"Camera and mode surround",0,-50,width,height).gameObject.AddComponent<Image>();
            hub.sprite=hubSprite;
            hub.raycastTarget=false;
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
            caption=T(diary,"",23,380,523,27,20,Gold);
            advice=T(diary,"",23,408,523,39,18,Dim,false);
            progress=T(diary,"",23,449,523,26,18,Mint,false);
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
            basePanel.sizeDelta=new Vector2(canvas.rect.width,Height*scale);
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
            weather.text=sky.Forecast;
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
                bars[i].rectTransform.sizeDelta=new Vector2(NeedWidth*value,9);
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
            LegacyVisible(legacyMenu,!live);
            LegacyVisible(legacyPanels,!live);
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

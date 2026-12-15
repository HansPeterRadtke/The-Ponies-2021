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
        private static readonly Color32 Ink=new Color32(29,29,100,255), Deep=new Color32(0,0,80,255),
            Tile=new Color32(55,55,119,255), Select=new Color32(78,83,147,255),
            Mint=new Color32(0,205,55,255), Cream=new Color32(230,235,252,255),
            Gold=new Color32(225,232,248,255), Blush=new Color32(225,25,32,255), Dim=new Color32(170,186,221,255);
        private const float Width=800, Height=98;
        private const float NeedWidth=64;
        private const TextAnchor Mid=TextAnchor.MiddleCenter;
        private HUDController hud;
        private SkillsDesk desk;
        private Skies sky;
        private RectTransform canvas,strip,basePanel,journal;
        private CanvasGroup screen,legacyMenu,legacyPanels;
        private Text clock,cash,caption,advice,summary,progress;
        private Text personality,bonus,friendship,targets,closetTitle,styleName;
        private GameObject[] legacyPersonalityControls;
        private Button walls,tend,prize;
        private RawImage portrait;
        private readonly Image[] bars=new Image[8];
        private readonly Button[] speeds=new Button[4],faces=new Button[8],plans=new Button[3];
        private readonly RawImage[] heads=new RawImage[8];
        private readonly Pony[] members=new Pony[8];
        private readonly Button[] outfits=new Button[6],dyes=new Button[6],tabs=new Button[4];
        private readonly Button[] originalLooks=new Button[3];
        private readonly int[] originalChoices=new int[3];
        private RectTransform diary,style;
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
        {
            var label=desk.Label(p,s,x,y,w,h,size,color,bold,anchor);
            label.font=ClassicFont;label.fontStyle=FontStyle.Normal;return label;
        }
        private Button B(Transform p,string name,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction click)
        {
            var button=desk.Action(p,name,text,x,y,w,h,()=>{click();refresh=0;});
            Tint(button,Tile);
            foreach(var label in button.GetComponentsInChildren<Text>()) {label.font=ClassicFont;label.fontStyle=FontStyle.Normal;}
            return button;
        }
        private static RawImage Picture(Transform parent,int x,int y,int size) {
            var photo=Box(parent,"Portrait",x,y,size,size).gameObject.AddComponent<RawImage>();
            photo.raycastTarget=false;
            return photo;
        }
        private static void Portrait(RawImage dest,Pony pony) {
            if(pony && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null &&
               pony.TryGetComponent<MeadowPony>(out var rig)) dest.texture=rig.Portrait();
        }
        private static Color Gauge(float value) => value<.28f?ClassicRed:value<.44f?new Color32(225,190,20,255):ClassicGreen;
        private static void Anchored(RectTransform r,Vector2 point) { r.anchorMin=r.anchorMax=r.pivot=point; r.anchoredPosition=Vector2.zero; }
        private void Start() {
            desk=GetComponent<SkillsDesk>();sky=GetComponent<Skies>();hud=HUDController.Instance;
            canvas=(RectTransform)hud.transform;
            if(!hud.labelPlaceholderControls) {enabled=false;return;}
            screen=hud.gameObject.AddComponent<CanvasGroup>();
            legacyMenu=LegacyGroup("GUI/Menu");legacyPanels=LegacyGroup("GUI/Panels");
            CreateClassicShell();MakeBook();MakeClassicCareBook();MakeMarket();
            UI.PlaceholderHud.InstallClassic(this,hud);
            MakeClassicCamera();Layout();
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
            T(mixer,"Ctrl+S saves the household, including your colors.",22,450,528,29,17,Dim,false);
            mixer.gameObject.SetActive(false);
        }

        private void RefreshMixer(HomeLife life) {
            if(!OriginalPonies.CanTint(life.Appearance,channel))channel=0;
            int active=life.Colour(channel);
            for(int i=0;i<parts.Length;i++) {
                bool on=i==channel;
                Set(partButtons[i],i==3 && life.Appearance>0?"Accent":parts[i],on?Gold:Tile,on?Deep:Cream,OriginalPonies.CanTint(life.Appearance,i));
                chip[i].color=Outfits.RGB(life.Colour(i));
            }
            for(int i=0;i<swatches.Length;i++)
                Tint(swatches[i],Outfits.Swatches[i]==active?Gold:Tile);
            sample.color=Outfits.RGB(active);
            code.text=(channel==3 && life.Appearance>0?"Accent":parts[channel])+"     #"+active.ToString("X6");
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
            for(int i=0;i<4;i++) {
                int n=i==3?4:i;
                tabs[i]=B(journal,"Journal page "+i," ",18+i*134,134,128,46,()=>Show(n));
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
            // The body race is part of the resident. Offer only the two original
            // characters whose silhouette can be represented by that same race.
            for(int i=0;i<originalLooks.Length;i++) {
                int k=i;
                originalLooks[i]=B(style,"Original appearance "+i," ",20+i*179,42,173,36,()=>{
                    Actor.life.DressOriginal(originalChoices[k]);
                });
            }
            for(int i=0;i<6;i++) {
                int k=i;
                int x=20+(i%3)*179,y=i/3*40;
                dyes[i]=B(style,"Palette "+i," ",x,86+y,173,36,()=>{
                    Actor.life.DressOriginal(0);
                    if(k==Actor.life.Palette) Actor.life.ResetColours();
                    else Actor.life.Dress(k,Actor.life.Accessory);
                });
                outfits[i]=B(style,"Wear "+i," ",x,204+y,173,36,()=>Actor.life.Dress(Actor.life.Palette,k));
            }
            T(style,"Accessories",21,169,532,30,23,Gold);
            var traitHeading=T(style,"Temperament",21,291,532,33,23,Gold);
            var previousTrait=B(style,"Previous trait","<",20,331,60,47,()=>Trait(-1));
            var nextTrait=B(style,"Next trait",">",491,331,60,47,()=>Trait(1));
            personality=T(style,"",86,331,400,47,24,Mint,true,Mid);
            bonus=T(style,"",23,387,527,51,19,Cream,false);
            legacyPersonalityControls=new[]{traitHeading.gameObject,previousTrait.gameObject,
                nextTrait.gameObject,personality.gameObject,bonus.gameObject};
            T(style,"Changes apply now. Press Ctrl+S to save your household.",22,441,529,27,17,Dim);
            MakeRoutine();
            journal.gameObject.SetActive(false);
        }

        private void Trait(int amount) {
            if(!Actor || !Actor.life.UsesLegacyTemperament)return;
            int n=HomeLife.Names.Length;
            Actor.life.Nature=(Temperament)(((int)Actor.life.Nature+n+amount)%n);
        }
        private void Layout() { LayoutClassic(); }
        public void CloseBook() { if(journal) journal.gameObject.SetActive(false); }
        private void ToggleBook() { if(Open) CloseBook(); else Show(0); }
        private void Show(int tab) {
            if(!Actor) return;
            CloseClassicInfo();
            CloseMarket(true);
            desk.Close();page=tab;
            journal.gameObject.SetActive(true);
            diary.gameObject.SetActive(tab==0);
            style.gameObject.SetActive(tab==1);
            mixer.gameObject.SetActive(tab==3);
            routine.gameObject.SetActive(tab==2);
            if(careBook) careBook.gameObject.SetActive(tab==4);
            Refresh();
        }
        private void Center() {
            var holder=CameraController.Instance.holder;
            var p=Actor.transform.position;
            holder.position=new Vector3(p.x,holder.position.y,p.z);
        }
        public void ToggleFollow() {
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
                CloseClassicInfo();CloseBook();
                desk.Close();
                photoNote="F9   Save photo      /      F8 or Esc   Back to Live";
                hideNote=Time.unscaledTime+3;
            }
        }

        private void OnGUI() {
            if(!Photo || capturing || Time.unscaledTime>=hideNote) return;
            GUI.Box(new Rect(Screen.width*.5f-222,20,444,28),Loc.Text(photoNote));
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
            RefreshClassic();
            var household=PropertyController.Property.ponies.Values;
            var peer=household.FirstOrDefault(p=>p && p!=a);
            int iFace=0;
            foreach(var p in household) {
                if(iFace>=members.Length) break;
                members[iFace]=p;
                faces[iFace].gameObject.SetActive(true);
                faces[iFace].image.color=p==a?ClassicAqua:Color.white;
                Portrait(heads[iFace],p);
                iFace++;
            }
            for(int i=iFace;i<faces.Length;i++) {members[i]=null;faces[i].gameObject.SetActive(false);}
            for(int i=0;i<8;i++) {
                float value=Mathf.Clamp01(Care.Value(a,i));
                bars[i].color=Gauge(value);
                bars[i].rectTransform.sizeDelta=new Vector2(NeedWidth*value,5);
                bars[i].enabled=value>.001f;
            }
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
                task!=null?"Click a queued activity to cancel it.":"Open Care to help with a need. Space switches ponies.");
            progress.text=life.Count+" / 3 wishes     "+a.skills.Credits+" / 6 credits";
            RefreshMarket();
            if(!Open) return;
            Portrait(portrait,a);
            Loc.Literal(closetTitle,a.ponyName);
            summary.text=life.Stars+" stars     /     "+life.Harvests+" harvests     /     "+life.Streak+" day streak";
            if(peer)Loc.ApplyFormat(friendship,"{0}     {1}     Yours {2}    Theirs {3}",peer.ponyName,Loc.Term(a.friends.Status(peer)),a.friends.Score(peer),peer.friends.Score(a));
            else Loc.Literal(friendship,"");
            Set(tabs[0],"My day",page==0?Gold:Tile,page==0?Deep:Cream);
            Set(tabs[3],"Care",page==4?Gold:Tile,page==4?Deep:Cream);
            Set(tabs[1],"Style",page==1||page==3?Gold:Tile,page==1||page==3?Deep:Cream);
            if(page==3) { RefreshMixer(life);return; }
            Set(tabs[2],"Routine",page==2?Gold:Tile,page==2?Deep:Cream);
            if(page==4) return;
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
                foreach(var control in legacyPersonalityControls)control.SetActive(life.UsesLegacyTemperament);
                personality.text=HomeLife.Names[(int)life.Nature];
                bonus.text=HomeLife.Descriptions[(int)life.Nature];
                styleName.text=(life.Appearance>0?OriginalPonies.Names[life.Appearance]:
                    life.Paint.Custom?"Custom":Outfits.Colours[life.Palette])+"    /    "+Outfits.Hats[life.Accessory];
                originalChoices[0]=0;
                int choice=1;
                for(int i=1;i<OriginalPonies.Names.Length && choice<originalChoices.Length;i++)
                    if(OriginalPonies.Compatible(i,a.race))originalChoices[choice++]=i;
                for(int i=0;i<originalLooks.Length;i++) {
                    bool available=i<choice;
                    originalLooks[i].gameObject.SetActive(available);
                    if(!available)continue;
                    bool selected=life.Appearance==originalChoices[i];
                    Set(originalLooks[i],OriginalPonies.Names[originalChoices[i]],selected?Mint:Tile,selected?Deep:Cream);
                }
                for(int i=0;i<6;i++) {
                    Set(outfits[i],Outfits.Hats[i],i==life.Accessory?Mint:Tile,i==life.Accessory?Deep:Cream);
                    bool customPalette=life.Appearance==0 && i==life.Palette;
                    Set(dyes[i],Outfits.Colours[i],customPalette?Mint:Tile,customPalette?Deep:Cream);
                }
            }
        }

        private void LateUpdate() {
            bool live=ModeController.Instance.CurrentMode==HudPanel.Live && Actor;
            LegacyVisible(legacyMenu,false);
            LegacyVisible(legacyPanels,!live && ModeController.Instance.CurrentMode!=HudPanel.Camera);
            Layout();UpdateClassicCamera();
            if(!live) { CloseBook(); CloseMarket(true); Photography(false); Following=false; CloseClassicInfo(); return; }
            var focus=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if(Application.isFocused && !(focus && focus.GetComponent<InputField>())) {
                if(Input.GetKeyDown(KeyCode.F8) || (Photo && Input.GetKeyDown(KeyCode.Escape))) Photography(!Photo);
                else if(Input.GetKeyDown(KeyCode.Escape)) {CloseBook();CloseClassicInfo();}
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
                if((Input.GetMouseButtonDown(1) && !hud.IsMouseOverGui()) || Mathf.Abs(Input.GetAxisRaw("Horizontal"))>.1f ||
                    Mathf.Abs(Input.GetAxisRaw("Vertical"))>.1f) Following=false;
            }
            if(Photo && Actor.indicator.activeSelf) Actor.indicator.SetActive(false);
            if(Following) {
                var holder=CameraController.Instance.holder;
                var target=Actor.model.position;
                target.y=holder.position.y;
                holder.position=Vector3.Lerp(holder.position,target,1-Mathf.Exp(-9*Time.unscaledDeltaTime));
            }
            MarketLayout();
            if(last!=Actor || Time.unscaledTime>=refresh) Refresh();
        }
    }
}

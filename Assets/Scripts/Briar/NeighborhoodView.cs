using System;
using System.Collections.Generic;
using System.Linq;
using Model.Data;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Briar.Carve;

namespace Briar {
    // The retail neighborhood is a single fixed isometric view. The miniatures below
    // come from the current save data; looking around this screen never saves a lot.
    [DefaultExecutionOrder(1000)]
    public sealed class NeighborhoodView : MonoBehaviour {
        private sealed class Home {
            internal int id;
            internal PropertyData data;
            internal bool saved;
            internal Vector3 position;
            internal Transform model, roofs;
            internal Bounds bounds;
            internal Button button;
            internal readonly List<MeadowPony> faces=new List<MeadowPony>();
        }
        private static readonly Color32 Navy=new Color32(0,0,80,255), Blue=new Color32(38,54,119,255),
            Silver=new Color32(190,198,215,255), Lilac=new Color32(96,96,144,255), White=new Color32(235,240,248,255);
        private const float MapSize=15.4f,MapElevation=35.26439f;
        // Screen coordinates are measured against the original base-game map at
        // 800 by 600. Save IDs remain those of this project.
        private static readonly Vector2[] MapAddresses={
            new Vector2(376,454),new Vector2(122,467),new Vector2(532,536),
            new Vector2(652,94),new Vector2(147,300),new Vector2(329,182),new Vector2(521,362)
        };
        private static Vector3 MapGround(Vector2 pixel) {
            float scale=600/(2*MapSize);
            float across=(pixel.x-400)/(scale*.70710678f);
            float along=(300-pixel.y)/(scale*.40824829f);
            return V((across+along)*.5f,0,(along-across)*.5f);
        }
        private readonly List<Home> homes=new List<Home>();
        private readonly string previewId=Guid.NewGuid().ToString("N");
        private readonly List<string> ownedMeshes=new List<string>();
        private RectTransform root,tip,families,creator,dialog,decision,moveBanner;
        private Camera view,preview;
        private RenderTexture previewTexture,familyTexture,mapTexture;
        private Transform previewStage;
        private Material meadow,riverWater,riverRock;
        private readonly List<Renderer> previewRenderers=new List<Renderer>();
        private TownHomes householdEditor;
        private MeadowPony previewModel;
        private bool groupMode;
        private int previewCount;
        private Text tipText;
        private RawImage[] tipFaces;
        private HouseholdLibrary library;
        private readonly Button[] familyRows=new Button[6];
        private readonly Text[] familyNames=new Text[6],familyAssets=new Text[6],familyFriends=new Text[6];
        private readonly RawImage[][] familyFaces=new RawImage[6][];
        private readonly List<MeadowPony> familyModels=new List<MeadowPony>();
        private Transform familyStage;
        private Button createFamily,enterFamily,deleteFamily,previousPage,nextPage,decisionYes;
        private Text familyNotice,pageLabel,decisionTitle,decisionText,moveNotice;
        private FamilyRecord[] availableFamilies=Array.Empty<FamilyRecord>();
        private FamilyRecord selectedFamily,movingFamily;
        private int familyPage,lastWindowFrame=-1;
        private Action decisionAction;
        private Home hovered;
        private Vector2 lastScreen;
        private bool closing;
        public bool FamilySelectionOpen => families && families.gameObject.activeSelf;
        public bool HouseholdEditorOpen => householdEditor && householdEditor.IsOpen;
        public int HoveredLot => hovered?.id??-1;

        private static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h) {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        private static Image Fill(RectTransform r,Color color) {var i=r.gameObject.AddComponent<Image>();i.color=color;return i;}
        private static Text Label(Transform p,string name,string text,float x,float y,float w,float h,int size=14) {
            var t=Rect(p,name,x,y,w,h).gameObject.AddComponent<LocalizedText>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=size;
            t.fontStyle=FontStyle.Normal;t.color=White;t.text=text;t.supportRichText=false;
            t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        private static Button Button(Transform p,string name,string text,float x,float y,float w,float h,Action action) {
            var r=Rect(p,name,x,y,w,h);var image=Fill(r,Blue);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
            var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.65f,.85f,1);
            colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.4f,.7f,1);b.colors=colors;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            if(action!=null)b.onClick.AddListener(()=>action());
            if(!string.IsNullOrEmpty(text))Label(r,"Caption",text,6,0,w-12,h).alignment=TextAnchor.MiddleCenter;
            return b;
        }
        private static RectTransform Window(Transform p,string name,string title,float x,float y,float w,float h) {
            var r=Rect(p,name,x,y,w,h);Fill(r,Silver);
            Fill(Rect(r,"Inner frame",2,2,w-4,h-4),Navy);
            Fill(Rect(r,"Title bar",5,5,w-10,32),Lilac);
            Label(r,"Title",title,16,5,w-32,32,19);return r;
        }
        private static RawImage Face(Transform p,string name,float x,float y,float size) {
            var image=Rect(p,name,x,y,size,size).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;image.gameObject.SetActive(false);return image;
        }

        internal void Install(Button[] oldButtons) {
            library=new HouseholdLibrary();
            var canvas=oldButtons[0].GetComponentInParent<Canvas>().rootCanvas;
            var scaler=canvas.GetComponent<CanvasScaler>();
            if(scaler)scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            var oldPanel=canvas.transform.Find("Panel");
            var backdrop=Rect(canvas.transform,"Neighborhood backdrop",0,0,0,0);
            backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;
            backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;Fill(backdrop,Navy);
            root=Rect(canvas.transform,"Neighborhood",0,0,800,600);
            root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;
            view=Camera.main;view.orthographic=true;view.orthographicSize=MapSize;
            view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color32(79,106,49,255);
            view.transform.rotation=Quaternion.Euler(MapElevation,45,0);view.transform.position=-view.transform.forward*85;
            view.farClipPlane=180;view.aspect=4f/3f;
            mapTexture=new RenderTexture(800,600,24){name="Neighborhood map",antiAliasing=2,filterMode=FilterMode.Bilinear};
            view.targetTexture=mapTexture;
            var map=Rect(root,"Neighborhood image",0,0,800,600).gameObject.AddComponent<RawImage>();
            map.texture=mapTexture;map.raycastTarget=false;
            Shader.SetGlobalVector("_OrchardAir",Vector4.zero);Shader.SetGlobalFloat("_BriarRain",0);
            var landscape=new GameObject("Neighborhood scenery").transform;
            DrawScenery(landscape);
            // These are the seven existing addresses, in the retail map's road layout.
            var positions=MapAddresses.Select(MapGround).ToArray();
            var ids=new[]{0,1,2,3,4,TownHomes.Willow,TownHomes.Maple};
            var loader=new PropertyLoader();
            for(int i=0;i<ids.Length;i++) {
                var home=new Home{id=ids[i],position=positions[i],saved=loader.PropertyExists(ids[i])};
                try {home.data=loader.LoadOrCreateProperty(home.id);} catch(Exception e) {Debug.LogException(e);continue;}
                homes.Add(home);DrawHome(home,landscape);
                var button=i<oldButtons.Length?oldButtons[i]:Button(root,"Address "+home.id,"",0,0,104,86,()=>Choose(home));
                if(i<oldButtons.Length) {
                    button.transform.SetParent(root,false);
                    foreach(var text in button.GetComponentsInChildren<Text>())text.gameObject.SetActive(false);
                    // Every address uses the same occupied/vacant and move-in checks.
                    button.onClick=new Button.ButtonClickedEvent();
                    button.onClick.AddListener(()=>Choose(home));
                }
                home.button=button;
                var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(102,80);rect.localScale=Vector3.one;
                button.image.sprite=null;button.image.color=new Color(0,0,0,0);
                button.transition=Selectable.Transition.None;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                var hover=button.gameObject.AddComponent<NeighborhoodHover>();
                hover.enter=()=>HoverLot(home.id,true);hover.leave=()=>HoverLot(home.id,false);
                BuildPortraits(home,landscape);
            }
            if(oldPanel)oldPanel.gameObject.SetActive(false);
            MakeTopControls();MakeTooltip();MakeFamilyWindow();MakeCreator();MakeQuitDialog();MakeDecisionDialog();
            Loc.Changed+=LanguageChanged;
            Resize();
        }

        private void MakeTopControls() {
            RoundControl("Select or Create Family",0,250,3,OpenFamilies);
            var bulldoze=RoundControl("Evict or Bulldoze",1,312,3,null);
            bulldoze.interactable=false;bulldoze.image.color=Color.gray; // No eviction persistence exists in this fork.
            RoundControl("Exit to desktop",2,446,3,()=>dialog.gameObject.SetActive(true));
            var web=RoundControl("View Web Pages",3,745,3,null);
            web.interactable=false;web.image.color=Color.gray; // No neighborhood album/web export is available.
            Button(root,"Language English","English",8,8,72,26,()=>Loc.SetLanguage("en"));
            Button(root,"Language German","Deutsch",84,8,72,26,()=>Loc.SetLanguage("de"));
        }
        private Button RoundControl(string name,int icon,float x,float y,Action action) {
            var b=Button(root,name,"",x,y,50,50,action);
            if(icon<3)Skin(b,icon==0?"fambin":icon==1?"bdoze":"btn_quit");
            else {b.image.sprite=CircleIcon(icon);b.image.color=Color.white;}
            var hint=Rect(root,name+" hint",Mathf.Clamp(x-45,3,625),58,170,24);Fill(hint,new Color(0,0,.25f,.9f));
            Label(hint,"Hint",name,4,0,162,24,12).alignment=TextAnchor.MiddleCenter;hint.gameObject.SetActive(false);
            var hover=b.gameObject.AddComponent<NeighborhoodHover>();
            hover.enter=()=>hint.gameObject.SetActive(true);hover.leave=()=>hint.gameObject.SetActive(false);return b;
        }
        // These text-free controls are restored byte-for-byte from the original
        // Pony repository. Keep the retail screen coordinates instead of its later menu layout.
        private static Sprite Art(string name) {
            var sprite=Resources.Load<Sprite>("NeighborhoodClassic/"+name);
            if(!sprite)throw new InvalidOperationException("Missing original neighborhood artwork: "+name);
            return sprite;
        }
        private static void Skin(Button button,string name) {
            button.image.sprite=Art(name+"_norm");button.image.color=Color.white;
            button.transition=Selectable.Transition.SpriteSwap;
            button.spriteState=new SpriteState {highlightedSprite=Art(name+"_hover"),
                pressedSprite=Art(name+"_press"),selectedSprite=Art(name+"_hover"),disabledSprite=Art(name+"_norm")};
        }
        private void FamilyHint(Button button,string caption) {
            var hint=Rect(families,button.name+" hint",275,578,470,20);
            Label(hint,"Hint",caption,0,0,470,20,12).alignment=TextAnchor.MiddleCenter;
            hint.gameObject.SetActive(false);
            var hover=button.gameObject.AddComponent<NeighborhoodHover>();
            hover.enter=()=>hint.gameObject.SetActive(true);hover.leave=()=>hint.gameObject.SetActive(false);
        }
        private static readonly Dictionary<int,Sprite> icons=new Dictionary<int,Sprite>();
        private static Sprite CircleIcon(int kind) {
            if(icons.TryGetValue(kind,out var found)&&found)return found;
            const int n=64;var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++) {
                float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));
                pixels[y*n+x]=d>31?new Color32(0,0,0,0):d>28?Silver:d>26?new Color32(38,42,72,255):new Color32(12,22,112,255);
            }
            void Dot(int x,int y,int radius=1) {for(int j=Mathf.Max(0,y-radius);j<=Mathf.Min(n-1,y+radius);j++)for(int i=Mathf.Max(0,x-radius);i<=Mathf.Min(n-1,x+radius);i++)pixels[j*n+i]=White;}
            void Line(int ax,int ay,int bx,int by,int thick=1) {int steps=Mathf.Max(Mathf.Abs(bx-ax),Mathf.Abs(by-ay));for(int i=0;i<=steps;i++)Dot(Mathf.RoundToInt(Mathf.Lerp(ax,bx,i/(float)Mathf.Max(1,steps))),Mathf.RoundToInt(Mathf.Lerp(ay,by,i/(float)Mathf.Max(1,steps))),thick);}
            if(kind==0)for(int person=0;person<3;person++) {
                int x=20+person*12,h=person==1?34:44;Dot(x,h,3);Line(x,h-7,x,23,2);
                Line(x-4,h-8,x-4,27);Line(x+4,h-8,x+4,27);Line(x-2,23,x-3,13);Line(x+2,23,x+3,13);
            }
            if(kind==1) {
                Line(15,18,44,18,2);Line(15,25,44,25,2);Line(12,20,12,23);Line(47,20,47,23);
                for(int i=17;i<45;i+=7)Dot(i,21);Line(18,28,40,28);Line(18,28,18,40);Line(18,40,33,40);Line(33,40,33,28);
                Line(39,29,44,42);Line(44,42,51,42);Line(51,42,51,26);Line(21,33,30,33);
            }
            if(kind==2) {Line(20,45,34,45);Line(20,45,20,37);Line(20,19,20,27);Line(20,19,34,19);Line(31,32,49,32,2);Line(41,40,49,32,2);Line(41,24,49,32,2);}
            if(kind==3) {Line(16,40,47,40);Line(16,36,39,36);Line(15,25,43,25);Line(43,25,48,31);Line(48,31,43,36);Line(15,25,13,20);Line(13,20,18,16);Line(44,44,48,40);}
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Neighborhood "+kind,filterMode=FilterMode.Bilinear};
            t.SetPixels32(pixels);t.Apply(false,true);return icons[kind]=Sprite.Create(t,new UnityEngine.Rect(0,0,n,n),new Vector2(.5f,.5f),1);
        }

        private void MakeTooltip() {
            tip=Rect(root,"Lot information",0,0,230,126);Fill(tip,new Color(0,0,.22f,.92f));
            tip.GetComponent<Image>().raycastTarget=false;
            tipText=Label(tip,"Saved household information","",9,4,212,68,13);
            tipFaces=Enumerable.Range(0,8).Select(i=>Face(tip,"Household portrait "+i,9+i*26,77,26)).ToArray();
            tip.gameObject.SetActive(false);
        }
        public void HoverLot(int id,bool enter) {
            var home=homes.Find(h=>h.id==id);if(home==null||!tip)return;
            if(!enter) {
                if(hovered!=home)return;
                if(home.roofs)home.roofs.gameObject.SetActive(true);hovered=null;tip.gameObject.SetActive(false);return;
            }
            if(FamilySelectionOpen||HouseholdEditorOpen||dialog.gameObject.activeSelf||decision&&decision.gameObject.activeSelf)return;
            if(hovered?.roofs)hovered.roofs.gameObject.SetActive(true);
            hovered=home;if(home.roofs)home.roofs.gameObject.SetActive(false);
            Loc.Literal(tipText,Description(home));ShowFaces(tipFaces,home);tip.gameObject.SetActive(true);
            PositionTooltip();tip.SetAsLastSibling();
        }
        private static string Description(Home h) {
            string address=string.IsNullOrWhiteSpace(h.data.streetName)||h.data.name=="untitled"?Loc.Format("Empty lot {0}",h.id):h.data.streetName;
            bool occupied=h.data.householdData!=null&&(h.id==0||h.saved);
            if(!occupied)return address+"\n"+Loc.Text(h.data.name=="untitled"?"Vacant land":"Unoccupied house")+
                "\n"+Loc.Format("Price: §{0:N0}",HouseholdLibrary.AskingPrice(h.data));
            long assets=(long)h.data.householdData.money+HouseholdLibrary.AskingPrice(h.data);
            return address+"\n"+h.data.householdData.householdName+"\n"+Loc.Format("§{0:N0}   {1} friends",assets,HouseholdFriends(h));
        }
        private static int HouseholdFriends(Home h) {
            if(h.data.householdData?.ponies==null)return 0;
            var own=new HashSet<string>(h.data.householdData.ponies.Select(p=>p.uuid));
            return (h.data.ponies??Array.Empty<GamePonyData>()).Where(p=>own.Contains(p.uuid))
                .SelectMany(p=>p.relationships??Array.Empty<Bond>())
                .Where(b=>b!=null && b.affinity>=20 && !own.Contains(b.other)).Select(b=>b.other).Distinct().Count();
        }
        private void PositionTooltip() {
            if(hovered==null)return;
            var p=view.WorldToViewportPoint(hovered.position);
            float x=Mathf.Clamp(p.x*800+45,4,566),y=Mathf.Clamp((1-p.y)*600-110,62,470);
            tip.anchoredPosition=new Vector2(x,-y);
        }
        private static void ShowFaces(RawImage[] slots,Home home) {
            for(int i=0;i<slots.Length;i++) {
                bool show=home!=null && i<home.faces.Count && (home.saved||home.id==0);
                slots[i].gameObject.SetActive(show);if(show)slots[i].texture=home.faces[i].Portrait();
            }
        }
        private void BuildPortraits(Home h,Transform parent) {
            if(h.data.householdData?.ponies==null)return;
            foreach(var info in h.data.householdData.ponies.Take(8)) {
                var rig=MeadowPony.Display(parent,(PonyRace)Mathf.Clamp(info.race,1,3),V(600+h.id,0,0),0);
                var look=h.data.ponies?.FirstOrDefault(p=>p.uuid==info.uuid)?.homeLife;
                rig.Apply(Mathf.Clamp(look?.palette??0,0,5),Mathf.Clamp(look?.accessory??0,0,5),look?.paint??default,look?.appearance??0);
                rig.enabled=false;h.faces.Add(rig);
            }
        }

        private void MakeFamilyWindow() {
            families=Rect(root,"Select A Family",0,0,800,600);Fill(families,Navy);
            Label(families,"Family title","SELECT A FAMILY",50,18,700,34,21).alignment=TextAnchor.MiddleCenter;
            var frame=Rect(families,"Family list frame",40,66,720,432).gameObject.AddComponent<RawImage>();
            frame.texture=Resources.Load<Texture2D>("NeighborhoodClassic/Box_Households");frame.raycastTarget=false;
            familyStage=new GameObject("Family bin portrait stage").transform;familyStage.position=V(1500,0,0);
            for(int row=0;row<6;row++) {
                int index=row;
                var button=Button(families,"Family slot "+row,"",47,74+row*69,706,65,()=>ChooseFamilyRow(index));
                Skin(button,"btn_fam");familyRows[row]=button;
                familyNames[row]=Label(button.transform,"Family surname","",12,4,162,56,16);
                familyFaces[row]=Enumerable.Range(0,8).Select(i=>Face(button.transform,"Family member "+i,178+i*43,11,42)).ToArray();
                familyAssets[row]=Label(button.transform,"Family assets","",528,4,166,25,14);
                familyAssets[row].alignment=TextAnchor.MiddleRight;
                familyFriends[row]=Label(button.transform,"Family friends","",528,31,166,25,14);
                familyFriends[row].alignment=TextAnchor.MiddleRight;
            }
            previousPage=Button(families,"Previous families","<",42,503,32,28,()=>ChangeFamilyPage(-1));
            nextPage=Button(families,"Next families",">",726,503,32,28,()=>ChangeFamilyPage(1));
            pageLabel=Label(families,"Family page","",646,503,78,28,12);pageLabel.alignment=TextAnchor.MiddleRight;
            familyNotice=Label(families,"Family selection feedback","",77,498,560,26,12);
            Button(families,"Close family selection","Cancel",108,537,130,38,CloseWindows);
            createFamily=Button(families,"Create Family","",350,516,87,60,()=>OpenCreator(null));
            Skin(createFamily,"btn_newfam");FamilyHint(createFamily,"Create a new family");
            deleteFamily=Button(families,"Delete Family","",437,516,82,60,AskDeleteFamily);
            Skin(deleteFamily,"btn_delfam");FamilyHint(deleteFamily,"Delete the selected family");
            enterFamily=Button(families,"Enter selected family","",519,516,92,60,BeginMove);
            Skin(enterFamily,"btn_impfam");FamilyHint(enterFamily,"Move the selected family into a home");
            families.gameObject.SetActive(false);
        }
        public void OpenFamilies() => OpenFamilies(null);
        private void OpenFamilies(string selectId) {
            CloseWindows();
            lastWindowFrame=Time.frameCount;
            availableFamilies=library.ListAvailable(homes.Select(h=>h.data));
            if(selectId==null)selectId=selectedFamily?.id;
            selectedFamily=availableFamilies.FirstOrDefault(f=>f.id==selectId)??availableFamilies.FirstOrDefault();
            int selectedIndex=Array.IndexOf(availableFamilies,selectedFamily);
            familyPage=Mathf.Max(0,selectedIndex/6);
            families.gameObject.SetActive(true);families.SetAsLastSibling();
            // Family creation belongs to the bin and does not depend on vacant lots.
            createFamily.interactable=true;createFamily.image.color=Color.white;
            RenderFamilyPage();
        }
        private void ChangeFamilyPage(int change) {
            int pages=Mathf.Max(1,(availableFamilies.Length+5)/6);
            familyPage=Mathf.Clamp(familyPage+change,0,pages-1);RenderFamilyPage();
        }
        private void RenderFamilyPage() {
            foreach(var model in familyModels)if(model){model.gameObject.SetActive(false);Destroy(model.gameObject);}
            familyModels.Clear();
            for(int row=0;row<familyRows.Length;row++) {
                int index=familyPage*6+row;
                var family=index<availableFamilies.Length?availableFamilies[index]:null;
                familyRows[row].name=family==null?"Empty family slot "+row:"Family "+family.id;
                familyRows[row].image.sprite=Art(family!=null&&family.id==selectedFamily?.id?"btn_fam_press":"btn_fam_norm");
                if(family==null)familyNames[row].text="Create New Family";
                else Loc.Literal(familyNames[row],family.household.householdName);
                Loc.ApplyFormat(familyAssets[row],family==null?"":"§{0:N0}",family?.household.money??0);
                Loc.ApplyFormat(familyFriends[row],family==null?"":"{0} friends",family==null?0:FamilyFriends(family));
                for(int member=0;member<8;member++) {
                    var face=familyFaces[row][member];face.gameObject.SetActive(family!=null&&member<family.ponies.Length);
                    if(!face.gameObject.activeSelf)continue;
                    var info=family.household.ponies[member];
                    var look=family.ponies.First(p=>p.uuid==info.uuid).homeLife;
                    var rig=MeadowPony.Display(familyStage,(PonyRace)info.race,V(member*2,0,row*2),0);
                    rig.Apply(Mathf.Clamp(look?.palette??0,0,5),Mathf.Clamp(look?.accessory??0,0,5),look?.paint??default,look?.appearance??0);
                    rig.enabled=false;familyModels.Add(rig);face.texture=rig.Portrait();rig.gameObject.SetActive(false);
                }
            }
            int pages=Mathf.Max(1,(availableFamilies.Length+5)/6);
            previousPage.interactable=familyPage>0;nextPage.interactable=familyPage+1<pages;
            Loc.ApplyFormat(pageLabel,"{0} / {1}",familyPage+1,pages);
            familyNotice.text=library.ReadErrors>0?"Some saved families could not be read. Their files were kept.":"";
            RefreshFamilySelection();
        }
        private static int FamilyFriends(FamilyRecord family) {
            var own=new HashSet<string>(family.household.ponies.Select(p=>p.uuid));
            return family.ponies.SelectMany(p=>p.relationships??Array.Empty<Bond>())
                .Where(b=>b!=null&&b.affinity>=20&&!own.Contains(b.other)).Select(b=>b.other).Distinct().Count();
        }
        private void ChooseFamilyRow(int row) {
            int index=familyPage*6+row;
            if(index>=availableFamilies.Length){OpenCreator(null);return;}
            selectedFamily=availableFamilies[index];RefreshFamilySelection();
        }
        private void RefreshFamilySelection() {
            enterFamily.interactable=deleteFamily.interactable=selectedFamily!=null;
            enterFamily.image.color=deleteFamily.image.color=selectedFamily!=null?Color.white:Color.gray;
            foreach(var row in familyRows)row.image.sprite=Art(selectedFamily!=null&&row.name=="Family "+selectedFamily.id?"btn_fam_press":"btn_fam_norm");
        }
        private void AskDeleteFamily() {
            if(selectedFamily==null)return;
            var family=selectedFamily;
            ShowDecision("Delete Family","Delete the {0} family?",family.household.householdName,()=>{
                try {library.Delete(family);decision.gameObject.SetActive(false);OpenFamilies();}
                catch(Exception e) {Debug.LogWarning(e.Message);decisionText.text="Could not delete this family. Its save was kept.";}
            });
        }
        private void BeginMove() {
            if(selectedFamily==null)return;
            movingFamily=selectedFamily;
            families.gameObject.SetActive(false);moveBanner.gameObject.SetActive(true);moveBanner.SetAsLastSibling();
            Loc.ApplyFormat(moveNotice,"Select a home for the {0} family.",movingFamily.household.householdName);
        }
        private void CancelMove() {
            string id=movingFamily?.id;movingFamily=null;moveBanner.gameObject.SetActive(false);OpenFamilies(id);
        }
        private void Choose(Home home) {
            if(closing)return;
            if(movingFamily!=null){AskMove(home);return;}
            if(TownHomes.IsNewAddress(home.id)&&!home.saved)OpenCreator(home);
            else {closing=true;GameController.Instance.EnterLot(home.id);}
        }
        private void AskMove(Home home) {
            var loader=new PropertyLoader();
            try {
                bool saved=loader.PropertyExists(home.id);var current=loader.LoadOrCreateProperty(home.id);
                if(!HouseholdLibrary.CanMoveInto(current,saved)){moveNotice.text="This home already has a family.";return;}
                int price=HouseholdLibrary.AskingPrice(current);
                if(movingFamily.household.money<price){moveNotice.text="This family cannot afford this home.";return;}
                var family=movingFamily;
                decisionTitle.text="Move In";
                Loc.ApplyFormat(decisionText,"Move the {0} family here?\nPrice: §{1:N0}\nFunds remaining: §{2:N0}",family.household.householdName,price,family.household.money-price);
                decisionAction=()=>{
                    try {
                        library.MoveIn(family,home.id,loader,price);
                        decision.gameObject.SetActive(false);closing=true;GameController.Instance.EnterLot(home.id);
                    } catch(Exception e) {
                        Debug.LogWarning(e.Message);
                        decisionText.text=e is InvalidOperationException?e.Message:"Could not move this family. Its save was kept.";
                        decisionYes.interactable=false;
                    }
                };
                decisionYes.interactable=true;decision.gameObject.SetActive(true);decision.SetAsLastSibling();
            } catch(Exception e) {Debug.LogWarning(e.Message);moveNotice.text="Could not read this home. Its save was kept.";}
        }
        private void MakeCreator() {
            creator=Rect(root,"Create A Family",0,0,800,600);
            var controls=Rect(creator,"Household details",0,0,800,600);
            var stage=new GameObject("Household preview stage").transform;stage.position=V(1000,0,0);previewStage=stage;
            preview=new GameObject("Household preview camera").AddComponent<Camera>();preview.enabled=false;
            preview.orthographic=true;preview.orthographicSize=1.05f;preview.clearFlags=CameraClearFlags.SolidColor;
            preview.backgroundColor=new Color32(101,94,175,255);preview.farClipPlane=20;
            preview.transform.rotation=Quaternion.Euler(8,0,0);
            preview.transform.position=stage.position+V(0,.95f,0)-preview.transform.forward*10;
            previewTexture=new RenderTexture(376,546,24){name="Create a pony preview",antiAliasing=2,filterMode=FilterMode.Bilinear};
            familyTexture=new RenderTexture(988,424,24){name="Create a family preview",antiAliasing=2,filterMode=FilterMode.Bilinear};
            householdEditor=gameObject.AddComponent<TownHomes>();householdEditor.Install(controls,stage,false);
            householdEditor.AttachTextures(previewTexture,familyTexture);
            householdEditor.Closed=()=>{creator.gameObject.SetActive(false);OpenFamilies();};
            householdEditor.Saved=family=>{creator.gameObject.SetActive(false);OpenFamilies(family.id);};
            creator.gameObject.SetActive(false);
        }
        private void OpenCreator(Home home) {
            CloseWindows();preview.orthographicSize=1.05f;previewModel=null;previewCount=-1;
            creator.gameObject.SetActive(true);creator.SetAsLastSibling();
            if(home==null)householdEditor.BeginNew();else householdEditor.Begin(home.id);
        }
        private void MakeDecisionDialog() {
            moveBanner=Rect(root,"Move family to a home",70,534,660,54);Fill(moveBanner,Navy);
            moveNotice=Label(moveBanner,"Move family instructions","",12,5,518,44,16);
            Button(moveBanner,"Cancel move in","Cancel",540,12,108,30,CancelMove);moveBanner.gameObject.SetActive(false);
            decision=Window(root,"Family confirmation","",195,199,410,202);
            decisionTitle=decision.Find("Title").GetComponent<Text>();
            decisionText=Label(decision,"Question","",22,47,366,99,16);
            decisionYes=Button(decision,"Confirm family action","Yes",105,157,85,30,()=>decisionAction?.Invoke());
            Button(decision,"Cancel family action","No",220,157,85,30,()=>decision.gameObject.SetActive(false));
            decision.gameObject.SetActive(false);
        }
        private void ShowDecision(string heading,string question,object value,Action action) {
            decisionTitle.text=heading;Loc.ApplyFormat(decisionText,question,value);decisionAction=action;
            decisionYes.interactable=true;decision.gameObject.SetActive(true);decision.SetAsLastSibling();
        }
        private void LanguageChanged() {
            if(hovered!=null)Loc.Literal(tipText,Description(hovered));
            if(FamilySelectionOpen)RenderFamilyPage();
        }
        private void MakeQuitDialog() {
            dialog=Window(root,"Quit neighborhood","Quit",230,220,340,150);
            Label(dialog,"Question","Quit the game?",22,47,296,36,17);
            Button(dialog,"Confirm exit","Yes",75,105,85,30,()=>Application.Quit());
            Button(dialog,"Cancel exit","No",180,105,85,30,()=>dialog.gameObject.SetActive(false));
            dialog.gameObject.SetActive(false);
        }
        private void CloseWindows() {
            if(hovered!=null)HoverLot(hovered.id,false);
            if(families)families.gameObject.SetActive(false);
            if(householdEditor)householdEditor.Hide();
            if(creator)creator.gameObject.SetActive(false);
            if(dialog)dialog.gameObject.SetActive(false);
            if(decision)decision.gameObject.SetActive(false);
            if(moveBanner)moveBanner.gameObject.SetActive(false);
            movingFamily=null;
        }
        private void Update() {
            if(lastScreen.x!=Screen.width||lastScreen.y!=Screen.height)Resize();
            if(Input.GetKeyDown(KeyCode.Escape)&&!HouseholdEditorOpen&&lastWindowFrame!=Time.frameCount) {
                if(decision&&decision.gameObject.activeSelf)decision.gameObject.SetActive(false);
                else if(movingFamily!=null)CancelMove();else CloseWindows();
            }
        }
        private void LateUpdate() {
            if(!creator||!creator.gameObject.activeSelf||!preview)return;
            bool group=!householdEditor.PonyEditorOpen;
            preview.targetTexture=group?familyTexture:previewTexture;
            preview.aspect=group?988f/424f:376f/546f;
            var models=householdEditor.ActivePreviews;
            previewRenderers.Clear();
            foreach(var model in models)previewRenderers.AddRange(model.GetComponentsInChildren<Renderer>(false));
            bool changed=group!=groupMode||models.Length!=previewCount||previewModel!=householdEditor.SelectedPreview;
            if(changed) {
                bool found=false;var combined=new Bounds();
                foreach(var renderer in previewRenderers) {
                    if(!renderer.enabled)continue;
                    if(!found){combined=renderer.bounds;found=true;}else combined.Encapsulate(renderer.bounds);
                }
                preview.transform.position=(found?combined.center:previewStage.position+V(0,.95f,0))-preview.transform.forward*10;
                preview.orthographicSize=group?1.1f:1.05f;
                previewModel=householdEditor.SelectedPreview;previewCount=models.Length;groupMode=group;
            }
            float extent=group?1.1f:1.05f;
            var matrix=preview.worldToCameraMatrix;
            foreach(var renderer in previewRenderers) {
                if(!renderer.enabled)continue;
                var bounds=renderer.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                    var point=matrix.MultiplyPoint3x4(bounds.center+Vector3.Scale(bounds.extents,V(x,y,z)));
                    extent=Mathf.Max(extent,Mathf.Max(Mathf.Abs(point.y)+.07f,(Mathf.Abs(point.x)+.07f)/preview.aspect));
                }
            }
            preview.orthographicSize=Mathf.Max(preview.orthographicSize,extent*1.03f);
            preview.Render();
        }
        private void Resize() {
            lastScreen=new Vector2(Screen.width,Screen.height);float scale=Mathf.Min(Screen.width/800f,Screen.height/600f);
            root.localScale=Vector3.one*scale;
            view.rect=new UnityEngine.Rect(0,0,1,1);view.aspect=4f/3f;
            foreach(var home in homes) {
                var minimum=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
                var maximum=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                    var point=view.WorldToViewportPoint(home.bounds.center+Vector3.Scale(home.bounds.extents,new Vector3(x,y,z)));
                    var pixel=new Vector2((point.x-.5f)*800,(point.y-.5f)*600);
                    minimum=Vector2.Min(minimum,pixel);maximum=Vector2.Max(maximum,pixel);
                }
                var rect=(RectTransform)home.button.transform;
                rect.anchoredPosition=(minimum+maximum)*.5f;
                rect.sizeDelta=Vector2.Max(new Vector2(70,50),maximum-minimum+Vector2.one*8);
            }
            PositionTooltip();
        }
        private void OnDestroy() {
            Loc.Changed-=LanguageChanged;
            hovered=null;
            if(familyStage)Destroy(familyStage.gameObject);
            if(previewStage)Destroy(previewStage.gameObject);
            foreach(var key in ownedMeshes)Carve.ReleaseOwned(key);
            if(view)view.targetTexture=null;
            if(mapTexture){mapTexture.Release();Destroy(mapTexture);}
            if(preview)Destroy(preview.gameObject);
            if(previewTexture){previewTexture.Release();Destroy(previewTexture);}
            if(familyTexture){familyTexture.Release();Destroy(familyTexture);}
            if(meadow)Destroy(meadow);
            if(riverWater)Destroy(riverWater);
            if(riverRock)Destroy(riverRock);
        }

        private void DrawHome(Home home,Transform scenery) {
            var model=new GameObject("Lot miniature "+home.id).transform;model.SetParent(scenery,false);model.localPosition=home.position;home.model=model;
            var data=home.data;
            // Keep the usual tile scale; fit very large saved buildings inside their address.
            var contents=new GameObject("Saved property").transform;contents.SetParent(model,false);
            string key="Neighborhood preview "+previewId+" "+home.id;
            ownedMeshes.Add(key+" floors");ownedMeshes.Add(key+" walls");ownedMeshes.Add(key+" roof mesh");
            Part(contents,key+" floors",Vector3.zero,b=>{
                foreach(var f in data.floorTileDatas??Array.Empty<FloorTileData>()) {
                    int c=f.floorGuid==Finishes.Id(2).ToString()?0x706b91:f.floorGuid==Finishes.Id(3).ToString()?0xb4c3b4:0xbca17b;
                    b.Box(c,V(f.x+.5f,.025f,f.y+.5f),V(.99f,.05f,.99f),0);
                }
            });
            Part(contents,key+" walls",Vector3.zero,b=>{
                foreach(var wall in data.wallDatas??Array.Empty<WallData>()) {
                    bool across=wall.direction==1;bool diagonal=wall.direction>2;
                    var center=V(wall.x+(across||diagonal?.5f:0),1.25f,wall.y+(!across||diagonal?.5f:0));
                    b.Box(0xc9bd9e,center,diagonal?V(1.414f,2.5f,.1f):across?V(1,2.5f,.1f):V(.1f,2.5f,1),0,yaw:diagonal?(wall.direction==3?45:-45):0);
                }
            });
            foreach(var obj in data.propertyObjectDatas??Array.Empty<PropertyObjectData>()) {
                if(!obj.furnitureGuid.StartsWith("ac5f7c09-d2c3-4013-b7ba-",StringComparison.OrdinalIgnoreCase))continue;
                if(!int.TryParse(obj.furnitureGuid.Substring(24),out int id)||!Enum.IsDefined(typeof(CottageKit.Item),id))continue;
                var item=(CottageKit.Item)id;
                var preset=FurniturePresets.Instance.GetFurniturePreset(new Guid(obj.furnitureGuid));
                var size=preset.GetTileSize();var rotation=Quaternion.Euler(0,(obj.rotation-1)*90,0);
                var offset=V(obj.x+.5f,0,obj.y+.5f)+rotation*V(size.x*.5f-.5f,0,size.y*.5f-.5f);
                var part=Part(contents,"Briar "+item,offset,b=>Furnishings.Draw(b,item));
                part.localRotation=rotation;
            }
            home.roofs=new GameObject("Saved roofs").transform;home.roofs.SetParent(contents,false);
            Part(home.roofs,key+" roof mesh",Vector3.zero,b=>{
                foreach(var roof in data.roofDatas??Array.Empty<RoofData>()) {
                    float width=Mathf.Abs(roof.x2-roof.x1)+1,depth=Mathf.Abs(roof.y2-roof.y1)+1;
                    float top=Mathf.Max(1,roof.height)*.5f,pitch=Mathf.Atan2(top,width*.5f)*Mathf.Rad2Deg;
                    int tint=roof.skin==1?0x9b6244:roof.skin==2?0x685e7b:0x62686c;
                    for(int side=-1;side<=1;side+=2)b.Box(tint,V((roof.x1+roof.x2+1)*.5f+side*width*.25f,2.55f+top*.5f,(roof.y1+roof.y2+1)*.5f),V(Mathf.Sqrt(width*width*.25f+top*top)+.2f,.12f,depth+.3f),0,roll:-side*pitch);
                }
            });
            var rendered=contents.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r=>r.GetComponent<MeshFilter>().sharedMesh.vertexCount>0).ToArray();
            bool developed=rendered.Length>0;
            if(!developed) {
                // The original neighborhood leaves undeveloped land as grass.
                // Its invisible hit area still reveals the lot's real tooltip.
                home.bounds=new Bounds(home.position,V(5.3f,.03f,5.3f));
                return;
            }
            var bounds=rendered.Length>0?rendered[0].bounds:new Bounds(home.position,Vector3.one);
            foreach(var renderer in rendered.Skip(1))bounds.Encapsulate(renderer.bounds);
            float scale=developed?Mathf.Min(.27f,5.3f/Mathf.Max(bounds.size.x,bounds.size.z)):1;
            var localCenter=bounds.center-home.position;
            contents.localScale=Vector3.one*scale;
            contents.localPosition=V(-localCenter.x*scale,0,-localCenter.z*scale);
            home.bounds=new Bounds(home.position+Vector3.up*localCenter.y*scale,bounds.size*scale);
        }
        private void DrawScenery(Transform p) {
            var ground=Part(p,"Neighborhood meadow",Vector3.zero,b=>
                b.Box(0x5f7e3b,V(0,-.07f,0),V(200,.12f,200),0));
            meadow=new Material(Resources.Load<Shader>("BriarNeighborhood")){name="Neighborhood grass"};
            ground.GetComponent<MeshRenderer>().sharedMaterial=meadow;
            var road=new List<Vector3>();
            for(int corner=0;corner<4;corner++)for(int step=0;step<24;step++) {
                float a=(corner*90+step*90f/23)*Mathf.Deg2Rad;
                float cx=corner==0||corner==3?11:-11,cz=corner<2?11:-11;
                road.Add(V(cx+3*Mathf.Cos(a),.035f,cz+3*Mathf.Sin(a)));
            }
            // The base-game stream crosses the road twice. It descends through
            // the rocky bank inside the loop, then bends around the lower right.
            var bends=new[]{new Vector2(394,-45),new Vector2(395,64),new Vector2(394,126),
                new Vector2(421,183),new Vector2(520,235),new Vector2(612,298),
                new Vector2(685,337),new Vector2(751,369),new Vector2(827,421),
                new Vector2(814,485),new Vector2(757,530),new Vector2(741,620)}.Select(MapGround).ToArray();
            var river=new List<Vector3>();
            for(int i=0;i<bends.Length-1;i++)for(int j=0;j<8;j++) {
                float t=j/8f,t2=t*t,t3=t2*t;
                var a=bends[Mathf.Max(0,i-1)];var b=bends[i];var c=bends[i+1];var d=bends[Mathf.Min(bends.Length-1,i+2)];
                river.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t2+(-a+3*b-3*c+d)*t3));
            }
            river.Add(bends[bends.Length-1]);
            float DistanceToPath(Vector3 point,List<Vector3> path,bool closed=false) {
                float nearest=float.MaxValue;
                int count=closed?path.Count:path.Count-1;
                for(int i=0;i<count;i++) {
                    var a=path[i];var d=path[(i+1)%path.Count]-a;
                    a.y=0;d.y=0;point.y=0;
                    float t=Mathf.Clamp01(Vector3.Dot(point-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
                    nearest=Mathf.Min(nearest,(point-a-t*d).sqrMagnitude);
                }
                return Mathf.Sqrt(nearest);
            }
            void Strip(Carve b,Vector3 a,Vector3 end,float width,int color,float y) {
                a.y=end.y=0;
                var delta=end-a;float angle=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                b.Box(color,(a+end)*.5f+Vector3.up*y,V(width,.025f,delta.magnitude+.06f),0,yaw:angle);
            }
            var canyonTrees=new List<Vector4>();
            var rocks=Part(p,"Neighborhood river banks",Vector3.zero,b=>{
                // The original canyon is asymmetric: broken high rock on the
                // back bank, scattered low ledges in front, and open grassy shore.
                // Each outcrop ends at ground level instead of continuing as a canal.
                void Outcrop(int side,int first,int length,float height,float width,int seed) {
                    var random=new System.Random(seed);
                    var crests=new float[length+1];var widths=new float[length+1];var toes=new float[length+1];
                    for(int i=0;i<=length;i++) {
                        crests[i]=height*(.67f+.58f*(float)random.NextDouble());
                        widths[i]=width*(.75f+.47f*(float)random.NextDouble());
                        toes[i]=.87f+.43f*(float)random.NextDouble();
                    }
                    Vector3 Bank(float u,float v) {
                        float along=(side>0?1-u:u)*length;
                        int k=Mathf.Min(length-1,Mathf.FloorToInt(along));float f=along-k;
                        float t=first+along;
                        int i=Mathf.Min(river.Count-2,Mathf.FloorToInt(t));float blend=t-i;
                        var at=Vector3.Lerp(river[i],river[i+1],blend);
                        var d=(river[Mathf.Min(i+2,river.Count-1)]-river[Mathf.Max(0,i-1)]).normalized;
                        var normal=V(-d.z,0,d.x);
                        float toe=Mathf.Lerp(toes[k],toes[k+1],f);
                        float spread=Mathf.Lerp(widths[k],widths[k+1],f);
                        float crown=Mathf.Lerp(crests[k],crests[k+1],f);
                        float edge=Mathf.SmoothStep(0,1,Mathf.Min(u*7,(1-u)*9));
                        var shoulder=at+normal*(side*(toe+spread*.32f));
                        float bridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,1.75f,DistanceToPath(shoulder,road,true)));
                        float profile=v<.68f?v/.68f:v<.80f?Mathf.Lerp(1,.88f,(v-.68f)/.12f):.88f*(1-(v-.80f)/.20f);
                        float outward=v<.68f?.23f*v/.68f:v<.80f?Mathf.Lerp(.23f,.58f,(v-.68f)/.12f):Mathf.Lerp(.58f,1,(v-.80f)/.20f);
                        at.y=.008f+crown*edge*bridge*profile;
                        float fracture=.10f*Mathf.Sin(along*4.1f+seed)*Mathf.Sin(v*Mathf.PI);
                        return at+normal*(side*(toe+spread*outward+fracture));
                    }
                    var levels=new[]{0f,.12f,.33f,.50f,.68f,.80f,1f};
                    var stone=new[]{0x969b93,0x899087,0xa7a69b,0x989487,0xa69b85,0x8b928a};
                    int faces=length*3;
                    for(int face=0;face<faces;face++) {
                        float lo=face/(float)faces,hi=(face+1f)/faces;
                        int tint=stone[random.Next(stone.Length)];
                        for(int band=0;band<levels.Length-1;band++) {
                            float bottom=levels[band],top=levels[band+1];
                            int color=band==levels.Length-2?0x5c713f:tint;
                            b.Surface(color,(u,v)=>Bank(Mathf.Lerp(lo,hi,u),Mathf.Lerp(bottom,top,v)),1,1);
                        }
                    }
                    int trees=side>0?length/2+1:2;
                    for(int j=0;j<trees;j++) {
                        float u=(j+.45f+.35f*(float)random.NextDouble())/trees;
                        var at=Bank(u,.73f+.22f*(float)random.NextDouble());
                        if(DistanceToPath(at,road,true)<1.02f)continue;
                        canyonTrees.Add(new Vector4(at.x,at.y,at.z,.43f+.47f*(float)random.NextDouble()));
                    }
                }
                Outcrop(1,15,7,1.12f,1.65f,218);
                Outcrop(1,24,8,1.72f,1.94f,301);
                Outcrop(1,34,5,2.06f,2.05f,412);
                Outcrop(1,41,7,1.53f,1.72f,507);
                Outcrop(1,50,6,1.83f,1.98f,622);
                Outcrop(-1,19,4,.24f,.73f,731);
                Outcrop(-1,27,4,.34f,.91f,838);
                Outcrop(-1,35,5,.55f,1.12f,943);
                Outcrop(-1,44,4,.38f,.84f,1051);
                Outcrop(-1,51,5,.62f,1.16f,1159);
                // Three angular, low islands interrupt the current; they do not
                // repeat along both banks or continue beyond the rocky canyon.
                foreach(int i in new[]{27,39,50}) {
                    var direction=(river[i+1]-river[i]).normalized;
                    var normal=V(-direction.z,0,direction.x);
                    var at=river[i]+normal*(i==39?.53f:-.55f);
                    float radius=i==50?.76f:.48f,height=i==50?.29f:.16f;
                    b.Surface(0x999d94,(u,v)=>{
                        float a=u*Mathf.PI*2;
                        float rough=1+.13f*Mathf.Sin(a*3+i)+.09f*Mathf.Cos(a*5-i);
                        float top=v<.70f?1-.10f*v:.93f*(1-(v-.70f)/.30f);
                        return at+V(Mathf.Cos(a)*radius*v*rough,.008f+height*top,Mathf.Sin(a)*radius*.73f*v*rough);
                    },10,4);
                }
            });
            riverRock=new Material(Resources.Load<Shader>("BriarNeighborhood")){name="Neighborhood canyon rock"};
            riverRock.SetFloat("_Rock",1);rocks.GetComponent<MeshRenderer>().sharedMaterial=riverRock;
            Part(p,"Neighborhood canyon pines",Vector3.zero,b=>{
                for(int i=0;i<canyonTrees.Count;i++) {
                    var tree=canyonTrees[i];DrawMapTree(b,V(tree.x,tree.y,tree.z),tree.w,false,321+i*7);
                }
            });
            var water=Part(p,"Neighborhood river water",Vector3.zero,b=>{
                for(int i=0;i<river.Count-1;i++)Strip(b,river[i],river[i+1],2.20f,0x35405d,.023f);
            });
            riverWater=new Material(Resources.Load<Shader>("BriarNeighborhood")){name="Neighborhood water"};
            riverWater.SetFloat("_Water",1);water.GetComponent<MeshRenderer>().sharedMaterial=riverWater;
            Part(p,"Neighborhood river foam",Vector3.zero,b=>{
                for(int i=18;i<70;i+=11) {
                    var a=river[i];var d=(river[i+1]-a).normalized;var n=V(-d.z,0,d.x);
                    for(int k=-3;k<=3;k++) {
                        var q=a+n*(k*.22f)+d*(.03f*k*k);
                        b.Oval(k%2==0?0xbcc5c7:0x899aa7,q+V(0,.045f,0),V(.14f,.018f,.26f),yaw:Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,sides:8);
                    }
                }
            });
            Part(p,"Neighborhood loop road",Vector3.zero,b=>{
                for(int i=0;i<road.Count;i++) {
                    var a=road[i];var end=road[(i+1)%road.Count];
                    Strip(b,a,end,1.58f,0xb6b8ad,.045f);Strip(b,a,end,1.32f,0x666a6e,.061f);
                    var delta=(end-a).normalized;var normal=V(-delta.z,0,delta.x);
                    for(int side=-1;side<=1;side+=2)Strip(b,a+normal*(side*.036f),end+normal*(side*.036f),.018f,0xb4a268,.079f);
                    if(DistanceToPath((a+end)*.5f,river)<1.9f) {
                        for(int side=-1;side<=1;side+=2) {
                            var edge=normal*(side*.78f);
                            Strip(b,a+edge,end+edge,.07f,0x745a41,.26f);
                            if(i%2==0)b.Post(0xc0bca5,a+edge,a+edge+Vector3.up*.29f,.055f,.05f,4);
                        }
                    }
                }
                // The entrance is the original divided avenue, with a planted
                // median, rather than a second single-width country road.
                var from=V(-14,0,-5);var to=V(-100,0,-5);
                Strip(b,from,to,3.1f,0xb6b8ad,.045f);
                for(int side=-1;side<=1;side+=2) {
                    var edge=Vector3.forward*(side*.91f);
                    Strip(b,from+edge,to+edge,1.02f,0x666a6e,.061f);
                }
                Strip(b,from+V(-.4f,0,0),to,.48f,0x58763a,.078f);
            });
            var positions=MapAddresses.Select(MapGround).ToArray();
            var rng=new System.Random(2000);
            for(int group=0;group<6;group++)Part(p,"Neighborhood woodland "+group,Vector3.zero,b=>{
                for(int n=0;n<360;n++) {
                    float x=(float)rng.NextDouble()*60-30,z=(float)rng.NextDouble()*60-30;
                    var at=V(x,0,z);
                    bool inner=Mathf.Abs(x)<12&&Mathf.Abs(z)<12;
                    if(inner&&n%8!=0)continue;
                    if(DistanceToPath(at,road,true)<1.02f || x< -13&&Mathf.Abs(z+5)<1.72f)continue;
                    if(positions.Any(q=>(q-at).sqrMagnitude<9.5f))continue;
                    if(DistanceToPath(at,river)<2.30f)continue;
                    // The upper-left hill is open in the original backdrop.
                    var viewport=view.WorldToViewportPoint(at);
                    if(viewport.x>.08f&&viewport.x<.34f&&viewport.y>.65f&&viewport.y<.89f&&n%6!=0)continue;
                    float h=.45f+(float)rng.NextDouble()*.72f;
                    if(!inner)h*=1.14f;
                    bool broadleaf=n%7==0;
                    DrawMapTree(b,at,h,broadleaf,n);
                }
            });
            Part(p,"Neighborhood avenue trees",Vector3.zero,b=>{
                for(int i=0;i<27;i++)DrawMapTree(b,V(-15.5f-i*.9f,0,-5),.57f,false,i);
            });
        }
        private static void DrawMapTree(Carve b,Vector3 at,float h,bool broadleaf,int seed) {
            b.Oval(0x304b27,at+V(-.13f,.002f,-.04f),V(h*.31f,.012f,h*.23f),yaw:35,sides:10);
            b.Post(0x6c5a3f,at,at+Vector3.up*h*.72f,.035f,.017f,6);
            if(broadleaf) {
                for(int j=0;j<5;j++) {
                    float a=(j*137+seed*17)*Mathf.Deg2Rad;
                    var center=at+V(Mathf.Sin(a)*h*.16f,h*(.58f+.09f*(j%3)),Mathf.Cos(a)*h*.16f);
                    b.Oval(j%2==0?0x567838:0x678743,center,V(h*.22f,h*.29f,h*.23f),yaw:seed*11,sides:9);
                }
            } else {
                for(int k=0;k<5;k++) {
                    float level=.19f+k*.14f,radius=h*(.26f-k*.037f);
                    for(int side=0;side<3;side++) {
                        float a=(side*120+k*37+seed*13)*Mathf.Deg2Rad;
                        var offset=V(Mathf.Sin(a)*radius*.19f,0,Mathf.Cos(a)*radius*.19f);
                        b.Post((k+side+seed)%3==0?0x345c2d:0x284d28,
                            at+Vector3.up*h*level+offset,at+Vector3.up*h*(level+.33f)+offset*.3f,
                            radius*(side==0?1:.8f),0,7);
                    }
                }
            }
        }
    }
    internal sealed class NeighborhoodHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
        internal Action enter,leave;
        public void OnPointerEnter(PointerEventData e)=>enter?.Invoke();
        public void OnPointerExit(PointerEventData e)=>leave?.Invoke();
        private void OnDisable()=>leave?.Invoke();
    }
}

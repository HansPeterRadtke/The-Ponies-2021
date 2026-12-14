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
        private readonly List<Home> homes=new List<Home>();
        private readonly string previewId=Guid.NewGuid().ToString("N");
        private readonly List<string> ownedMeshes=new List<string>();
        private RectTransform root,tip,families,creator,dialog;
        private Camera view,preview;
        private RenderTexture previewTexture,mapTexture;
        private Transform previewStage;
        private Material meadow;
        private readonly List<Renderer> previewRenderers=new List<Renderer>();
        private TownHomes householdEditor;
        private Text tipText;
        private RawImage[] tipFaces;
        private readonly Dictionary<int,RawImage[]> familyFaces=new Dictionary<int,RawImage[]>();
        private Button createFamily,enterFamily;
        private Home selected,hovered;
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
            var t=Rect(p,name,x,y,w,h).gameObject.AddComponent<Text>();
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
            var canvas=oldButtons[0].GetComponentInParent<Canvas>().rootCanvas;
            var scaler=canvas.GetComponent<CanvasScaler>();
            if(scaler)scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            var oldPanel=canvas.transform.Find("Panel");
            var backdrop=Rect(canvas.transform,"Neighborhood backdrop",0,0,0,0);
            backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;
            backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;Fill(backdrop,Navy);
            root=Rect(canvas.transform,"Neighborhood",0,0,800,600);
            root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);root.anchoredPosition=Vector2.zero;
            view=Camera.main;view.orthographic=true;view.orthographicSize=15.4f;
            view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color32(79,106,49,255);
            view.transform.rotation=Quaternion.Euler(30,45,0);view.transform.position=-view.transform.forward*85;
            view.farClipPlane=180;view.aspect=4f/3f;
            mapTexture=new RenderTexture(1600,1200,24){name="Neighborhood map",antiAliasing=2};
            view.targetTexture=mapTexture;
            var map=Rect(root,"Neighborhood image",0,0,800,600).gameObject.AddComponent<RawImage>();
            map.texture=mapTexture;map.raycastTarget=false;
            Shader.SetGlobalVector("_OrchardAir",Vector4.zero);Shader.SetGlobalFloat("_BriarRain",0);
            var landscape=new GameObject("Neighborhood scenery").transform;
            DrawScenery(landscape);
            // These are the seven existing addresses, in the retail map's road layout.
            var positions=new[]{V(-9,0,-8),V(-18,0,2),V(-8,0,-20),V(20,0,6),V(-5,0,2),V(4,0,9),V(3,0,-6)};
            var ids=new[]{0,1,2,3,4,TownHomes.Willow,TownHomes.Maple};
            var loader=new PropertyLoader();
            for(int i=0;i<ids.Length;i++) {
                var home=new Home{id=ids[i],position=positions[i],saved=loader.PropertyExists(ids[i])};
                try {home.data=loader.LoadOrCreateProperty(home.id);} catch(Exception e) {Debug.LogException(e);continue;}
                homes.Add(home);DrawHome(home,landscape);
                var button=i<oldButtons.Length?oldButtons[i]:Button(root,"Address "+home.id,"",0,0,104,86,()=>Choose(home));
                if(i<oldButtons.Length) {
                    button.transform.SetParent(root,false);
                    // Keep the serialized entry points for the five original lots.
                    foreach(var text in button.GetComponentsInChildren<Text>())text.gameObject.SetActive(false);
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
            MakeTopControls();MakeTooltip();MakeFamilyWindow();MakeCreator();MakeQuitDialog();
            Resize();
        }

        private void MakeTopControls() {
            RoundControl("Select or Create Family",0,250,3,OpenFamilies);
            var bulldoze=RoundControl("Evict or Bulldoze",1,312,3,null);
            bulldoze.interactable=false;bulldoze.image.color=Color.gray; // No eviction persistence exists in this fork.
            RoundControl("Exit to desktop",2,446,3,()=>dialog.gameObject.SetActive(true));
            var web=RoundControl("View Web Pages",3,745,3,null);
            web.interactable=false;web.image.color=Color.gray; // No neighborhood album/web export is available.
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
            if(FamilySelectionOpen||HouseholdEditorOpen||dialog.gameObject.activeSelf)return;
            if(hovered?.roofs)hovered.roofs.gameObject.SetActive(true);
            hovered=home;if(home.roofs)home.roofs.gameObject.SetActive(false);
            tipText.text=Description(home);ShowFaces(tipFaces,home);tip.gameObject.SetActive(true);
            PositionTooltip();tip.SetAsLastSibling();
        }
        private static string Description(Home h) {
            string address=string.IsNullOrWhiteSpace(h.data.streetName)?"Empty lot "+h.id:h.data.streetName;
            if(h.data.name=="untitled")address="Empty lot "+h.id;
            bool occupied=h.data.householdData!=null && (h.id==0||h.saved);
            long objects=h.data.propertyObjectDatas?.Sum(o=>(long)Mathf.Max(0,o.value))??0;
            if(!occupied)return address+"\n"+(h.data.name=="untitled"?"Vacant land":"Unoccupied house")+"\nFurnishings: §"+objects.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
            return address+"\n"+h.data.householdData.householdName+"\n§"+((long)h.data.householdData.money+objects).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+"   "+HouseholdFriends(h)+" friends";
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
                rig.Apply(Mathf.Clamp(look?.palette??0,0,5),Mathf.Clamp(look?.accessory??0,0,5),look?.paint??default);
                rig.enabled=false;h.faces.Add(rig);
            }
        }

        private void MakeFamilyWindow() {
            families=Rect(root,"Select A Family",0,0,800,600);Fill(families,Navy);
            Label(families,"Family title","SELECT A FAMILY",50,18,700,34,21).alignment=TextAnchor.MiddleCenter;
            var frame=Rect(families,"Family list frame",40,66,720,432).gameObject.AddComponent<RawImage>();
            frame.texture=Resources.Load<Texture2D>("NeighborhoodClassic/Box_Households");frame.raycastTarget=false;
            var available=homes.Where(h=>h.data.householdData!=null).ToArray();
            for(int row=0;row<6;row++) {
                var home=row<available.Length?available[row]:null;
                var b=Button(families,home==null?"Empty family slot "+row:"Family "+home.id,"",47,74+row*69,706,65,
                    home==null?(Action)null:()=>SelectFamily(home));
                Skin(b,"btn_fam");b.interactable=home!=null;
                if(home==null)b.image.color=new Color(.55f,.55f,.55f);
                if(home==null)continue;
                string name=home.saved||home.id==0?home.data.householdData.householdName:TownHomes.Address(home.id);
                Label(b.transform,"Family surname",name,12,4,162,56,16);
                var faces=Enumerable.Range(0,8).Select(i=>Face(b.transform,"Family member "+i,178+i*46,10,44)).ToArray();
                familyFaces.Add(home.id,faces);
                bool placed=home.saved||home.id==0;
                long funds=home.data.householdData.money+(home.data.propertyObjectDatas?.Sum(o=>(long)Mathf.Max(0,o.value))??0);
                Label(b.transform,"Family assets",placed?"§"+funds.ToString("N0",System.Globalization.CultureInfo.InvariantCulture):"New household",560,4,134,25,14).alignment=TextAnchor.MiddleRight;
                Label(b.transform,"Family friends",placed?HouseholdFriends(home)+" friends":"",560,31,134,25,14).alignment=TextAnchor.MiddleRight;
            }
            Button(families,"Close family selection","Cancel",108,527,130,38,CloseWindows);
            createFamily=Button(families,"Create Family","",350,516,87,60,()=>{
                var empty=homes.FirstOrDefault(h=>TownHomes.IsNewAddress(h.id)&&!h.saved);
                if(empty!=null)OpenCreator(empty);
            });
            Skin(createFamily,"btn_newfam");FamilyHint(createFamily,"Create a new family");
            var remove=Button(families,"Delete Family","",437,516,82,60,null);
            Skin(remove,"btn_delfam");remove.interactable=false;remove.image.color=Color.gray;
            FamilyHint(remove,"Delete family — unavailable");
            enterFamily=Button(families,"Enter selected family","",519,516,92,60,()=>{if(selected!=null)Choose(selected);});
            Skin(enterFamily,"btn_impfam");FamilyHint(enterFamily,"Enter the selected home, or create its household");
            families.gameObject.SetActive(false);
        }
        public void OpenFamilies() {
            CloseWindows();families.gameObject.SetActive(true);families.SetAsLastSibling();
            createFamily.interactable=homes.Any(h=>TownHomes.IsNewAddress(h.id)&&!h.saved);
            createFamily.image.color=createFamily.interactable?Color.white:Color.gray;
            foreach(var home in homes)if(familyFaces.TryGetValue(home.id,out var faces))ShowFaces(faces,home);
            SelectFamily(homes.FirstOrDefault(h=>h.data.householdData!=null));
        }
        private void SelectFamily(Home home) {
            selected=home;
            enterFamily.interactable=home!=null;
            enterFamily.image.color=home!=null?Color.white:Color.gray;
            foreach(var b in families.GetComponentsInChildren<Button>())
                if(b.name.StartsWith("Family "))b.image.sprite=Art(home!=null&&b.name=="Family "+home.id?"btn_fam_press":"btn_fam_norm");
        }
        private void Choose(Home home) {
            if(closing)return;
            if(TownHomes.IsNewAddress(home.id)&&!home.saved)OpenCreator(home);
            else {closing=true;GameController.Instance.EnterLot(home.id);}
        }
        private void MakeCreator() {
            creator=Window(root,"Create A Family","Create A Family",30,30,740,540);
            var controls=Rect(creator,"Household details",10,42,330,480);
            var stage=new GameObject("Household preview stage").transform;stage.position=V(1000,0,0);previewStage=stage;
            preview=new GameObject("Household preview camera").AddComponent<Camera>();preview.enabled=false;
            preview.orthographic=true;preview.orthographicSize=2.1f;preview.clearFlags=CameraClearFlags.SolidColor;
            preview.backgroundColor=Blue;preview.farClipPlane=12;
            preview.transform.rotation=Quaternion.Euler(8,0,0);
            preview.transform.position=stage.position+V(0,.8f,-.5f)-preview.transform.forward*6;
            previewTexture=new RenderTexture(512,600,24){name="Create a family preview",antiAliasing=2};
            preview.targetTexture=previewTexture;
            var image=Rect(creator,"Household preview",350,43,377,480).gameObject.AddComponent<RawImage>();
            image.texture=previewTexture;image.raycastTarget=false;
            householdEditor=gameObject.AddComponent<TownHomes>();householdEditor.Install(controls,stage,false);
            householdEditor.Closed=()=>creator.gameObject.SetActive(false);
            creator.gameObject.SetActive(false);
        }
        private void OpenCreator(Home home) {CloseWindows();preview.orthographicSize=2.1f;creator.gameObject.SetActive(true);creator.SetAsLastSibling();householdEditor.Begin(home.id);}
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
            if(creator)creator.gameObject.SetActive(false);
            if(dialog)dialog.gameObject.SetActive(false);
        }
        private void Update() {
            if(lastScreen.x!=Screen.width||lastScreen.y!=Screen.height)Resize();
            if(Input.GetKeyDown(KeyCode.Escape)&&!HouseholdEditorOpen)CloseWindows();
        }
        private void LateUpdate() {
            if(!creator||!creator.gameObject.activeSelf||!preview)return;
            // Fit after the residents' pose update. Grow only while this editor is
            // open, so a moving tail cannot clip or make the camera breathe.
            previewRenderers.Clear();previewStage.GetComponentsInChildren(false,previewRenderers);
            float extent=2.1f;
            var matrix=preview.worldToCameraMatrix;
            foreach(var renderer in previewRenderers) {
                if(!renderer.enabled)continue;
                var bounds=renderer.bounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2) {
                    var point=matrix.MultiplyPoint3x4(bounds.center+Vector3.Scale(bounds.extents,V(x,y,z)));
                    extent=Mathf.Max(extent,Mathf.Max(Mathf.Abs(point.y)+.08f,(Mathf.Abs(point.x)+.08f)/preview.aspect));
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
            hovered=null;
            foreach(var key in ownedMeshes)Carve.ReleaseOwned(key);
            if(view)view.targetTexture=null;
            if(mapTexture){mapTexture.Release();Destroy(mapTexture);}
            if(preview)Destroy(preview.gameObject);
            if(previewTexture){previewTexture.Release();Destroy(previewTexture);}
            if(meadow)Destroy(meadow);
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
                Part(contents,"Vacant lot plot "+home.id,Vector3.zero,b=>{
                    b.Box(0x687d43,V(0,.015f,0),V(4,.03f,3.8f),0);
                    for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2)b.Box(0xc8c9ae,V(s*1.95f,.075f,t*1.85f),V(.10f,.15f,.10f),0);
                });
                rendered=contents.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r=>r.GetComponent<MeshFilter>().sharedMesh.vertexCount>0).ToArray();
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
            meadow=new Material(Resources.Load<Shader>("BriarMeadow")) {
                name="Neighborhood grass",mainTexture=Texture2D.grayTexture
            };
            ground.GetComponent<MeshRenderer>().sharedMaterial=meadow;
            var road=new List<Vector3>();
            for(int corner=0;corner<4;corner++)for(int step=0;step<24;step++) {
                float a=(corner*90+step*90f/23)*Mathf.Deg2Rad;
                float cx=corner==0||corner==3?11:-11,cz=corner<2?11:-11;
                road.Add(V(cx+3*Mathf.Cos(a),.035f,cz+3*Mathf.Sin(a)));
            }
            Part(p,"Neighborhood loop road",Vector3.zero,b=>{
                void Strip(Vector3 a,Vector3 end,float width,int color,float y) {
                    Vector3 delta=end-a;float angle=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                    b.Box(color,(a+end)*.5f+Vector3.up*y,V(width,.025f,delta.magnitude+.06f),0,yaw:angle);
                }
                for(int i=0;i<road.Count;i++) {
                    Vector3 a=road[i],end=road[(i+1)%road.Count];
                    Strip(a,end,1.50f,0xc0bda6,.015f);Strip(a,end,1.20f,0x64666a,.032f);
                    Strip(a,end,.035f,0xd1bb71,.049f);
                }
                var from=V(-14,.04f,-5);var to=V(-100,.04f,-5);
                Strip(from,to,1.5f,0xc0bda6,.015f);Strip(from,to,1.2f,0x64666a,.032f);Strip(from,to,.035f,0xd1bb71,.049f);
            });
            Part(p,"Neighborhood river",Vector3.zero,b=>{
                for(int i=-24;i<26;i++) {
                    float x=17+1.6f*Mathf.Sin(i*.13f),next=17+1.6f*Mathf.Sin((i+1)*.13f);
                    Vector3 a=V(x,.019f,i*1.4f),end=V(next,.019f,(i+1)*1.4f);
                    b.Box(0x465b6c,(a+end)*.5f,V(2.6f,.027f,1.5f),0);
                    if(i%2==0)for(int side=-1;side<=1;side+=2)b.Oval(i%3==0?0x9c9e8e:0x7d8477,V(x+side*1.5f,.13f,i*1.4f),V(.55f,.34f,.84f),sides:8);
                }
            });
            bool OnRoad(float x,float z) {
                var point=new Vector2(x,z);
                bool Near(Vector2 a,Vector2 end) {
                    var delta=end-a;
                    float t=Mathf.Clamp01(Vector2.Dot(point-a,delta)/Mathf.Max(.0001f,delta.sqrMagnitude));
                    return (point-a-delta*t).sqrMagnitude<1.25f*1.25f;
                }
                if(Near(new Vector2(-14,-5),new Vector2(-100,-5)))return true;
                for(int i=0;i<road.Count;i++) {
                    var a=road[i];var end=road[(i+1)%road.Count];
                    if(Near(new Vector2(a.x,a.z),new Vector2(end.x,end.z)))return true;
                }
                return false;
            }
            var random=new System.Random(2000);
            for(int group=0;group<4;group++)Part(p,"Neighborhood trees "+group,Vector3.zero,b=>{
                for(int n=0;n<100;n++) {
                    float x=(float)random.NextDouble()*48-24,z=(float)random.NextDouble()*48-24;
                    // Keep the central lawn sparse and the seven address footprints clear.
                    if(Mathf.Abs(x)<12&&Mathf.Abs(z)<12&&n%4!=0)continue;
                    if(OnRoad(x,z))continue;
                    if((x+9)*(x+9)+(z+8)*(z+8)<18||(x-4)*(x-4)+(z-9)*(z-9)<18||(x-3)*(x-3)+(z+6)*(z+6)<18)continue;
                    if((x+18)*(x+18)+(z-2)*(z-2)<15||(x+8)*(x+8)+(z+20)*(z+20)<15||(x-20)*(x-20)+(z-6)*(z-6)<15||(x+5)*(x+5)+(z-2)*(z-2)<15)continue;
                    if(Mathf.Abs(x-17-1.6f*Mathf.Sin(z/1.4f*.13f))<1.6f)continue;
                    float h=.6f+(float)random.NextDouble()*.85f;
                    b.Post(0x675a3f,V(x,0,z),V(x,h*.75f,z),.055f,.025f,6);
                    for(int k=0;k<3;k++)b.Post(k==2?0x2a5532:0x29492c,V(x,h*(.2f+k*.2f),z),V(x,h*(.68f+k*.16f),z),h*(.27f-k*.055f),0,7);
                }
            });
        }
    }
    internal sealed class NeighborhoodHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
        internal Action enter,leave;
        public void OnPointerEnter(PointerEventData e)=>enter?.Invoke();
        public void OnPointerExit(PointerEventData e)=>leave?.Invoke();
        private void OnDisable()=>leave?.Invoke();
    }
}

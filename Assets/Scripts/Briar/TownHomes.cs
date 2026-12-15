using System;
using System.Linq;
using Model.Data;
using Model.Ponies;
using Model.Property;
using UnityEngine;
using UnityEngine.UI;
using static Briar.Carve;

namespace Briar {
    public sealed class TownHomes : MonoBehaviour {
        // Original lot zero and the four public building lots keep their existing IDs.
        public const int Willow=101, Maple=102;
        public static bool IsNewAddress(int id) => id==Willow || id==Maple;
        public static string Address(int id) => id==Willow?"Willow House":"Maple Lodge";
        private static readonly Color32 Ink=new Color32(0,0,80,255), Deep=new Color32(0,0,80,255),
            Tile=new Color32(38,54,119,255), Cream=new Color32(235,240,248,255), Mint=new Color32(190,198,215,255), Gold=new Color32(174,184,215,255);
        private static readonly string[] Labels={"Unicorn","Pegasus","Earth pony"};
        private static readonly string[] Keys={"Kind","Coat and mane","Accessory","Temperament"};
        private static readonly int[] Limits={3,6,6,5};
        private static readonly string[] Names={"Mallow","Basil","Bramble","Lilac","Juniper","Sorrel","Flint","Rue","Dahlia","Elm","Aster","Fern"};
        private readonly MeadowPony[] models=new MeadowPony[HouseholdLibrary.MaximumMembers];
        private readonly Button[] residents=new Button[HouseholdLibrary.MaximumMembers];
        private readonly int[,] style=new int[HouseholdLibrary.MaximumMembers,4];
        private readonly int[] appearance=new int[HouseholdLibrary.MaximumMembers];
        private readonly SimsPersonality[] personalities=new SimsPersonality[HouseholdLibrary.MaximumMembers];
        private readonly Text[] personalityLabels=new Text[5];
        private readonly Button[,] personalityPoints=new Button[5,10];
        private Text personalityRemaining;
        private SimsPersonality previousPersonality;
        private readonly string[] names=new string[HouseholdLibrary.MaximumMembers], biographies=new string[HouseholdLibrary.MaximumMembers], identities=new string[HouseholdLibrary.MaximumMembers];
        private Transform garden;
        private RectTransform editor,overview;
        private Text warn,character,familyWarn,memberCount;
        private InputField nameBox,bioBox,familyBox;
        private Button finishPony,finishFamily,addPony,deletePony,editPony,useOriginals;
        private readonly Text[] values=new Text[4];
        private int selected,count;
        private int[] previousStyle;
        private int previousAppearance;
        private string previousName,previousBiography;
        private bool updating,adding;
        private HouseholdLibrary library;
        private RawImage singlePreview,groupPreview;
        internal Action Closed;
        internal Action<FamilyRecord> Saved;
        public bool IsOpen => editor&&editor.gameObject.activeInHierarchy||overview&&overview.gameObject.activeInHierarchy;
        public bool PonyEditorOpen => editor&&editor.gameObject.activeInHierarchy;
        public int MemberCount => count;
        public SimsPersonality SelectedPersonality => selected>=0&&selected<count?personalities[selected]?.Copy():null;
        public MeadowPony SelectedPreview => selected>=0&&selected<count?models[selected]:null;
        public MeadowPony[] ActivePreviews => models.Where(m=>m&&m.gameObject.activeSelf).ToArray();
        private static Sprite creatorWell,creatorButton,creatorBackdrop,creatorAction;
        private static Font Face => HearthHud.ClassicFont;
        private static RectTransform Box(Transform p,string label,float x,float y,float w,float h) {
            var r=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(p,false);
            r.anchorMin=r.anchorMax=new Vector2(x,1-y);
            r.anchorMax=new Vector2(x+w,1-y);
            r.anchorMin=new Vector2(x,1-y-h);
            r.offsetMax=r.offsetMin=Vector2.zero;
            return r;
        }
        private static Text Caption(Transform p,string caption,int size,Color tint,bool bold=true,bool literal=false) {
            var label=Box(p,"Label",.025f,.02f,.95f,.96f).gameObject;
            Text t=literal?label.AddComponent<Text>():label.AddComponent<LocalizedText>();
            t.font=Face;t.fontSize=size;
            t.resizeTextForBestFit=true;t.resizeTextMaxSize=size;t.resizeTextMinSize=11;
            t.text=caption;t.color=tint;t.supportRichText=false;t.raycastTarget=false;
            t.alignment=TextAnchor.MiddleCenter;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            return t;
        }
        private static Button Control(Transform p,string key,string text,float x,float y,float w,float h,
            UnityEngine.Events.UnityAction click,bool primary=false) {
            var panel=Box(p,key,x,y,w,h);
            var img=panel.gameObject.AddComponent<Image>();
            OrchardUI.Frame(img);
            var b=panel.gameObject.AddComponent<Button>();
            b.targetGraphic=img;
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            b.onClick.AddListener(click);
            Caption(panel,text,19,primary?Deep:Cream);
            SkillsDesk.Tint(b,primary?Gold:Tile);
            return b;
        }
        private static RectTransform Pixel(Transform p,string label,float x,float y,float w,float h) =>
            Box(p,label,x/800f,y/600f,w/800f,h/600f);
        private static Sprite Surface(bool button) {
            var cached=button?creatorButton:creatorWell;
            if(cached)return cached;
            const int w=64,h=64,radius=11;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name=button?"Creator button":"Creator blue well",filterMode=FilterMode.Bilinear};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                float dx=Mathf.Max(radius-x,x-(w-radius-1)),dy=Mathf.Max(radius-y,y-(h-radius-1));
                float edge=radius-Mathf.Sqrt(Mathf.Pow(Mathf.Max(0,dx),2)+Mathf.Pow(Mathf.Max(0,dy),2));
                edge=Mathf.Min(edge,Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y)));
                Color color=button?Color.Lerp(new Color32(0,130,220,255),new Color32(0,172,232,255),y/(float)h):
                    Color.Lerp(new Color32(12,2,193,255),new Color32(4,0,180,255),y/(float)h);
                if(edge<0)color=Color.clear;
                else if(edge<2)color=Color.Lerp(new Color32(45,34,170,255),new Color32(176,177,255,255),(x<10||y>h-10)?1:.5f);
                else if(edge<4)color=button?new Color32(29,176,242,255):new Color32(69,63,224,255);
                pixels[y*w+x]=color;
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            cached=Sprite.Create(texture,new UnityEngine.Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
            if(button)creatorButton=cached;else creatorWell=cached;
            return cached;
        }
        private static Sprite ActionSurface() {
            if(creatorAction)return creatorAction;
            // The original creator's two footer buttons are slanted cyan lozenges.
            // Keep the existing rectangular hit areas and let only the artwork slope.
            const int w=256,h=128;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Creator slanted action",filterMode=FilterMode.Bilinear};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                float px=110f*x/(w-1),py=54f*y/(h-1);
                float horizontal=px-55-35*(py/54-.5f),vertical=py-27;
                var d=new Vector2(Mathf.Abs(horizontal)-25,Mathf.Abs(vertical)-14);
                float distance=new Vector2(Mathf.Max(d.x,0),Mathf.Max(d.y,0)).magnitude+
                    Mathf.Min(Mathf.Max(d.x,d.y),0)-12;
                float edge=-distance;
                var color=Color.Lerp(new Color32(0,136,218,255),new Color32(0,178,237,255),py/54);
                float shine=Mathf.Clamp01(.5f+vertical/35-horizontal/140);
                if(edge<0)color=Color.clear;
                else if(edge<1.3f)color=Color.Lerp(new Color32(13,79,179,255),new Color32(158,222,255,255),shine);
                else if(edge<3.2f)color=Color.Lerp(new Color32(0,121,207,255),new Color32(48,198,251,255),shine);
                color.a*=Mathf.Clamp01(edge*2);
                pixels[y*w+x]=color;
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            creatorAction=Sprite.Create(texture,new UnityEngine.Rect(0,0,w,h),new Vector2(.5f,.5f));
            return creatorAction;
        }
        private static Sprite Backdrop() {
            if(creatorBackdrop)return creatorBackdrop;
            const int w=256,h=192;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Creator blue background",filterMode=FilterMode.Bilinear};
            var colors=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                float mix=.6f*x/(w-1)+.4f*(1-y/(float)(h-1));
                var color=Color.Lerp(new Color32(5,9,208,255),new Color32(25,84,240,255),mix);
                int noise=((x*197+y*269+x*y*3)&31)-15;
                color.r+=noise/1700f;color.g+=noise/1200f;color.b+=noise/1400f;
                colors[y*w+x]=color;
            }
            texture.SetPixels32(colors);texture.Apply(false,true);
            creatorBackdrop=Sprite.Create(texture,new UnityEngine.Rect(0,0,w,h),new Vector2(.5f,.5f));
            return creatorBackdrop;
        }
        internal static Image CreatorWell(RectTransform panel) {
            var image=panel.gameObject.AddComponent<Image>();image.sprite=Surface(false);image.type=Image.Type.Sliced;return image;
        }
        private static Text CreatorText(Transform p,string key,string text,float x,float y,float w,float h,int size=18,TextAnchor align=TextAnchor.MiddleCenter) {
            var t=Caption(Pixel(p,key,x,y,w,h),text,size,Cream,false);t.alignment=align;return t;
        }
        private static Button CreatorControl(Transform p,string key,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction click,bool action=false) {
            var panel=Pixel(p,key,x,y,w,h);
            var image=panel.gameObject.AddComponent<Image>();image.sprite=action?ActionSurface():Surface(true);
            image.type=action?Image.Type.Simple:Image.Type.Sliced;
            var button=panel.gameObject.AddComponent<Button>();button.targetGraphic=image;
            button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(click);
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.8f,1,1);
            colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.55f,.78f,1);colors.disabledColor=new Color(.65f,.7f,.8f);
            button.colors=colors;
            Caption(panel,text,18,Cream,false);
            return button;
        }
        private static InputField NameInput(Transform parent,string label,float x,float y,float width) {
            var panel=Pixel(parent,label,x,y,width,38);
            var image=CreatorWell(panel);
            var input=panel.gameObject.AddComponent<InputField>();input.targetGraphic=image;
            input.textComponent=Caption(Box(panel,"Text inset",.04f,.05f,.92f,.9f),"",20,Cream,false,true);
            input.textComponent.alignment=TextAnchor.MiddleLeft;
            input.customCaretColor=true;input.caretColor=Cream;input.selectionColor=new Color(.4f,.65f,1,.55f);
            input.characterLimit=32;input.lineType=InputField.LineType.SingleLine;
            input.onValidateInput=(s,i,c)=>char.IsControl(c)?(char)0:c;
            return input;
        }
        internal void Install(RectTransform panel,Transform stage,bool addresses=true) {
            library=new HouseholdLibrary();
            garden=stage;
            if(addresses) {
                var loader=new PropertyLoader();
                for(int i=0;i<2;i++) {
                    int id=i==0?Willow:Maple;
                    bool saved=loader.PropertyExists(id);
                    string heading=saved?"Play {0}":"Create at {0}";
                    var b=Control(panel,"Address "+id,"",.085f,.417f+.099f*i,.83f,.089f,
                        ()=>{if(loader.PropertyExists(id))GameController.Instance.EnterLot(id);else Begin(id);});
                    Loc.ApplyFormat(b.GetComponentInChildren<Text>(),heading,Address(id));
                }
            }
            overview=Box(panel,"Family overview",0,0,1,1);
            overview.gameObject.AddComponent<Image>().sprite=Backdrop();
            CreatorText(overview,"Family heading","CREATE A FAMILY",200,9,400,29,24);
            CreatorText(overview,"Family name prompt","Enter Last Name:",107,49,149,32,18,TextAnchor.MiddleRight);
            familyBox=NameInput(overview,"Family name",262,46,280);
            familyBox.onValueChanged.AddListener(_=>{if(!updating)RefreshFamily();});
            CreatorWell(Pixel(overview,"Family preview frame",70,102,510,308));
            groupPreview=Pixel(overview,"Family preview",78,110,494,212).gameObject.AddComponent<RawImage>();
            groupPreview.raycastTarget=false;
            for(int i=0;i<residents.Length;i++) {
                int member=i;
                residents[i]=CreatorControl(overview,"Choose resident "+i,"",82+i%4*121,334+i/4*33,115,29,()=>SelectFamilyMember(member));
            }
            addPony=CreatorControl(overview,"Add New Pony","Add New Pony",593,104,137,96,AddPony);
            deletePony=CreatorControl(overview,"Delete Selected Pony","Delete Selected Pony",593,209,137,96,DeletePony);
            editPony=CreatorControl(overview,"Edit Selected Pony","Edit Selected Pony",593,314,137,96,EditPony);
            useOriginals=CreatorControl(overview,"Use Mane Six","Use Mane Six",93,438,205,32,UseManeSix);
            memberCount=CreatorText(overview,"Family members and funds","",320,429,270,49,16);
            finishFamily=CreatorControl(overview,"Save family","Done",146,533,110,54,SaveFamily,true);
            CreatorControl(overview,"Cancel family","Cancel",539,533,120,54,Back,true);
            familyWarn=CreatorText(overview,"Family feedback","",268,529,268,58,13);

            editor=Box(panel,"New household",0,0,1,1);
            editor.gameObject.AddComponent<Image>().sprite=Backdrop();
            CreatorText(editor,"Home","CREATE A PONY",200,9,400,29,24);
            CreatorText(editor,"Name prompt","Enter First Name:",107,49,149,32,18,TextAnchor.MiddleRight);
            nameBox=NameInput(editor,"Pony name",262,46,280);
            nameBox.onValueChanged.AddListener(s=>{if(!updating){names[selected]=s;RefreshPony();}});
            CreatorText(editor,"Personality heading","PERSONALITY",82,89,220,26,20);
            CreatorWell(Pixel(editor,"Personality well",82,119,220,203));
            for(int trait=0;trait<5;trait++) {
                int row=trait;float y=126+trait*33;
                personalityLabels[trait]=CreatorText(editor,"Personality "+SimsPersonality.Names[trait],"",96,y,192,16,13,TextAnchor.MiddleLeft);
                for(int point=1;point<=10;point++) {
                    int level=point;
                    personalityPoints[trait,point-1]=CreatorControl(editor,"Personality "+SimsPersonality.Names[trait]+" point "+point,
                        "",96+(point-1)*18,y+18,16,11,()=>ChangePersonality(row,level));
                }
            }
            personalityRemaining=CreatorText(editor,"Personality remaining","",96,297,192,20,13,TextAnchor.MiddleLeft);
            CreatorText(editor,"Editing help","Choose a character, or create your own pony.",82,335,220,55,16);
            CreatorControl(editor,"Previous original character","<",397,125,27,34,()=>ChangeOriginal(-1));
            CreatorControl(editor,"Next original character",">",528,125,27,34,()=>ChangeOriginal(1));
            CreatorText(editor,"Character setting","Character",398,103,156,22,17);
            character=CreatorText(editor,"Original character"," ",427,122,98,40,16);
            for(int k=0;k<3;k++) {
                int row=k;float y=174+k*65;
                CreatorText(editor,"Setting "+k,Keys[k],397,y,158,22,16);
                CreatorControl(editor,"Previous "+Keys[k],"<",397,y+24,27,34,()=>Change(row,-1));
                CreatorControl(editor,"Next "+Keys[k],">",528,y+24,27,34,()=>Change(row,1));
                values[k]=CreatorText(editor,"Value "+k," ",427,y+21,98,40,15);
            }
            CreatorControl(editor,"Surprise","Shuffle",415,371,122,30,Shuffle);
            CreatorWell(Pixel(editor,"Character preview frame",562,103,204,289));
            singlePreview=Pixel(editor,"Household preview",570,111,188,273).gameObject.AddComponent<RawImage>();
            singlePreview.raycastTarget=false;
            CreatorText(editor,"Biography heading","BIO",18,389,60,27,17,TextAnchor.MiddleLeft);
            var bioPanel=Pixel(editor,"Pony biography",14,419,772,104);
            var bioImage=CreatorWell(bioPanel);
            bioBox=bioPanel.gameObject.AddComponent<InputField>();bioBox.targetGraphic=bioImage;
            var textPanel=Box(bioPanel,"Biography text area",.017f,.09f,.966f,.82f);
            textPanel.gameObject.AddComponent<RectMask2D>();
            bioBox.textComponent=Caption(textPanel,"",17,Cream,false,true);
            bioBox.textComponent.alignment=TextAnchor.UpperLeft;
            bioBox.textComponent.resizeTextForBestFit=false;
            bioBox.textComponent.horizontalOverflow=HorizontalWrapMode.Wrap;
            bioBox.textComponent.verticalOverflow=VerticalWrapMode.Truncate;
            bioBox.customCaretColor=true;bioBox.caretColor=Cream;bioBox.selectionColor=new Color(.4f,.65f,1,.55f);
            bioBox.lineType=InputField.LineType.MultiLineNewline;
            bioBox.characterLimit=HomeLife.BiographyLimit;
            bioBox.onValueChanged.AddListener(s=>{if(!updating)biographies[selected]=s;});
            finishPony=CreatorControl(editor,"Finish pony","Done",146,533,110,54,FinishPony,true);
            CreatorControl(editor,"Cancel pony","Cancel",539,533,120,54,CancelPony,true);
            warn=CreatorText(editor,"Feedback","",278,537,243,45,13);
            Hide();
        }
        internal void AttachTextures(Texture single,Texture group) {singlePreview.texture=single;groupPreview.texture=group;}
        internal void BeginNew() {
            Reset();
            updating=true;familyBox.text="";updating=false;
            ShowFamily();
            familyBox.Select();familyBox.ActivateInputField();
        }
        internal void Begin(int id) {
            Reset();
            updating=true;familyBox.text=Address(id);updating=false;
            AddOriginal(id==Willow?1:3);AddOriginal(id==Willow?2:5);
            selected=0;ShowFamily();
        }
        private void Reset() {
            Hide();
            for(int i=0;i<models.Length;i++)if(models[i]) {Destroy(models[i].gameObject);models[i]=null;}
            count=0;selected=-1;adding=false;
            Array.Clear(names,0,names.Length);Array.Clear(biographies,0,biographies.Length);
            Array.Clear(identities,0,identities.Length);Array.Clear(appearance,0,appearance.Length);
            Array.Clear(style,0,style.Length);Array.Clear(personalities,0,personalities.Length);
        }
        private void AddOriginal(int original) {
            int n=count++;
            identities[n]=Guid.NewGuid().ToString();names[n]=OriginalPonies.Names[original];biographies[n]="";
            personalities[n]=new SimsPersonality();
            appearance[n]=original;style[n,0]=(int)OriginalPonies.Race(original)-1;
            style[n,1]=style[n,2]=0;style[n,3]=new[]{0,4,2,1,4,3,1}[original];
            Render(n);
        }
        private void UseManeSix() {
            if(count!=0)return;
            for(int i=1;i<=6;i++)AddOriginal(i);
            if(string.IsNullOrWhiteSpace(familyBox.text)) {updating=true;familyBox.text="Mane Six";updating=false;}
            selected=0;ShowFamily();
        }
        internal void Hide() {
            if(editor)editor.gameObject.SetActive(false);
            if(overview)overview.gameObject.SetActive(false);
            foreach(var model in models)if(model)model.gameObject.SetActive(false);
        }
        private void Back() {Hide();Closed?.Invoke();}
        private void Render(int n) {
            if(models[n]) {models[n].gameObject.SetActive(false);Destroy(models[n].gameObject);}
            models[n]=MeadowPony.Display(garden,(PonyRace)(style[n,0]+1),Vector3.zero,155);
            models[n].Apply(style[n,1],style[n,2],default,appearance[n]);
        }
        private void ShowFamily() {
            editor.gameObject.SetActive(false);overview.gameObject.SetActive(true);
            for(int i=0;i<models.Length;i++)if(models[i]) {
                models[i].gameObject.SetActive(i<count);
                models[i].transform.localPosition=new Vector3((i-(count-1)*.5f)*1.03f,0,0);
                models[i].transform.localRotation=Quaternion.Euler(0,155,0);
            }
            RefreshFamily();
        }
        private void SelectFamilyMember(int n) {if(n>=count)return;selected=n;RefreshFamily();}
        private void AddPony() {
            if(!addPony.interactable)return;
            selected=count++;adding=true;
            identities[selected]=Guid.NewGuid().ToString();names[selected]="";biographies[selected]="";
            appearance[selected]=0;for(int k=0;k<4;k++)style[selected,k]=0;
            personalities[selected]=new SimsPersonality();
            Render(selected);ShowPony();nameBox.Select();nameBox.ActivateInputField();
        }
        private void EditPony() {
            if(selected<0||selected>=count)return;
            adding=false;previousName=names[selected];previousBiography=biographies[selected];previousAppearance=appearance[selected];
            previousStyle=Enumerable.Range(0,4).Select(k=>style[selected,k]).ToArray();
            previousPersonality=personalities[selected]?.Copy();
            ShowPony();
        }
        private void ShowPony() {
            overview.gameObject.SetActive(false);editor.gameObject.SetActive(true);
            for(int i=0;i<models.Length;i++)if(models[i]) {
                models[i].gameObject.SetActive(i==selected);models[i].transform.localPosition=Vector3.zero;
            }
            updating=true;nameBox.text=names[selected]??"";bioBox.text=biographies[selected]??"";updating=false;
            RefreshPony();
        }
        private bool ValidMember(int n) => (personalities[n]==null||personalities[n].IsValid)&&HouseholdLibrary.ValidName(names[n])&&
            !Enumerable.Range(0,count).Any(i=>i!=n&&string.Equals(names[i]?.Trim(),names[n]?.Trim(),StringComparison.OrdinalIgnoreCase));
        private void FinishPony() {if(ValidMember(selected)){adding=false;ShowFamily();}}
        private void CancelPony() {
            if(adding)RemoveAt(selected);
            else {
                names[selected]=previousName;biographies[selected]=previousBiography;appearance[selected]=previousAppearance;
                personalities[selected]=previousPersonality?.Copy();
                for(int k=0;k<4;k++)style[selected,k]=previousStyle[k];Render(selected);
            }
            adding=false;ShowFamily();
        }
        private void DeletePony() {if(selected>=0&&selected<count){RemoveAt(selected);ShowFamily();}}
        private void RemoveAt(int n) {
            if(models[n]){models[n].gameObject.SetActive(false);Destroy(models[n].gameObject);}
            for(int i=n;i<count-1;i++) {
                models[i]=models[i+1];names[i]=names[i+1];biographies[i]=biographies[i+1];identities[i]=identities[i+1];appearance[i]=appearance[i+1];
                personalities[i]=personalities[i+1];
                for(int k=0;k<4;k++)style[i,k]=style[i+1,k];
            }
            count--;models[count]=null;names[count]=biographies[count]=identities[count]=null;personalities[count]=null;
            selected=count==0?-1:Mathf.Min(n,count-1);
        }
        private void ChangePersonality(int trait,int level) {
            var personality=selected>=0&&selected<count?personalities[selected]:null;
            if(personality==null)return;
            int next=personality[trait]==level?level-1:level;
            if(personality.TrySet(trait,next))RefreshPony();
        }
        private void RefreshPersonality() {
            var personality=personalities[selected];
            for(int trait=0;trait<5;trait++) {
                int points=personality?[trait]??0;
                Loc.ApplyFormat(personalityLabels[trait],"{0}   {1} / 10",Loc.Term(SimsPersonality.Names[trait]),points);
                for(int point=1;point<=10;point++) {
                    var button=personalityPoints[trait,point-1];
                    button.image.color=point<=points?Cream:Tile;
                    button.interactable=personality!=null && (point<=points || point-points<=personality.Remaining);
                }
            }
            Loc.ApplyFormat(personalityRemaining,"Points remaining: {0}",personality?.Remaining??0);
        }
        private void Change(int k,int delta) {
            style[selected,k]=(style[selected,k]+Limits[k]+delta)%Limits[k];
            if(k==1||k==0&&!OriginalPonies.Compatible(appearance[selected],(PonyRace)(style[selected,0]+1)))appearance[selected]=0;
            if(k==0)Render(selected);else if(k<3)models[selected].Apply(style[selected,1],style[selected,2],default,appearance[selected]);
            RefreshPony();
        }
        private void ChangeOriginal(int delta) {
            int original=(appearance[selected]+7+delta)%7;appearance[selected]=original;
            if(original!=0) {
                style[selected,0]=(int)OriginalPonies.Race(original)-1;style[selected,1]=style[selected,2]=0;
                style[selected,3]=new[]{0,4,2,1,4,3,1}[original];
                names[selected]=OriginalPonies.Names[original];
            }
            Render(selected);ShowPony();
        }
        private void Shuffle() {
            appearance[selected]=0;for(int i=0;i<3;i++)style[selected,i]=UnityEngine.Random.Range(0,Limits[i]);
            int start=UnityEngine.Random.Range(0,Names.Length);
            for(int j=0;j<Names.Length;j++) {
                string candidate=Names[(start+j)%Names.Length];
                if(!Enumerable.Range(0,count).Any(i=>i!=selected&&names[i]==candidate)){names[selected]=candidate;break;}
            }
            Render(selected);ShowPony();
        }
        private void RefreshPony() {
            values[0].text=Labels[style[selected,0]];
            if(appearance[selected]==0)character.text=OriginalPonies.Names[0];
            else Loc.Literal(character,OriginalPonies.Names[appearance[selected]]);
            values[1].text=appearance[selected]==0?Outfits.Colours[style[selected,1]]:"Original colors";
            values[2].text=Outfits.Hats[style[selected,2]];
            RefreshPersonality();
            finishPony.interactable=ValidMember(selected);
            warn.text=personalities[selected]!=null&&!personalities[selected].IsValid?"Use no more than 25 personality points.":
                finishPony.interactable?"":"Enter a different name for every pony.";
        }
        private void RefreshFamily() {
            for(int i=0;i<residents.Length;i++) {
                residents[i].gameObject.SetActive(i<count);
                if(i<count) {
                    Loc.Literal(residents[i].GetComponentInChildren<Text>(),names[i]??"");
                    residents[i].image.color=i==selected?new Color(.66f,.87f,1):Color.white;
                }
            }
            bool named=HouseholdLibrary.ValidName(familyBox.text);
            addPony.interactable=named&&count<HouseholdLibrary.MaximumMembers;
            deletePony.interactable=editPony.interactable=selected>=0&&selected<count;
            useOriginals.interactable=count==0;
            finishFamily.interactable=named&&count>=1&&Enumerable.Range(0,count).All(ValidMember);
            Loc.ApplyFormat(memberCount,"{0} / 8 ponies\n§20,000",count);
            familyWarn.text=!named?"Enter a family name.":count==0?"Add a pony to your family.":
                Enumerable.Range(0,count).Any(i=>personalities[i]!=null&&!personalities[i].IsValid)?"Use no more than 25 personality points.":
                !finishFamily.interactable?"Enter a different name for every pony.":"";
        }
        public static bool ValidNames(string a,string b) => HouseholdLibrary.ValidName(a)&&HouseholdLibrary.ValidName(b)
            &&!string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
        private void SaveFamily() {
            if(!finishFamily.interactable)return;
            var family=new FamilyRecord {id=Guid.NewGuid().ToString("N"),
                household=new HouseholdData(familyBox.text.Trim(),HouseholdLibrary.StartingFunds,new PonyInfoData[count]),
                ponies=new GamePonyData[count]};
            for(int i=0;i<count;i++) {
                family.household.ponies[i]=new PonyInfoData(identities[i],names[i].Trim(),style[i,0]+1,(int)Gender.Female,(int)PonyAge.Adult);
                family.ponies[i]=new GamePonyData(identities[i],0,0) {
                    homeLife=new LifeRecord {palette=style[i,1],accessory=style[i,2],nature=style[i,3],appearance=appearance[i],
                        biography=HomeLife.NormalizeBiography(biographies[i]),personality=personalities[i]?.Copy()}
                };
            }
            finishFamily.interactable=false;
            try {library.Create(family);}
            catch(Exception e) {Debug.LogException(e);familyWarn.text="Could not save this family. Check the save folder.";finishFamily.interactable=true;return;}
            Hide();Saved?.Invoke(family);
            if(Saved==null)Closed?.Invoke();
        }
        private void Update() {
            if(!IsOpen)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&!nameBox.isFocused&&!bioBox.isFocused&&!familyBox.isFocused) {
                if(PonyEditorOpen)CancelPony();else Back();
            }
            if(PonyEditorOpen&&SelectedPreview)SelectedPreview.transform.localRotation=Quaternion.Euler(0,155+Mathf.Sin(Time.unscaledTime*.65f)*12,0);
        }
    }
}

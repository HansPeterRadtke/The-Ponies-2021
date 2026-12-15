using System;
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
        private readonly MeadowPony[] models=new MeadowPony[2];
        private readonly Button[] residents=new Button[2];
        private readonly int[,] style=new int[2,4];
        private readonly int[] appearance=new int[2];
        private readonly string[] names=new string[2];
        private readonly string[] biographies=new string[2];
        private Transform garden;
        private RectTransform editor;
        private Text title,explain,warn,character;
        private InputField nameBox,bioBox;
        private Button move;
        private readonly Text[] values=new Text[4];
        private int selected,slot;
        private bool updating;
        internal Action Closed;
        public bool IsOpen => editor && editor.gameObject.activeInHierarchy;
        public MeadowPony SelectedPreview => models[selected];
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
        private static Text Caption(Transform p,string caption,int size,Color tint,bool bold=true) {
            var t=Box(p,"Label",.025f,.02f,.95f,.96f).gameObject.AddComponent<Text>();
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
        internal void Install(RectTransform panel,Transform stage,bool addresses=true) {
            garden=stage;
            var loader=new PropertyLoader();
            for(int i=0;addresses && i<2;i++) {
                int id=i==0?Willow:Maple;
                bool saved=loader.PropertyExists(id);
                string note=i==0?"Art studio and garden":"Workshop and garden";
                string heading="Create at "+Address(id);
                if(saved) {
                    var home=loader.LoadProperty(id);
                    heading="Play "+home.name;
                    note=home.householdData.ponies[0].ponyName+" and "+home.householdData.ponies[1].ponyName;
                }
                var b=Control(panel,"Address "+id,heading+"\n"+note,.085f,.417f+.099f*i,.83f,.089f,
                    ()=>{if(loader.PropertyExists(id)) GameController.Instance.EnterLot(id);else Begin(id);});
                SkillsDesk.Tint(b,saved?OrchardUI.Selected:Tile);
            }
            editor=Box(panel,"New household",0,0,1,1);
            editor.gameObject.AddComponent<Image>().sprite=Backdrop();
            title=CreatorText(editor,"Home","CREATE A PONY",200,9,400,29,24);
            CreatorText(editor,"Name prompt","Enter First Name:",107,49,149,32,18,TextAnchor.MiddleRight);
            var input=Pixel(editor,"Pony name",262,46,280,38);
            var field=CreatorWell(input);
            nameBox=input.gameObject.AddComponent<InputField>();nameBox.targetGraphic=field;
            nameBox.textComponent=Caption(Box(input,"Text inset",.04f,.05f,.92f,.9f),"",20,Cream,false);
            nameBox.textComponent.alignment=TextAnchor.MiddleLeft;
            nameBox.customCaretColor=true;nameBox.caretColor=Cream;nameBox.selectionColor=new Color(.4f,.65f,1,.55f);
            nameBox.characterLimit=16;nameBox.lineType=InputField.LineType.SingleLine;
            nameBox.onValidateInput=(s,i,c)=>char.IsLetterOrDigit(c) || c==' ' || c=='-' || c==(char)39?c:(char)0;
            nameBox.onValueChanged.AddListener(s=>{if(!updating){names[selected]=s;Refresh();}});

            CreatorText(editor,"Personality heading","PERSONALITY",82,89,220,26,20);
            CreatorWell(Pixel(editor,"Personality well",82,119,220,203));
            CreatorText(editor,"Temperament label","Temperament",96,132,192,24,17);
            values[3]=CreatorText(editor,"Temperament value","",112,169,160,29,21);
            explain=CreatorText(editor,"Perk","",97,208,190,62,16);
            CreatorControl(editor,"Previous Temperament","<",95,279,36,29,()=>Change(3,-1));
            CreatorControl(editor,"Next Temperament",">",253,279,36,29,()=>Change(3,1));
            CreatorText(editor,"Temperament choice","Choose temperament",133,278,118,30,13);
            for(int i=0;i<2;i++) {
                int n=i;
                residents[n]=CreatorControl(editor,"Choose resident "+i," ",82,335+i*34,220,30,()=>Select(n));
            }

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
            CreatorText(editor,"Biography heading","BIO",18,389,60,27,17,TextAnchor.MiddleLeft);
            var bioPanel=Pixel(editor,"Pony biography",14,419,772,104);
            var bioImage=CreatorWell(bioPanel);
            bioBox=bioPanel.gameObject.AddComponent<InputField>();bioBox.targetGraphic=bioImage;
            var textPanel=Box(bioPanel,"Biography text area",.017f,.09f,.966f,.82f);
            textPanel.gameObject.AddComponent<RectMask2D>();
            bioBox.textComponent=Caption(textPanel,"",17,Cream,false);
            bioBox.textComponent.alignment=TextAnchor.UpperLeft;
            bioBox.textComponent.resizeTextForBestFit=false;
            bioBox.textComponent.horizontalOverflow=HorizontalWrapMode.Wrap;
            bioBox.textComponent.verticalOverflow=VerticalWrapMode.Truncate;
            bioBox.customCaretColor=true;bioBox.caretColor=Cream;bioBox.selectionColor=new Color(.4f,.65f,1,.55f);
            bioBox.lineType=InputField.LineType.MultiLineNewline;
            bioBox.characterLimit=HomeLife.BiographyLimit;
            bioBox.onValueChanged.AddListener(s=>{if(!updating)biographies[selected]=s;});
            move=CreatorControl(editor,"Move in","Done",146,533,110,54,Create,true);
            CreatorControl(editor,"Back to homes","Cancel",539,533,120,54,Back,true);
            warn=CreatorText(editor,"Feedback","",278,537,243,45,13);
            Back();
        }
        internal void Begin(int id) {
            slot=id;
            appearance[0]=id==Willow?1:3;
            appearance[1]=id==Willow?2:5;
            names[0]=OriginalPonies.Names[appearance[0]];
            names[1]=OriginalPonies.Names[appearance[1]];
            int[,] initial=id==Willow?new[,]{{0,0,0,4},{2,0,0,2}}:new[,]{{1,0,0,1},{1,0,0,3}};
            Array.Copy(initial,style,initial.Length);
            biographies[0]=biographies[1]="";
            title.text="CREATE A PONY";
            editor.gameObject.SetActive(true);
            Render(0);Render(1);
            Select(0);
        }
        private void Back() {
            editor.gameObject.SetActive(false);
            foreach(var model in models)if(model)model.gameObject.SetActive(false);
            Closed?.Invoke();
        }
        private void Render(int n) {
            if(models[n]) { models[n].gameObject.SetActive(false);Destroy(models[n].gameObject); }
            models[n]=MeadowPony.Display(garden,(PonyRace)(style[n,0]+1),Vector3.zero,155);
            models[n].Apply(style[n,1],style[n,2],default,appearance[n]);
            models[n].gameObject.SetActive(n==selected);
        }
        private void Select(int n) {
            selected=n;
            for(int i=0;i<models.Length;i++)if(models[i])models[i].gameObject.SetActive(i==n);
            updating=true;nameBox.text=names[n];bioBox.text=biographies[n]??"";updating=false;
            Refresh();
        }
        private void Change(int k,int delta) {
            style[selected,k]=(style[selected,k]+Limits[k]+delta)%Limits[k];
            if(k==1 || k==0&&!OriginalPonies.Compatible(appearance[selected],(PonyRace)(style[selected,0]+1)))appearance[selected]=0;
            if(k==0) Render(selected); else if(k<3) models[selected].Apply(style[selected,1],style[selected,2],default,appearance[selected]);
            Refresh();
        }
        private void ChangeOriginal(int delta) {
            int original=(appearance[selected]+7+delta)%7;
            appearance[selected]=original;
            if(original!=0) {
                style[selected,0]=(int)OriginalPonies.Race(original)-1;
                style[selected,1]=0;style[selected,2]=0;
                names[selected]=OriginalPonies.Names[original];
            }
            Render(selected);Select(selected);
        }
        private void Shuffle() {
            appearance[selected]=0;
            for(int i=0;i<4;i++) style[selected,i]=UnityEngine.Random.Range(0,Limits[i]);
            int j=UnityEngine.Random.Range(0,Names.Length);
            if(Names[j]==names[1-selected]) j=(j+1)%Names.Length;
            names[selected]=Names[j];
            Render(selected);
            Select(selected);
        }
        private void Refresh() {
            for(int i=0;i<2;i++)
                SkillsDesk.Set(residents[i],string.IsNullOrWhiteSpace(names[i])?"Pony "+(i+1):names[i],selected==i?new Color(.66f,.87f,1):Color.white,Cream);
            values[0].text=Labels[style[selected,0]];
            character.text=OriginalPonies.Names[appearance[selected]];
            values[1].text=appearance[selected]==0?Outfits.Colours[style[selected,1]]:"Original colors";
            values[2].text=Outfits.Hats[style[selected,2]];
            values[3].text=HomeLife.Names[style[selected,3]];
            explain.text=HomeLife.Descriptions[style[selected,3]];
            move.interactable=ValidNames(names[0],names[1]);
            warn.text=move.interactable?Address(slot)+"\nTwo residents · §20,000":"Choose two different names.";
        }
        public static bool ValidNames(string a,string b) => !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
            && !string.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);
        private void Create() {
            if(!move.interactable || !ValidNames(names[0],names[1])) return;
            var loader=new PropertyLoader();
            move.interactable=false;
            if(loader.PropertyExists(slot)) {warn.text="This address already has a household.";return;}
            try {
                var home=loader.LoadOrCreateProperty(slot);
                for(int i=0;i<2;i++) {
                    var profile=home.householdData.ponies[i];
                    profile.ponyName=names[i].Trim();
                    profile.race=style[i,0]+1;
                    home.ponies[i].homeLife=new LifeRecord {
                        palette=style[i,1], accessory=style[i,2], nature=style[i,3], appearance=appearance[i],
                        biography=HomeLife.NormalizeBiography(biographies[i])
                    };
                }
                loader.StartHousehold(home);
            } catch(Exception e) {
                Debug.LogException(e);
                warn.text="Could not create this save. Check the save folder.";
                move.interactable=true;
                return;
            }
            GameController.Instance.EnterLot(slot);
        }
        private void Update() {
            if(!IsOpen) return;
            if(Input.GetKeyDown(KeyCode.Escape) && !nameBox.isFocused && !bioBox.isFocused) Back();
            if(Input.GetKeyDown(KeyCode.Tab) && !bioBox.isFocused) Select(1-selected);
            if(SelectedPreview)SelectedPreview.transform.localRotation=Quaternion.Euler(0,155+Mathf.Sin(Time.unscaledTime*.65f)*12,0);
        }
    }
}

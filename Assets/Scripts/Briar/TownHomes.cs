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
        private readonly string[] names=new string[2];
        private Transform garden;
        private RectTransform editor;
        private Text title,explain,warn;
        private InputField nameBox;
        private Button move;
        private readonly Text[] values=new Text[4];
        private int selected,slot;
        private bool updating;
        internal Action Closed;
        public bool IsOpen => editor && editor.gameObject.activeInHierarchy;
        private static Font Face => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            editor.gameObject.AddComponent<Image>().color=Ink;
            title=Caption(Box(editor,"Home",.04f,.025f,.92f,.075f),"",32,Gold);
            Caption(Box(editor,"Guide",.05f,.093f,.9f,.041f),"Choose a household member.",16,Mint,false);
            for(int i=0;i<2;i++) {
                int n=i;
                residents[n]=Control(editor,"Choose resident "+i," ",.06f+.45f*i,.152f,.43f,.066f,()=>Select(n));
            }
            var input=Box(editor,"Pony name",.06f,.239f,.88f,.076f);
            var field=input.gameObject.AddComponent<Image>();
            field.color=Cream;
            OrchardUI.Frame(field);
            nameBox=input.gameObject.AddComponent<InputField>();
            nameBox.targetGraphic=field;
            nameBox.textComponent=Caption(input,"",23,Ink);
            nameBox.characterLimit=16;
            nameBox.lineType=InputField.LineType.SingleLine;
            nameBox.onValidateInput=(s,i,c)=>char.IsLetterOrDigit(c) || c==' ' || c=='-' || c=='\''?c:'\0';
            nameBox.onValueChanged.AddListener(s=>{if(!updating){names[selected]=s;Refresh();}});
            for(int k=0;k<4;k++) {
                int row=k;
                float y=.337f+k*.094f;
                Control(editor,"Previous "+Keys[k],"<",.06f,y,.116f,.077f,()=>Change(row,-1));
                Control(editor,"Next "+Keys[k],">",.824f,y,.116f,.077f,()=>Change(row,1));
                Caption(Box(editor,"Setting",.19f,y,.62f,.029f),Keys[k],14,Mint,false);
                values[k]=Caption(Box(editor,"Value",.18f,y+.029f,.64f,.048f)," ",20,Cream);
            }
            explain=Caption(Box(editor,"Perk",.05f,.709f,.9f,.068f),"",16,Mint,false);
            warn=Caption(Box(editor,"Feedback",.04f,.78f,.92f,.054f),"",15,Gold);
            Control(editor,"Surprise","Shuffle",.06f,.852f,.215f,.084f,Shuffle);
            Control(editor,"Back to homes","Back",.288f,.852f,.19f,.084f,Back);
            move=Control(editor,"Move in","Move in and save",.49f,.852f,.45f,.084f,Create,true);
            Caption(Box(editor,"Notice",.07f,.947f,.86f,.037f),"Each address has its own save.",14,Mint,false);
            Back();
        }
        internal void Begin(int id) {
            slot=id;
            names[0]=id==Willow?"Lilac":"Basil";
            names[1]=id==Willow?"Flint":"Dahlia";
            int[,] initial=id==Willow?new[,]{{0,1,1,4},{2,2,4,2}}:new[,]{{1,3,2,1},{2,5,5,3}};
            Array.Copy(initial,style,initial.Length);
            title.text=Address(id);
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
            models[n]=MeadowPony.Display(garden,(PonyRace)(style[n,0]+1),n==0?V(-.816f,0,-.533f):V(.817f,0,-.445f),n==0?137:219);
            models[n].Apply(style[n,1],style[n,2]);
        }
        private void Select(int n) {
            selected=n;
            updating=true; nameBox.text=names[n]; updating=false;
            Refresh();
        }
        private void Change(int k,int delta) {
            style[selected,k]=(style[selected,k]+Limits[k]+delta)%Limits[k];
            if(k==0) Render(selected); else if(k<3) models[selected].Apply(style[selected,1],style[selected,2]);
            Refresh();
        }
        private void Shuffle() {
            for(int i=0;i<4;i++) style[selected,i]=UnityEngine.Random.Range(0,Limits[i]);
            int j=UnityEngine.Random.Range(0,Names.Length);
            if(Names[j]==names[1-selected]) j=(j+1)%Names.Length;
            names[selected]=Names[j];
            Render(selected);
            Select(selected);
        }
        private void Refresh() {
            for(int i=0;i<2;i++)
                SkillsDesk.Set(residents[i],string.IsNullOrWhiteSpace(names[i])?"Pony "+(i+1):names[i],selected==i?Mint:Tile,selected==i?Deep:Cream);
            values[0].text=Labels[style[selected,0]];
            values[1].text=Outfits.Colours[style[selected,1]];
            values[2].text=Outfits.Hats[style[selected,2]];
            values[3].text=HomeLife.Names[style[selected,3]];
            explain.text=HomeLife.Descriptions[style[selected,3]];
            move.interactable=ValidNames(names[0],names[1]);
            warn.text=move.interactable?"Two beds, a full bathroom and §20,000":"Choose two different names.";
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
                        palette=style[i,1], accessory=style[i,2], nature=style[i,3]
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
            if(Input.GetKeyDown(KeyCode.Escape) && !nameBox.isFocused) Back();
            if(Input.GetKeyDown(KeyCode.Tab)) Select(1-selected);
            for(int i=0;i<2;i++) {
                float baseAngle=i==0?137:219;
                models[i].transform.localRotation=Quaternion.Euler(0,baseAngle+(i==selected?Mathf.Sin(Time.unscaledTime*1.35f)*24:0),0);
            }
        }
    }
}

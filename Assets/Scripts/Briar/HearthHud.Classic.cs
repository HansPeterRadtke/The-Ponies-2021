using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Controllers;
using Controllers.Playmode;
using Controllers.Singletons;
using Model.Ponies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Briar.SkillsDesk;

namespace Briar {
    public sealed partial class HearthHud {
        // Retail The Sims (2000): 800 logical pixels of controls, with extra
        // desktop width continuing the rail instead of stretching its controls.
        private static readonly Color32 ClassicNavy=new Color32(0,0,128,255),
            ClassicMetal=new Color32(110,104,166,255), ClassicEdge=new Color32(180,198,231,255),
            ClassicAqua=new Color32(0,235,239,255), ClassicGreen=new Color32(0,205,55,255),
            ClassicWhite=new Color32(230,235,252,255), ClassicRed=new Color32(225,25,32,255);
        private static readonly Dictionary<int,Sprite> classicGlyphs=new Dictionary<int,Sprite>();
        private static readonly Dictionary<string,Sprite> classicArtwork=new Dictionary<string,Sprite>();
        private static Sprite classicDisc,classicWing,classicSelector,classicInset;
        private static Font classicFont;
        private RectTransform classicLive,classicTip,needInfo,careBook,classicCamera,classicCaptureFrame;
        private Text cameraDimensions;
        private readonly RawImage[] needExamples=new RawImage[2];
        private readonly Text[] needExampleNames=new Text[2];
        private readonly Button[] cameraSizes=new Button[3],cameraQualities=new Button[3];
        private readonly Image[] classicSpeedIcons=new Image[4];
        private readonly List<RaycastResult> cameraHits=new List<RaycastResult>();
        private int cameraSize,cameraQuality;
        private Vector2 customCaptureSize;
        private Text classicTipText,needTitle,needText,personalityText,relationshipText,jobText,houseText,familyFriends;
        private RectTransform relationshipInfo;
        private Text relationshipDetails,pausedLabel;
        private Pony relationshipSource,relationshipTarget,trendActor;
        private long trendTick=-1;
        private readonly Image[] classicViewIcons=new Image[6],needFalls=new Image[8],needRises=new Image[8];
        private readonly ClassicHint[] relationshipHints=new ClassicHint[4];
        private readonly float[] previousNeeds=new float[8];
        private readonly int[] needDirections=new int[8];
        private readonly RectTransform[] classicPages=new RectTransform[5];
        private readonly Button[] classicTabs=new Button[5],classicModes=new Button[5],classicZoom=new Button[2];
        private readonly Image[] classicZoomIcons=new Image[2];
        private readonly Image[] classicModeIcons=new Image[5],classicTabIcons=new Image[5];
        private readonly Image[,] classicSummary=new Image[4,10];
        private readonly Image[,] classicSkills=new Image[6,10];
        private readonly Text[] relationshipNames=new Text[4];
        private readonly RawImage[] relationshipHeads=new RawImage[4];
        private readonly Image[] relationshipBars=new Image[4];
        private int classicPage;
        private bool classicCollapsed;
        private static readonly string[] NeedAdvice={
            "A hungry pony needs a meal. Use the kitchen or choose food in the house. Eating restores Hunger.",
            "Energy returns with sleep or a nap. A comfortable bed lets your pony rest before the next busy day.",
            "Comfort improves when your pony sits down or rests on comfortable furniture.",
            "Fun comes from enjoyable activities. Read, dance, play a game or spend time on a favourite skill.",
            "A shower or bath keeps your pony clean and restores Hygiene.",
            "Friendly conversation and shared activities restore Social. Choose another pony to interact.",
            "Use a toilet when your pony needs the bathroom. Waiting too long makes daily life difficult.",
            "Room reflects the surroundings. Clean, well-lit and pleasant spaces improve this need."
        };

        public RectTransform ClassicModeContent { get; private set; }
        public RectTransform ClassicMenuHost => ClassicModeContent;
        public float ClassicScale { get; private set; }=1;
        public bool ClassicLiveVisible => ModeController.Instance.CurrentMode==HudPanel.Live && Actor && !classicCollapsed;
        public void OpenClassicTab(int tab) {
            if(tab<0 || tab>=classicPages.Length || !Actor) return;
            CloseClassicInfo();
            if(ModeController.Instance.CurrentMode!=HudPanel.Live) hud.ActivatePanel((int)HudPanel.Live);
            classicCollapsed=false;classicPage=tab;
            foreach(var p in classicPages) if(p) p.gameObject.SetActive(p==classicPages[tab]);
            RefreshClassic();
        }
        public void ToggleClassicPanel() {
            if(!Actor || ModeController.Instance.liveModeButton.Locked) return;
            if(ModeController.Instance.CurrentMode!=HudPanel.Live) { hud.ActivatePanel((int)HudPanel.Live);classicCollapsed=false; }
            else classicCollapsed=!classicCollapsed;
        }

        internal static Font ClassicFont {
            get {
                if(classicFont) return classicFont;
                if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                    return classicFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var fonts=Font.GetOSInstalledFontNames();
                classicFont=fonts.Contains("Comic Sans MS")?Font.CreateDynamicFontFromOSFont("Comic Sans MS",12):
                    Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return classicFont;
            }
        }
        private Text CT(Transform parent,string value,float x,float y,float w,float h,int size=11,Color? color=null,
            TextAnchor alignment=TextAnchor.MiddleLeft) {
            var t=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<LocalizedText>();
            t.font=ClassicFont;t.fontSize=size;t.fontStyle=FontStyle.Normal;
            t.color=color??ClassicWhite;t.text=value;t.alignment=alignment;
            t.raycastTarget=false;t.supportRichText=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Min(8,size);t.resizeTextMaxSize=size;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            return t;
        }
        private static Sprite ClassicFrame {
            get {
                if(classicInset) return classicInset;
                const int s=16;
                var t=new Texture2D(s,s,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
                for(int y=0;y<s;y++) for(int x=0;x<s;x++) {
                    int e=Mathf.Min(x,s-1-x,y,s-1-y);
                    bool corner=(x<2||x>s-3)&&(y<2||y>s-3);
                    Color c=e==0?ClassicEdge:e==1?ClassicMetal:ClassicNavy;
                    if(corner) c=Color.clear;
                    t.SetPixel(x,y,c);
                }
                t.Apply(false,true);
                classicInset=Sprite.Create(t,new Rect(0,0,s,s),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(3,3,3,3));
                return classicInset;
            }
        }
        private Button CB(Transform parent,string id,string label,float x,float y,float w,float h,Action action,string hint=null) {
            var im=Box(parent,id,x,y,w,h).gameObject.AddComponent<Image>();
            im.sprite=ClassicFrame;im.type=Image.Type.Sliced;im.color=Color.white;im.raycastTarget=true;
            var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            var colors=b.colors;colors.normalColor=colors.selectedColor=Color.white;
            colors.highlightedColor=new Color(.65f,1,1);colors.pressedColor=new Color(.5f,.75f,1);
            colors.disabledColor=new Color(.4f,.4f,.55f);colors.fadeDuration=.06f;b.colors=colors;
            if(action!=null) b.onClick.AddListener(()=>{HideClassicHint();action();refresh=0;});
            if(label!=null) CT(b.transform,label,2,0,w-4,h,11,null,TextAnchor.MiddleCenter);
            if(hint!=null) Hint(b,hint);
            return b;
        }
        private void Hint(Component item,string caption) {
            var h=item.gameObject.AddComponent<ClassicHint>();h.owner=this;h.caption=caption;
        }
        internal void ShowClassicHint(Component source,string text,bool literal=false,object[] arguments=null) {
            if(!classicTip || Photo) return;
            var rect=source.transform as RectTransform;
            var points=new Vector3[4];rect.GetWorldCorners(points);
            var position=canvas.InverseTransformPoint(points[1]);
            if(literal)Loc.Literal(classicTipText,text);
            else if(arguments!=null)Loc.ApplyFormat(classicTipText,text,arguments);
            else Loc.Apply(classicTipText,text);
            float width=Mathf.Clamp(classicTipText.text.Length*6+14,90,360);
            classicTip.sizeDelta=new Vector2(width,27);
            classicTipText.rectTransform.sizeDelta=new Vector2(width-10,27);
            classicTip.anchoredPosition=new Vector2(Mathf.Clamp(position.x+canvas.rect.width*canvas.pivot.x,4,canvas.rect.width-width-4),
                Mathf.Clamp(position.y-canvas.rect.height*(1-canvas.pivot.y)+32,-canvas.rect.height+32,-4));
            classicTip.gameObject.SetActive(true);classicTip.SetAsLastSibling();
        }
        internal void HideClassicHint() { if(classicTip) classicTip.gameObject.SetActive(false); }

        private static Sprite ClassicDisc {
            get {
                if(classicDisc) return classicDisc;
                const int s=96;var t=new Texture2D(s,s,TextureFormat.RGBA32,false);
                for(int y=0;y<s;y++) for(int x=0;x<s;x++) {
                    float dx=x-47.5f,dy=y-47.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
                    Color c=Color.Lerp(new Color32(5,13,85,255),new Color32(37,76,151,255),(y+20f)/116);
                    if(r>38)c=ClassicNavy;
                    if(r>40)c=Color.Lerp(ClassicMetal,ClassicEdge,Mathf.Clamp01(.5f+(dy-dx)/100));
                    if(r>44)c=new Color32(34,71,122,255);
                    c.a=Mathf.Clamp01(47-r);t.SetPixel(x,y,c);
                }
                t.Apply(false,true);classicDisc=Sprite.Create(t,new Rect(0,0,s,s),new Vector2(.5f,.5f),100);
                return classicDisc;
            }
        }
        internal static Sprite ClassicGlyph(int kind) {
            if(classicGlyphs.TryGetValue(kind,out var found) && found) return found;
            const int s=48;var t=new Texture2D(s,s,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
            var pixels=new Color32[s*s];t.SetPixels32(pixels);
            void Dot(float x,float y,float radius=1.1f) {
                for(int py=Mathf.Max(0,Mathf.FloorToInt(y-radius));py<=Mathf.Min(s-1,Mathf.CeilToInt(y+radius));py++)
                    for(int px=Mathf.Max(0,Mathf.FloorToInt(x-radius));px<=Mathf.Min(s-1,Mathf.CeilToInt(x+radius));px++)
                        if((px-x)*(px-x)+(py-y)*(py-y)<=radius*radius)t.SetPixel(px,s-1-py,Color.white);
            }
            void Line(float ax,float ay,float bx,float by,float width=1.2f) {
                int n=Mathf.CeilToInt(Vector2.Distance(new Vector2(ax,ay),new Vector2(bx,by))*2);
                for(int i=0;i<=n;i++) {float f=n==0?0:(float)i/n;Dot(Mathf.Lerp(ax,bx,f),Mathf.Lerp(ay,by,f),width);}
            }
            void BoxLine(float x,float y,float w,float h) {Line(x,y,x+w,y);Line(x+w,y,x+w,y+h);Line(x+w,y+h,x,y+h);Line(x,y+h,x,y);}
            void Circle(float x,float y,float r,float start=0,float end=360) {
                for(float a=start;a<=end;a+=3)Dot(x+Mathf.Cos(a*Mathf.Deg2Rad)*r,y+Mathf.Sin(a*Mathf.Deg2Rad)*r);
            }
            void Person(float x,float y,float scale=1) {
                Circle(x,y+4*scale,3*scale);Line(x,y+9*scale,x,y+26*scale,2*scale);
                Line(x-5*scale,y+12*scale,x+5*scale,y+12*scale);Line(x-3*scale,y+24*scale,x-3*scale,y+34*scale);
                Line(x+3*scale,y+24*scale,x+3*scale,y+34*scale);
            }
            if(kind==0 || kind==19) {Person(15,6,.85f);Person(32,7,.85f);if(kind==0)Person(24,18,.62f);}
            else if(kind==1) {Line(10,6,10,32,2);Line(10,26,34,26,2);Line(34,14,34,32,2);Line(10,32,36,32,2);Line(14,32,14,41,2);Line(33,32,33,41,2);}
            else if(kind==2 || kind==21) {Line(5,23,24,7,2);Line(24,7,43,23,2);BoxLine(12,21,24,21);BoxLine(21,29,8,13);Line(33,10,33,19,2);}
            else if(kind==3) {BoxLine(7,15,34,25);BoxLine(15,9,12,6);Circle(24,27,8);Line(34,19,37,19);}
            else if(kind==4) {for(int i=0;i<3;i++)Dot(11+13*i,24,3);}
            else if(kind==5 || kind==6) {Line(11,24,37,24,2);if(kind==5)Line(24,11,24,37,2);}
            else if(kind==7 || kind==8) {Circle(24,25,13,kind==7?10:170,kind==7?290:450);float x=kind==7?28:20;Line(x,11,x+(kind==7?-9:9),10,2);Line(x,11,x+(kind==7?-3:3),20,2);}
            else if(kind==9 || kind==10) {BoxLine(7,21,30,20);Line(6,21,23,8);Line(23,8,40,21);Line(15,27,15,39);Line(25,27,25,39);if(kind==9)Line(7,30,37,30);}
            else if(kind>=11 && kind<=14) {
                Line(5,23,23,13);Line(23,13,43,23);Line(43,23,24,36);Line(24,36,5,23);
                if(kind==11) {Line(5,23,23,5);Line(23,5,43,23);Line(23,5,24,27);}
                else if(kind==12) {Line(5,23,5,10);Line(5,10,23,0);Line(23,0,43,10);Line(43,10,43,23);Line(23,0,23,13);}
                else if(kind==13) {Line(5,23,5,10);Line(5,10,23,0);Line(23,0,43,10);Line(23,0,23,13);}
            }
            else if(kind==15) {Circle(24,24,17);Dot(18,19,2);Dot(30,19,2);Circle(24,25,10,20,160);}
            else if(kind==16) {
                Line(5,7,23,4);Line(23,4,23,22);Circle(14,20,9,0,180);Line(5,7,5,20);Dot(10,13,1.8f);Dot(18,11,1.8f);Circle(14,17,5,15,160);
                Line(24,21,42,18);Line(42,18,42,35);Circle(33,34,9,0,180);Line(24,21,24,34);Dot(29,27,1.8f);Dot(37,25,1.8f);Circle(33,36,5,200,340);
            }
            else if(kind==17) {Circle(23,18,11,145,400);Line(13,23,13,38);Line(13,38,33,38);Line(30,27,30,38);Line(31,12,37,22);Line(37,22,31,24);}
            else if(kind==20) {BoxLine(7,17,34,24);BoxLine(17,9,14,8);Line(7,25,41,25);Line(22,23,26,23,2);}
            t.Apply(false,true);found=Sprite.Create(t,new Rect(0,0,s,s),new Vector2(.5f,.5f),100);
            classicGlyphs[kind]=found;return found;
        }
        private static Sprite ClassicSpeedGlyph(int speed) {
            int key=100+speed;
            if(classicGlyphs.TryGetValue(key,out var cached) && cached) return cached;
            const int w=21,h=11;
            var pixels=new Color32[w*h];
            if(speed==0) {
                for(int y=2;y<9;y++)for(int x=0;x<2;x++) {
                    pixels[y*w+7+x]=Color.white;
                    pixels[y*w+12+x]=Color.white;
                }
            } else {
                int arrowWidth=speed==3?5:6,span=speed*arrowWidth+(speed-1)*2,start=(w-span)/2;
                for(int arrow=0;arrow<speed;arrow++)
                    for(int x=0;x<arrowWidth;x++)
                        for(int y=1;y<10;y++)
                            if(Mathf.Abs(y-5)<=4f*(arrowWidth-1-x)/(arrowWidth-1))
                                pixels[y*w+start+arrow*(arrowWidth+2)+x]=Color.white;
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
            texture.SetPixels32(pixels);texture.Apply(false,true);
            cached=Sprite.Create(texture,new Rect(0,0,w,h),new Vector2(.5f,.5f),100);
            classicGlyphs[key]=cached;return cached;
        }
        private static Sprite ClassicArt(string name) {
            if(classicArtwork.TryGetValue(name,out var sprite))return sprite;
            sprite=Resources.Load<Sprite>("ClassicHud/"+name);classicArtwork[name]=sprite;return sprite;
        }
        private static Sprite ClassicSurface(string name,int width,int height,Func<int,int,Color> paint) {
            if(classicArtwork.TryGetValue(name,out var cached))return cached;
            var pixels=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[(height-1-y)*width+x]=paint(x,y);
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) {
                name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            sprite.name=name;classicArtwork[name]=sprite;return sprite;
        }
        private void ClassicShellInset(string name,float x,float y,float width,float height,Sprite sprite) {
            var inset=Box(strip,name,x,y,width,height).gameObject.AddComponent<Image>();
            inset.sprite=sprite;inset.raycastTarget=false;
        }
        private static bool InClassicSelector(float x,float y) {
            float vertical=(y-49)/47f;
            bool left=x<=44 && Mathf.Pow((x-32)/32f,2)+vertical*vertical<=1;
            bool bridge=x>=32 && x<=74 && y>=33 && y<=65;
            bool right=x>=67 && ((x<=126 && y>=2 && y<=96) ||
                Mathf.Pow((x-126)/47f,2)+vertical*vertical<=1);
            return left || bridge || right;
        }
        private static bool ApplyClassicArt(Button button,string key) {
            var normal=ClassicArt(key+"_norm")??ClassicArt(key);
            if(!normal)return false;
            var art=button.gameObject.AddComponent<ClassicArtButton>();
            art.Initialize(button,normal,ClassicArt(key+"_hover"),ClassicArt(key+"_press")??ClassicArt(key+"_pressed"),ClassicArt(key+"_disabled"));
            return true;
        }
        private static void SelectClassicArt(Image icon,bool selected,Color plain) {
            var art=icon.GetComponentInParent<ClassicArtButton>();
            if(art)art.Select(selected);
            else icon.color=plain;
        }

        private Button Round(Transform parent,string id,int glyph,float x,float y,float size,Action action,string hint,out Image icon) {
            var b=CB(parent,id,null,x,y,size,size,action,hint);b.image.sprite=ClassicDisc;b.image.type=Image.Type.Simple;
            icon=Box(b.transform,"Symbol",size*.20f,size*.18f,size*.60f,size*.60f).gameObject.AddComponent<Image>();
            icon.sprite=ClassicGlyph(glyph);icon.color=ClassicWhite;icon.raycastTarget=false;
            string[] art={"mode_live","mode_buy","mode_build","mode_camera","mode_options","button_zoomin","button_zoomout","rot_cc","rot_c"};
            if(glyph>=0 && glyph<art.Length && ApplyClassicArt(b,art[glyph])) {icon.gameObject.SetActive(false);icon=b.image;}
            return b;
        }
        private Button TinyIcon(string id,int glyph,float x,float y,float w,float h,Action action,string hint) {
            var b=CB(strip,id,null,x,y,w,h,action,hint);b.image.sprite=null;b.image.color=Color.clear;
            var im=Box(b.transform,"Symbol",0,0,w,h).gameObject.AddComponent<Image>();
            im.sprite=ClassicGlyph(glyph);im.color=ClassicEdge;im.raycastTarget=false;
            string[] art={"floorup","floordwn","view_roof","view_wallup","view_cutaway","view_down"};
            if(glyph>=9 && glyph<=14 && ApplyClassicArt(b,art[glyph-9]))im.gameObject.SetActive(false);
            return b;
        }

        private void CreateClassicShell() {
            basePanel=Box(canvas,"Household dashboard",0,0,canvas.rect.width,Height);Anchored(basePanel,Vector2.zero);
            var backdrop=basePanel.gameObject.AddComponent<Image>();backdrop.color=ClassicNavy;
            basePanel.gameObject.AddComponent<ClassicHudPointer>();
            strip=Box(basePanel,"Live controls",0,0,Width,Height);Anchored(strip,Vector2.zero);
            var line=Box(basePanel,"Top rim",0,0,canvas.rect.width,1).gameObject.AddComponent<Image>();line.color=ClassicMetal;line.raycastTarget=false;
            if(!classicWing) {
                const int w=220,h=178;var t=new Texture2D(w,h,TextureFormat.RGBA32,false);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
                    // Match the retail arc: a shallow shoulder above the clock,
                    // steepening beside the rightmost controls into the bottom rail.
                    float x2=x*x,nativeY=97-y,top=-23+.00112f*x2+.0000000283f*x2*x2,d=nativeY-top;
                    Color c=d<0?new Color32(0,97,140,255):
                        Color.Lerp(new Color32(0,70,145,255),ClassicNavy,Mathf.Clamp01((nativeY+20)/120));
                    if(d>=0&&d<4)c=Color.Lerp(Color.white,ClassicEdge,Mathf.Clamp01(d/4)*.3f);
                    else if(d>=4&&d<9)c=new Color32(0,54,81,255);
                    c.a=Mathf.Clamp01(d+24);t.SetPixel(x,y,c);
                }
                t.Apply(false,true);classicWing=Sprite.Create(t,new Rect(0,0,w,h),new Vector2(.5f,.5f),100);
            }
            var wing=Box(strip,"Original control arc",0,-80,220,178).gameObject.AddComponent<Image>();wing.sprite=classicWing;wing.raycastTarget=false;
            // Original retail chrome has shaded inset wells. The older Pony bitmap
            // preserves their arrangement but replaces that material with flat teal.
            var diamond=ClassicSurface("Retail zoom well",77,78,(x,y)=>{
                float d=Mathf.Abs((x-38)/38f)+Mathf.Abs((y-38.5f)/38.5f);
                if(d>1)return Color.clear;
                if(d>.91f)return new Color32(8,29,81,255);
                if(d>.86f)return Color.Lerp(new Color32(132,183,216,255),new Color32(17,48,100,255),y/77f);
                return Color.Lerp(new Color32(30,99,157,255),new Color32(14,48,112,255),y/77f);
            });
            ClassicShellInset("Zoom diamond",0,20,77,78,diamond);
            var well=ClassicSurface("Retail clock and funds well",128,24,(x,y)=>{
                float cx=Mathf.Clamp(x,11.5f,115.5f),cy=11.5f;
                float distance=Mathf.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));
                if(distance>11.5f)return Color.clear;
                if(distance>10.2f)return y<12?new Color32(88,97,159,255):new Color32(10,25,76,255);
                return new Color32(0,0,49,255);
            });
            ClassicShellInset("Clock well",80,30,108,20,well);
            ClassicShellInset("Funds well",59,74,134,24,well);
            string[] names={"Go live","Go buy","Go build","Photo mode","Go options"};
            string[] hints={"Live Mode - F1","Buy Mode - F2","Build Mode - F3","Camera Mode - F4","Options Mode - F5"};
            float[] mx={5,66,116,176,191},my={-80,-63,-41,8,38},ms={57,50,43,30,25};
            for(int i=0;i<5;i++) {
                int n=i;
                classicModes[i]=Round(strip,names[i],i,mx[i],my[i],ms[i],()=>{
                    if(n==0) ToggleClassicPanel();
                    else hud.ActivatePanel((int)(n==1?HudPanel.Buy:n==2?HudPanel.Build:n==3?HudPanel.Camera:HudPanel.Options));
                },hints[i],out classicModeIcons[i]);
            }
            var upper=TinyIcon("Second floor",9,3,0,20,13,null,"Second floor unavailable on this lot");upper.interactable=false;
            var lower=TinyIcon("First floor",10,3,14,20,13,()=>{},"First floor");
            var roof=TinyIcon("Roof view",11,28,-1,22,18,()=>GetComponent<Landscape>().ShowRoofs(!GetComponent<Landscape>().RoofsVisible),"Roof view");
            var full=TinyIcon("Walls up",12,52,3,22,18,()=>SetClassicWalls(WallVisibility.Full),"Walls up - Home");
            walls=TinyIcon("Cutaway",13,77,9,22,18,()=>SetClassicWalls(WallVisibility.Partially),"Walls cutaway");
            var down=TinyIcon("Walls down",14,102,17,22,17,()=>SetClassicWalls(WallVisibility.Low),"Walls down - End");
            Button[] views={upper,lower,roof,full,walls,down};
            for(int i=0;i<views.Length;i++)classicViewIcons[i]=views[i].GetComponent<ClassicArtButton>()?views[i].image:views[i].transform.Find("Symbol").GetComponent<Image>();
            classicZoom[0]=Round(strip,"Zoom in",5,25,24,27,()=>hud.Zoom(1),"Zoom in - +",out classicZoomIcons[0]);
            classicZoom[1]=Round(strip,"Zoom out",6,25,70,27,()=>hud.Zoom(-1),"Zoom out - -",out classicZoomIcons[1]);
            Round(strip,"Rotate left",7,2,47,27,()=>hud.Rotate(false),"Rotate left - ,",out _);
            Round(strip,"Rotate right",8,48,47,27,()=>hud.Rotate(true),"Rotate right - .",out _);
            clock=CT(strip,"",82,31,104,19,11,ClassicGreen,TextAnchor.MiddleCenter);clock.name="Household clock";
            for(int i=0;i<4;i++) {
                int n=i;
                speeds[i]=CB(strip,"Set speed "+n,null,81+i*24,51,23,15,()=>hud.SetSpeed(n),
                    i==0?"Pause - P":i==1?"Normal speed - 1":i==2?"High speed - 2":"Ultra speed - 3");
                speeds[i].image.sprite=null;speeds[i].image.color=Color.clear;
                classicSpeedIcons[i]=Box(speeds[i].transform,"Speed symbol",1,2,21,11).gameObject.AddComponent<Image>();
                classicSpeedIcons[i].sprite=ClassicSpeedGlyph(i);classicSpeedIcons[i].raycastTarget=false;
            }
            TinyIcon("Family friends",15,62,80,14,14,()=>OpenClassicTab(2),"Family friends");
            familyFriends=CT(strip,"0",79,77,27,20,11,ClassicGreen,TextAnchor.MiddleCenter);
            var money=CB(strip,"Household budget",null,109,76,83,22,()=>OpenClassicTab(4),"Household funds");money.image.sprite=null;money.image.color=Color.clear;
            cash=CT(money.transform,"",0,0,83,22,12,ClassicGreen,TextAnchor.MiddleRight);
            ClassicModeContent=Box(strip,"Mode content",220,0,580,98);
            classicLive=Box(strip,"Character subpanels",220,0,580,98);
            var gallery=Box(classicLive,"Family gallery",0,0,232,98).gameObject.AddComponent<Image>();
            gallery.sprite=ClassicSurface("Retail family plate",232,98,(x,y)=>{
                float curve=200+32*(1-Mathf.Sqrt(Mathf.Clamp01(1-Mathf.Pow((y-49)/49f,2))));
                if(x>curve || (x<7 && (y<7 || y>90) && Mathf.Pow(x-7,2)+Mathf.Pow(y<7?y-7:y-90,2)>49))return Color.clear;
                var c=Color.Lerp(new Color32(142,134,176,255),new Color32(45,38,120,255),x/200f);
                if(x==0)c=Color.Lerp(c,ClassicEdge,.3f);
                return c;
            });
            gallery.type=Image.Type.Simple;gallery.raycastTarget=false;
            for(int i=0;i<faces.Length;i++) {
                int n=i;float x=6+46*(i%4),y=4+46*(i/4);
                faces[i]=CB(classicLive,"Resident "+i,null,x,y,44,43,()=>{
                    if(!members[n])return;
                    if(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))Show(0);
                    else if(members[n]==Actor)Center();else HouseholdController.Instance.SetSelectedPony(members[n]);
                });
                ApplyClassicArt(faces[i],"ponyselect");
                heads[i]=Picture(faces[i].transform,3,1,38);
                var pointer=faces[i].gameObject.AddComponent<ClassicPortraitAction>();pointer.owner=this;pointer.index=i;
            }
            CreateClassicTabs();CreateClassicNeedInfo();CreateClassicRelationshipInfo();
            pausedLabel=CT(canvas,"Paused",0,0,320,96,64,Color.red,TextAnchor.MiddleCenter);
            pausedLabel.name="Paused indicator";
            pausedLabel.rectTransform.anchorMin=pausedLabel.rectTransform.anchorMax=pausedLabel.rectTransform.pivot=new Vector2(.5f,1);
            pausedLabel.gameObject.SetActive(false);
            classicTip=Box(canvas,"Control tooltip",0,0,160,27);var paper=classicTip.gameObject.AddComponent<Image>();paper.color=ClassicNavy;OrchardUI.Frame(paper);paper.raycastTarget=false;
            classicTipText=CT(classicTip,"",5,0,270,27,12,ClassicWhite);classicTip.gameObject.SetActive(false);
        }
        private void SetClassicWalls(WallVisibility desired) {
            GetComponent<Landscape>().ShowRoofs(false);
            WallVisibilityController.Instance.SetWallVisibility(desired);
        }
        internal void ClassicPortraitRight(int index) {
            if(index<0||index>=members.Length||!members[index])return;
            HouseholdController.Instance.SetSelectedPony(members[index]);Following=true;Center();
        }
        internal string ClassicPortraitName(int index) => members[index]?members[index].ponyName:"";

        private void CreateClassicTabs() {
            var cluster=Box(classicLive,"Character information selectors",200,0,174,98).gameObject.AddComponent<Image>();
            if(!classicSelector)classicSelector=ClassicSurface("Retail information selector",174,98,(x,y)=>{
                if(!InClassicSelector(x,y))return Color.clear;
                if(!InClassicSelector(x-1,y) || !InClassicSelector(x,y-1))return new Color32(174,167,213,255);
                if(!InClassicSelector(x+1,y) || !InClassicSelector(x,y+1))return new Color32(48,42,108,255);
                return Color.Lerp(new Color32(126,120,181,255),new Color32(80,73,137,255),.25f*x/173+.75f*y/97);
            });
            cluster.sprite=classicSelector;cluster.raycastTarget=false;
            string[] captions={"Mood","Personality","Relationships","Job","House"};
            float[] x={203,236,266,266,266},y={30,34,3,35,67},w={30,27,29,29,29},h={42,30,29,29,29};
            int[] glyph={16,17,19,20,21};
            string[] artwork={"btn_needs","btn_info","btn_rel","btn_job","btn_lot"};
            for(int i=0;i<5;i++) {
                int n=i;classicTabs[i]=CB(classicLive,"Character "+captions[i],null,x[i],y[i],w[i],h[i],()=>OpenClassicTab(n),captions[i]);
                classicTabIcons[i]=Box(classicTabs[i].transform,"Symbol",3,2,w[i]-6,h[i]-4).gameObject.AddComponent<Image>();
                classicTabIcons[i].sprite=ClassicGlyph(glyph[i]);classicTabIcons[i].raycastTarget=false;
                if(ApplyClassicArt(classicTabs[i],artwork[i])) {classicTabIcons[i].gameObject.SetActive(false);classicTabIcons[i]=classicTabs[i].image;}
                classicPages[i]=Box(classicLive,captions[i]+" panel",380,0,198,98);
                classicPages[i].gameObject.SetActive(i==0);
            }
            for(int i=0;i<10;i++) {
                int y2=i<5?3+i*5:73+(i-5)*5;
                classicSummary[0,i]=Chip(classicLive,"Mood segment",210+(i<5?4-i:i-5),y2,19,3,0x35356d);
                for(int r=1;r<4;r++) classicSummary[r,i]=Chip(classicLive,captions[r+1]+" segment",300+i*6,7+(r-1)*32,3,21,0x30306b);
            }
            var needs=classicPages[0];CT(needs,"Needs",3,1,190,20,14);
            for(int i=0;i<8;i++) {
                int n=i;float x2=8+i%2*98,y2=18+i/2*19;
                var cell=CB(needs,"Care "+Care.Names[i],null,x2,y2,90,19,()=>ShowNeedInfo(n),Care.Names[i]);cell.image.sprite=null;cell.image.color=Color.clear;
                CT(cell.transform,Care.Names[i],0,-1,90,13,10,null,TextAnchor.MiddleCenter);
                Chip(cell.transform,"Need well",14,13,64,5,0x30306b);
                bars[i]=Chip(cell.transform,"Value",14,13,64,5,0x00cd37);
                needFalls[i]=NeedTrend(cell.transform,"Need falling",false,4);
                needRises[i]=NeedTrend(cell.transform,"Need rising",true,81);
            }
            var persona=classicPages[1];CT(persona,"Personality",3,1,190,19,14);
            personalityText=CT(persona,"",5,22,188,51,10);
            CB(persona,"Dress up","Style",4,76,58,18,()=>Show(1),"Appearance and colors");
            CB(persona,"Resident routine","Routine",67,76,62,18,()=>Show(2),"Daily routine");
            CB(persona,"Voice preview","Voice",134,76,59,18,()=>GetComponent<Landscape>().PreviewVoice(),"Hear this pony's voice");
            var relations=classicPages[2];CT(relations,"Relationships",3,1,190,20,14);
            for(int i=0;i<4;i++) {
                int n=i;float x3=6+47*i;
                var target=CB(relations,"Relationship "+i,null,x3,24,43,49,()=>OpenClassicRelationship(n),"Relationship");
                relationshipHints[i]=target.GetComponent<ClassicHint>();
                relationshipHeads[i]=Picture(target.transform,3,1,36);
                relationshipBars[i]=Chip(target.transform,"Relationship score",3,42,37,4,0x00cd37);
                relationshipNames[i]=CT(relations,"",x3,74,43,17,10,null,TextAnchor.MiddleCenter);
                relationshipNames[i].name="Relationship points "+i;
            }
            relationshipText=CT(relations,"",4,22,190,56,11);relationshipText.gameObject.SetActive(false);
            var job=classicPages[3];CT(job,"Job",3,1,88,18,14);jobText=CT(job,"",4,22,78,68,10);jobText.name="Employment details";
            CT(job,"Skills",86,2,111,17,12);
            for(int i=0;i<6;i++) {
                int n=i;var skill=CB(job,i==0?"Study book":"Study "+Academy.Titles[i],null,84,21+i*12,113,12,()=>{Actor.skills.Focus=(Skill)n;desk.Toggle();},Academy.Titles[i]+" — lessons, school and work");
                skill.image.sprite=null;skill.image.color=Color.clear;CT(skill.transform,Academy.Titles[i],0,0,66,12,9);
                for(int k=0;k<10;k++)classicSkills[i,k]=Chip(skill.transform,"Skill point",67+k*4,2,3,8,0x30306b);
            }
            var house=classicPages[4];CT(house,"House",3,1,190,19,14);houseText=CT(house,"",4,21,188,28,10);
            CB(house,"Open journal","My day",4,50,60,19,()=>Show(0),"Household journal and care");
            CB(house,"Kitchen  U","Kitchen",69,50,60,19,OpenKitchen,"Kitchen");
            CB(house,"Market  N","Market",134,50,60,19,VisitMarket,"Lantern Market");
            CB(house,"Weather","Weather",4,74,60,19,()=>sky.Cycle(),"Preview the weather");
            CB(house,"Clock  L","Light",69,74,60,19,()=>GetComponent<Landscape>().CycleLight(),"Preview lighting");
            CB(house,"Household routine","Routine",134,74,60,19,()=>Show(2),"Household routine");
        }
        private void OpenClassicRelationship(int index) {
            var others=PropertyController.Property.ponies.Values.Where(p=>p&&p!=Actor).Take(4).ToArray();
            if(index<0 || index>=others.Length)return;
            CloseClassicInfo();CloseBook();CloseMarket(true);desk.Close();
            relationshipSource=Actor;relationshipTarget=others[index];
            UpdateRelationshipInfo();
            relationshipInfo.gameObject.SetActive(true);relationshipInfo.SetAsLastSibling();
        }
        private void CreateClassicNeedInfo() {
            // The retail need help is a wide illustrated panel directly above the
            // control rail. Its examples explain a need without queueing an order.
            needInfo=Box(strip,"Need information",220,-130,580,128);
            var paper=needInfo.gameObject.AddComponent<Image>();paper.sprite=ClassicFrame;paper.type=Image.Type.Sliced;paper.raycastTarget=true;
            needInfo.gameObject.AddComponent<ClassicHudPointer>();
            needTitle=CT(needInfo,"",122,8,326,25,18);
            needText=CT(needInfo,"",122,37,326,80,12);
            for(int i=0;i<needExamples.Length;i++) {
                int x=i==0?8:464;
                needExamples[i]=Picture(needInfo,x+7,8,92);
                needExamples[i].name="Need example "+i;
                needExampleNames[i]=CT(needInfo,"",x,101,108,19,10,null,TextAnchor.MiddleCenter);
            }
            CB(needInfo,"Close need information","X",553,3,23,22,()=>needInfo.gameObject.SetActive(false),"Close need information");
            needInfo.gameObject.SetActive(false);
        }
        private void ShowNeedInfo(int need) {
            CloseClassicInfo();CloseBook();CloseMarket(true);desk.Close();
            needTitle.text=Care.Names[need];needText.text=NeedAdvice[need];
            CottageKit.Item[,] examples={
                {CottageKit.Item.Fridge,CottageKit.Item.Range},{CottageKit.Item.Bed,CottageKit.Item.CanopyBed},
                {CottageKit.Item.Chair,CottageKit.Item.Loveseat},{CottageKit.Item.Books,CottageKit.Item.Stereo},
                {CottageKit.Item.Bath,CottageKit.Item.Shower},{CottageKit.Item.Chair,CottageKit.Item.Loveseat},
                {CottageKit.Item.Toilet,CottageKit.Item.Toilet},{CottageKit.Item.Pot,CottageKit.Item.Lamp}
            };
            bool preview=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null && GameObject.FindGameObjectWithTag("PreviewGenerator");
            var peers=need==5?PropertyController.Property.ponies.Values.Where(p=>p && p!=Actor).Take(1).ToArray():null;
            for(int i=0;i<needExamples.Length;i++) {
                var picture=needExamples[i];picture.texture=null;
                if(need==5) {
                    var pony=i==0?Actor:peers.FirstOrDefault();
                    if(pony)Portrait(picture,pony);
                    if(pony)Loc.Literal(needExampleNames[i],pony.ponyName);else Loc.Apply(needExampleNames[i],"Conversation");
                } else {
                    var item=FurniturePresets.Instance.GetFurniturePreset(CottageKit.Key(examples[need,i]));
                    needExampleNames[i].text=item?.name??"";
                    if(preview && item!=null)picture.texture=item.GetPreviewTextures()?.FirstOrDefault();
                }
                picture.enabled=picture.texture;
                if(need==6 && i==1) {picture.enabled=false;needExampleNames[i].text="";}
            }
            needInfo.gameObject.SetActive(true);needInfo.SetAsLastSibling();
        }

        private static string SignedPoints(int score) => score.ToString("+0;-0;0",System.Globalization.CultureInfo.InvariantCulture);

        private void CreateClassicRelationshipInfo() {
            relationshipInfo=Box(canvas,"Relationship information",0,0,300,184);
            relationshipInfo.anchorMin=relationshipInfo.anchorMax=relationshipInfo.pivot=new Vector2(.5f,.5f);
            var paper=relationshipInfo.gameObject.AddComponent<Image>();paper.sprite=ClassicFrame;paper.type=Image.Type.Sliced;paper.raycastTarget=true;
            relationshipInfo.gameObject.AddComponent<ClassicHudPointer>();
            CT(relationshipInfo,"Relationships",15,9,270,27,18);
            relationshipDetails=CT(relationshipInfo,"",16,42,268,98,13);
            CB(relationshipInfo,"Close relationship information","OK",112,148,76,25,()=>relationshipInfo.gameObject.SetActive(false));
            relationshipInfo.gameObject.SetActive(false);
        }

        private void UpdateRelationshipInfo() {
            if(!relationshipSource || !relationshipTarget)return;
            Loc.ApplyFormat(relationshipDetails,"{0}\nFrom {1}'s point of view:\n{2}\n{3} relationship points",
                relationshipTarget.ponyName,relationshipSource.ponyName,Loc.Term(relationshipSource.friends.Status(relationshipTarget)),
                SignedPoints(relationshipSource.friends.Score(relationshipTarget)));
        }

        private void CloseClassicInfo() {
            if(needInfo)needInfo.gameObject.SetActive(false);
            if(relationshipInfo)relationshipInfo.gameObject.SetActive(false);
        }

        private static string ClassicEmployment(Pony actor) {
            var market=actor.life.Market;
            int stall=actor.currentAction is Market.Visit visit && !visit.canceled && visit.Kind==Errand.Shift ?
                visit.Stall : market.autoStall-1;
            if(stall>=0 && stall<3) {
                var job=market[stall];
                return Market.Jobs[stall]+"\n"+Market.Grades[Mathf.Clamp(job.rank,0,2)]+"\n§"+
                    Market.Wage(actor,stall)+" / shift\n"+job.shifts+" shifts";
            }
            int shifts=market.stalls.Sum(record=>record.shifts);
            if(shifts>0 || market.pay>0)
                return "Market work\n"+shifts+" shifts\n§"+market.pay.ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" earned";
            var chosen=actor.skills.Focus;
            return actor.skills[chosen].Passed ?
                "Qualified\n"+actor.skills.Title(chosen)+"\n§"+actor.skills.Pay(chosen)+" / job" :
                "No job\n"+actor.skills.Credits+" school credits";
        }

        private Image NeedTrend(Transform parent,string name,bool rising,float x) {
            int key=rising?111:110;
            if(!classicGlyphs.TryGetValue(key,out var sprite) || !sprite) {
                const int width=6,height=7;
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point};
                var pixels=new Color32[width*height];
                for(int y=0;y<height;y++)for(int px=0;px<width;px++)
                    if((rising?px:width-1-px)<=width-1-Mathf.Abs(y-3)*2)pixels[y*width+px]=Color.white;
                texture.SetPixels32(pixels);texture.Apply(false,true);
                sprite=Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),100);
                classicGlyphs[key]=sprite;
            }
            var marker=Box(parent,name,x,12,6,7).gameObject.AddComponent<Image>();
            marker.sprite=sprite;marker.color=rising?ClassicGreen:ClassicRed;marker.raycastTarget=false;marker.enabled=false;
            return marker;
        }

        private void UpdateNeedTrends(Pony actor,bool paused) {
            long tick=PropertyController.Property.GameTime;
            // Paused edits become the new baseline, never a later simulated gain.
            bool reset=paused || actor!=trendActor || tick<trendTick;
            if(reset || tick!=trendTick) {
                for(int i=0;i<8;i++) {
                    float value=Care.Value(actor,i),change=value-previousNeeds[i];
                    needDirections[i]=reset?0:change>.00001f?1:change<-.00001f?-1:0;
                    previousNeeds[i]=value;
                }
                trendActor=actor;trendTick=tick;
            }
            for(int i=0;i<8;i++) {
                needFalls[i].enabled=!paused && needDirections[i]<0;
                needRises[i].enabled=!paused && needDirections[i]>0;
            }
        }

        private void MakeClassicCareBook() {
            careBook=Box(journal,"Care actions",0,190,572,475);
            T(careBook,"Help with a need",22,0,528,40,24,Cream);
            for(int i=0;i<8;i++) {int n=i;B(careBook,"Help "+Care.Names[i],Care.Names[i],20,47+i*48,532,42,()=>Care.Help(Actor,n));}
            T(careBook,"Choose a need to queue a suitable activity for this pony.",23,436,523,34,17,Dim,false);
            careBook.gameObject.SetActive(false);
        }
        private void MakeClassicCamera() {
            classicCamera=Box(ClassicModeContent,"Camera controls",0,0,580,98);
            cameraDimensions=CT(classicCamera,"",34,37,120,25,11,ClassicWhite,TextAnchor.MiddleRight);
            for(int i=0;i<3;i++) {
                int n=i;
                cameraSizes[i]=CB(classicCamera,"Camera size "+i,null,168,4+i*31,33,27,()=>{cameraSize=n;customCaptureSize=Vector2.zero;},new[]{"Large picture","Medium picture","Small picture"}[i]);
                float w=24-i*5,h=18-i*4;
                var frame=Box(cameraSizes[i].transform,"Picture outline",(33-w)*.5f,(27-h)*.5f,w,h).gameObject.AddComponent<Image>();
                frame.sprite=ClassicFrame;frame.type=Image.Type.Sliced;frame.raycastTarget=false;
                cameraQualities[i]=CB(classicCamera,"Camera quality "+i,null,294,4+i*31,33,27,()=>cameraQuality=n,new[]{"High picture quality","Medium picture quality","Low picture quality"}[i]);
                var symbol=Box(cameraQualities[i].transform,"Quality symbol",7,4,19,19).gameObject.AddComponent<Image>();
                symbol.sprite=ClassicGlyph(2);symbol.color=Color.Lerp(ClassicWhite,ClassicMetal,i*.3f);symbol.raycastTarget=false;
            }
            var album=CB(classicCamera,"Photo album",null,425,29,65,41,null,"Photo album unavailable. Pictures are saved in Pictures / Briar Cottage.");
            album.interactable=false;
            for(int i=0;i<3;i++) {
                var cell=Box(album.transform,"Film frame",5+i*19,7,17,27).gameObject.AddComponent<Image>();
                cell.sprite=ClassicFrame;cell.type=Image.Type.Sliced;cell.raycastTarget=false;
                for(int j=0;j<2;j++) {Chip(cell.transform,"Perforation",3+j*8,2,3,3,0xb4c6e7);Chip(cell.transform,"Perforation",3+j*8,22,3,3,0xb4c6e7);}
            }
            classicCaptureFrame=Box(canvas,"Photograph frame",0,0,640,480);
            classicCaptureFrame.anchorMin=classicCaptureFrame.anchorMax=classicCaptureFrame.pivot=new Vector2(.5f,.5f);
            for(int i=0;i<4;i++)Chip(classicCaptureFrame,"Frame edge "+i,0,0,1,1,0xe6ebfc);
            classicCaptureFrame.gameObject.SetActive(false);classicCamera.gameObject.SetActive(false);
        }
        private void UpdateClassicCamera() {
            bool active=ModeController.Instance.CurrentMode==HudPanel.Camera;
            classicCamera.gameObject.SetActive(active);
            classicCaptureFrame.gameObject.SetActive(active&&!capturing);
            if(!active)return;
            float[] widths={640,320,160};
            var size=customCaptureSize==Vector2.zero?new Vector2(widths[cameraSize],widths[cameraSize]*.75f):customCaptureSize;
            float scale=Mathf.Min(ClassicScale,(canvas.rect.height-basePanel.sizeDelta.y-12)/size.y,(canvas.rect.width-12)/size.x);
            size*=scale;
            if(Application.isFocused&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl))) {
                float dx=Input.GetKeyDown(KeyCode.RightArrow)?16:Input.GetKeyDown(KeyCode.LeftArrow)?-16:0;
                float dy=Input.GetKeyDown(KeyCode.UpArrow)?16:Input.GetKeyDown(KeyCode.DownArrow)?-16:0;
                if(dx!=0||dy!=0)customCaptureSize=new Vector2(Mathf.Clamp(size.x/scale+dx,64,1000),Mathf.Clamp(size.y/scale+dy,64,750));
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,Input.mousePosition,null,out var pointer);
            float left=-canvas.rect.width*canvas.pivot.x,right=canvas.rect.width*(1-canvas.pivot.x);
            float centerX=Mathf.Clamp(pointer.x,left+size.x*.5f+3,right-size.x*.5f-3);
            // The mode arc rises above the lower rail. Keep photographs clear
            // of it when their left edge crosses that part of the screen.
            bool overlapsArc=centerX-size.x*.5f<left+220*ClassicScale+3;
            float reservedHeight=overlapsArc?Mathf.Max(basePanel.sizeDelta.y,178*ClassicScale):basePanel.sizeDelta.y;
            float availableHeight=Mathf.Max(1,canvas.rect.height-reservedHeight-12);
            if(size.y>availableHeight)size*=availableHeight/size.y;
            float bottom=-canvas.rect.height*canvas.pivot.y+reservedHeight+5,top=canvas.rect.height*(1-canvas.pivot.y);
            classicCaptureFrame.sizeDelta=size;
            classicCaptureFrame.anchoredPosition=new Vector2(Mathf.Clamp(pointer.x,left+size.x*.5f+3,right-size.x*.5f-3),Mathf.Clamp(pointer.y,bottom+size.y*.5f,top-size.y*.5f-3));
            for(int i=0;i<4;i++) {
                var edge=classicCaptureFrame.GetChild(i) as RectTransform;
                edge.anchoredPosition=new Vector2(i==1?size.x-1:0,i==3?-size.y+1:0);
                edge.sizeDelta=i<2?new Vector2(1,size.y):new Vector2(size.x,1);
            }
            cameraDimensions.text=Mathf.RoundToInt(size.x*canvas.GetComponent<Canvas>().scaleFactor)+" x "+Mathf.RoundToInt(size.y*canvas.GetComponent<Canvas>().scaleFactor);
            for(int i=0;i<3;i++) {cameraSizes[i].image.color=i==cameraSize?ClassicAqua:Color.white;cameraQualities[i].image.color=i==cameraQuality?ClassicAqua:Color.white;}
            if(!capturing&&Application.isFocused&&Input.GetMouseButtonDown(0)) {
                cameraHits.Clear();
                if(EventSystem.current)EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=Input.mousePosition},cameraHits);
                if(!cameraHits.Any(h=>h.module is GraphicRaycaster))StartCoroutine(CaptureClassicPhotograph());
            }
        }
        private System.Collections.IEnumerator CaptureClassicPhotograph() {
            if(capturing)yield break;
            capturing=true;
            var corners=new Vector3[4];classicCaptureFrame.GetWorldCorners(corners);
            var min=RectTransformUtility.WorldToScreenPoint(null,corners[0]);
            var max=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            classicCaptureFrame.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            Texture2D frame=null;
            try {
                int x=Mathf.Clamp(Mathf.RoundToInt(min.x),0,Screen.width-1),y=Mathf.Clamp(Mathf.RoundToInt(min.y),0,Screen.height-1);
                int w=Mathf.Clamp(Mathf.RoundToInt(max.x-min.x),1,Screen.width-x),h=Mathf.Clamp(Mathf.RoundToInt(max.y-min.y),1,Screen.height-y);
                frame=new Texture2D(w,h,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(x,y,w,h),0,0);frame.Apply();
                var pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if(string.IsNullOrEmpty(pictures))throw new System.IO.IOException("Pictures folder unavailable");
                var folder=System.IO.Path.Combine(pictures,"Briar Cottage");System.IO.Directory.CreateDirectory(folder);
                var path=System.IO.Path.Combine(folder,"Briar-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".jpg");
                var bytes=frame.EncodeToJPG(cameraQuality==0?95:cameraQuality==1?75:45);
                using(var output=System.IO.File.Open(path,System.IO.FileMode.CreateNew))output.Write(bytes,0,bytes.Length);
                if(Actor)Actor.friends.Say("Photograph saved to Pictures / Briar Cottage.");
            } catch(Exception e) {Debug.LogWarning("Photograph could not be saved: "+e.GetType().Name);}
            finally {if(frame)Destroy(frame);capturing=false;}
        }
        private void RefreshClassic() {
            if(!strip)return;
            var mode=ModeController.Instance.CurrentMode;
            var time=TimeController.Instance;bool paused=time.IsPaused();
            bool roofs=GetComponent<Landscape>().RoofsVisible;
            var wallMode=WallVisibilityController.Instance.wallVisibility;
            var camera=CameraController.Instance;
            classicZoom[0].interactable=camera.CanZoomIn;classicZoom[1].interactable=camera.CanZoomOut;
            for(int i=0;i<2;i++)SelectClassicArt(classicZoomIcons[i],false,classicZoom[i].interactable?ClassicWhite:new Color32(90,90,90,255));
            SelectClassicArt(classicViewIcons[0],false,new Color32(90,90,90,255));
            SelectClassicArt(classicViewIcons[1],true,ClassicAqua);
            bool[] selectedView={roofs,!roofs && wallMode==WallVisibility.Full,!roofs && wallMode==WallVisibility.Partially,!roofs && wallMode==WallVisibility.Low};
            for(int i=0;i<selectedView.Length;i++)SelectClassicArt(classicViewIcons[i+2],selectedView[i],selectedView[i]?ClassicAqua:ClassicEdge);
            pausedLabel.gameObject.SetActive(Actor && !Photo && (mode==HudPanel.Live && paused ||
                mode==HudPanel.Options && time.GetCurrentSpeed().GetIndex()==0));
            HudPanel[] modeValues={HudPanel.Live,HudPanel.Buy,HudPanel.Build,HudPanel.Camera,HudPanel.Options};
            for(int i=0;i<5;i++)SelectClassicArt(classicModeIcons[i],mode==modeValues[i],mode==modeValues[i]?ClassicAqua:ClassicWhite);
            classicModes[0].interactable=Actor && !ModeController.Instance.liveModeButton.Locked;
            cash.text=MoneyController.Instance.UseFunds?"§"+MoneyController.Instance.Funds.ToString("N0",Loc.Culture):"";
            if(!Actor) {clock.text="";return;}
            for(int i=0;i<5;i++)SelectClassicArt(classicTabIcons[i],i==classicPage,i==classicPage?ClassicAqua:ClassicWhite);
            var a=Actor;var others=PropertyController.Property.ponies.Values.Where(p=>p&&p!=a).ToArray();
            int friends=others.Count(p=>a.friends.Score(p)>=20);familyFriends.text=friends.ToString();
            float[] scores={(float)a.needs.GetMood(),others.Length==0?0:(float)others.Average(p=>Mathf.Max(0,a.friends.Score(p)))/100f,a.skills.Total/60f,a.needs.Room};
            int positive=Mathf.RoundToInt(Mathf.Max(0,scores[0]-.5f)*10),negative=Mathf.RoundToInt(Mathf.Max(0,.5f-scores[0])*10);
            for(int i=0;i<10;i++)classicSummary[0,i].color=i<5?(i>=5-positive?ClassicGreen:new Color32(37,37,101,255)):(i-5<negative?ClassicRed:new Color32(37,37,101,255));
            for(int r=1;r<4;r++)for(int i=0;i<10;i++)classicSummary[r,i].color=i<Mathf.RoundToInt(scores[r]*10)?ClassicAqua:new Color32(37,37,101,255);
            var personality=a.life.Personality;
            if(personality!=null)Loc.ApplyFormat(personalityText,"{0}: {1}\n{2}: {3}\n{4}: {5}\n{6}: {7}\n{8}: {9}",
                Loc.Term(SimsPersonality.Names[0]),personality[0],Loc.Term(SimsPersonality.Names[1]),personality[1],
                Loc.Term(SimsPersonality.Names[2]),personality[2],Loc.Term(SimsPersonality.Names[3]),personality[3],
                Loc.Term(SimsPersonality.Names[4]),personality[4]);
            else personalityText.text=HomeLife.Names[(int)a.life.Nature]+"\n"+HomeLife.Descriptions[(int)a.life.Nature];
            for(int i=0;i<4;i++) {
                bool exists=i<others.Length;relationshipHeads[i].transform.parent.gameObject.SetActive(exists);relationshipNames[i].gameObject.SetActive(exists);
                if(!exists)continue;var p=others[i];Portrait(relationshipHeads[i],p);
                int bond=a.friends.Score(p);
                relationshipNames[i].text=SignedPoints(bond);relationshipNames[i].color=bond<0?ClassicRed:ClassicGreen;
                relationshipHints[i].caption="{0} - {1}";
                relationshipHints[i].arguments=new object[]{p.ponyName,Loc.Term(a.friends.Status(p))};
                relationshipBars[i].color=bond<0?ClassicRed:ClassicGreen;
                relationshipBars[i].rectTransform.sizeDelta=new Vector2(37*Mathf.Abs(bond)/100f,4);
            }
            relationshipText.gameObject.SetActive(others.Length==0);relationshipText.text="No other household members.";
            jobText.text=ClassicEmployment(a);
            if(relationshipInfo.gameObject.activeSelf) {
                if(relationshipSource!=a || !relationshipTarget)relationshipInfo.gameObject.SetActive(false);
                else UpdateRelationshipInfo();
            }
            UpdateNeedTrends(a,paused);
            for(int i=0;i<6;i++)for(int k=0;k<10;k++)classicSkills[i,k].color=k<a.skills.Level((Skill)i)?ClassicAqua:new Color32(37,37,101,255);
            Loc.ApplyFormat(houseText,"{0}\n{1}",PropertyController.Property.propertyName,Loc.Term(sky.Forecast));
            for(int i=0;i<faces.Length;i++)if(members[i])SelectClassicArt(faces[i].image,members[i]==a,members[i]==a?ClassicAqua:Color.white);
            int speed=time.GetCurrentSpeed().GetIndex();
            bool blink=(Mathf.FloorToInt(Time.unscaledTime*2f)&1)==0;
            for(int i=0;i<speeds.Length;i++)classicSpeedIcons[i].color=i==speed?(i==0?(blink?ClassicRed:ClassicEdge):ClassicGreen):ClassicEdge;
            int minute=(int)(PropertyController.Property.GameTime%1440),hour=minute/60;
            clock.text=Controllers.Global.SettingsController.Instance.twelveHourClock.Value?
                (hour<12?"AM ":"PM ")+(hour%12==0?12:hour%12)+":"+(minute%60).ToString("00"):
                hour.ToString("00")+":"+(minute%60).ToString("00");
        }
        private void LayoutClassic() {
            ClassicScale=Mathf.Min(canvas.rect.width/800f,canvas.rect.height/768f);
            strip.localScale=Vector3.one*ClassicScale;basePanel.sizeDelta=new Vector2(canvas.rect.width,Height*ClassicScale);
            var border=basePanel.Find("Top rim") as RectTransform;if(border)border.sizeDelta=new Vector2(canvas.rect.width,ClassicScale);
            classicLive.gameObject.SetActive(ClassicLiveVisible);
            journal.localScale=Vector3.one*Mathf.Clamp((canvas.rect.height-97-basePanel.sizeDelta.y)/675,.48f,1);
            if(relationshipInfo)relationshipInfo.localScale=Vector3.one*Mathf.Max(.8f,ClassicScale);
            if(pausedLabel) {
                pausedLabel.rectTransform.localScale=Vector3.one*ClassicScale;
                pausedLabel.rectTransform.anchoredPosition=Vector2.zero;
            }
            RefreshClassic();
        }
    }

    internal sealed class ClassicArtButton : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler {
        private Button button;
        private Sprite normal,hover,pressed,disabled;
        private bool selected,inside,down;
        internal void Initialize(Button target,Sprite idle,Sprite over,Sprite active,Sprite unavailable) {
            button=target;normal=idle;hover=over;pressed=active;disabled=unavailable;
            button.transition=Selectable.Transition.None;button.image.type=Image.Type.Simple;
            Refresh();
        }
        internal void Select(bool active) {selected=active;Refresh();}
        private void Refresh() {
            if(!button)return;
            bool enabled=button.IsInteractable();
            button.image.sprite=!enabled?(disabled?disabled:normal):(down||selected)?(pressed?pressed:normal):inside&&hover?hover:normal;
            button.image.color=enabled||disabled?Color.white:new Color(.4f,.4f,.55f);
        }
        private void LateUpdate() {Refresh();}
        private void OnDisable() {inside=down=false;}
        public void OnPointerEnter(PointerEventData e) {inside=true;Refresh();}
        public void OnPointerExit(PointerEventData e) {inside=down=false;Refresh();}
        public void OnPointerDown(PointerEventData e) {if(e.button==PointerEventData.InputButton.Left)down=true;Refresh();}
        public void OnPointerUp(PointerEventData e) {down=false;Refresh();}
    }

    internal sealed class ClassicHudPointer : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
        public void OnPointerEnter(PointerEventData e) {HUDController.Instance.OnPointerEnter(e);}
        public void OnPointerExit(PointerEventData e) {HUDController.Instance.OnPointerExit(e);}
    }
    internal sealed class ClassicHint : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler {
        internal HearthHud owner;internal string caption;
        internal object[] arguments;
        public void OnPointerEnter(PointerEventData e) {if(owner)owner.ShowClassicHint(this,caption,false,arguments);}
        public void OnPointerExit(PointerEventData e) {if(owner)owner.HideClassicHint();}
    }
    internal sealed class ClassicPortraitAction : MonoBehaviour,IPointerClickHandler,IPointerEnterHandler,IPointerExitHandler {
        internal HearthHud owner;internal int index;
        public void OnPointerClick(PointerEventData e) {if(e.button==PointerEventData.InputButton.Right)owner.ClassicPortraitRight(index);}
        public void OnPointerEnter(PointerEventData e) {owner.ShowClassicHint(this,owner.ClassicPortraitName(index),true);}
        public void OnPointerExit(PointerEventData e) {owner.HideClassicHint();}
    }
}

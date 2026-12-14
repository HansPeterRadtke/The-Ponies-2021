using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    // The title scene shares the same meshes as the lot, without creating any simulation objects.
    public sealed class CottageMenu : MonoBehaviour {
        private Camera view;
        private static readonly Color32 Ink=OrchardUI.Rail, Mint=OrchardUI.Sky,
            Honey=OrchardUI.Amber, Cream=OrchardUI.White;

        internal static void Install(Button[] buttons) {
            var canvas = buttons[0].GetComponentInParent<Canvas>().rootCanvas;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler) {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280,720);
                scaler.matchWidthOrHeight = .65f;
            }
            var panel = (RectTransform)canvas.transform.Find("Panel");
            Box(panel,0,0,.36f,1);
            panel.GetComponent<Image>().sprite = null;
            panel.GetComponent<Image>().color = Ink;
            var banner = new GameObject("Orchard Lane",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            banner.transform.SetParent(panel,false);
            banner.texture=Resources.Load<Texture2D>("OrchardArt/Vale");
            banner.uvRect = new Rect(0,.35f,1,.405f);
            banner.raycastTarget=false;
            Box(banner.rectTransform,0,.842f,1,1);
            Label(panel,"The Ponies",.718f,.83f,53,Cream);
            Label(panel,"BUILD ON A LOT",.329f,.381f,14,Mint);
            var build=new GameObject("Prism edition",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            build.transform.SetParent(panel,false);
            Box(build.rectTransform,.085f,.017f,.591f,.085f);
            Format(build,15,Mint);
            build.alignment=TextAnchor.MiddleLeft;
            build.text="PRISM     /     M   Sound";
            var exit=new GameObject("Exit to desktop",typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<Button>();
            exit.transform.SetParent(panel,false);
            exit.targetGraphic=exit.GetComponent<Image>();
            Box((RectTransform)exit.transform,.62f,.023f,.915f,.082f);
            UI.PlaceholderHud.Style(exit);
            UI.PlaceholderHud.Label(exit,"Exit game");
            exit.onClick.AddListener(()=>Application.Quit());
            for (int i=0;i<buttons.Length;i++) {
                var button = buttons[i];
                button.transform.SetParent(panel,false);
                var caption = button.GetComponentInChildren<Text>();
                if (i==0) Box((RectTransform)button.transform,.085f,.598f,.915f,.707f);
                else {
                    float x=.085f+(i-1)%2*.427f, y=.218f-(i-1)/2*.11f;
                    Box((RectTransform)button.transform,x,y,x+.403f,y+.09f);
                }
                UI.PlaceholderHud.Style(button);
                var colors = button.colors;
                colors.normalColor = i==0 ? Honey : OrchardUI.Switch;
                colors.selectedColor = colors.highlightedColor = i==0 ? Cream : OrchardUI.Selected;
                colors.pressedColor = Mint;
                button.colors = colors;
                Box(caption.rectTransform,.05f,.06f,.95f,.94f);
                Format(caption,i==0?21:18,i==0?Ink:Cream);
            }

            var camera = Camera.main;
            var stage = camera.gameObject.AddComponent<CottageMenu>();
            stage.view=camera;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color32(171,201,228,255);
            camera.orthographic=true;
            camera.transform.rotation=Quaternion.Euler(30,26,0);
            stage.LateUpdate();
            var garden=CreateGarden();
            camera.gameObject.AddComponent<TownHomes>().Install(panel,garden);
        }

        private static void Box(RectTransform r,float l,float b,float right,float t) {
            r.anchorMin=new Vector2(l,b); r.anchorMax=new Vector2(right,t);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        private static void Format(Text t,int size,Color color) {
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle=FontStyle.Bold;
            t.alignment=TextAnchor.MiddleCenter;
            t.color=color;
            t.raycastTarget=false;
            t.supportRichText=false;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=9;
            t.resizeTextMaxSize=size;
        }

        private static void Label(RectTransform panel,string text,float bottom,float top,int size,Color color) {
            var label = new GameObject(text,typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(panel,false);
            Box(label.rectTransform,.09f,bottom,.91f,top);
            Format(label,size,color);
            label.text=text;
        }

        private void LateUpdate() {
            view.orthographicSize=Mathf.Max(2.62f,4.87f/view.aspect);
            transform.position=V(0,1.012f,0)-transform.right*(.36f*view.orthographicSize*view.aspect)-transform.forward*14;
        }

        private static Transform CreateGarden() {
            var garden = new GameObject("Orchard garden").transform;
            Part(garden,"Millstone courtyard",Vector3.zero,b=>{
                b.Box(0x68675f,V(0,-.153f,0),V(20,.235f,19));
                for(int row=-8;row<=7;row++) for(int c=-9;c<=9;c++) {
                    int i=(301+row*13+c*11)%5;
                    float x=c*.85f+.423f*(row&1), z=.51f*row;
                    bool lane=Mathf.Abs(x)<1.55f || Mathf.Abs(z+.34f)<.91f;
                    b.Box(lane ? (i==1?0xc1b59d:i==2?0xa9a290:i==3?0xb7aa94:0xb6ac9c) :
                        (i==1?0x77835c:0x79845b),V(x,-.034f,z),V(.84f,.064f,.50f),.006f);
                }
                for(int s=-1;s<=1;s+=2) {
                    b.Box(0x81685b,V(s*1.94f,.098f,-1.993f),V(2.46f,.193f,.832f));
                    b.Box(0x57432e,V(s*1.94f,.204f,-1.993f),V(2.36f,.048f,.736f));
                    for(int i=0;i<8;i++) b.Box(0xb7a58d,V(s*(.868f+.306f*i),.206f,-2.36f),V(.298f,.073f,.134f));
                }
                for(int i=-12;i<=12;i++) {
                    b.Box(i%3==0?0xc29876:0xb89171,V(i*.587f,.22f,2.185f),V(.577f,.435f,.326f));
                    b.Box(0xdac6a0,V(i*.587f,.482f,2.185f),V(.58f,.096f,.414f));
                }
            });
            Part(garden,"Mill cottages",Vector3.zero,b=>{
                for(int i=-3;i<=3;i++) {
                    float x=i*2.37f, y=1.12f+.21f*(i%2);
                    int tint=(i&1)==0?0x88573e:Outfits.Straw;
                    b.Box(tint,V(x,y,4.52f),V(2.35f,y*2,1.76f));
                    b.Box(0x50443e,V(x,y*2,3.588f),V(2.36f,.119f,.132f));
                    b.Box(0x463d36,V(x-1.11f,y,3.59f),V(.101f,y*2,.104f));
                    for(int s=-1;s<=1;s+=2) {
                        b.Box(i%2==0?0x7e4038:Outfits.Indigo,V(x,2*y+.381f,4.52f+s*.525f),
                            V(2.41f,.112f,1.356f),pitch:s*37);
                        float px=x+s*.545f;
                        b.Box(0x594434,V(px,y+.23f,3.585f),V(.638f,.936f,.157f));
                        for(int k=-1;k<=1;k+=2) for(int j=0;j<3;j++)
                            b.Box(Outfits.Ice,V(px+k*.139f,y-.046f+j*.269f,3.497f),V(.239f,.237f,.016f));
                        b.Box(0xe4cfae,V(px,y-.254f,3.526f),V(.766f,.085f,.281f));
                    }
                    b.Box(0x884d3d,V(x-.819f,2*y+.669f,4.24f),V(.29f,.881f,.31f));
                    b.Box(0x4c3b39,V(x-.819f,2*y+1.153f,4.24f),V(.36f,.11f,.368f));
                }
            });
            void Prop(Item id,float x,float z,float scale=1,float angle=180) {
                var pos = Part(garden,"Briar "+id,V(x,0,z),b=>Furnishings.Draw(b,id));
                pos.localScale=Vector3.one*scale;
                pos.localRotation=Quaternion.Euler(0,angle,0);
            }
            for (int j=-1;j<=1;j++) Prop(Item.Fence,j,1.73f,.84f);
            Prop(Item.Spruce,-1.88f,1.22f,.87f);
            Prop(Item.BerryTree,1.82f,1.04f,.837f);
            Prop(Item.AppleCrate,1.94f,-.49f,.78f,149);
            Prop(Item.Lantern,-2.09f,-.48f,.85f);
            for (int i=-1;i<=1;i+=2) {
                Prop(Item.Border,i*1.58f,-1.97f,.92f);
                Prop(Item.Border,i*.974f,-1.96f,.75f);
                Prop(Item.Border,i*2.07f,.13f,.87f);
            }
            return garden;
        }
    }
}

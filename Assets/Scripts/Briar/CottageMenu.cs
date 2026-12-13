using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;
using static Briar.Carve;
using Item = Briar.CottageKit.Item;

namespace Briar {
    // The title scene shares the same meshes as the lot, without creating any simulation objects.
    public sealed class CottageMenu : MonoBehaviour {
        private Camera view;
        private static readonly Color32 Ink = new Color32(23,58,65,255);
        private static readonly Color32 Mint = new Color32(148,227,204,255);
        private static readonly Color32 Honey = new Color32(255,201,101,255);
        private static readonly Color32 Cream = new Color32(255,248,225,255);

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
            Box(banner.rectTransform,0,.81f,1,1);
            Label(panel,"The Ponies",.662f,.792f,60,Cream);
            Label(panel,"B U I L D   O N   A   L O T",.39f,.456f,14,Mint);
            Label(panel,"Press M to toggle sound",.045f,.097f,15,Mint);
            for (int i=0;i<buttons.Length;i++) {
                var button = buttons[i];
                button.transform.SetParent(panel,false);
                var caption = button.GetComponentInChildren<Text>();
                if (i==0) Box((RectTransform)button.transform,.115f,.505f,.885f,.646f);
                else {
                    float x=.115f+(i-1)%2*.4f, y=.285f-(i-1)/2*.124f;
                    Box((RectTransform)button.transform,x,y,x+.37f,y+.099f);
                }
                UI.PlaceholderHud.Style(button);
                var colors = button.colors;
                colors.normalColor = i==0 ? Honey : new Color32(42,94,99,255);
                colors.selectedColor = colors.highlightedColor = i==0 ? Cream : new Color32(33,130,124,255);
                colors.pressedColor = Mint;
                button.colors = colors;
                Box(caption.rectTransform,.05f,.06f,.95f,.94f);
                Format(caption,i==0?25:18,i==0?Ink:Cream);
            }

            var camera = Camera.main;
            var stage = camera.gameObject.AddComponent<CottageMenu>();
            stage.view=camera;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color32(168,222,221,255);
            camera.orthographic=true;
            camera.transform.rotation=Quaternion.Euler(22,0,0);
            stage.LateUpdate();
            CreateGarden();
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
            transform.position=V(-.36f*view.orthographicSize*view.aspect,1.055f,0)-transform.forward*14;
        }

        private static void CreateGarden() {
            var garden = new GameObject("Orchard garden").transform;
            Part(garden,"Sunlit meadow",Vector3.zero,b => {
                b.Post(0xad7243,V(0,-.384f,0),V(0,-.083f,0),2.347f,2.597f,56);
                b.Post(0x9aca63,V(0,-.14f,0),Vector3.zero,2.661f,2.634f,56);
                for (int i=-1;i<=1;i+=2) {
                    b.Oval(0x72a74d,V(i*.817f,.002f,-.5f),V(.568f,.009f,.553f),sides:20);
                    b.Oval(0x76ae53,V(i*1.68f,.003f,.85f),V(.578f,.008f,.605f),sides:20);
                }
                for(int i=0;i<5;i++)
                    b.Oval(0xf1c583,V(-.12f+.165f*(i%2),.001f,-2.36f+.349f*i),
                        V(.32f,.029f,.152f),0,i*3,0,12);
            });
            Part(garden,"Summer skies",Vector3.zero,b=>{
                b.Oval(0x1fff0ac,V(-.47f,1.294f,3.8f),V(.431f,.431f,.431f),sides:28);
                for(int i=-1;i<=1;i+=2) {
                    for(int j=0;j<3;j++)
                        b.Oval(0x1fffbed,V(i*2.08f+(j-1)*.321f,1.27f+.327f*i,4),
                            V(.328f,j==1?.239f:.137f,.187f),sides:18);
                }
            });
            void Prop(Item id,float x,float z,float scale=1,float angle=180) {
                var pos = Part(garden,"Briar "+id,V(x,0,z),b=>Furnishings.Draw(b,id));
                pos.localScale=Vector3.one*scale;
                pos.localRotation=Quaternion.Euler(0,angle,0);
            }
            for (int j=-1;j<=1;j++) Prop(Item.Fence,j,1.73f);
            Prop(Item.Spruce,-1.7f,.87f,.88f);
            Prop(Item.BerryTree,1.57f,.94f,.86f);
            Prop(Item.AppleCrate,1.94f,-.49f,.78f,149);
            Prop(Item.Lantern,-2.09f,-.48f,.85f);
            for (int i=-1;i<=1;i+=2) {
                Prop(Item.Border,i*1.49f,-1.46f,.92f);
                Prop(Item.Border,i*.81f,-1.96f,.75f);
                Prop(Item.Border,i*2.07f,.13f,.87f);
            }
            MeadowPony.Display(garden,PonyRace.Pegasus,V(-.816f,0,-.533f),137);
            MeadowPony.Display(garden,PonyRace.EarthPony,V(.817f,0,-.445f),219);
        }
    }
}

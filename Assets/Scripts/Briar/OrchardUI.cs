using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    public static class OrchardUI {
        private static Sprite pill;
        private static Sprite Panel {
            get {
                if(pill) return pill;
                const int size=40;
                var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                    name="Porcelain edge", wrapMode=TextureWrapMode.Clamp
                };
                for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                    var q=new Vector2(Mathf.Max(0,Mathf.Abs(x-19.5f)-8),Mathf.Max(0,Mathf.Abs(y-19.5f)-8));
                    float edge=11.5f-q.magnitude;
                    float value=edge<1.6f ? (y>18?1:.64f) : .88f+.12f*y/39f;
                    t.SetPixel(x,y,new Color(value,value,value,Mathf.Clamp01(edge+.38f)));
                }
                t.Apply(false,true);
                pill=Sprite.Create(t,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,
                    new Vector4(14,14,14,14));
                return pill;
            }
        }

        public static void Round(Image surface) {
            surface.sprite=Panel;
            surface.type=Image.Type.Sliced;
        }

        public static void Center(Transform parent,Pony actor,Pony other) {
            var pad=new GameObject("Conversation card",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            pad.transform.SetParent(parent,false);
            pad.rectTransform.sizeDelta=new Vector2(158,105);
            pad.color=new Color32(16,54,60,249);
            Round(pad);
            UI.PlaceholderHud.Label(pad,other.ponyName+"\n"+actor.friends.Status(other)+"\n"+actor.friends.Score(other));
            var text=pad.GetComponentInChildren<Text>();
            text.lineSpacing=1.04f;
            text.color=new Color32(255,235,174,255);
        }

        public static void Format(Button button,Text title,bool conflict) {
            button.targetGraphic=button.GetComponent<Image>();
            UI.PlaceholderHud.Style(button);
            var colors=button.colors;
            colors.normalColor=conflict ? new Color32(133,68,60,255) : new Color32(27,90,94,255);
            colors.highlightedColor=conflict ? new Color32(176,85,62,255) : new Color32(16,126,113,255);
            button.colors=colors;
            var rect=button.image.rectTransform;
            rect.sizeDelta=new Vector2(151,49);
            title.color=new Color32(255,249,230,255);
            title.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontStyle=FontStyle.Bold;
            foreach(var effect in title.GetComponents<Shadow>()) effect.enabled=false;
            title.alignment=TextAnchor.MiddleCenter;
            title.resizeTextForBestFit=true;
            title.resizeTextMinSize=11;
            title.resizeTextMaxSize=20;
            title.raycastTarget=false;
            title.rectTransform.anchorMin=Vector2.zero;
            title.rectTransform.anchorMax=Vector2.one;
            title.rectTransform.offsetMin=new Vector2(6,3);
            title.rectTransform.offsetMax=new Vector2(-6,-3);
        }
    }
}

using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    public static class OrchardUI {
        // The public menu prefab uses cobalt #092E87 and white text. Lighter
        // controls and a deeper recessed surface keep the same hue family.
        internal static readonly Color32 Cobalt = new Color32(9,46,135,255),
            Rail = new Color32(16,39,86,255), Slate = new Color32(30,63,131,255),
            Switch = new Color32(48,85,157,255), Selected = new Color32(54,107,183,255),
            Sky = new Color32(184,216,255,255), White = new Color32(248,251,255,255),
            Amber = new Color32(255,222,107,255), Green = new Color32(129,233,99,255);
        private static Sprite panel, disk;
        private static Sprite Panel {
            get {
                if(panel) return panel;
                const int size=24;
                var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                    name="Inset edge", wrapMode=TextureWrapMode.Clamp
                };
                for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                    int left=Mathf.Min(x,size-1-y), right=Mathf.Min(size-1-x,y);
                    int edge=Mathf.Min(left,right);
                    float value=edge==0 ? .50f : edge==1 ? (left<right?1:.63f) : .835f+.112f*y/(size-1);
                    float alpha=Mathf.Min(x,size-1-x)+Mathf.Min(y,size-1-y)<2 ? 0 : 1;
                    t.SetPixel(x,y,new Color(value,value,value,alpha));
                }
                t.Apply(false,true);
                panel=Sprite.Create(t,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,
                    new Vector4(4,4,4,4));
                return panel;
            }
        }

        public static void Frame(Image surface) {
            surface.sprite=Panel;
            surface.type=Image.Type.Sliced;
        }

        private static Sprite Medallion() {
            if(disk) return disk;
            const int size=240;
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name="Portrait rim", wrapMode=TextureWrapMode.Clamp
            };
            for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                float dx=x-119.5f, dy=y-119.5f;
                float r=Mathf.Sqrt(dx*dx+dy*dy);
                Color c=Color.Lerp(Cobalt,Selected,Mathf.Clamp01(.49f+.004f*dy));
                if(r>106) c=Rail;
                if(r>110) c=Color.Lerp(Switch,Sky,Mathf.Clamp01(.5f+(dy-dx)*.0034f));
                if(r>115) c=Rail;
                c.a=Mathf.Clamp01(118-r);
                t.SetPixel(x,y,c);
            }
            t.Apply(false,true);
            disk=Sprite.Create(t,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            return disk;
        }

        internal static Button Center(Image image,Pony actor,Pony other) {
            image.name="Dismiss choices";
            image.rectTransform.sizeDelta=new Vector2(112,112);
            image.sprite=Medallion();
            image.type=Image.Type.Simple;
            image.color=Color.white;
            image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            var colors=button.colors;
            colors.highlightedColor=new Color(.94f,.98f,1);
            colors.pressedColor=new Color(.68f,.79f,.97f);
            button.colors=colors;
            if (SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null &&
                actor.TryGetComponent<MeadowPony>(out var rig)) {
                var face=new GameObject("Active pony",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                face.transform.SetParent(image.transform,false);
                face.rectTransform.sizeDelta=new Vector2(103,103);
                face.texture=rig.Portrait();
                face.raycastTarget=false;
            } else {
                UI.PlaceholderHud.Label(image,actor.ponyName);
            }
            if(other) {
                var pad=new GameObject("Conversation card",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                pad.transform.SetParent(image.transform,false);
                pad.rectTransform.sizeDelta=new Vector2(179,38);
                pad.rectTransform.anchoredPosition=new Vector2(0,-74);
                pad.color=Rail;
                Frame(pad);
                UI.PlaceholderHud.Label(pad,other.ponyName+"   "+actor.friends.Status(other)+"   "+actor.friends.Score(other));
                var text=pad.GetComponentInChildren<Text>();
                text.color=White;
                text.raycastTarget=false;
            }
            return button;
        }

        public static void Format(Button button,Text title,bool conflict) {
            button.targetGraphic=button.GetComponent<Image>();
            UI.PlaceholderHud.Style(button);
            var colors=button.colors;
            colors.normalColor=conflict ? new Color32(133,68,60,255) : Cobalt;
            colors.highlightedColor=conflict ? new Color32(176,85,62,255) : Selected;
            colors.selectedColor=colors.highlightedColor;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            button.colors=colors;
            var rect=button.image.rectTransform;
            rect.sizeDelta=new Vector2(162,49);
            title.color=White;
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

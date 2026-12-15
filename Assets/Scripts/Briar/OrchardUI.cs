using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    public static class OrchardUI {
        internal static readonly Color32 Cobalt = new Color32(22,57,139,255),
            Rail = new Color32(10,25,76,255), Slate = Outfits.RGB(Outfits.Indigo),
            Switch = new Color32(53,92,179,255), Selected = new Color32(72,113,193,255),
            Sky = Outfits.RGB(Outfits.Ice), White = Outfits.RGB(Outfits.Pearl),
            Amber = Outfits.RGB(Outfits.Straw), Green = Outfits.RGB(Outfits.Leaf);
        private static Sprite panel, disk;
        private static Sprite Panel {
            get {
                if(panel) return panel;
                const int size=24;
                var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                    name="Inset edge", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
                };
                for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
                    int left=Mathf.Min(x,size-1-y), right=Mathf.Min(size-1-x,y);
                    int edge=Mathf.Min(left,right);
                    float value=edge==0 ? .29f : edge==1 ? (left<right?1:.46f) :
                        edge==2 ? (left<right?.98f:.65f) : .88f;
                    const float alpha=1;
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
                Loc.Literal(image.GetComponentInChildren<Text>(),actor.ponyName);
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
                Loc.ApplyFormat(text,"{0}   {1}   {2}",other.ponyName,Loc.Term(actor.friends.Status(other)),actor.friends.Score(other));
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

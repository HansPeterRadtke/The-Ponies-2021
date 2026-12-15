using Controllers.Playmode;
using UnityEngine;
using UnityEngine.UI;

namespace UI {

// Keep the public prefab's callbacks; the compact retail layout is installed by HearthHud.
internal static class PlaceholderHud {
    private static readonly Color32 Idle = Briar.OrchardUI.Switch;
    private static readonly Color32 Highlight = Briar.OrchardUI.Selected;
    private const string Caption = "Control caption";

    internal static void Install(HUDController hud) {
        // Start order is deliberately immaterial: this must not rebuild the old dashboard
        // after HearthHud has already installed the classic control strip.
        foreach (var image in hud.GetComponentsInChildren<Image>(true)) {
            if (image.name == "CalendarSymbol" || image.name == "FriendsSymbol" || image.name == "BitsSymbol")
                image.enabled = false;
        }
        foreach (var text in hud.GetComponentsInChildren<Text>(true))
            if (text.name == "FriendCount") text.enabled = false;
        hud.fundsText.color = new Color32(0, 255, 96, 255);
        hud.fundsText.font = hud.timeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    internal static void InstallClassic(Briar.HearthHud classic, HUDController hud) {
        if (!classic || !hud || !classic.ClassicModeContent) return;
        var view = classic.ClassicModeContent.GetComponent<ClassicCatalogView>();
        if (!view) view = classic.ClassicModeContent.gameObject.AddComponent<ClassicCatalogView>();
        view.Initialize(classic, hud);
    }

    internal static string WallTitle(WallVisibility view) {
        return view == WallVisibility.Full ? "Full" : view == WallVisibility.Low ? "Low" : "Cut";
    }

    // Shared by the existing journal, pie menu and other extended game windows.
    // Their approved appearance is separate from the small original control strip.
    internal static void Style(Button button) {
        button.transition = Selectable.Transition.ColorTint;
        Briar.OrchardUI.Frame(button.image);
        button.image.color = Color.white;
        var colors = button.colors;
        colors.normalColor = Idle;
        colors.highlightedColor = Highlight;
        colors.selectedColor = Highlight;
        colors.pressedColor = new Color32(8, 41, 72, 255);
        colors.disabledColor = button.name.StartsWith("Btn_Speed") ? Highlight : new Color32(64, 77, 97, 255);
        colors.fadeDuration = 0.06f;
        button.colors = colors;
    }

    internal static void SetMode(Button button, bool active) {
        ColorBlock block = button.colors;
        block.normalColor = active ? block.highlightedColor : Idle;
        button.colors = block;
    }

    internal static void Label(Component control, string value) {
        var existing = control.transform.Find(Caption);
        if (existing != null) {
            Briar.Loc.Apply(existing.GetComponent<Text>(), value);
            return;
        }
        if (string.IsNullOrEmpty(value)) return;
        var label = new GameObject(Caption, typeof(RectTransform), typeof(Briar.LocalizedText)).GetComponent<Text>();
        label.transform.SetParent(control.transform, false);
        label.raycastTarget = false;
        label.supportRichText = false;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 9;
        label.resizeTextMaxSize = 21;
        label.text = value;
        var rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(2, 1);
        rect.offsetMax = new Vector2(-2, -1);
    }
}
}

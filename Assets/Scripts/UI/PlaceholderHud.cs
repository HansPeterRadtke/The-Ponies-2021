using Controllers.Playmode;
using UnityEngine;
using UnityEngine.UI;

namespace UI {

// The public HUD keeps the original button bindings but ships flat placeholder sprites.
// Keep mod-provided stairs accessible and put the spare slot to use on one-floor lots.
internal static class PlaceholderHud {
    private static readonly Color32 Idle = new Color32(43, 102, 105, 255);
    private static readonly Color32 Highlight = new Color32(10, 136, 128, 255);
    private const string Caption = "Control caption";

    internal static void Install(HUDController hud) {
        foreach (var panel in hud.GetComponentsInChildren<Image>(true)) {
            if (panel.name.StartsWith("Panel_") || panel.name == "Menu") {
                panel.sprite = null;
                panel.color = new Color32(23, 58, 65, 249);
            }
            if (panel.name == "CalendarSymbol" || panel.name == "FriendsSymbol" || panel.name == "BitsSymbol")
                panel.enabled = false;
            if (panel.name == "Icon" && panel.transform.parent.name == "Mood") {
                panel.sprite = null;
                panel.color = new Color32(23, 58, 65, 228);
                Label(panel, "Mood");
            }
        }
        foreach (var text in hud.GetComponentsInChildren<Text>(true)) {
            if (text.name == "FriendCount") text.enabled = false; // Static mock value in the public prefab.
        }
        var needs = HouseholdController.Instance.needsPanel;
        needs.positiveColor = new Color32(112,222,165,255);
        needs.neutralColor = new Color32(255,196,98,255);
        needs.negativeColor = new Color32(255,109,102,255);
        foreach (var bar in new[] { needs.hungerFill, needs.energyFill, needs.funFill, needs.roomFill,
                                   needs.socialFill, needs.comfortFill, needs.hygieneFill, needs.bladderFill }) {
            Briar.OrchardUI.Round(bar);
            var well = bar.transform.parent.GetComponent<Image>();
            if (well && well.rectTransform.rect.height < 30) {
                Briar.OrchardUI.Round(well);
                well.color = new Color32(12, 39, 51, 255);
            }
        }
        foreach (var title in needs.GetComponentsInChildren<Text>(true)) {
            title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontStyle = FontStyle.Bold;
            title.color = new Color32(242, 242, 219, 255);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 10;
            title.resizeTextMaxSize = 18;
        }
        var stats = HouseholdController.Instance.playableCharactersView.statsPane;
        var tips = new GameObject("Getting started", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        tips.transform.SetParent(stats, false);
        tips.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tips.fontSize = 21;
        tips.lineSpacing = 1.24f;
        tips.color = new Color32(241, 238, 212, 255);
        tips.raycastTarget = false;
        tips.alignment = TextAnchor.MiddleLeft;
        tips.gameObject.AddComponent<Briar.CottageGuide>();
        var area = tips.rectTransform;
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(464, 10);
        area.offsetMax = new Vector2(-30, -10);
        hud.fundsText.color = new Color32(143, 251, 193, 255);
        foreach (var button in hud.GetComponentsInChildren<Button>(true)) {
            var title = Title(button.name);
            if (title == null) continue;
            Style(button);
            if (button.name == "cat_stairs" && CatalogItemProvider.GetCatalogItems(ObjectCategory.Stairs).Count == 0) {
                title = "Move";
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(() => {
                    var catalog = Controllers.Playmode.CatalogController.Instance;
                    catalog.CloseCatalog();
                    catalog.toolController.SetTool(ToolType.None);
                    catalog.toolController.SetTool(ToolType.Buy);
                });
            }
            if (button.name == "opt_audio") button.onClick.AddListener(GameController.ToggleSound);
            if (button.name.StartsWith("cat_") || button.name.StartsWith("opt_")) {
                button.image.rectTransform.sizeDelta -= new Vector2(4, 4);
            }
            if (button.name.StartsWith("opt_")) {
                // Leave room for the overlapping left edge of the mode panel.
                button.image.rectTransform.anchoredPosition += new Vector2(26, 10);
            }
            Label(button, title);
        }
    }

    private static string Title(string control) {
        switch (control) {
            case "Btn_LiveMode": return "Live";
            case "Btn_BuyMode": return "Buy";
            case "Btn_BuildMode": return "Build";
            case "Btn_CamMode": return "Cam";
            case "Btn_OptMode": return "Opt";
            case "Btn_RotClockwise": return "<";
            case "Btn_RotCounterC": return ">";
            case "Btn_ZoomIn": return "+";
            case "Btn_ZoomOut": return "-";
            case "Btn_Speedx0": return "II";
            case "Btn_Speedx1": return "1x";
            case "Btn_Speedx3": return "3x";
            case "Btn_Speedx10": return "10x";
            case "Btn_Walls": return WallTitle(WallVisibilityController.Instance.wallVisibility);
            case "PreviousButton": return "<";
            case "NextButton": return ">";
            case "opt_audio": return "Mute";
            case "cat_flora": return "Garden";
            case "cat_electronics": return "Audio";
            case "cat_appliances": return "Kitchen";
            case "cat_fireplaces": return "Hearth";
            case "opt_nhood": return "Lots";
            case "opt_miscoptions": return "Other";
            case "cat_misc": return "Misc.";
        }
        // Build, buy and settings controls use the category as their prefab name.
        if (control.Length > 4 && (control.StartsWith("cat_") || control.StartsWith("opt_"))) {
            return char.ToUpperInvariant(control[4]) + control.Substring(5);
        }
        return null;
    }

    internal static string WallTitle(WallVisibility view) {
        return view == WallVisibility.Full ? "Full" : view == WallVisibility.Low ? "Low" : "Cut";
    }

    internal static void Style(Button button) {
        button.transition = Selectable.Transition.ColorTint;
        Briar.OrchardUI.Round(button.image);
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

    // Adapted from the pre-sprite HUD controller (e2c06f6). Keep the active mode
    // highlighted when the pointer leaves it, including keyboard mode changes.
    internal static void SetMode(Button button, bool active) {
        ColorBlock block = button.colors;
        block.normalColor = active ? block.highlightedColor : Idle;
        button.colors = block;
    }

    internal static void Label(Component control, string value) {
        var existing = control.transform.Find(Caption);
        if (existing != null) {
            existing.GetComponent<Text>().text = value;
            return;
        }

        if (string.IsNullOrEmpty(value)) return;
        var label = new GameObject(Caption, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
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

using Controllers.Playmode;
using UnityEngine;
using UnityEngine.UI;

namespace UI {

// The public HUD keeps the original button bindings but ships flat placeholder sprites.
// Keep mod-provided stairs accessible and put the spare slot to use on one-floor lots.
internal static class PlaceholderHud {
    private static readonly Color32 Idle = Briar.OrchardUI.Switch;
    private static readonly Color32 Highlight = Briar.OrchardUI.Selected;
    private const string Caption = "Control caption";

    internal static void Install(HUDController hud) {
        foreach (var panel in hud.GetComponentsInChildren<Image>(true)) {
            if (panel.name.StartsWith("Panel_") || panel.name == "Menu") {
                panel.sprite = null;
                panel.color = new Color32(30, 63, 131, 249);
            }
            if (panel.name == "CalendarSymbol" || panel.name == "FriendsSymbol" || panel.name == "BitsSymbol")
                panel.enabled = false;
            if (panel.name == "Icon" && panel.transform.parent.name == "Mood") {
                panel.sprite = null;
                panel.color = new Color32(30, 63, 131, 228);
                Label(panel, "Mood");
            }
        }
        foreach (var text in hud.GetComponentsInChildren<Text>(true)) {
            if (text.name == "FriendCount") text.enabled = false; // Static mock value in the public prefab.
        }
        var needs = HouseholdController.Instance.needsPanel;
        needs.positiveColor = Briar.OrchardUI.Green;
        needs.neutralColor = Briar.OrchardUI.Amber;
        needs.negativeColor = new Color32(255,109,102,255);
        foreach (var bar in new[] { needs.hungerFill, needs.energyFill, needs.funFill, needs.roomFill,
                                   needs.socialFill, needs.comfortFill, needs.hygieneFill, needs.bladderFill }) {
            Briar.OrchardUI.Frame(bar);
            var well = bar.transform.parent.GetComponent<Image>();
            if (well && well.rectTransform.rect.height < 30) {
                Briar.OrchardUI.Frame(well);
                well.color = Briar.OrchardUI.Rail;
            }
        }
        foreach (var title in needs.GetComponentsInChildren<Text>(true)) {
            title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontStyle = FontStyle.Bold;
            title.color = Briar.OrchardUI.White;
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
        tips.color = Briar.OrchardUI.White;
        tips.raycastTarget = false;
        tips.alignment = TextAnchor.MiddleLeft;
        tips.gameObject.AddComponent<Briar.CottageGuide>();
        var area = tips.rectTransform;
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(464, 10);
        area.offsetMax = new Vector2(-30, -10);
        hud.fundsText.color = Briar.OrchardUI.Green;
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
            if (button.name.StartsWith("cat_")) {
                button.image.rectTransform.sizeDelta -= new Vector2(4, 4);
            }
            Label(button, title);
        }
        foreach(var panel in hud.GetComponentsInChildren<RectTransform>(true))
            if(panel.name=="Panel_Options") LayoutOptions(panel);
        hud.fundsText.font=hud.timeText.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private static void LayoutOptions(RectTransform panel) {
        // Keep the prefab events and the two settings panes. The first 90 units
        // belong to the mode buttons on the left of the shared control strip.
        void Place(string id,int column,int row) {
            var r=panel.Find(id) as RectTransform;
            if(!r) return;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;
            r.anchoredPosition=new Vector2(101+198*column,16+64*row);
            r.sizeDelta=new Vector2(190,56);
            if(id=="opt_quit") {
                Briar.SkillsDesk.Tint(r.GetComponent<Button>(),Briar.OrchardUI.Amber);
                r.GetComponentInChildren<Text>(true).color=Briar.OrchardUI.Rail;
            }
        }
        Place("opt_save",0,1);
        Place("opt_nhood",1,1);
        Place("opt_quit",2,1);
        Place("opt_graphics",0,0);
        Place("opt_audio",1,0);
        Place("opt_miscoptions",2,0);
        foreach(var id in new[]{"Optns_Graphics","Optns_Miscs"}) {
            var r=panel.Find(id) as RectTransform;
            if(!r) continue;
            r.anchoredPosition=new Vector2(707,0);
            var paper=r.GetComponent<Image>();
            Briar.OrchardUI.Frame(paper);
            paper.color=Briar.OrchardUI.Rail;
            foreach(var text in r.GetComponentsInChildren<Text>(true))
                text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        var heading=Briar.SkillsDesk.Box(panel,"Game options",103,5,585,43);
        Label(heading,"Options     /     Return to Live to resume");
        var caption=heading.GetComponentInChildren<Text>(true);
        caption.alignment=TextAnchor.MiddleLeft;
        caption.color=Briar.OrchardUI.Sky;
        var help=Briar.SkillsDesk.Box(panel,"View controls",732,17,501,158);
        Label(help,"Ctrl + Left / Right     Rotate view\nRight drag     Pan\nMouse wheel     Zoom\nN     Visit the market\nP     Pause or resume");
        var keys=help.GetComponentInChildren<Text>(true);
        keys.lineSpacing=1.18f;
        keys.alignment=TextAnchor.MiddleLeft;
        keys.color=Briar.OrchardUI.Sky;
        help.SetAsFirstSibling();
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
            case "opt_audio": return "Toggle sound   M";
            case "cat_flora": return "Garden";
            case "cat_electronics": return "Audio";
            case "cat_appliances": return "Kitchen";
            case "cat_fireplaces": return "Hearth";
            case "opt_nhood": return "Edit and leave";
            case "opt_quit": return "Quit lot";
            case "opt_miscoptions": return "Gameplay";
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

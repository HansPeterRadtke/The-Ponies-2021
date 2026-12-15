using System;
using System.Collections.Generic;
using Controllers.Playmode;
using Controllers.Singletons;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI {

// Original retail geometry is in logical 800-pixel screen coordinates. HearthHud
// owns the first 220 pixels and applies one uniform scale to the whole strip.
public sealed class ClassicCatalogView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    internal static readonly Color32 Navy = new Color32(0, 0, 80, 255);
    internal static readonly Color32 Rim = new Color32(96, 96, 144, 255);
    internal static readonly Color32 Cyan = new Color32(0, 255, 255, 255);
    internal static readonly Color32 Ivory = new Color32(222, 222, 238, 255);
    private static readonly Dictionary<string, Sprite> glyphs = new Dictionary<string, Sprite>();
    private static Sprite idleTile, activeTile, buyPaper, buildPaper, optionsPaper;
    private static ClassicCatalogView current;
    private HUDController hud;
    private CatalogController catalog;
    private RectTransform panels, buy, build, options, graphics, gameplay, audio, legacyCamera;
    private readonly Button[] buyButtons = new Button[8];
    private readonly Button[] buildButtons = new Button[12];
    private readonly Button[] settingsButtons = new Button[3];
    private readonly Button[] languageButtons = new Button[2];
    private Text tooltip;
    private RectTransform tooltipBox;
    private Toggle antiAlias, shadows;
    private readonly Slider[] volumes = new Slider[3];
    private bool initialized;
    private HudPanel lastMode = (HudPanel)(-10);
    private int optionsPage = 2;
    private static readonly string[] BuyNames = { "seating", "surfaces", "decor", "electronics", "appliances", "plumbing", "lighting", "misc" };
    private static readonly string[] BuyTitles = { "Seating", "Surfaces", "Decorative", "Electronics", "Appliances", "Plumbing", "Lighting", "Miscellaneous" };
    private static readonly string[] RoomIcons = { "sofa", "surfaces", "bed", "desk", "appliances", "plumbing", "flora", "misc" };
    private static readonly string[] RoomTitles = { "Living room", "Dining room", "Bedroom", "Study", "Kitchen", "Bathroom", "Outdoors", "Other rooms" };
    private static readonly string[] BuildNames = { "terrain", "water", "walls", "paint", "stairs", "fireplaces", "flora", "floors", "doors", "windows", "roof", "hand" };
    private static readonly string[] BuildTitles = { "Terrain", "Water", "Walls and fences", "Wall coverings", "Stairs", "Fireplaces", "Plants", "Floors", "Doors", "Windows", "Roof", "Hand tool" };
    private static readonly ObjectCategory[] BuildCategories = { ObjectCategory.Terrain, ObjectCategory.Water, ObjectCategory.Wall, ObjectCategory.WallCover,
        ObjectCategory.Stairs, ObjectCategory.Fireplaces, ObjectCategory.Gardening, ObjectCategory.Floors, ObjectCategory.Doors, ObjectCategory.Windows, ObjectCategory.Roofs, ObjectCategory.None };

    internal static Font Face => Briar.HearthHud.ClassicFont ? Briar.HearthHud.ClassicFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    public static bool AntiAliasingEnabled => QualitySettings.antiAliasing > 0 && (!Camera.main || Camera.main.allowMSAA);
    public static bool ShadowsEnabled => QualitySettings.shadows != ShadowQuality.Disable;
    public static void ToggleAntiAliasing() { SetAntiAliasing(!AntiAliasingEnabled); }
    public static void ToggleShadows() { SetShadows(!ShadowsEnabled); }
    private static void SetAntiAliasing(bool on) {
        QualitySettings.antiAliasing = on ? 4 : 0;
        if (Camera.main) Camera.main.allowMSAA = on;
        PlayerPrefs.SetInt("ClassicAntiAliasing", on ? 1 : 0);
        PlayerPrefs.Save();
    }
    private static void SetShadows(bool on) {
        QualitySettings.shadows = on ? ShadowQuality.All : ShadowQuality.Disable;
        PlayerPrefs.SetInt("ClassicShadows", on ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal void Initialize(Briar.HearthHud classic, HUDController original) {
        if (initialized) return;
        hud = original;
        catalog = CatalogController.Instance;
        foreach (var r in hud.GetComponentsInChildren<RectTransform>(true)) {
            if (r.name == "Panels") panels = r;
        }
        if (!panels || !catalog) return;
        initialized = true;
        current = this;
        if (PlayerPrefs.HasKey("ClassicAntiAliasing")) SetAntiAliasing(PlayerPrefs.GetInt("ClassicAntiAliasing") != 0);
        if (PlayerPrefs.HasKey("ClassicShadows")) SetShadows(PlayerPrefs.GetInt("ClassicShadows") != 0);
        panels.SetParent(classic.ClassicModeContent, false);
        Place(panels, 0, 0, 580, 98);
        buy = panels.Find("Panel_Buy") as RectTransform;
        build = panels.Find("Panel_Build") as RectTransform;
        options = panels.Find("Panel_Options") as RectTransform;
        legacyCamera = panels.Find("Panel_Camera") as RectTransform;
        if (legacyCamera) legacyCamera.gameObject.SetActive(false);
        SetPaper(buy, ref buyPaper, .36f);
        SetPaper(build, ref buildPaper, .61f);
        SetPaper(options, ref optionsPaper, .38f);
        for (int i = 0; i < BuyNames.Length; i++) {
            int index = i;
            var b = FindButton(buy, "cat_" + BuyNames[i]);
            if (!b) continue;
            buyButtons[i] = b;
            Place(b.GetComponent<RectTransform>(), 14 + i % 4 * 41, i < 4 ? 51 : 6, 42, 42);
            Icon(b, BuyNames[i], BuyTitles[i]);
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(() => catalog.OpenBuyCategory(index));
        }
        for (int i = 0; i < BuildNames.Length; i++) {
            int index = i;
            var b = FindButton(build, "cat_" + BuildNames[i]);
            if (!b) {
                b = NewButton(build, "cat_" + BuildNames[i]);
                if (i < 11) b.onClick.AddListener(() => catalog.OpenCatalog(BuildCategories[index]));
            }
            buildButtons[i] = b;
            Place(b.GetComponent<RectTransform>(), 55 + i % 6 * 44, i < 6 ? 51 : 6, 40, 42);
            Icon(b, BuildNames[i], BuildTitles[i]);
            if (i == 11) {
                b.onClick = new Button.ButtonClickedEvent();
                b.onClick.AddListener(() => {
                    catalog.CloseCatalog();
                    catalog.toolController.SetTool(ToolType.None);
                    catalog.toolController.SetTool(ToolType.Buy);
                });
            } else if (i == 4) {
                // There is a dedicated hand tool; never rename the stair slot to Move.
                b.interactable = CatalogItemProvider.GetCatalogItems(ObjectCategory.Stairs).Count > 0;
                if (!b.interactable) Tip(b, "Stairs — no stair objects installed");
            }
        }
        // The game has no build history yet. Keep the original quiet, disabled slots
        // rather than presenting controls that pretend to undo or redo edits.
        for (int i = 0; i < 2; i++) {
            var b = NewButton(build, i == 0 ? "Build undo" : "Build redo");
            Place(b.GetComponent<RectTransform>(), 5, i == 0 ? 53 : 12, 35, 29);
            Icon(b, i == 0 ? "undo" : "redo", i == 0 ? "Undo unavailable" : "Redo unavailable");
            b.interactable = false;
        }
        var divider = Box(build, "Tool divider", 49, 8, 1, 84).gameObject.AddComponent<Image>();
        divider.color = Rim;
        divider.raycastTarget = false;
        BuildOptions();
        catalog.ConfigureClassic(panels);
        tooltipBox = Box(transform, "Classic tooltip", 5, 102, 160, 23);
        var tipBackground = tooltipBox.gameObject.AddComponent<Image>();
        tipBackground.color = new Color32(255, 255, 212, 255);
        tipBackground.raycastTarget = false;
        tooltip = TextAt(tooltipBox, "", 5, 1, 150, 21, 12, TextAnchor.MiddleLeft);
        tooltip.color = new Color32(0, 0, 0, 255);
        tooltipBox.gameObject.SetActive(false);
        RefreshMode();
    }

    private static Button FindButton(Transform parent, string name) {
        var t = parent ? parent.Find(name) : null;
        return t ? t.GetComponent<Button>() : null;
    }

    private void BuildOptions() {
        if (!options) return;
        graphics = options.Find("Optns_Graphics") as RectTransform;
        gameplay = options.Find("Optns_Miscs") as RectTransform;
        if (graphics) Place(graphics, 220, 0, 355, 98);
        if (gameplay) Place(gameplay, 220, 0, 355, 98);
        string[] names = { "save", "nhood", "quit", "graphics", "audio", "miscoptions" };
        string[] titles = { "Save", "Neighborhood", "Quit", "Graphics options", "Sound options", "Play options" };
        for (int i = 0; i < names.Length; i++) {
            var b = FindButton(options, "opt_" + names[i]);
            if (!b) continue;
            Place(b.GetComponent<RectTransform>(), 11 + i % 3 * 65, i < 3 ? 51 : 6, 50, 42);
            Icon(b, names[i], titles[i]);
            if (i >= 3) {
                int page = i - 3;
                settingsButtons[page] = b;
                b.onClick.AddListener(() => SelectOptions(page));
            }
        }
        if (graphics) {
            foreach (Transform child in graphics) child.gameObject.SetActive(false);
            var bg = graphics.GetComponent<Image>();
            if (bg) bg.enabled = false;
            antiAlias = Check(graphics, "Anti-aliasing", 4, 62, AntiAliasingEnabled, SetAntiAliasing);
            shadows = Check(graphics, "Shadows", 4, 37, ShadowsEnabled, SetShadows);
            Tip(antiAlias, "Anti-aliasing (A)");
            Tip(shadows, "Shadows (S)");
        }
        if (gameplay) {
            var bg = gameplay.GetComponent<Image>();
            if (bg) bg.enabled = false;
            foreach (var text in gameplay.GetComponentsInChildren<Text>(true)) {
                FormatText(text, 11);
                if (text.name == "Title_Miscs" || text.name == "FreeWillTitle") text.gameObject.SetActive(false);
            }
            LayoutToggle(gameplay.Find("Toggle_Clocks"), 4, 66, 153, "12-hour clock");
            LayoutToggle(gameplay.Find("DiscordIntegrationToggle"), 4, 41, 153, "Discord activity");
            LayoutFreeWill(gameplay.Find("FreeWillSelectedPony"), 160, 51, "Selected pony free will");
            LayoutFreeWill(gameplay.Find("FreeWillHousehold"), 160, 6, "Household free will");
            TextAt(gameplay, "Language", 4, 20, 153, 19, 11, TextAnchor.MiddleLeft);
            string[] codes = { "en", "de" };
            string[] languages = { "English", "Deutsch" };
            for (int i = 0; i < codes.Length; i++) {
                string code = codes[i];
                var button = NewButton(gameplay, "Language " + code);
                Place(button.GetComponent<RectTransform>(), 4 + i * 78, 0, 75, 20);
                CatalogButton(button, Briar.Loc.Language == code);
                TextAt(button.transform, languages[i], 2, 0, 71, 20, 11, TextAnchor.MiddleCenter);
                button.onClick.AddListener(() => Briar.Loc.SetLanguage(code));
                languageButtons[i] = button;
            }
        }
        audio = Box(options, "Optns_Audio", 220, 0, 355, 98);
        string[] channels = { "F/X", "Music", "Vox" };
        for (int i = 0; i < channels.Length; i++) {
            int channel = i;
            float y = 69 - i * 27;
            TextAt(audio, channels[i], 4, y - 3, 65, 23, 12, TextAnchor.MiddleRight);
            var sliderRect = Box(audio, channels[i] + " volume", 82, y, 184, 17);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            var track = Box(sliderRect, "Track", 0, 5, 184, 6).gameObject.AddComponent<Image>();
            track.color = Rim;
            var fillArea = Box(sliderRect, "Fill area", 0, 5, 184, 6);
            var fill = Box(fillArea, "Fill", 0, 0, 184, 6).gameObject.AddComponent<Image>();
            fill.color = Ivory;
            // Slider drives the fill anchors; zero offsets keep its width within the track.
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handleArea = Box(sliderRect, "Handle area", 4, 0, 176, 17);
            var handle = Box(handleArea, "Handle", 0, 0, 8, 17).gameObject.AddComponent<Image>();
            handle.color = Ivory;
            handle.rectTransform.anchorMin = Vector2.zero;
            handle.rectTransform.anchorMax = Vector2.one;
            handle.rectTransform.pivot = Vector2.one * .5f;
            handle.rectTransform.sizeDelta = new Vector2(8, 0);
            handle.rectTransform.anchoredPosition = Vector2.zero;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(Briar.ClassicSoundMix.GetVolume(channel));
            slider.onValueChanged.AddListener(value => Briar.ClassicSoundMix.SetVolume(channel, value));
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            volumes[i] = slider;
        }
        SelectOptions(2);
    }

    private static void LayoutFreeWill(Transform root, float x, float y, string caption) {
        if (!root) return;
        Place((RectTransform)root, x, y, 191, 39);
        var label = root.Find("Label");
        if (label) { Place((RectTransform)label, 0, 20, 191, 19); Briar.Loc.Apply(label.GetComponent<Text>(), caption); }
        var row = root.Find("FreeWillOptions");
        if (!row) return;
        Place((RectTransform)row, 0, 0, 191, 19);
        string[] ids = { "FullOption", "MinimalOption", "OffOption" };
        string[] words = { "Full", "Low", "Off" };
        for (int i = 0; i < 3; i++) LayoutToggle(row.Find(ids[i]), i * 63, 0, 61, words[i]);
    }

    private static void LayoutToggle(Transform root, float x, float y, float width, string caption) {
        if (!root) return;
        Place((RectTransform)root, x, y, width, 18);
        var bg = root.Find("Background") as RectTransform;
        if (bg) {
            Place(bg, 0, 3, 12, 12);
            var image = bg.GetComponent<Image>();
            image.sprite = Tile(false);
            image.color = Color.white;
            var check = bg.Find("Checkmark") as RectTransform;
            if (check) {
                Place(check, 2, 2, 8, 8);
                var mark = check.GetComponent<Image>();
                mark.sprite = Glyph("check");
                mark.color = Ivory;
            }
        }
        var label = root.Find("Label") as RectTransform;
        if (label) {
            Place(label, 17, 0, width - 18, 18);
            var text = label.GetComponent<Text>();
            FormatText(text, 11);
            Briar.Loc.Apply(text, caption);
        }
        var toggle = root.GetComponent<Toggle>();
        if (toggle) toggle.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static Toggle Check(Transform parent, string caption, float x, float y, bool state, Action<bool> action) {
        var root = Box(parent, caption, x, y, 170, 19);
        var toggle = root.gameObject.AddComponent<Toggle>();
        var bg = Box(root, "Background", 0, 3, 12, 12).gameObject.AddComponent<Image>();
        bg.sprite = Tile(false);
        var check = Box(bg.transform, "Checkmark", 2, 2, 8, 8).gameObject.AddComponent<Image>();
        check.sprite = Glyph("check");
        check.color = Ivory;
        toggle.targetGraphic = bg;
        toggle.graphic = check;
        toggle.navigation = new Navigation { mode = Navigation.Mode.None };
        toggle.SetIsOnWithoutNotify(state);
        toggle.onValueChanged.AddListener(value => action(value));
        TextAt(root, caption, 18, 0, 151, 19, 12, TextAnchor.MiddleLeft);
        return toggle;
    }

    private void SelectOptions(int page) {
        optionsPage = page;
        if (graphics) graphics.gameObject.SetActive(page == 0);
        if (audio) audio.gameObject.SetActive(page == 1);
        if (gameplay) gameplay.gameObject.SetActive(page == 2);
        for (int i = 0; i < settingsButtons.Length; i++) TintIcon(settingsButtons[i], i == page);
    }

    private void RefreshMode() {
        if (!initialized) return;
        var mode = ModeController.Instance.CurrentMode;
        if (mode != lastMode) {
            lastMode = mode;
            HideTip();
            if (mode == HudPanel.Buy) catalog.OpenBuyCategory(0);
            if (mode == HudPanel.Build) catalog.OpenCatalog(ObjectCategory.Terrain);
            if (mode == HudPanel.Options) SelectOptions(optionsPage);
        }
        if (legacyCamera && legacyCamera.gameObject.activeSelf) legacyCamera.gameObject.SetActive(false);
        for (int i = 0; i < buyButtons.Length; i++) {
            var b = buyButtons[i];
            if (!b) continue;
            var icon = b.transform.Find("Classic glyph").GetComponent<Image>();
            icon.sprite = Glyph(catalog.SortBuyByRoom ? RoomIcons[i] : BuyNames[i]);
            var hint = b.GetComponent<ClassicCatalogTip>();
            hint.Caption = catalog.SortBuyByRoom ? RoomTitles[i] : BuyTitles[i];
            hint.Context = catalog.SortBuyByRoom ? "room" : null;
            TintIcon(b, mode == HudPanel.Buy && catalog.catalogBar.gameObject.activeSelf &&
                (catalog.SortBuyByRoom ? catalog.BuyRoomIndex == i : catalog.CurrentCategory == (ObjectCategory)(i + 1)));
        }
        for (int i = 0; i < buildButtons.Length; i++)
            TintIcon(buildButtons[i], mode == HudPanel.Build && catalog.CurrentCategory == BuildCategories[i]);
        for (int i = 0; i < languageButtons.Length; i++)
            if (languageButtons[i]) CatalogButton(languageButtons[i], Briar.Loc.Language == (i == 0 ? "en" : "de"));
        if (antiAlias) antiAlias.SetIsOnWithoutNotify(AntiAliasingEnabled);
        if (shadows) shadows.SetIsOnWithoutNotify(ShadowsEnabled);
        for (int i = 0; i < volumes.Length; i++)
            if (volumes[i]) volumes[i].SetValueWithoutNotify(Briar.ClassicSoundMix.GetVolume(i));
    }

    private void LateUpdate() { RefreshMode(); }
    private void OnDestroy() { if (current == this) current = null; }
    public void OnPointerEnter(PointerEventData data) { if (hud) hud.OnPointerEnter(data); }
    public void OnPointerExit(PointerEventData data) { if (hud) hud.OnPointerExit(data); HideTip(); }

    internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height) {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        Place(r, x, y, width, height);
        return r;
    }
    internal static void Place(RectTransform r, float x, float y, float width, float height) {
        r.anchorMin = r.anchorMax = r.pivot = Vector2.zero;
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(width, height);
        r.localScale = Vector3.one;
    }
    private static Text TextAt(Transform parent, string caption, float x, float y, float width, float height, int size, TextAnchor alignment) {
        var text = Box(parent, "Label", x, y, width, height).gameObject.AddComponent<Briar.LocalizedText>();
        FormatText(text, size);
        text.alignment = alignment;
        Briar.Loc.Apply(text, caption);
        return text;
    }
    internal static void FormatText(Text text, int size) {
        text.font = Face;
        text.fontStyle = FontStyle.Normal;
        text.fontSize = size;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Math.Min(8, size);
        text.resizeTextMaxSize = size;
        Briar.Loc.Watch(text);
        text.color = Ivory;
        text.raycastTarget = false;
        text.supportRichText = false;
        foreach (var shadow in text.GetComponents<Shadow>()) shadow.enabled = false;
    }
    private static Button NewButton(Transform parent, string name) {
        var r = Box(parent, name, 0, 0, 40, 40);
        r.gameObject.AddComponent<Image>();
        return r.gameObject.AddComponent<Button>();
    }
    private static void SetPaper(RectTransform panel, ref Sprite paper, float fade) {
        if (!panel) return;
        Place(panel, 0, 0, 580, 98);
        var image = panel.GetComponent<Image>();
        if (!image) image = panel.gameObject.AddComponent<Image>();
        if (!paper) {
            var texture = new Texture2D(128, 98, TextureFormat.RGBA32, false);
            texture.name = "Classic selector gradient";
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < 128; x++) for (int y = 0; y < 98; y++) {
                var c = Color.Lerp(Rim, Navy, Mathf.Clamp01(x / (128f * fade)));
                if (y == 97) c = Color.Lerp(c, Ivory, .14f);
                texture.SetPixel(x, y, c);
            }
            texture.Apply(false, true);
            paper = Sprite.Create(texture, new Rect(0, 0, 128, 98), Vector2.one * .5f);
        }
        image.sprite = paper;
        image.type = Image.Type.Simple;
        image.color = Color.white;
        image.raycastTarget = true;
    }
    private static void Icon(Button button, string kind, string caption) {
        foreach (var text in button.GetComponentsInChildren<Text>(true)) text.gameObject.SetActive(false);
        var hit = button.GetComponent<Image>();
        if (!hit) hit = button.gameObject.AddComponent<Image>();
        hit.sprite = null;
        hit.color = Color.clear;
        hit.raycastTarget = true;
        var glyph = Box(button.transform, "Classic glyph", 5, 4, 32, 34).gameObject.AddComponent<Image>();
        glyph.sprite = Glyph(kind);
        glyph.preserveAspect = true;
        glyph.raycastTarget = false;
        button.targetGraphic = glyph;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = Ivory;
        colors.highlightedColor = Cyan;
        colors.selectedColor = Ivory;
        colors.pressedColor = Cyan;
        colors.disabledColor = new Color32(130, 130, 166, 115);
        colors.fadeDuration = .06f;
        button.colors = colors;
        Tip(button, caption);
    }
    private static void TintIcon(Button button, bool selected) {
        if (!button) return;
        var colors = button.colors;
        Color tint = selected ? (Color)Cyan : Ivory;
        if (colors.normalColor == tint && colors.selectedColor == tint) return;
        colors.normalColor = colors.selectedColor = tint;
        button.colors = colors;
    }
    internal static void Tip(Component control, string caption) {
        var tip = control.GetComponent<ClassicCatalogTip>();
        if (!tip) tip = control.gameObject.AddComponent<ClassicCatalogTip>();
        tip.Caption = caption;
    }
    internal static void ShowTip(string caption, Vector2 screen, string context = null) {
        if (!current || !current.tooltipBox || string.IsNullOrEmpty(caption)) return;
        var box = current.tooltipBox;
        Briar.Loc.ApplyFormat(current.tooltip, "{0}", Briar.Loc.Term(caption, context));
        float width = Mathf.Clamp(current.tooltip.text.Length * 6.4f + 12, 75, 355);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)current.transform, screen, null, out var point);
        Place(box, Mathf.Clamp(point.x + 7, 0, 580 - width), Mathf.Max(102, point.y + 20), width, 23);
        Place(current.tooltip.rectTransform, 5, 1, width - 10, 21);

        box.SetAsLastSibling();
        box.gameObject.SetActive(true);
    }
    internal static void HideTip() { if (current && current.tooltipBox) current.tooltipBox.gameObject.SetActive(false); }

    internal static Sprite Tile(bool selected) {
        if (selected ? activeTile : idleTile) return selected ? activeTile : idleTile;
        const int size = 42;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
            int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
            Color c = Color.Lerp(new Color32(111, 157, 189, 255), new Color32(52, 82, 127, 255), y / 42f);
            if (edge == 0) c = selected ? (Color)Cyan : new Color32(30, 50, 98, 255);
            else if (edge == 1) c = selected ? (Color)Cyan : new Color32(112, 132, 186, 255);
            texture.SetPixel(x, y, c);
        }
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, new Vector4(2, 2, 2, 2));
        if (selected) activeTile = sprite; else idleTile = sprite;
        return sprite;
    }
    internal static void CatalogButton(Button button, bool selected) {
        button.transition = Selectable.Transition.SpriteSwap;
        button.targetGraphic = button.GetComponent<Image>();
        button.image.sprite = Tile(selected);
        button.image.color = Color.white;
        button.image.type = Image.Type.Sliced;
        button.spriteState = new SpriteState { highlightedSprite = Tile(true), pressedSprite = Tile(true), selectedSprite = Tile(selected) };
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    // Small monochrome pictograms drawn specifically for these controls; no emoji,
    // commercial game art or platform-dependent icon font is required.
    internal static Sprite Glyph(string kind) {
        if (glyphs.TryGetValue(kind, out var cached) && cached) return cached;
        const int n = 64;
        var pixels = new Color32[n * n];
        void Dot(int x, int y) { if (x >= 0 && x < n && y >= 0 && y < n) pixels[y * n + x] = Color.white; }
        void Line(float x1, float y1, float x2, float y2, int thickness = 3) {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x2 - x1), Mathf.Abs(y2 - y1)));
            for (int s = 0; s <= steps; s++) {
                float t = steps == 0 ? 0 : (float)s / steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x1, x2, t)), y = Mathf.RoundToInt(Mathf.Lerp(y1, y2, t));
                for (int dx = -thickness / 2; dx <= thickness / 2; dx++) for (int dy = -thickness / 2; dy <= thickness / 2; dy++) Dot(x + dx, y + dy);
            }
        }
        void Rect(int x, int y, int w, int h, bool fill = false) {
            if (fill) { for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) Dot(xx, yy); return; }
            Line(x, y, x + w, y); Line(x + w, y, x + w, y + h); Line(x + w, y + h, x, y + h); Line(x, y + h, x, y);
        }
        void Circle(float x, float y, float radius, bool fill = false) {
            for (int yy = (int)(y - radius - 2); yy <= y + radius + 2; yy++) for (int xx = (int)(x - radius - 2); xx <= x + radius + 2; xx++) {
                float distance = Vector2.Distance(new Vector2(xx, yy), new Vector2(x, y));
                if (fill ? distance <= radius : Mathf.Abs(distance - radius) < 1.6f) Dot(xx, yy);
            }
        }
        void Triangle(Vector2 a, Vector2 b, Vector2 c, bool fill = true) {
            if (!fill) { Line(a.x, a.y, b.x, b.y); Line(b.x, b.y, c.x, c.y); Line(c.x, c.y, a.x, a.y); return; }
            float Cross(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) {
                var p = new Vector2(x, y); float aa = Cross(a, b, p), bb = Cross(b, c, p), cc = Cross(c, a, p);
                if ((aa >= 0 && bb >= 0 && cc >= 0) || (aa <= 0 && bb <= 0 && cc <= 0)) Dot(x, y);
            }
        }
        void House(int x, int y, int w) { Rect(x, y, w, w); Triangle(new Vector2(x - 3, y + w), new Vector2(x + w / 2f, y + w * 1.6f), new Vector2(x + w + 3, y + w)); }
        switch (kind) {
            case "seating": Rect(17, 32, 10, 26); Line(24, 30, 48, 27, 6); Line(24, 27, 24, 9); Line(44, 27, 44, 8); Line(19, 7, 30, 7); Line(40, 6, 50, 6); break;
            case "surfaces": Rect(6, 39, 52, 5, true); Line(15, 39, 15, 9); Line(49, 39, 49, 9); Line(10, 44, 54, 44); break;
            case "decor": Rect(13, 10, 38, 42); Circle(32, 39, 7, true); Rect(23, 18, 18, 11, true); Line(10, 8, 54, 8); Line(25, 57, 39, 57); break;
            case "electronics": Rect(23, 5, 20, 54); Rect(26, 46, 14, 8); for (int x = 27; x <= 39; x += 6) for (int y = 13; y <= 38; y += 7) Rect(x, y, 3, 3, true); break;
            case "appliances": Rect(10, 8, 44, 44); Rect(16, 15, 32, 23); Line(11, 44, 53, 44); Circle(18, 49, 2, true); Circle(31, 49, 2, true); Circle(45, 49, 2, true); break;
            case "plumbing": Line(19, 8, 19, 38, 7); Line(19, 38, 44, 38, 7); Line(44, 38, 44, 26, 7); Line(32, 39, 32, 51); Line(22, 52, 42, 52); Circle(32, 53, 3, true); break;
            case "lighting": Circle(32, 38, 12); Line(25, 29, 27, 20); Line(39, 29, 37, 20); Line(27, 19, 37, 19); Line(27, 14, 37, 14); for (int a = 0; a < 9; a++) { float angle = a * Mathf.PI / 4; Line(32 + Mathf.Cos(angle) * 17, 38 + Mathf.Sin(angle) * 17, 32 + Mathf.Cos(angle) * 23, 38 + Mathf.Sin(angle) * 23, 2); } break;
            case "misc": Circle(20, 18, 8); Circle(44, 18, 8); Circle(32, 43, 8); break;
            case "terrain": Circle(48, 51, 6); Line(43, 46, 22, 24, 4); Triangle(new Vector2(9, 18), new Vector2(20, 8), new Vector2(31, 28)); break;
            case "water": Triangle(new Vector2(32, 58), new Vector2(20, 25), new Vector2(44, 25)); Circle(32, 24, 12, true); break;
            case "walls": Line(13, 8, 13, 50); Line(13, 50, 32, 58); Line(32, 58, 51, 50); Line(51, 50, 51, 8); Line(32, 58, 32, 17); Line(13, 8, 32, 17); Line(32, 17, 51, 8); break;
            case "paint": Line(16, 8, 34, 30, 6); Line(30, 29, 47, 48, 13); Line(44, 46, 53, 57, 5); break;
            case "stairs": Line(8, 12, 18, 12); Line(18, 12, 18, 24); Line(18, 24, 30, 24); Line(30, 24, 30, 36); Line(30, 36, 42, 36); Line(42, 36, 42, 48); Line(42, 48, 56, 48); Line(8, 32, 55, 60); Line(13, 16, 13, 35); Line(49, 48, 49, 56); break;
            case "fireplaces": Rect(8, 48, 48, 6, true); Rect(13, 12, 38, 32); Rect(22, 12, 20, 24); Line(8, 8, 56, 8); break;
            case "flora": Rect(29, 5, 6, 17, true); for (int y = 19; y <= 40; y += 10) Triangle(new Vector2(12 + (y - 19) / 3, y), new Vector2(32, y + 20), new Vector2(52 - (y - 19) / 3, y)); break;
            case "floors": Line(5, 31, 32, 12); Line(32, 12, 59, 31); Line(59, 31, 32, 49); Line(32, 49, 5, 31); Line(18, 21, 45, 40, 1); Line(18, 40, 45, 21, 1); break;
            case "doors": Rect(16, 6, 33, 50); Rect(21, 9, 23, 42); Circle(39, 30, 2, true); break;
            case "windows": Rect(15, 7, 34, 49); Rect(19, 12, 26, 39); Line(19, 31, 45, 31); Line(32, 12, 32, 51); break;
            case "roof": Triangle(new Vector2(5, 22), new Vector2(26, 51), new Vector2(47, 22)); Line(26, 51, 46, 57); Line(46, 57, 61, 29); Line(61, 29, 47, 22); break;
            case "hand": Line(24, 12, 13, 30, 7); Line(23, 14, 45, 14, 8); Line(46, 14, 53, 42, 7); Line(23, 24, 20, 51, 5); Line(29, 26, 29, 58, 5); Line(37, 26, 39, 58, 5); Line(45, 26, 49, 53, 5); break;
            case "save": Rect(10, 6, 44, 51); Rect(18, 35, 28, 22); Rect(18, 10, 28, 17); Rect(35, 42, 6, 13, true); break;
            case "nhood": House(4, 13, 20); House(37, 13, 20); House(22, 36, 18); break;
            case "quit": Rect(11, 8, 25, 48); Line(28, 32, 59, 32, 5); Line(48, 43, 59, 32, 4); Line(48, 21, 59, 32, 4); break;
            case "graphics": Rect(7, 22, 50, 34); Rect(12, 27, 40, 24); Line(32, 21, 32, 11); Line(20, 9, 44, 9, 5); break;
            case "audio": Rect(7, 23, 13, 18, true); Triangle(new Vector2(18, 23), new Vector2(35, 12), new Vector2(35, 52)); Line(44, 22, 49, 32); Line(49, 32, 44, 43); Line(51, 13, 58, 32); Line(58, 32, 51, 52); break;
            case "miscoptions": for (int a = 0; a < 8; a++) { float t = a * Mathf.PI / 4; Line(25 + Mathf.Cos(t) * 12, 39 + Mathf.Sin(t) * 12, 25 + Mathf.Cos(t) * 20, 39 + Mathf.Sin(t) * 20, 7); } Circle(25, 39, 11); Circle(47, 18, 10); Circle(47, 18, 3); break;
            case "undo": case "redo": { float flip = kind == "undo" ? 1 : -1; for (int a = 0; a < 130; a++) { float t = a * Mathf.Deg2Rad; Dot(Mathf.RoundToInt(32 + flip * Mathf.Cos(t) * 17), Mathf.RoundToInt(27 + Mathf.Sin(t) * 17)); } float x = 32 - flip * 11; Line(x, 40, x - flip * 7, 41); Line(x - flip * 7, 41, x - flip * 6, 50); } break;
            case "check": Line(12, 34, 26, 16, 6); Line(26, 16, 54, 52, 6); break;
            case "sofa": Rect(9, 16, 46, 17); Rect(15, 32, 34, 19); Line(7, 16, 7, 39, 5); Line(57, 16, 57, 39, 5); Line(14, 16, 14, 8); Line(50, 16, 50, 8); break;
            case "bed": Rect(10, 16, 45, 26); Line(9, 13, 9, 54, 5); Line(57, 13, 57, 32, 5); Rect(15, 31, 13, 9); break;
            case "desk": Rect(7, 31, 50, 6, true); Line(11, 31, 11, 7); Line(53, 31, 53, 7); Rect(23, 40, 25, 19); Line(35, 40, 35, 36); break;
            case "left": Triangle(new Vector2(43, 9), new Vector2(19, 32), new Vector2(43, 55)); break;
            case "right": Triangle(new Vector2(21, 9), new Vector2(45, 32), new Vector2(21, 55)); break;
        }
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Classic " + kind, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var result = Sprite.Create(texture, new Rect(0, 0, n, n), Vector2.one * .5f);
        glyphs[kind] = result;
        return result;
    }
}

internal sealed class ClassicCatalogTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    internal string Caption, Context;
    public void OnPointerEnter(PointerEventData data) { ClassicCatalogView.ShowTip(Caption, data.position, Context); }
    public void OnPointerExit(PointerEventData data) { ClassicCatalogView.HideTip(); }
    private void OnDisable() { ClassicCatalogView.HideTip(); }
}
}

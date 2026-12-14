using System;
using System.Collections.Generic;
using Assets.Scripts.Util;
using Controllers.Singletons;
using Model.CatalogItems;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace Controllers.Playmode {

/// <summary>Furniture and building catalogs, with the original two-row retail layout.</summary>
public class CatalogController : SingletonMonoBehaviour<CatalogController> {
    public Button buttonPrefab;
    public RectTransform catalogBar;
    public Button catalogPreviousButton;
    public Button catalogNextButton;
    public ToolController toolController;
    public ObjectInfoPanel objectInfoPanel;
    private ObjectCategory category = ObjectCategory.None;
    private int tab, pageCount = 1;
    private readonly List<Button> catalogItemButtons = new List<Button>();
    private readonly List<CatalogItem> visibleItems = new List<CatalogItem>();
    private Button pressedButton;
    private CatalogItem selectedItem;
    private bool classic;

    public ObjectCategory CurrentCategory => category;
    public bool SortBuyByRoom { get; private set; }
    public int BuyRoomIndex { get; private set; }
    public int CurrentPage => tab;
    public int PageCount => pageCount;

    private void Update() {
        if (pressedButton != null && ShouldCloseInfoPanel()) {
            objectInfoPanel.SetVisible(false);
            pressedButton = null;
            SoundController.Instance.PlaySound(SoundType.Woosh);
        }
    }

    private bool ShouldCloseInfoPanel() {
        if (classic) {
            // Screen-space hit testing respects the uniform scale of the small strip.
            return !RectTransformUtility.RectangleContainsScreenPoint(catalogBar, Input.mousePosition, null) &&
                !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)objectInfoPanel.transform, Input.mousePosition, null) &&
                !RectTransformUtility.RectangleContainsScreenPoint(objectInfoPanel.notesPanel, Input.mousePosition, null);
        }
        RectTransform objectInfoTransform = objectInfoPanel.GetComponent<RectTransform>();
        float left = Mathf.Min(catalogBar.position.x, objectInfoTransform.position.x);
        float top = objectInfoTransform.position.y + objectInfoTransform.sizeDelta.y;
        return Input.mousePosition.x < left || Input.mousePosition.y > top;
    }

    private void OnApplicationFocus(bool hasFocus) {
        if (hasFocus && category != ObjectCategory.None && catalogBar && catalogBar.gameObject.activeSelf) UpdateCatalogButtons();
    }

    public void OpenCatalog(int category) { OpenCatalog((ObjectCategory)category); }

    public void OpenCatalog(ObjectCategory requested) {
        if (!classic && category == requested) {
            CloseCatalog();
            toolController.SetTool(ToolType.Buy);
            return;
        }
        OpenCategory(requested);
    }

    private void OpenCategory(ObjectCategory requested) {
        objectInfoPanel.SetVisible(false);
        pressedButton = null;
        selectedItem = null;
        toolController.SetToolForCategory(requested);
        var property = PropertyController.Property;
        var garden = property ? property.GetComponent<Briar.Landscape>() : null;
        if (garden) garden.ShowRoofs(requested == ObjectCategory.Roofs);
        category = requested;
        tab = 0;
        catalogBar.gameObject.SetActive(true);
        catalogBar.localScale = Vector3.one;
        UpdateCatalogButtons();
    }

    public void OpenBuyCategory(int index) {
        index = Mathf.Clamp(index, 0, 7);
        BuyRoomIndex = index;
        OpenCategory((ObjectCategory)(index + 1));
    }

    /// <summary>The original F2 repeat action changes the catalog sort without leaving Buy.</summary>
    public void ToggleBuySort() {
        if (ModeController.Instance.CurrentMode != HudPanel.Buy) return;
        SortBuyByRoom = !SortBuyByRoom;
        OpenBuyCategory(0);
    }

    public void CloseCatalog() {
        if (category == ObjectCategory.Roofs) {
            var property = PropertyController.Property;
            var garden = property ? property.GetComponent<Briar.Landscape>() : null;
            if (garden) garden.ShowRoofs(false);
        }
        category = ObjectCategory.None;
        selectedItem = null;
        objectInfoPanel.SetVisible(false);
        pressedButton = null;
        catalogBar.gameObject.SetActive(false);
        if (!classic) catalogBar.localScale = Vector3.zero;
        ClassicCatalogView.HideTip();
    }

    public void ConfigureClassic(RectTransform host) {
        classic = true;
        catalogBar.SetParent(host, false);
        objectInfoPanel.transform.SetParent(host, false);
        var background = catalogBar.GetComponent<Image>();
        if (background) { background.sprite = null; background.color = ClassicCatalogView.Navy; }
        StyleArrow(catalogPreviousButton, "left", "Previous page (Z)");
        StyleArrow(catalogNextButton, "right", "Next page (X)");
        LayoutClassic();
        LayoutInformation();
        if (category != ObjectCategory.None && catalogBar.gameObject.activeSelf) UpdateCatalogButtons();
    }

    private static void StyleArrow(Button button, string glyph, string title) {
        foreach (var text in button.GetComponentsInChildren<Text>(true)) text.gameObject.SetActive(false);
        button.image.sprite = ClassicCatalogView.Glyph(glyph);
        button.image.type = Image.Type.Simple;
        button.image.preserveAspect = false;
        button.image.color = Color.white;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = ClassicCatalogView.Ivory;
        colors.highlightedColor = colors.pressedColor = ClassicCatalogView.Cyan;
        button.colors = colors;
        ClassicCatalogView.Tip(button, title);
    }

    private void LayoutClassic() {
        bool build = ModeController.Instance.CurrentMode == HudPanel.Build;
        float x = build ? 340 : 195, width = build ? 240 : 385;
        ClassicCatalogView.Place(catalogBar, x, 0, width, 98);
        ClassicCatalogView.Place(catalogPreviousButton.GetComponent<RectTransform>(), -13, 23, 10, 52);
        ClassicCatalogView.Place(catalogNextButton.GetComponent<RectTransform>(), width - 15, 23, 10, 52);
    }

    private void EmptyCatalog() {
        foreach (var button in catalogItemButtons) {
            button.gameObject.SetActive(false);
            Destroy(button.gameObject);
        }
        catalogItemButtons.Clear();
        visibleItems.Clear();
    }

    private List<CatalogItem> Items() {
        if (classic && SortBuyByRoom && ObjectCategoryUtil.IsBuyCategory(category)) {
            var rooms = new List<CatalogItem>();
            for (int i = 1; i <= 8; i++)
                foreach (var item in CatalogItemProvider.GetCatalogItems((ObjectCategory)i))
                    if (MatchesRoom(item, BuyRoomIndex)) rooms.Add(item);
            if (CheatsController.Instance.showHiddenCatalog && BuyRoomIndex == 7) rooms.AddRange(CatalogItemProvider.GetHiddenItems());
            rooms.Sort((a, b) => a.price != b.price ? a.price.CompareTo(b.price) : string.Compare(a.name, b.name, StringComparison.Ordinal));
            return rooms;
        }
        var items = CatalogItemProvider.GetCatalogItems(category);
        if (CheatsController.Instance.showHiddenCatalog && category == ObjectCategory.Misc) items.AddRange(CatalogItemProvider.GetHiddenItems());
        return items;
    }

    // Imported content may supply a room tag. Existing objects retain their function
    // category and receive suggested-room views without changing content or saves.
    public static bool MatchesRoom(CatalogItem item, int room) {
        if (item == null || !ObjectCategoryUtil.IsBuyCategory(item.category)) return false;
        if (room == 7) return true;
        var furniture = item as FurniturePreset;
        string[] names = { "living", "dining", "bedroom", "study", "kitchen", "bathroom", "outdoor" };
        if (furniture != null && furniture.tags != null && furniture.tags.TryGetValue("room", out var tag) && !string.IsNullOrWhiteSpace(tag))
            return room >= 0 && room < names.Length && tag.IndexOf(names[room], StringComparison.OrdinalIgnoreCase) >= 0;
        string type = furniture != null ? furniture.Type.ToLowerInvariant() : "";
        string name = item.name.ToLowerInvariant();
        bool light = item.category == ObjectCategory.Lighting;
        bool decor = item.category == ObjectCategory.Decoration;
        bool bed = type.Contains("bed") || name.Contains("bed") || type.Contains("wardrobe") || name.Contains("wardrobe");
        bool outdoor = name.Contains("garden") || name.Contains("path") || name.Contains("outdoor") || name.Contains("orchard") || name.Contains("lantern");
        switch (room) {
            case 0: return !bed && !outdoor && (item.category == ObjectCategory.Seating || item.category == ObjectCategory.Electronics || decor || light || type == "endtable");
            case 1: return type == "table" || type == "chair" || type == "counter" || decor || light;
            case 2: return bed || type == "endtable" || light || decor;
            case 3: return type == "desk" || type == "computer" || type == "chair" || name.Contains("book") || name.Contains("library") || item.category == ObjectCategory.Misc || light;
            case 4: return item.category == ObjectCategory.Appliances || type == "counter" || type == "table" || type == "chair" || type.Contains("sink") || name.Contains("kitchen") || name.Contains("mug") || name.Contains("tea") || name.Contains("bin") || light;
            case 5: return item.category == ObjectCategory.Plumbing || light || decor;
            case 6: return outdoor || type == "chair" || type == "table";
            default: return false;
        }
    }

    private void UpdateCatalogButtons() {
        EmptyCatalog();
        if (category == ObjectCategory.None) return;
        var items = Items();
        if (classic) LayoutClassic();
        int margin = classic ? 2 : 35;
        int gap = classic ? 3 : 5;
        Vector2 size = classic ? new Vector2(42, 42) : buttonPrefab.GetComponent<RectTransform>().sizeDelta;
        float areaWidth = catalogBar.rect.width - margin * 2;
        int columns = classic ? (ModeController.Instance.CurrentMode == HudPanel.Build ? 5 : 8) : Mathf.Max(1, Mathf.FloorToInt(areaWidth / (size.x + gap)));
        int capacity = columns * 2;
        pageCount = Mathf.Max(1, Mathf.CeilToInt((float)items.Count / capacity));
        tab = Mathf.Clamp(tab, 0, pageCount - 1);
        catalogPreviousButton.gameObject.SetActive(tab > 0);
        catalogNextButton.gameObject.SetActive(tab + 1 < pageCount);
        float spare = classic ? 0 : areaWidth % (size.x + gap) / 2;
        for (int i = tab * capacity; i < Mathf.Min((tab + 1) * capacity, items.Count); i++) {
            CatalogItem item = items[i];
            int local = i - tab * capacity;
            var button = Instantiate(buttonPrefab, catalogBar);
            button.name = "Catalog " + item.name;
            var rect = button.GetComponent<RectTransform>();
            if (classic) ClassicCatalogView.Place(rect, margin + local % columns * (size.x + gap), local < columns ? 51 : 6, size.x, size.y);
            else rect.anchoredPosition = new Vector2(margin + local % columns * (size.x + gap) + spare, local < columns ? 0 : -size.y - gap);
            var preview = button.GetComponentInChildren<RawImage>();
            preview.raycastTarget = false;
            if (classic) {
                ClassicCatalogView.CatalogButton(button, item == selectedItem);
                preview.rectTransform.anchorMin = Vector2.zero;
                preview.rectTransform.anchorMax = Vector2.one;
                preview.rectTransform.offsetMin = new Vector2(2, 2);
                preview.rectTransform.offsetMax = new Vector2(-2, -2);
                ClassicCatalogView.Tip(button, item.name + "  §" + item.price);
                if (item is WallPreset) {
                    preview.enabled = false;
                    var symbol = ClassicCatalogView.Box(button.transform, "Wall", 5, 5, 32, 32).gameObject.AddComponent<Image>();
                    symbol.sprite = ClassicCatalogView.Glyph("walls");
                    symbol.color = ClassicCatalogView.Ivory;
                    symbol.raycastTarget = false;
                } else preview.texture = item.GetPreviewTextures()[0];
            } else if (item is WallPreset && HUDController.Instance.labelPlaceholderControls) {
                preview.enabled = false;
                PlaceholderHud.Style(button);
                PlaceholderHud.Label(button, item.name + "\n§" + item.price);
            } else preview.texture = item.GetPreviewTextures()[0];
            button.onClick.AddListener(() => OnCatalogItemClicked(button, item));
            catalogItemButtons.Add(button);
            visibleItems.Add(item);
        }
    }

    private void OnCatalogItemClicked(Button button, CatalogItem item) {
        selectedItem = item;
        objectInfoPanel.DisplayItem(item);
        if (classic) {
            LayoutInformation();
            for (int i = 0; i < catalogItemButtons.Count; i++) ClassicCatalogView.CatalogButton(catalogItemButtons[i], visibleItems[i] == item);
            ClassicCatalogView.HideTip();
        }
        objectInfoPanel.SetVisible(true);
        objectInfoPanel.transform.SetAsLastSibling();
        SoundController.Instance.PlaySound(SoundType.Click);
        SoundController.Instance.PlaySound(SoundType.Woosh);
        pressedButton = button;
    }

    private void LayoutInformation() {
        var root = (RectTransform)objectInfoPanel.transform;
        ClassicCatalogView.Place(root, 180, 98, 400, 170);
        foreach (var image in objectInfoPanel.GetComponentsInChildren<Image>(true)) {
            if (image.GetComponent<Button>()) continue;
            image.sprite = ClassicCatalogView.Tile(false);
            image.type = Image.Type.Sliced;
            image.color = ClassicCatalogView.Navy;
        }
        foreach (var text in objectInfoPanel.GetComponentsInChildren<Text>(true)) ClassicCatalogView.FormatText(text, 12);
        ClassicCatalogView.Place(objectInfoPanel.previewImage.rectTransform, 7, 42, 104, 104);
        ClassicCatalogView.Place(objectInfoPanel.titleText.rectTransform, 119, 144, 272, 21);
        objectInfoPanel.titleText.fontSize = 14;
        ClassicCatalogView.Place(objectInfoPanel.priceText.rectTransform, 119, 124, 272, 19);
        ClassicCatalogView.Place(objectInfoPanel.descriptionText.rectTransform, 119, 33, 272, 89);
        objectInfoPanel.descriptionText.alignment = TextAnchor.UpperLeft;
        ClassicCatalogView.Place(objectInfoPanel.notesPanel, -110, 0, 110, Mathf.Max(50, objectInfoPanel.notesPanel.sizeDelta.y));
        var notes = objectInfoPanel.notesPanel.GetComponentInChildren<Text>();
        if (notes) {
            objectInfoPanel.notesPanel.gameObject.SetActive(!string.IsNullOrEmpty(notes.text));
            notes.alignment = TextAnchor.UpperLeft;
            notes.rectTransform.anchorMin = Vector2.zero;
            notes.rectTransform.anchorMax = Vector2.one;
            notes.rectTransform.offsetMin = new Vector2(6, 5);
            notes.rectTransform.offsetMax = new Vector2(-5, -5);
        }
        int index = 0;
        foreach (var button in objectInfoPanel.GetComponentsInChildren<Button>(true)) {
            ClassicCatalogView.Place(button.GetComponent<RectTransform>(), 119 + index++ * 31, 4, 27, 27);
            ClassicCatalogView.CatalogButton(button, false);
            var image = button.GetComponentInChildren<RawImage>();
            if (image) image.raycastTarget = false;
        }
    }

    public void SelectCatalogItem(CatalogItem item, int skin) {
        if (toolController.HasActiveTool) toolController.ActiveTool.OnCatalogSelect(item, skin);
    }

    public void CatalogPreviousButton() { PreviousPage(); }
    public void CatalogNextButton() { NextPage(); }
    public void PreviousPage() {
        if (category == ObjectCategory.None || !catalogBar.gameObject.activeSelf || tab <= 0) return;
        tab--;
        objectInfoPanel.SetVisible(false);
        pressedButton = null;
        UpdateCatalogButtons();
    }
    public void NextPage() {
        if (category == ObjectCategory.None || !catalogBar.gameObject.activeSelf || tab + 1 >= pageCount) return;
        tab++;
        objectInfoPanel.SetVisible(false);
        pressedButton = null;
        UpdateCatalogButtons();
    }
}
}

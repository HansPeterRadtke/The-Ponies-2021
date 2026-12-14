using System.Collections.Generic;
using Briar;
using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Model.Actions {

public class ActionQueue : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    private const int WidthBetweenButtons = 5;
    private const float ClassicSize = 44, ClassicGap = 6, ClassicMargin = 32;
    internal static readonly Color32 QueueIdle = new Color32(63, 108, 136, 255);
    internal static readonly Color32 QueueActive = new Color32(255, 240, 32, 255);
    internal static readonly Color32 QueueCanceled = new Color32(225, 25, 32, 255);
    internal static readonly Color32 QueueHover = new Color32(0, 235, 239, 255);
    public Button queueButtonPrefab;
    public Color itemColor;
    public Color activeItemColor;
    public Color canceledItemColor;
    private readonly List<Button> queueButtons = new List<Button>();
    private bool classic, pointerInside;
    private Vector2 lastCanvas;
    private HearthHud classicHud;
    private static Sprite classicTile;

    public void UpdateActions(List<PonyAction> actions) {
        HideHint();
        foreach (Button button in queueButtons) {
            if (button) Destroy(button.gameObject);
        }
        queueButtons.Clear();
        classic = HUDController.Instance.labelPlaceholderControls;
        foreach (PonyAction action in actions) {
            Button button = Instantiate(queueButtonPrefab, transform);
            if (classic) CreateClassicItem(button, action);
            else button.image.color = GetActionButtonColor(action);
            button.onClick.AddListener(() => { action.pony.CancelAction(action); });
            queueButtons.Add(button);
        }
        Layout();
    }

    private void LateUpdate() {
        if (classic && lastCanvas != UI.UiScaler.CanvasSize) Layout();
    }

    private void Layout() {
        if (!classic) {
            for (int i = 0; i < queueButtons.Count; i++) {
                var rect = (RectTransform)queueButtons[i].transform;
                rect.anchoredPosition = new Vector2(i * (rect.sizeDelta.x + WidthBetweenButtons), 0);
            }
            return;
        }

        // Retail icons start at the upper left and use the same scale as the
        // 800-pixel control panel. Long queues loaded from existing saves are
        // retained; only their overflow wraps after the original eight slots.
        lastCanvas = UI.UiScaler.CanvasSize;
        float scale = Mathf.Max(.01f, Mathf.Min(lastCanvas.x / 800f, lastCanvas.y / 768f));
        int columns = Mathf.Clamp(Mathf.FloorToInt((lastCanvas.x / scale - ClassicMargin * 2 + ClassicGap) /
            (ClassicSize + ClassicGap)), 1, 8);
        var host = (RectTransform)transform;
        host.anchorMin = host.anchorMax = host.pivot = new Vector2(0, 1);
        host.anchoredPosition = new Vector2(ClassicMargin * scale, -ClassicMargin * scale);
        host.localScale = Vector3.one * scale;
        host.sizeDelta = new Vector2(columns * (ClassicSize + ClassicGap) - ClassicGap,
            Mathf.Max(1, Mathf.CeilToInt(queueButtons.Count / (float)columns)) * (ClassicSize + ClassicGap) - ClassicGap);
        for (int i = 0; i < queueButtons.Count; i++) {
            var rect = (RectTransform)queueButtons[i].transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(ClassicSize, ClassicSize);
            rect.anchoredPosition = new Vector2(i % columns * (ClassicSize + ClassicGap),
                -(i / columns) * (ClassicSize + ClassicGap));
        }
    }

    private void CreateClassicItem(Button button, PonyAction action) {
        button.name = "Queue action " + action.identifier;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.image.sprite = ClassicTile();
        button.image.type = Image.Type.Simple;

        var background = Inset(button.transform, "Queue background", 2).gameObject.AddComponent<Image>();
        background.sprite = ClassicTile();
        background.type = Image.Type.Simple;
        background.color = new Color32(104, 164, 188, 255);
        background.raycastTarget = false;
        var picture = Inset(button.transform, "Action target", 3).gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        picture.texture = ActionTexture(action);
        picture.enabled = picture.texture;

        var hover = button.gameObject.AddComponent<ClassicQueueAction>();
        hover.Initialize(this, action, button.image);
    }

    private static Sprite ClassicTile() {
        if (classicTile) return classicTile;
        const int size = 44;
        const float radius = 3.5f;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float dx = Mathf.Max(0, Mathf.Max(radius - x - .5f, x + .5f - (size - radius)));
                float dy = Mathf.Max(0, Mathf.Max(radius - y - .5f, y + .5f - (size - radius)));
                byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
            name = "Classic action tile", filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        classicTile = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        classicTile.name = "Classic action tile";
        classicTile.hideFlags = HideFlags.HideAndDontSave;
        return classicTile;
    }

    private static RectTransform Inset(Transform parent, string name, float inset) {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = -Vector2.one * inset;
        return rect;
    }

    private static Texture ActionTexture(PonyAction action) {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
        if (action is ObjectAction item && item.target && item.target.preset != null &&
            GameObject.FindGameObjectWithTag("PreviewGenerator")) {
            var previews = item.target.preset.GetPreviewTextures();
            if (previews != null && previews.Length > 0) {
                var texture = previews[Mathf.Clamp(item.target.skin, 0, previews.Length - 1)];
                if (texture) return texture;
            }
        }
        Pony subject = action is SocialAction social && social.target ? social.target : action.pony;
        return subject && subject.TryGetComponent<MeadowPony>(out var rig) ? rig.Portrait() : null;
    }

    internal void ShowHint(Component source, PonyAction action) {
        if (!classicHud && PropertyController.HasInstance && PropertyController.Property)
            classicHud = PropertyController.Property.GetComponent<HearthHud>();
        if (classicHud) classicHud.ShowClassicHint(source, action.name + (action.canceled ? " (canceling)" : ""));
    }

    internal void HideHint() {
        if (classicHud) classicHud.HideClassicHint();
    }

    public void OnPointerEnter(PointerEventData data) {
        pointerInside = true;
        if (HUDController.HasInstance) HUDController.Instance.OnPointerEnter(data);
    }

    public void OnPointerExit(PointerEventData data) {
        pointerInside = false;
        if (HUDController.HasInstance) HUDController.Instance.OnPointerExit(data);
        HideHint();
    }

    private void OnDisable() {
        if (pointerInside && HUDController.HasInstance) HUDController.Instance.OnPointerExit(null);
        pointerInside = false;
        HideHint();
    }

    private Color GetActionButtonColor(PonyAction action) {
        if (action.canceled) return canceledItemColor;
        if (action.active) return activeItemColor;
        return itemColor;
    }
}

internal sealed class ClassicQueueAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    private ActionQueue owner;
    private PonyAction action;
    private Image rim;
    private bool hovered;

    internal void Initialize(ActionQueue queue, PonyAction order, Image border) {
        owner = queue;
        action = order;
        rim = border;
        Refresh();
    }

    private void LateUpdate() { Refresh(); }

    private void Refresh() {
        if (!rim || action == null) return;
        rim.color = action.canceled ? ActionQueue.QueueCanceled : action.active ? ActionQueue.QueueActive :
            hovered ? ActionQueue.QueueHover : ActionQueue.QueueIdle;
    }

    public void OnPointerEnter(PointerEventData data) {
        hovered = true;
        owner.ShowHint(this, action);
        Refresh();
    }

    public void OnPointerExit(PointerEventData data) {
        hovered = false;
        owner.HideHint();
        Refresh();
    }

    private void OnDisable() {
        if (hovered && owner) owner.HideHint();
        hovered = false;
    }
}
}

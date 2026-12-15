using System.Collections.Generic;
using Controllers.Singletons;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace Model.Actions {

public class PieMenu : MonoBehaviour {
    public Button buttonPrefab;
    private readonly List<Button> choices = new List<Button>();
    private RectTransform hub;
    private Vector2 lastCanvas, origin;
    private bool closed, social;
    private const float StepX = 174, StepY = 62;

    public void Init(Pony pony, ICollection<PonyAction> actions) {
        Pony target = null;
        foreach (var action in actions) {
            if (action is SocialAction visit && visit.target != pony) {
                target = visit.target;
                break;
            }
        }
        social = target != null;
        // Reuse the image in the original prefab so no square raycast blocker
        // survives behind the portrait, even when there is just one action.
        var button = Briar.OrchardUI.Center(GetComponentInChildren<Image>(), pony, target);
        hub = (RectTransform)button.transform;
        button.onClick.AddListener(Close);
        foreach (var action in actions) {
            Button choice = Instantiate(buttonPrefab, transform);
            choices.Add(choice);
            Text label = choice.GetComponentInChildren<Text>();
            Briar.Loc.Apply(label, action.name);
            Briar.OrchardUI.Format(choice, label, action.identifier == "briar.argue");
            choice.onClick.AddListener(() => {
                if (closed) return;
                Close();
                SoundController.Instance.PlaySound(SoundType.PieSelect);
                if (action is Briar.Market.Visit visit)
                    Briar.Market.Queue(pony,visit.Stall,visit.Kind);
                else pony.QueueAction(action, PonyActionTrigger.Player);
            });
        }
        var rect = (RectTransform)transform;
        origin = rect.anchoredPosition / UI.UiScaler.CanvasSize;
        Layout();
        SoundController.Instance.PlaySound(SoundType.PieAppear);
    }

    public void Close() {
        if (closed) return;
        closed = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // PointerUp and the household's world raycast may run in either order.
    public bool ConsumesRelease(Vector2 pixel) {
        if (closed || RectTransformUtility.RectangleContainsScreenPoint(hub,pixel)) return true;
        foreach (var choice in choices)
            if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)choice.transform,pixel)) return true;
        return false;
    }

    // At the outermost pixels we inset the portrait to keep it visible.
    // A repeat click at that original point should still dismiss it.
    public bool RepeatAtEdge(Vector2 pixel) {
        if (closed) return false;
        Vector2 anchor = Vector2.Scale(origin, new Vector2(Screen.width, Screen.height));
        return (pixel-anchor).sqrMagnitude <= 36;
    }

    private void LateUpdate() {
        if (hub && lastCanvas != UI.UiScaler.CanvasSize) Layout();
    }

    private void Layout() {
        lastCanvas = UI.UiScaler.CanvasSize;
        Vector2 centre = Vector2.Scale(origin, lastCanvas);
        centre.x = Mathf.Clamp(centre.x, social ? 95 : 59, lastCanvas.x - (social ? 95 : 59));
        centre.y = Mathf.Clamp(centre.y, social ? 96 : 59, lastCanvas.y - 59);
        ((RectTransform)transform).anchoredPosition = centre;
        // Keep the face at the click. Near an edge only the choices move.
        var used = new HashSet<Vector2Int>();
        int count = choices.Count;
        for (int i = 0; i < count; i++) {
            float angle = 2 * Mathf.PI * i / count;
            Vector2 ideal = new Vector2(Mathf.Sin(angle)*179, Mathf.Cos(angle)*119);
            float best = float.PositiveInfinity;
            Vector2Int slot = default;
            for (int x = -2; x <= 2; x++) {
                for (int y = -4; y <= 4; y++) {
                    if (x == 0 && Mathf.Abs(y) < 2) continue;
                    var candidate = new Vector2Int(x,y);
                    if (used.Contains(candidate)) continue;
                    Vector2 offset = Offset(candidate);
                    Vector2 at = centre + offset;
                    if (at.x < 85 || at.x > lastCanvas.x - 85 || at.y < 30 || at.y > lastCanvas.y - 30) continue;
                    float cost = (offset - ideal).sqrMagnitude;
                    if (cost >= best) continue;
                    best = cost;
                    slot = candidate;
                }
            }
            used.Add(slot);
            ((RectTransform)choices[i].transform).anchoredPosition = Offset(slot);
        }
    }

    private Vector2 Offset(Vector2Int cell) {
        float x = cell.x * StepX;
        if (social && cell.x != 0) x += Mathf.Sign(cell.x) * 12;
        return new Vector2(x, cell.y * StepY);
    }
}
}

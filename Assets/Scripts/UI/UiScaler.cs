using Assets.Scripts.Util;
using UnityEngine;
using UnityEngine.UI;

namespace UI {

/// <summary>
/// Keeps the live controls legible on high-density screens and short windows.
/// </summary>
public class UiScaler : SingletonMonoBehaviour<UiScaler> {
    public RectTransform canvasTransform;
    public CanvasScaler canvasScaler;
    private int lastWidth, lastHeight;
    private static float uiScale = 1f;

    /// <summary>
    /// The size of the canvas, which may be larger than the screen size when scaling is applied.
    /// </summary>
    public static Vector2 CanvasSize {
        get {
            Rect pixelRect = Instance.canvasTransform.rect;
            return new Vector2(pixelRect.width, pixelRect.height);
        }
    } 

    private void Start() {
        UpdateSize();
    }

    private void Update() {
        if (lastWidth != Screen.width || lastHeight != Screen.height) {
            UpdateSize();
        }
    }

    private void UpdateSize() {
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        uiScale = Scale(lastWidth, lastHeight);
        canvasScaler.scaleFactor = uiScale;
    }

    public static float Scale(int width, int height) {
        // The dashboard is 1840 units wide. A short window also needs space for
        // the journal above it. Avoid jumps at old resolution thresholds.
        return Mathf.Clamp(Mathf.Min(width / 1840f, height / 1010f), .38f, 3f);
    }

    /// <summary>
    /// Scale a point on the screen, to match the canvas scale.
    /// This is useful for converting mouse positions to canvas positions.
    /// </summary>
    public static Vector2 ScalePointToCanvas(Vector2 point) {
        return Vector2.Scale(point, CanvasSize / new Vector2(Mathf.Max(1,Screen.width), Mathf.Max(1,Screen.height)));
    }
}

}

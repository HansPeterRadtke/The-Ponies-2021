using System;
using Assets.Scripts.Util;
using UnityEngine;

namespace Controllers {

public enum CursorType {
    Normal = 0,
    Unavailable = 1,
    GoHere = 2,
    Interact = 3,
    InteractPony = 4,
    Hourglass = 5,
    Hand = 6,
    Rotate = 7,
    Terrain = 8,
    Delete = 9,
    Bulldozer = 10
}

public class CursorController : SingletonMonoBehaviour<CursorController> {
    public CursorSetting[] cursorSettings;
    private CursorType? currentCursor;
    
    [Serializable]
    public struct CursorSetting {
        public Texture2D texture;
        public Vector2Int hotspot;
    }

    // Defer selection until after the live and building controllers have handled input.
    // Always return to the native arrow when a panel, the menu or another window has focus.
    private CursorType requested;
    private void LateUpdate() {
        var next = requested;
        requested = CursorType.Normal;
        if (!Application.isFocused || Controllers.Playmode.HUDController.Instance.IsMouseOverGui())
            next = CursorType.Normal;
        else if (Input.GetMouseButton(1))
            next = CursorType.Hand;
        else {
            var tools = Controllers.Singletons.ToolController.Instance;
            if (tools.HasActiveTool) {
                if (ReferenceEquals(tools.ActiveTool, tools.buyTool)) next = tools.buyTool.Pointer;
                else next = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                    ? CursorType.Delete : CursorType.Terrain;
            }
        }
        Apply(next);
    }

    public void SetCursor(CursorType type) {
        requested = type;
    }

    public CursorSetting Resolve(CursorType type) {
        int i = (int)type;
        if (cursorSettings != null && i >= 0 && i < cursorSettings.Length && cursorSettings[i].texture)
            return cursorSettings[i];
        var icon = Briar.OrchardPointer.Icon(type);
        return new CursorSetting { texture = icon, hotspot = icon ? Vector2Int.one : Vector2Int.zero };
    }

    private void Apply(CursorType next) {
        if (currentCursor == next) return;
        var setting = Resolve(next);
        Cursor.SetCursor(setting.texture, setting.hotspot, CursorMode.Auto);
        currentCursor = next;
    }

    private void OnApplicationFocus(bool focused) {
        ResetPointer();
    }

    private void OnDisable() {
        ResetPointer();
    }

    private void ResetPointer() {
        currentCursor = null;
        requested = CursorType.Normal;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}

}

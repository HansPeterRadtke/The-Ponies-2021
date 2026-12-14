using Assets.Scripts.Controllers;
using Assets.Scripts.Util;
using Controllers.Global;
using Controllers.Singletons;
using UI;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Controllers.Playmode {

public class ModeController : SingletonMonoBehaviour<ModeController> {
    public ModeButton liveModeButton;
    public ModeButton buyModeButton;
    public ModeButton buildModeButton;
    public ModeButton cameraModeButton;
    public ModeButton optionsModeButton;

    public HudPanel CurrentMode { get; private set; } = HudPanel.None;
    private int resumeSpeed = 1;
    private static readonly KeyCode[] ClassicKeys = {
        KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5,
        KeyCode.A, KeyCode.S, KeyCode.Home, KeyCode.End, KeyCode.Space, KeyCode.N,
        KeyCode.Return, KeyCode.KeypadEnter, KeyCode.P, KeyCode.BackQuote,
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3,
        KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3,
        KeyCode.Z, KeyCode.X, KeyCode.Plus, KeyCode.Equals, KeyCode.Minus,
        KeyCode.KeypadPlus, KeyCode.KeypadMinus, KeyCode.Comma, KeyCode.Period, KeyCode.Q
    };

    private void Update() {
        if (!Application.isFocused) return;
        var focus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (focus && focus.GetComponent<InputField>()) return;
        bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        foreach (var key in ClassicKeys) {
            if (!Input.GetKeyDown(key)) continue;
            var save = Object.FindAnyObjectByType<SaveWindowController>();
            if (save && save.IsOpen) return;
            ApplyClassicShortcut(key, control, shift);
        }
    }

    // The retail reference card assigns F2 to Buy and F3 to Build. Keep the
    // same action entry point for keyboard input and the control regression tests.
    public bool ApplyClassicShortcut(KeyCode key, bool control = false, bool shift = false) {
        var hud = HUDController.Instance;
        var lot = PropertyController.Property;
        if (!lot || !hud) return false;
        var landscape = lot.GetComponent<Briar.Landscape>();
        if (key == KeyCode.F1) {
            var classic = lot.GetComponent<Briar.HearthHud>();
            if (classic) classic.ToggleClassicPanel(); else SwitchMode(HudPanel.Live);
            return true;
        }
        if (key >= KeyCode.F1 && key <= KeyCode.F5) {
            SwitchMode((HudPanel)((int)key - (int)KeyCode.F1));
            return true;
        }
        if (key == KeyCode.S && control) { landscape?.QuickSave(); return true; }
        if (key == KeyCode.A && !control) { ClassicCatalogView.ToggleAntiAliasing(); return true; }
        if (key == KeyCode.S && !control) { ClassicCatalogView.ToggleShadows(); return true; }
        if (key == KeyCode.Home || key == KeyCode.End) {
            var walls = WallVisibilityController.Instance;
            int current = landscape && landscape.RoofsVisible ? 3 : (int)walls.wallVisibility;
            int next = Mathf.Clamp(current + (key == KeyCode.Home ? 1 : -1), 0, 3);
            walls.SetWallVisibility((WallVisibility)Mathf.Min(next, 2));
            if (landscape) landscape.ShowRoofs(next == 3);
            return true;
        }
        if ((key == KeyCode.Comma || key == KeyCode.Period) && !ToolController.Instance.buyTool.IsHoldingItem) {
            hud.Rotate(key == KeyCode.Period);
            return true;
        }
        if (key == KeyCode.Plus || key == KeyCode.Equals || key == KeyCode.KeypadPlus) {
            hud.Zoom(1); return true;
        }
        if (key == KeyCode.Minus || key == KeyCode.KeypadMinus) { hud.Zoom(-1); return true; }
        if (key == KeyCode.Z || key == KeyCode.X) {
            var catalog = CatalogController.Instance;
            if ((CurrentMode != HudPanel.Buy && CurrentMode != HudPanel.Build) ||
                !catalog.catalogBar.gameObject.activeInHierarchy) return false;
            var button = key == KeyCode.Z ? catalog.catalogPreviousButton : catalog.catalogNextButton;
            if (button.gameObject.activeInHierarchy && button.IsInteractable()) button.onClick.Invoke();
            return true;
        }
        if (key == KeyCode.Q && !control) {
            Object.FindAnyObjectByType<SaveWindowController>()?.OpenSaveAndQuitDialog();
            return true;
        }
        if (CurrentMode != HudPanel.Live && CurrentMode != HudPanel.None) return false;
        if (!control && (key == KeyCode.Space || key == KeyCode.N)) {
            var family = HouseholdController.Instance;
            var members = family.Household?.ponies.Values.ToList();
            if (members != null && members.Count > 1)
                family.SetSelectedPony(members[(members.IndexOf(family.selectedPony) + 1) % members.Count]);
            return true;
        }
        if (key == KeyCode.Return || key == KeyCode.KeypadEnter) {
            var pony = HouseholdController.Instance.selectedPony;
            if (pony) {
                var holder = CameraController.Instance.holder;
                var point = pony.transform.position;
                holder.position = new Vector3(point.x, holder.position.y, point.z);
            }
            return true;
        }
        var clock = TimeController.Instance;
        if (key == KeyCode.P || key == KeyCode.BackQuote) {
            int current = clock.GetCurrentSpeed().GetIndex();
            if (current != 0) resumeSpeed = current;
            clock.SetSpeed(current == 0 ? resumeSpeed : 0);
            return true;
        }
        if (key >= KeyCode.Alpha1 && key <= KeyCode.Alpha3) {
            clock.SetSpeed((int)key - (int)KeyCode.Alpha1 + 1); return true;
        }
        if (key >= KeyCode.Keypad1 && key <= KeyCode.Keypad3) {
            clock.SetSpeed((int)key - (int)KeyCode.Keypad1 + 1); return true;
        }
        return false;
    }

    public void SwitchMode(HudPanel mode) {
        if (mode == CurrentMode && mode == HudPanel.Buy && HUDController.Instance.labelPlaceholderControls) {
            CatalogController.Instance.ToggleBuySort();
            return;
        }
        if (mode == CurrentMode)
            mode = HudPanel.None;
        CurrentMode = mode;
        var landscape = PropertyController.Property.GetComponent<Briar.Landscape>();
        if (landscape) landscape.ShowRoofs(false);
        CatalogController.GetInstance().CloseCatalog();

        // Quit any tools that may be open from the last panel
        ToolController.Instance.SetTool(ToolType.None);

        if (mode == HudPanel.Buy || mode == HudPanel.Build) {
            // Note that we intentionally set the tool to None first.
            // This is to ensure the buy tool is always disabling when switching from build to buy. 
            ToolController.Instance.SetTool(ToolType.Buy);
        }

        liveModeButton.SetModeActive(mode == HudPanel.Live);
        buyModeButton.SetModeActive(mode == HudPanel.Buy);
        buildModeButton.SetModeActive(mode == HudPanel.Build);
        cameraModeButton.SetModeActive(mode == HudPanel.Camera);
        optionsModeButton.SetModeActive(mode == HudPanel.Options);

        switch (mode) {
            case HudPanel.None:
                MusicController.Instance.SwitchMusic(MusicType.NoMusic);
                break;
            case HudPanel.Live:
                MusicController.Instance.SwitchMusic(MusicType.NoMusic);
                break;
            case HudPanel.Buy:
                MusicController.Instance.SwitchMusic(MusicType.BuyMode);
                break;
            case HudPanel.Build:
                MusicController.Instance.SwitchMusic(MusicType.BuildMode);
                break;
            case HudPanel.Camera:
                MusicController.Instance.SwitchMusic(MusicType.NoMusic);
                break;
            case HudPanel.Options:
                MusicController.Instance.SwitchMusic(MusicType.NoMusic);
                break;
        }

        // Only pause for Buy Mode and up, excluding Live mode and whenever no mode is selected.
        // No pannel = -1
        //      Live = 0
        TimeController.Instance.ForcePause(mode > 0);
        HUDController.Instance.UpdateSpeed();
        HUDController.Instance.OnModeUpdate(mode);
        DiscordController.Instance.UpdateActivity(GetDiscordStateForMode(mode),
            PropertyController.Instance.property.GetDiscordDetail());
    }

    /// <summary>
    /// Get the Discord state for the selected panel.
    /// </summary>
    private DiscordController.DiscordState GetDiscordStateForMode(HudPanel mode) {
        switch (mode) {
            case HudPanel.Live:
                return DiscordController.DiscordState.LiveMode;
            case HudPanel.Buy:
                return DiscordController.DiscordState.BuyMode;
            case HudPanel.Build:
                return DiscordController.DiscordState.BuildMode;
            case HudPanel.Options:
                return DiscordController.DiscordState.Settings;
            default:
                return DiscordController.DiscordState.None;
        }
    }

    public void LockLiveMode(bool locked) {
        if (locked && CurrentMode == HudPanel.Live) {
            CurrentMode = HudPanel.None;
        }
        liveModeButton.Locked = locked;
    }
}

}

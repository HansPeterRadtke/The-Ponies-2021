using System.Collections.Generic;
using System.Linq;
using Assets.Scripts.Util;
using Controllers.Singletons;
using JetBrains.Annotations;
using Model.Actions;
using Model.Ponies;
using Model.Property;
using UI;
using UnityEngine;

namespace Controllers.Playmode {

public class HouseholdController : SingletonMonoBehaviour<HouseholdController> {
    private int interactionLayer;
    
    public PieMenu pieMenuPrefab;
    public ActionQueue actionQueue;
    public PlayableCharactersView playableCharactersView;
    public NeedsPanel needsPanel;
    [CanBeNull] public Household Household => PropertyController.Instance.property.household;
    [CanBeNull] public Pony selectedPony;

    private PieMenu pieMenu;

    private void Start() {
        interactionLayer = LayerMask.GetMask("Default", "Terrain");
        if (selectedPony == null && Household?.ponies.Count > 0) {
            SetSelectedPony(Household.ponies.Values.First());
        }
    }

    public void SetSelectedPony(Pony pony) {
        if (pieMenu) pieMenu.Close();
        if (selectedPony != null) {
            selectedPony.SetSelected(false);
        }
        selectedPony = pony;
        selectedPony.SetSelected(true);
        actionQueue.UpdateActions(selectedPony.queuedActions);
        playableCharactersView.UpdateHousehold();
        needsPanel.UpdateNeeds(pony.needs);
    }

    /// <summary>
    /// Called when all ponies (and other tick listeners) have been ticked.
    /// </summary>
    public void AfterTick() {
        if (selectedPony != null) {
            needsPanel.UpdateNeeds(selectedPony.needs);
        }
    }

    private void Update() {
        if (pieMenu && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)
            || ModeController.Instance.CurrentMode != HudPanel.Live)) pieMenu.Close();
        if (ModeController.Instance.CurrentMode == HudPanel.Live && selectedPony != null) {
            HandlePlayerInteraction();
        }
    }

    private void HandlePlayerInteraction() {
        CursorController cursorController = CursorController.Instance;
        if (PropertyController.Property.TryGetComponent<Briar.HearthHud>(out var hud) && hud.Photo) {
            cursorController.SetCursor(CursorType.Normal);
            return;
        }
        if (pieMenu && Input.GetMouseButtonUp(0)) {
            if (pieMenu.ConsumesRelease(Input.mousePosition)) return;
            if (pieMenu.RepeatAtEdge(Input.mousePosition)) {
                pieMenu.Close();
                return;
            }
        }
        bool showHiddenActions = CheatsController.Instance.showHiddenActions;
        
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        bool blocked = HUDController.GetInstance().IsMouseOverGui();
        bool found = Physics.Raycast(ray, out hit, 1000, interactionLayer);
        int vendor = !blocked && hud ? hud.VendorAt(ray,found ? hit.distance : float.PositiveInfinity) : -1;
        if (vendor >= 0) {
            cursorController.SetCursor(CursorType.Interact);
            if (Input.GetMouseButtonUp(0)) hud.OfferVendor(vendor,Input.mousePosition);
            return;
        }
        if (blocked || !found) {
            cursorController.SetCursor(CursorType.Normal);
            return;
        }
        TerrainTile terrainTile = hit.transform.GetComponent<TerrainTile>();
        if (terrainTile != null) {
            ICollection<PonyAction> actions = terrainTile.GetActions(selectedPony, showHiddenActions);
            cursorController.SetCursor(actions.Count > 0 ? CursorType.GoHere : CursorType.Unavailable);
            HandleHover(actions);
            return;
        }
        Transform hitParent = hit.transform.parent;
        if (hitParent != null) {
            PropertyObject propertyObject = hit.transform.GetComponentInParent<PropertyObject>();
            if (propertyObject != null) {
                ICollection<PonyAction> actions = propertyObject.GetActions(selectedPony, showHiddenActions);
                cursorController.SetCursor(actions.Count > 0 ? CursorType.Interact : CursorType.Unavailable);
                HandleHover(actions);
                return;
            }
            Pony pony = hit.transform.parent.GetComponent<Pony>();
            if (pony != null) {
                ICollection<PonyAction> actions = pony.GetActions(selectedPony, showHiddenActions);
                cursorController.SetCursor(actions.Count > 0 ? CursorType.InteractPony : CursorType.Unavailable);
                HandleHover(actions);
                return;
            }
        }
        cursorController.SetCursor(CursorType.Normal);
    }

    private void HandleHover(ICollection<PonyAction> actions) {
        if (Input.GetMouseButtonUp(0)) ShowChoices(actions, Input.mousePosition);
    }

    public void ShowChoices(ICollection<PonyAction> actions, Vector2 pixel) {
        if (pieMenu) pieMenu.Close();
        if (actions.Count == 0) {
            SoundController.Instance.PlaySound(SoundType.Deny);
            return;
        }
        pieMenu = Instantiate(pieMenuPrefab, transform.parent);
        var rect = (RectTransform)pieMenu.transform;
        rect.anchoredPosition = UiScaler.ScalePointToCanvas(pixel);
        pieMenu.Init(selectedPony, actions);
    }
}
}

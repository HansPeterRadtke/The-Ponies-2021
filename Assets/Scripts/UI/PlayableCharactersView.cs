using System;
using System.Collections.Generic;
using Controllers.Playmode;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace UI {

[RequireComponent(typeof(RectTransform))]
public class PlayableCharactersView : MonoBehaviour {
    private const int PortraitsMargin = 10;
    private const int SpaceBetweenPortraits = 35;
    private const float NameWidth = 108f;
    private float PortraitSpacing => HUDController.Instance.labelPlaceholderControls ? NameWidth + 4f : SpaceBetweenPortraits;
    private const int MinPaneWidth = 180;

    public Button portraitPrefab;
    public RectTransform charactersButtonsPane;
    public RectTransform statsPane;
    public GameObject selectedCharacterPortrait;

    private GameObject[] portraits = new GameObject[0];

    private void Start() {
        UpdateHousehold();
    }

    public void UpdateHousehold() {
        Dictionary<Guid, Pony> ponies = PropertyController.Instance.property.household.ponies;
        UpdatePortraits(ponies.Values);
        UpdatePaneSize();
    }

    private void UpdatePortraits(IReadOnlyCollection<Pony> ponies) {
        foreach (GameObject portrait in portraits) {
            Destroy(portrait);
        }

        int numberOfPortraits = ponies.Count;
        if (HouseholdController.Instance.selectedPony != null) {
            numberOfPortraits--;
        }

        portraits = new GameObject[numberOfPortraits];
        int index = 0;
        foreach (Pony pony in ponies) {
            if (pony.IsSelected) {
                if (HUDController.Instance.labelPlaceholderControls) {
                    var button = selectedCharacterPortrait.GetComponent<Button>();
                    PlaceholderHud.Label(button, pony.ponyName);
                    if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null &&
                        pony.TryGetComponent<Briar.MeadowPony>(out var rig)) {
                        var portraitImage = button.GetComponentInChildren<RawImage>();
                        if (!portraitImage) {
                            portraitImage = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage))
                                .GetComponent<RawImage>();
                            portraitImage.raycastTarget = false;
                            portraitImage.transform.SetParent(button.transform, false);
                            var rect = portraitImage.rectTransform;
                            rect.anchorMin = new Vector2(.134f, .24f);
                            rect.anchorMax = new Vector2(.866f, .972f);
                            rect.offsetMin = rect.offsetMax = Vector2.zero;
                            button.GetComponentInChildren<Text>().rectTransform.anchorMax = new Vector2(1f, .27f);
                            button.image.color = new Color32(38, 118, 116, 255);
                            Briar.OrchardUI.Round(button.image);
                        }
                        portraitImage.texture = rig.Portrait();
                    }
                }
                continue;
            }
            Button portrait = Instantiate(portraitPrefab, charactersButtonsPane);
            portrait.GetComponent<RectTransform>().anchoredPosition = new Vector2(index * PortraitSpacing, 0);
            if (HUDController.Instance.labelPlaceholderControls) {
                portrait.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, NameWidth);
                PlaceholderHud.Style(portrait);
                PlaceholderHud.Label(portrait, pony.ponyName);
                if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null &&
                    pony.TryGetComponent<Briar.MeadowPony>(out var otherRig)) {
                    var small = new GameObject("Companion portrait", typeof(RectTransform), typeof(RawImage))
                        .GetComponent<RawImage>();
                    small.raycastTarget = false;
                    small.transform.SetParent(portrait.transform,false);
                    small.rectTransform.anchorMin = new Vector2(.04f, .09f);
                    small.rectTransform.anchorMax = new Vector2(.39f, .91f);
                    small.rectTransform.offsetMin = small.rectTransform.offsetMax = Vector2.zero;
                    small.texture = otherRig.Portrait();
                    portrait.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.38f, 0);
                }
            }
            portrait.onClick.AddListener(() => HouseholdController.Instance.SetSelectedPony(pony));
            portraits[index] = portrait.gameObject;
            index++;
        }
    }

    private void UpdatePaneSize() {
        RectTransform charactersPane = GetComponent<RectTransform>();
        float buttonWidth = HUDController.Instance.labelPlaceholderControls
            ? NameWidth : portraitPrefab.GetComponent<RectTransform>().sizeDelta.x;
        float totalButtonWidth = (portraits.Length - 1) * PortraitSpacing + buttonWidth;
        charactersButtonsPane.sizeDelta = new Vector2(totalButtonWidth, charactersButtonsPane.sizeDelta.y);
        float paneWidth = Mathf.Max(totalButtonWidth + PortraitsMargin * 2, MinPaneWidth);
        charactersPane.sizeDelta = new Vector2(paneWidth, charactersPane.sizeDelta.y);
        statsPane.anchoredPosition =
            new Vector2(charactersPane.anchoredPosition.x + paneWidth, statsPane.anchoredPosition.y);
    }
}

}
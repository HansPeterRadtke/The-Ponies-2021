using System.Collections.Generic;
using Controllers.Singletons;
using Model.Ponies;
using UnityEngine;
using UnityEngine.UI;

namespace Model.Actions {

public class PieMenu : MonoBehaviour {
    private const int ButtonDistance = 100;
    
    public Button buttonPrefab;
    private Pony pony;
    private bool visit;
    private ICollection<PonyAction> actions;

    public void Init(Pony pony, ICollection<PonyAction> actions) {
        this.pony = pony;
        this.actions = actions;
        foreach (var choice in actions) {
            if (choice is SocialAction social && social.target != pony &&
                Controllers.Playmode.HUDController.Instance.labelPlaceholderControls) {
                visit = true;
                Briar.OrchardUI.Center(transform, pony, social.target);
                break;
            }
        }
        int index = 0;
        foreach (PonyAction action in actions) {
            CreateActionButton(action, index++, actions.Count);
        }
        SoundController.Instance.PlaySound(SoundType.PieAppear);
    }

    private void CreateActionButton(PonyAction action, int index, int totalActions) {
        Button button = Instantiate(buttonPrefab, transform);
        RectTransform rectTransform = button.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = GetPositionInCircle(index, totalActions);
        Text text = button.GetComponentInChildren<Text>();
        text.text = action.name;
        if (Controllers.Playmode.HUDController.Instance.labelPlaceholderControls)
            Briar.OrchardUI.Format(button, text, action.identifier == "briar.argue");
        button.onClick.AddListener(() => {
            SoundController.Instance.PlaySound(SoundType.PieSelect);
            pony.QueueAction(action, PonyActionTrigger.Player);
            Destroy(gameObject);
        });
    }

    private Vector2 GetPositionInCircle(int index, int totalActions) {
        float radians = index * Mathf.PI * 2 / totalActions;
        if (visit || (totalActions > 3 && Controllers.Playmode.HUDController.Instance.labelPlaceholderControls))
            return new Vector2(Mathf.Sin(radians)*179, Mathf.Cos(radians)*109);
        return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * ButtonDistance;
    }
}

}
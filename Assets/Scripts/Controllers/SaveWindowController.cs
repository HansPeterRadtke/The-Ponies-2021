using Briar;
using UnityEngine;
using UnityEngine.UI;

public class SaveWindowController : MonoBehaviour {
    public GameObject savePanel;
    public InputField saveNameField;
    public InputField saveDescriptionField;
    public Button saveButton;
    public Button dontSaveButton;
    public Button cancelButton;
    private RectTransform veil;
    private Text title, explanation;
    private bool leave, quick, busy;

    public bool IsOpen => veil && veil.gameObject.activeSelf;

    private void Build() {
        var panel=(RectTransform)savePanel.transform;
        var parent=panel.GetComponentInParent<Canvas>().rootCanvas.transform;
        var shade=new GameObject("Leave lot backdrop",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        veil=shade.rectTransform;
        veil.SetParent(parent,false);
        veil.anchorMin=Vector2.zero;
        veil.anchorMax=Vector2.one;
        veil.offsetMin=veil.offsetMax=Vector2.zero;
        shade.color=new Color32(3,10,26,166);
        panel.SetParent(veil,false);
        panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);
        panel.anchoredPosition=Vector2.zero;
        var surface=panel.GetComponent<Image>();
        if(!surface) surface=panel.gameObject.AddComponent<Image>();
        OrchardUI.Frame(surface);
        surface.color=OrchardUI.Slate;
        Text Heading(string key,int font,int y) {
            var label=SkillsDesk.Box(panel,key,18,y,600,46).gameObject.AddComponent<LocalizedText>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=font;
            label.fontStyle=font>24?FontStyle.Bold:FontStyle.Normal;
            label.alignment=TextAnchor.MiddleCenter;
            label.color=OrchardUI.White;
            label.raycastTarget=false;
            return label;
        }
        title=Heading("Destination",27,14);
        explanation=Heading("Save status",18,58);
        void Field(InputField field,int y,int h) {
            var rect=(RectTransform)field.transform;
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-y);
            rect.sizeDelta=new Vector2(584,h);
        }
        foreach(var label in panel.GetComponentsInChildren<Text>(true))
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Field(saveNameField,112,46);
        Field(saveDescriptionField,173,128);
        if(saveNameField.placeholder is Text namePlaceholder)Loc.Apply(namePlaceholder,"Property name");
        if(saveDescriptionField.placeholder is Text descriptionPlaceholder)Loc.Apply(descriptionPlaceholder,"Description");
    }

    private void Offer(Button b,string label,int x,bool primary) {
        var r=(RectTransform)b.transform;
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,0);
        r.sizeDelta=new Vector2(188,54);
        r.anchoredPosition=new Vector2(x,22);
        UI.PlaceholderHud.Style(b);
        SkillsDesk.Tint(b,primary?OrchardUI.Amber:OrchardUI.Switch);
        var text=b.GetComponentInChildren<Text>(true);
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.raycastTarget=false;
        text.alignment=TextAnchor.MiddleCenter;
        text.rectTransform.anchorMin=Vector2.zero;
        text.rectTransform.anchorMax=Vector2.one;
        text.rectTransform.offsetMin=new Vector2(4,1);
        text.rectTransform.offsetMax=new Vector2(-4,-1);
        text.color=primary?OrchardUI.Rail:OrchardUI.White;
        text.fontStyle=FontStyle.Bold;
        text.fontSize=19;
        text.resizeTextForBestFit=true;
        text.resizeTextMinSize=12;
        text.resizeTextMaxSize=19;
        Loc.Apply(text,label);
    }

    public void OpenNormalSaveDialog() => Open(false,false);
    public void OpenSaveAndReturnDialog() => Open(true,false);
    // This is the serialized callback of Options > Quit. Only the title screen exits the game.
    public void OpenSaveAndQuitDialog() => Open(true,true);

    private void Open(bool returnToMenu,bool quickReturn) {
        if(!veil) Build();
        busy=false;
        leave=returnToMenu;
        quick=quickReturn;
        var lot=PropertyController.Property;
        veil.gameObject.SetActive(true);
        veil.SetAsLastSibling();
        savePanel.transform.localScale=Vector3.one;
        ((RectTransform)savePanel.transform).sizeDelta=new Vector2(636,quick?202:402);
        title.text=leave?"Return to the main menu?":"Save household";
        explanation.text=leave?"Leaving without saving will discard changes since your last save.":"Edit the property name and description below.";
        saveNameField.gameObject.SetActive(!quick);
        saveDescriptionField.gameObject.SetActive(!quick);
        saveNameField.text=lot.propertyName;
        saveDescriptionField.text=lot.description;
        dontSaveButton.gameObject.SetActive(leave);
        dontSaveButton.transform.localScale=Vector3.one;
        Offer(cancelButton,"Cancel",leave?-201:-100,false);
        Offer(dontSaveButton,"Leave without saving",0,false);
        Offer(saveButton,leave?"Save and return":"Save",leave?201:100,true);
    }

    public void ConfirmSaveButton() {
        if(!IsOpen || busy) return;
        busy=true;
        var lot=PropertyController.Property;
        var nameBefore=lot.propertyName;
        var notesBefore=lot.description;
        try {
            if(!quick) {
                if(!string.IsNullOrWhiteSpace(saveNameField.text)) lot.propertyName=saveNameField.text.Trim();
                lot.description=saveDescriptionField.text;
            }
            PropertyController.Instance.SaveProperty();
        } catch(System.Exception e) {
            lot.propertyName=nameBefore;
            lot.description=notesBefore;
            busy=false;
            explanation.text="Save failed. Your lot is still open. Check disk space and try again.";
            Debug.LogException(e);
            return;
        }
        CloseSaveDialog();
        if(leave) GameController.Instance.EnterNeighbourhood();
    }

    public void DontSaveButton() {
        if(!leave || !IsOpen || busy) return;
        busy=true;
        CloseSaveDialog();
        GameController.Instance.EnterNeighbourhood();
    }

    public void CloseSaveDialog() {
        savePanel.transform.localScale=Vector3.zero;
        if(veil) veil.gameObject.SetActive(false);
    }

    private void Update() {
        if(IsOpen && Input.GetKeyDown(KeyCode.Escape)) CloseSaveDialog();
    }
}

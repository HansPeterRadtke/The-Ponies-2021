using System;
using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    // Adapts the old serialized prefabs without replacing their Text components or
    // breaking serialized references. Only explicitly selected display labels bind.
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedBinding : MonoBehaviour {
        private Text label;
        private string source,format,rendered;
        private object[] arguments;
        private bool literal;
        public string EnglishSource => source??"";
        public void SetSource(string english) {
            source=english??"";format=null;arguments=null;literal=false;RefreshLanguage();
        }
        public void SetFormat(string englishFormat,params object[] args) {
            format=englishFormat??"";arguments=args==null?Array.Empty<object>():(object[])args.Clone();
            source=Loc.RawFormat(format,arguments);literal=false;RefreshLanguage();
        }
        public void SetLiteral(string value) {
            source=value??"";format=null;arguments=null;literal=true;RefreshLanguage();
        }
        private void OnEnable() {
            label=GetComponent<Text>();
            if(source==null) source=label.text;
            Loc.Changed+=RefreshLanguage;RefreshLanguage();
        }
        private void OnDisable() { Loc.Changed-=RefreshLanguage; }
        private void LateUpdate() {
            // Legacy catalog layout sets the title font after its shared text styling.
            if(label && label.resizeTextForBestFit && label.resizeTextMaxSize<label.fontSize)
                label.resizeTextMaxSize=label.fontSize;
            if(label && label.text!=rendered) {
                source=label.text;format=null;arguments=null;literal=false;RefreshLanguage();
            }
        }
        private void RefreshLanguage() {
            if(!label) label=GetComponent<Text>();
            rendered=literal?source:format!=null?Loc.Format(format,arguments):Loc.Text(source);
            label.text=rendered??"";
        }
    }
}

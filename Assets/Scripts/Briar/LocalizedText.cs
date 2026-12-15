using System;
using UnityEngine.UI;

namespace Briar {
    // Retains English source across repeated language changes and dynamic assignments.
    public sealed class LocalizedText : Text {
        private string source,format;
        private object[] arguments;
        private bool literal;
        public string EnglishSource => source??base.text;
        public override string text {
            get => base.text;
            set { SetSource(value); }
        }
        public void SetSource(string english) {
            if(source==english && format==null && !literal) return;
            source=english??"";format=null;arguments=null;literal=false;RefreshLanguage();
        }
        public void SetFormat(string englishFormat,params object[] args) {
            format=englishFormat??"";arguments=args==null?Array.Empty<object>():(object[])args.Clone();
            source=Loc.RawFormat(format,arguments);literal=false;RefreshLanguage();
        }
        public void SetLiteral(string value) {
            source=value??"";format=null;arguments=null;literal=true;RefreshLanguage();
        }
        protected override void OnEnable() {
            if(source==null) source=base.text;
            base.OnEnable();Loc.Changed+=RefreshLanguage;RefreshLanguage();
        }
        protected override void OnDisable() { Loc.Changed-=RefreshLanguage;base.OnDisable(); }
        private void RefreshLanguage() {
            base.text=literal?source:format!=null?Loc.Format(format,arguments):Loc.Text(source);
        }
    }
}

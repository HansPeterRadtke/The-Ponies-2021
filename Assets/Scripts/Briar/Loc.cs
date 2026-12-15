using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Briar {
    // Language is a presentation preference. Save identifiers, action names, character
    // names and biographies remain in their original form; only bound UI labels change.
    public static partial class Loc {
        public const string PreferenceKey = "PoniesLanguage";
        private static string language;
        private static readonly Dictionary<string,string> cache = new Dictionary<string,string>(StringComparer.Ordinal);
        private static readonly HashSet<string> missing = new HashSet<string>(StringComparer.Ordinal);
        public static event Action Changed;
        public static string Language {
            get {
                if(language==null) language=PlayerPrefs.GetString(PreferenceKey,"en")=="de"?"de":"en";
                return language;
            }
        }
        public static CultureInfo Culture => CultureInfo.GetCultureInfo(Language=="de"?"de-DE":"en-US");
        public static IReadOnlyCollection<string> MissingTranslations => missing;
        public static int TranslationCount => German.Count;

        public static void SetLanguage(string code,bool persist=true) {
            if(code!="en" && code!="de") throw new ArgumentException("Supported language codes are en and de.",nameof(code));
            bool changed=Language!=code;
            language=code;
            if(persist) { PlayerPrefs.SetString(PreferenceKey,code);PlayerPrefs.Save(); }
            cache.Clear();
            if(changed) Changed?.Invoke();
        }
        public static void ReloadLanguage() => SetLanguage(PlayerPrefs.GetString(PreferenceKey,"en")=="de"?"de":"en",false);
        public static void ClearMissingTranslations() => missing.Clear();
        public static bool HasTranslation(string english) => english!=null && German.ContainsKey(english);

        // Explicitly mark a format argument as a game term. Ordinary arguments, such as
        // a player-entered name, are never translated even if they equal a UI keyword.
        public readonly struct TermValue {
            internal readonly string English,Context;
            internal TermValue(string english,string context) { English=english;Context=context; }
            public override string ToString() => Text(English,Context);
        }
        public static TermValue Term(string english,string context=null) => new TermValue(english,context);

        public static string Format(string englishFormat,params object[] arguments) {
            if(englishFormat==null) return "";
            string format=englishFormat;
            if(Language=="de" && !German.TryGetValue(englishFormat,out format)) { format=englishFormat;Missing(englishFormat); }
            return string.Format(Culture,format,arguments??Array.Empty<object>());
        }
        internal static string RawFormat(string format,object[] arguments) {
            var raw=arguments==null?Array.Empty<object>():arguments.Select(a=>a is TermValue t?(object)t.English:a).ToArray();
            return string.Format(CultureInfo.InvariantCulture,format,raw);
        }

        public static string Text(string english,string context) {
            if(Language=="de" && context!=null && German.TryGetValue(context+"|"+english,out var translated)) return translated;
            return Text(english);
        }

        public static string Text(string english) {
            if(string.IsNullOrEmpty(english)) return english??"";
            if(Language=="en") return english;
            if(German.TryGetValue(english,out var translated)) return translated;
            if(cache.TryGetValue(english,out translated)) return translated;
            translated=Translate(english,0);
            if(cache.Count>=2048) cache.Clear();
            cache[english]=translated;
            return translated;
        }

        private static string Translate(string source,int depth) {
            if(depth>6 || string.IsNullOrEmpty(source)) return source;
            if(German.TryGetValue(source,out var found)) return found;
            string trimmed=source.Trim();
            if(trimmed.Length!=source.Length && trimmed.Length>0) {
                int start=source.IndexOf(trimmed,StringComparison.Ordinal);
                return source.Substring(0,start)+Translate(trimmed,depth+1)+source.Substring(start+trimmed.Length);
            }
            if(source.Length<=4096) foreach(var pattern in Patterns) {
                if(pattern.Prefix.Length>0 && !source.StartsWith(pattern.Prefix,StringComparison.Ordinal)) continue;
                Match match;
                try { match=pattern.Expression.Match(source); } catch(RegexMatchTimeoutException) { continue; }
                if(!match.Success) continue;
                var args=new object[pattern.ArgumentCount];
                for(int i=0;i<args.Length;i++) {
                    string value=match.Groups["a"+i].Value;
                    args[i]=pattern.Terms.Contains(i)?Translate(value,depth+1):value;
                }
                return string.Format(Culture,pattern.German,args);
            }
            // These are explicit presentation separators used by the existing journal,
            // catalog and status panels. No free-text word replacement is performed.
            var parts=Regex.Split(source,@"(\r?\n|\s{2,}/\s{2,}|\s{2,}•\s{2,}| {3,})");
            if(parts.Length>1) {
                for(int i=0;i<parts.Length;i+=2) parts[i]=Translate(parts[i],depth+1);
                return string.Concat(parts);
            }
            Missing(source);
            return source;
        }
        private static void Missing(string value) {
            if(missing.Count<2048 && value.Any(char.IsLetter)) missing.Add(value);
        }

        public static Text Apply(Text label,string english) {
            if(!label) return label;
            if(label is LocalizedText translated) translated.SetSource(english);
            else Binding(label).SetSource(english);
            return label;
        }
        public static Text ApplyFormat(Text label,string englishFormat,params object[] args) {
            if(!label) return label;
            if(label is LocalizedText translated) translated.SetFormat(englishFormat,args);
            else Binding(label).SetFormat(englishFormat,args);
            return label;
        }
        public static Text Literal(Text label,string value) {
            if(!label) return label;
            if(label is LocalizedText translated) translated.SetLiteral(value);
            else {
                var binding=label.GetComponent<LocalizedBinding>();
                if(binding) binding.SetLiteral(value); else label.text=value??"";
            }
            return label;
        }
        public static Text Watch(Text label) {
            if(label && !(label is LocalizedText) && !label.GetComponent<LocalizedBinding>()) Binding(label).SetSource(label.text);
            return label;
        }
        private static LocalizedBinding Binding(Text label) {
            var binding=label.GetComponent<LocalizedBinding>();
            return binding?binding:label.gameObject.AddComponent<LocalizedBinding>();
        }

        private sealed class Pattern {
            internal readonly Regex Expression;
            internal readonly string Prefix,German;
            internal readonly int ArgumentCount;
            internal readonly HashSet<int> Terms;
            internal Pattern(string english,string german,params int[] terms) {
                German=german;Terms=new HashSet<int>(terms);
                var tokens=Regex.Matches(english,@"\{(\d+)\}");
                Prefix=tokens.Count>0?english.Substring(0,tokens[0].Index):english;
                var regex=new StringBuilder("\\A");
                int offset=0,max=-1;
                var seen=new HashSet<int>();
                foreach(Match token in tokens) {
                    regex.Append(Regex.Escape(english.Substring(offset,token.Index-offset)));
                    int index=int.Parse(token.Groups[1].Value,CultureInfo.InvariantCulture);
                    regex.Append(seen.Add(index)?"(?<a"+index+">.*?)":"\\k<a"+index+">");
                    max=Math.Max(max,index);offset=token.Index+token.Length;
                }
                regex.Append(Regex.Escape(english.Substring(offset))).Append("\\z");
                ArgumentCount=max+1;
                Expression=new Regex(regex.ToString(),RegexOptions.CultureInvariant|RegexOptions.Singleline,TimeSpan.FromMilliseconds(20));
            }
        }
    }
}

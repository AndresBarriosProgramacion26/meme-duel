using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MemeDuel
{
    // Translation is the last step before measuring or drawing a label. ID,
    // move, replay, network and QA data never depend on the screen language.
    internal static class DuelLanguage
    {
        public static readonly string[] Codes={"vi","en","ja","ko","zh-Hans","zh-Hant","es-419","pt-BR","fr","de","it"};
        public static readonly string[] Names={"Tiếng Việt","English","日本語","한국어","简体中文","繁體中文",
            "Español (Latinoamérica)","Português (Brasil)","Français","Deutsch","Italiano"};
        public static int Current {get;private set;}
        public static string Code=>Codes[Current];
        public static bool Native=>Current==0;

#pragma warning disable CS0649
        [Serializable] sealed class DictionaryFile { public string code; public Pair[] lines; public Pattern[] formats; }
        [Serializable] sealed class Pair { public string source,value; }
        // The Rust feed stays Vietnamese in every locale. Parse only complete,
        // known formats. Values such as deck names, card names and table hashes
        // must pass through untouched, even if they include spaces or braces.
        [Serializable] sealed class Pattern
        {
            public string[] chunks,kinds;
            public string value;

            static bool Digits(string text,int start,int end)
            {
                for(int i=start;i<end;i++){
                    char ch=text[i];
                    if(ch>='0'&&ch<='9')continue;
                    if(ch!='.'||i==start||(end-i)%4!=0)return false;
                }
                return true;
            }

            public string Match(string text,int depth)
            {
                int count=kinds.Length;
                string first=chunks[0],last=chunks[count];
                if(text.Length<first.Length+last.Length+count||
                    !text.StartsWith(first,StringComparison.Ordinal)||!text.EndsWith(last,StringComparison.Ordinal))return null;
                int pos=first.Length;
                object[] args=null;
                for(int i=0;i<count;i++){
                    string next=chunks[i+1];
                    // Only the raw first field can include the separator itself
                    // (e.g. a player-provided name containing a bullet).
                    int end=i+1==count?text.Length-last.Length:
                        kinds[i]=="raw"?text.LastIndexOf(next,StringComparison.Ordinal):text.IndexOf(next,pos,StringComparison.Ordinal);
                    if(end<=pos||end>text.Length-last.Length)return null;
                    if(kinds[i]=="num"&&!Digits(text,pos,end))return null;
                    string item=text.Substring(pos,end-pos);
                    switch(kinds[i]){
                        case "num":
                            if(item.IndexOf('.')>=0&&Current!=7&&Current!=9&&Current!=10)
                                item=item.Replace('.',Current==8?' ':',');
                            break;
                        case "coin":
                            // A second sentence can also start with "Rút". Only a
                            // coin result is a valid prefix of a coin summary.
                            if(item!="Mặt ngửa"&&item!="Mặt sấp")return null;
                            goto case "label";
                        case "zone":
                            if(item.StartsWith("ô quái ",StringComparison.Ordinal)||item.StartsWith("ô chung ",StringComparison.Ordinal))
                                item="Ô"+item.Substring(1);
                            goto case "label";
                        case "label":
                            item=Translate(item,depth+1);
                            break;
                    }
                    if(args==null)args=new object[count];
                    args[i]=item;
                    pos=end+next.Length;
                }
                return string.Format(System.Globalization.CultureInfo.InvariantCulture,value,args);
            }
        }
#pragma warning restore CS0649

        static Pattern[] formats=Array.Empty<Pattern>();
        static readonly Dictionary<string,string> labels=new Dictionary<string,string>(StringComparer.Ordinal);
        static readonly Dictionary<string,string> composed=new Dictionary<string,string>(StringComparer.Ordinal);
        static readonly Dictionary<char,List<Pair>> phrases=new Dictionary<char,List<Pair>>();
        static readonly HashSet<string> fixedNames=new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> translations=new HashSet<string>(StringComparer.Ordinal);
        public static int LabelCount=>labels.Count;

        public static void Register(Library library)
        {
            fixedNames.Clear();
            foreach(var card in library.cards)fixedNames.Add(card.Name);
            foreach(var code in Names)fixedNames.Add(code);
        }

        public static bool Select(string code)
        {
            int index=Array.IndexOf(Codes,code);
            if(index<0)index=0;
            if(index==Current)return index!=0||code=="vi";
            DictionaryFile input=null;
            if(index!=0){
                var file=Resources.Load<TextAsset>("GameArt/lang-"+Codes[index]);
                if(file==null)return false;
                try{input=JsonUtility.FromJson<DictionaryFile>(file.text);}
                catch(ArgumentException){return false;}
                finally{Resources.UnloadAsset(file);}
                if(input==null||input.code!=code||input.lines==null||input.lines.Length==0)return false;
            }
            labels.Clear();composed.Clear();phrases.Clear();translations.Clear();
            formats=input?.formats??Array.Empty<Pattern>();
            Current=index;
            if(index==0)return true;
            // Whole messages take precedence. Also keep variants for all-caps
            // headings and labels that surround a number, card name or shortcut.
            foreach(var p in input.lines){
                Add(p.source,p.value);
                string a=p.source.Trim(),b=p.value.Trim();
                if(a.Length>0&&a!=p.source)Add(a,b);
            }
            foreach(var p in input.lines){
                string a=p.source.Trim(),b=p.value.Trim();
                if(a.Length>0&&a.Length<80)Add(a.ToUpperInvariant(),b.ToUpperInvariant());
            }
            foreach(var p in labels){
                if(p.Key.Length<2||p.Key.Length>200||p.Key==p.Value||fixedNames.Contains(p.Key))continue;
                char first=p.Key[0];
                if(!phrases.TryGetValue(first,out var list))phrases.Add(first,list=new List<Pair>());
                list.Add(new Pair{source=p.Key,value=p.Value});
            }
            // Keep card and language names as single units in mixed labels.
            // Otherwise e.g. the last word in "Mèo Cau Có" becomes "Yes".
            foreach(string name in fixedNames){
                if(string.IsNullOrWhiteSpace(name)||name.Length<2)continue;
                if(phrases.TryGetValue(name[0],out var list))list.Add(new Pair{source=name,value=name});
            }
            foreach(var list in phrases.Values)list.Sort((x,y)=>y.source.Length.CompareTo(x.source.Length));
            return true;
        }
        static void Add(string source,string value)
        {
            if(string.IsNullOrWhiteSpace(source)||string.IsNullOrEmpty(value)||labels.ContainsKey(source))return;
            labels.Add(source,value);
            translations.Add(value);
        }
        public static string Exact(string key)
        {
            return !Native&&key!=null&&labels.TryGetValue(key,out string value)?value:key;
        }
        public static string Display(string source)=>Translate(source,0);
        static string Translate(string source,int depth)
        {
            if(Native||string.IsNullOrEmpty(source)||fixedNames.Contains(source))return source;
            if(labels.TryGetValue(source,out string label))return label;
            if(translations.Contains(source))return source;
            if(composed.TryGetValue(source,out label))return label;
            if(depth>=3)return source;
            // The bounded cache keeps transient LP and countdown values from
            // accumulating across duels. Do not translate substrings of words.
            if(composed.Count>=2048)composed.Clear();
            string result=Compose(source,depth);
            if(depth==0)composed[source]=result;
            return result;
        }
        static string FormatLine(string text,int depth)
        {
            foreach(var f in formats){
                string translated=f.Match(text,depth);
                if(translated!=null)return translated;
            }
            return null;
        }
        static string Compose(string text,int depth)
        {
            if(depth<3&&text.Length<=512){
                string line=FormatLine(text,depth);
                if(line!=null)return line;
                // Some on-field examples append the result of a triggered
                // draw or heal. Try the complete sentence first in case the
                // localized outcome needs its clauses in a different order.
                int cut=text.LastIndexOf(". ",StringComparison.Ordinal);
                if(cut>0&&cut+2<text.Length){
                    string tail=FormatLine(text.Substring(cut+2),depth+1);
                    if(tail!=null){
                        string head=Translate(text.Substring(0,cut+1),depth+1);
                        return head+(Current==2||Current==4||Current==5?"":" ")+tail;
                    }
                }
            }
            StringBuilder result=null;
            int cursor=0;
            for(int i=0;i<text.Length;i++){
                if(!phrases.TryGetValue(text[i],out var group))continue;
                if(i>0&&char.IsLetter(text[i])&&char.IsLetter(text[i-1]))continue;
                foreach(var p in group){
                    int end=i+p.source.Length;
                    if(end>text.Length||end<text.Length&&char.IsLetter(text[end-1])&&char.IsLetter(text[end]))continue;
                    if(string.CompareOrdinal(text,i,p.source,0,p.source.Length)!=0)continue;
                    if(p.source==p.value){i=end-1;break;}
                    if(result==null)result=new StringBuilder(text.Length+16);
                    result.Append(text,cursor,i-cursor).Append(p.value);
                    cursor=end;i=end-1;
                    break;
                }
            }
            return result==null?text:result.Append(text,cursor,text.Length-cursor).ToString();
        }
        // Script detection also covers the language list while the interface
        // itself uses Latin characters. Only the fonts needed here are loaded.
        public static int Script(string text)
        {
            if(string.IsNullOrEmpty(text))return 0;
            for(int i=0;i<text.Length;i++){
                char c=text[i];
                if(c<'\u3000')continue;
                if(c>='\uac00'&&c<='\ud7af')return 3;
                if(c>='\u3040'&&c<='\u30ff')return 2;
                if(c>='\u3400'&&c<='\u9fff'){
                    if(text==Names[2])return 2;
                    if(text==Names[4])return 4;
                    if(text==Names[5])return 5;
                    return Current>=2&&Current<=5?Current:4;
                }
            }
            return 0;
        }
    }
}

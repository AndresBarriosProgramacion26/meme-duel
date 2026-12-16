using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Expected values stay independent of the settings implementation.
        static readonly int[] expectedReaderSizes={18,21,24};
        sealed class RulesFonts
        {
            // A missing regional resource silently falls back to the Latin face in G.TextStyle.
            static readonly string[] assets={"BeVietnamPro-Medium",null,"MemeDuelSansJP","MemeDuelSansKR","MemeDuelSansSC","MemeDuelSansTC"};
            readonly Dictionary<int,Font> loaded=new Dictionary<int,Font>();
            readonly HashSet<(int,char)> covered=new HashSet<(int,char)>();

            public string Error(GUIStyle style,string value)
            {
                int script=DuelLanguage.Script(value);
                if(!loaded.TryGetValue(script,out var font))
                    loaded[script]=font=Resources.Load<Font>("GameArt/"+assets[script]);
                if(!font||style.font!=font)return "expected "+assets[script]+", got "+(style.font?style.font.name:"no font");
                if(style.fontStyle!=FontStyle.Normal||!style.wordWrap||style.richText||style.alignment!=TextAnchor.UpperLeft)
                    return "expected plain wrapped text aligned upper left";
                foreach(char c in value){
                    // HasCharacter accepts one UTF-16 code unit. Check split pairs at page boundaries separately.
                    if(char.IsWhiteSpace(c)||char.IsSurrogate(c)||covered.Contains((script,c)))continue;
                    if(!font.HasCharacter(c))return $"{assets[script]} missing U+{(int)c:X4}";
                    covered.Add((script,c));
                }
                return null;
            }
        }

        sealed class RulesReport
        {
            readonly GUIContent content=new GUIContent();
            readonly List<string> rows=new List<string>();
            readonly List<string> issues=new List<string>();
            readonly int scale;
            readonly RulesFonts fonts;
            int Expected=>expectedReaderSizes[scale];
            int complete,overflow,pagingErrors,fontErrors,untranslated,maxPages,minReader,minBody,minRecipe;
            bool clipped,badFont;
            public int Passed {get;private set;}
            public int Count=>rows.Count;
            public RulesReport(int scale,RulesFonts fonts){this.scale=scale;this.fonts=fonts;}

            static int Minimum(int prior,int size)=>prior==0?size:Math.Min(prior,size);
            (int size,int height) Measure(string label,string value,(Rect area,int size,int min) layout)
            {
                content.text=value;
                var style=G.FitText(layout.area,content,layout.size,Face.Plain,TextAnchor.UpperLeft,true,layout.min);
                string error=fonts.Error(style,value);
                int min=layout.min>0?layout.min:Expected,max=layout.min>0?layout.size:Expected;
                if(style.fontSize<min||style.fontSize>max)error=$"size {style.fontSize} outside {min}..{max}";
                if(error!=null){badFont=true;issues.Add(label+" "+error);}
                float height=style.CalcHeight(content,layout.area.width);
                if(height>layout.area.height){
                    clipped=true;
                    issues.Add(label+" overflow "+Mathf.CeilToInt(height)+"/"+layout.area.height);
                }
                return (style.fontSize,Mathf.CeilToInt(height));
            }
            public void Missing(string locale,Entry card,string why)
            {
                untranslated++;
                rows.Add($"{locale}\t{card.original.code}\t{Expected}\t0\t0\t0\t0\t0\t0\t0\t0\t"+why);
            }
            public void Check(RulesPages reader,int id,Entry card)
            {
                issues.Clear();clipped=badFont=false;
                if(string.IsNullOrWhiteSpace(card.text)){Missing(DuelLanguage.Code,card,"empty source effect");return;}
                bool recipe=!string.IsNullOrWhiteSpace(card.recipe);
                string text=DuelLanguage.Exact(card.text),condition=recipe?DuelLanguage.Exact(card.recipe):"";
                if(string.IsNullOrWhiteSpace(text)||!DuelLanguage.Native&&text==card.text)issues.Add("untranslated effect");
                if(recipe&&(string.IsNullOrWhiteSpace(condition)||!DuelLanguage.Native&&condition==card.recipe))
                    issues.Add("untranslated recipe");
                if(issues.Count>0)untranslated++;

                reader.Load(id,card,scale);
                int pages=reader.parts.Count,bodyChars=0;
                maxPages=Math.Max(maxPages,pages);
                int beforePages=issues.Count;
                if(reader.id!=id||reader.language!=DuelLanguage.Current||reader.at!=0)issues.Add("stale reader state");
                for(int n=0;n<pages;n++){
                    string part=reader.parts[n];
                    if(n<reader.recipeStart)bodyChars+=part.Length;
                    if(string.IsNullOrWhiteSpace(part))issues.Add("empty page "+(n+1));
                    else if(char.IsLowSurrogate(part[0])||char.IsHighSurrogate(part[part.Length-1]))
                        issues.Add("split Unicode character on page "+(n+1));
                }
                if(string.Concat(reader.parts)!=text+condition)issues.Add("text changed across pages");
                if(bodyChars!=text.Length||reader.recipeStart<=0||reader.recipeStart>pages||recipe!=(reader.recipeStart<pages))
                    issues.Add("incorrect recipe boundary");
                bool badPages=issues.Count!=beforePages;
                if(issues.Count==0)complete++;

                int readerSize=0,tallest=0;
                var area=new Rect(0,0,ReaderWidth,ReaderHeight);
                for(int n=0;n<pages;n++){
                    var page=Measure("page "+(n+1),reader.parts[n],(area,reader.size,0));
                    readerSize=Minimum(readerSize,page.size);
                    tallest=Math.Max(tallest,page.height);
                }
                if(badPages||clipped)pagingErrors++;
                var body=Measure("body",text,DetailRules(recipe,false));
                var summon=recipe?Measure("recipe",condition,DetailRules(true,true)):default;
                minReader=Minimum(minReader,readerSize);minBody=Minimum(minBody,body.size);
                if(recipe)minRecipe=Minimum(minRecipe,summon.size);
                if(clipped)overflow++;
                if(badFont)fontErrors++;
                if(issues.Count==0)Passed++;
                rows.Add($"{DuelLanguage.Code}\t{card.original.code}\t{Expected}\t{pages}\t{reader.recipeStart}\t{readerSize}\t{tallest}\t"+
                    $"{body.size}\t{body.height}\t{summon.size}\t{summon.height}\t"+string.Join(" | ",issues));
            }
            public static void Save(string path,RulesReport[] runs,int cards,int locales)
            {
                const string header="locale\tcard\trequested_size\tpages\teffect_pages\treader_size\treader_max_height\tbody_size\tbody_height\trecipe_size\trecipe_height\tissues";
                File.WriteAllLines(Path.Combine(path,"reader.tsv"),new[]{header}.Concat(runs.SelectMany(r=>r.rows)));
                var summary=new List<string>{
                    $"cards={cards} locales={locales} pairs={cards*locales} sizes={runs.Length} checks={runs.Sum(r=>r.Count)}",
                    $"complete={runs.Sum(r=>r.complete)} passed={runs.Sum(r=>r.Passed)} overflow={runs.Sum(r=>r.overflow)} untranslated={runs.Sum(r=>r.untranslated)}",
                    $"pagination_errors={runs.Sum(r=>r.pagingErrors)} font_errors={runs.Sum(r=>r.fontErrors)}",
                    FormattableString.Invariant($"screen={Screen.width}x{Screen.height} scale={G.Scale:0.###} reader={ReaderWidth}x{ReaderHeight}"),""
                };
                foreach(var run in runs){
                    string file=$"reader-{run.Expected}.tsv";
                    File.WriteAllLines(Path.Combine(path,file),new[]{header}.Concat(run.rows));
                    summary.Add($"size={run.Expected} pairs={run.Count} complete={run.complete} passed={run.Passed} overflow={run.overflow} untranslated={run.untranslated}");
                    summary.Add($"  pagination_errors={run.pagingErrors} font_errors={run.fontErrors} report={file}");
                    summary.Add(FormattableString.Invariant($"  max_pages={run.maxPages} min_reader_size={run.minReader} scaled_reader_size={run.minReader*G.Scale:0.##} min_body_size={run.minBody} min_recipe_size={run.minRecipe}"));
                }
                File.WriteAllLines(Path.Combine(path,"reader.txt"),summary);
            }
        }

        IEnumerator RulesTest()
        {
            int cards=new HashSet<string>(Array.ConvertAll(db.cards,c=>c.original.code)).Count;
            int locales=new HashSet<string>(DuelLanguage.Codes).Count;
            var fonts=new RulesFonts();
            var runs=Enumerable.Range(0,expectedReaderSizes.Length).Select(scale=>new RulesReport(scale,fonts)).ToArray();
            string original=DuelLanguage.Code;
            try{
                foreach(string locale in DuelLanguage.Codes){
                    if(!DuelLanguage.Select(locale)){
                        foreach(var run in runs)foreach(var card in db.cards)run.Missing(locale,card,"locale unavailable");
                        continue;
                    }
                    int next=0;
                    while(next<db.cards.Length){
                        int end=Math.Min(next+24,db.cards.Length);
                        // First label of the repaint gives us initialized IMGUI fonts. Measure
                        // without drawing a second label or disturbing G.Text's shared content.
                        G.Drawn=(_,_,_,_)=>{
                            G.Drawn=null;
                            for(;next<end;next++)
                                foreach(var run in runs)run.Check(reader,next,db.cards[next]);
                        };
                        yield return Drawn;
                        Verify(next==end,"reader measurement did not run "+locale+" "+next);
                    }
                }
            }finally{
                G.Drawn=null;
                RulesReport.Save(audit,runs,cards,locales);
                DuelLanguage.Select(original);
            }
            Verify(cards==933&&locales==11&&runs.All(r=>r.Count==cards*locales),$"reader coverage {cards} x {locales} x {runs.Length}");
            yield return RulesExamples(fonts);
            Verify(runs.All(r=>r.Passed==r.Count),$"reader {runs.Sum(r=>r.Passed)}/{runs.Sum(r=>r.Count)} passed, see reader.tsv");
        }

        IEnumerator ResizeReader(int scale)
        {
            yield return Press("Tạm dừng");
            yield return Press("Cài đặt");
            yield return Press(readerLabels[scale]);
            yield return Press("Đã xong");
            yield return Press("TIẾP TỤC");
            Verify(overlay==Overlay.None&&profile.readerScale==scale,"reader scale "+scale);
        }

        IEnumerator ReaderHover(RulesFonts fonts)
        {
            Verify(DuelLanguage.Select("de"),"German hover sample");
            profile.readerScale=2;
            var hand=Board.sides[0].hand;
            int revision=Board.rev;
            var order=Enumerable.Range(0,hand.Length).GroupBy(i=>hand[i]).Select(g=>g.First())
                .OrderByDescending(i=>DuelLanguage.Exact(db.cards[hand[i]].text).Length).ToArray();
            Verify(order.Length>=2,"two distinct cards for hover");
            int other=order[0],pin=order[1];
            yield return ClickHand(pin+1);
            if(reader.parts.Count>1)yield return Press("Sau",0);
            int pinnedPage=reader.at;
            Verify(reader.id==hand[pin]&&selectedId==hand[pin],"pin the first reader");

            string shown=null,styleError=null;
            G.Drawn=(_,text,area,style)=>{
                if(G.Block||area.width!=ReaderWidth||area.height!=ReaderHeight)return;
                shown=style.fontSize==24?text:null;
                styleError??=fonts.Error(style,text);
            };
            G.Probe=CardPoint(other);
            for(float end=uiTime+.15f;uiTime<end;)yield return Drawn;
            Verify(preview.id==hand[other]&&previewPages.id==hand[other],"hover a second hand card");
            // Cross empty space and stay on the reader longer than the one-second grace period.
            G.Probe=new Vector2(ReaderFrame.xMin-6,ReaderFrame.center.y);
            yield return Drawn;
            G.Probe=ReaderFrame.center;
            for(float end=uiTime+1.12f;uiTime<end;)yield return Drawn;
            shown=null;
            yield return Drawn;
            Verify(preview.id==hand[other]&&shown==previewPages.parts[previewPages.at],"hover survives transfer to reader");
            if(previewPages.parts.Count>1){
                yield return Press("Sau",0);
                Verify(previewPages.at==1&&shown==previewPages.parts[1],"turn preview page");
            }
            Verify(reader.at==pinnedPage&&selectedId==hand[pin],"preview leaves pinned page alone");
            Snap("reader-hover",true);
            yield return Press("Đọc toàn bộ",0);
            Verify(overlay==Overlay.Inspect&&inspectId==hand[other],"inspect the hovered card");
            Snap("reader-hover-detail",true);
            ClosePopup();G.Probe=CardPoint(pin);shown=null;
            yield return Drawn;
            Verify(styleError==null,"hover "+styleError);
            Verify(preview.id<0&&reader.id==hand[pin]&&selectedId==hand[pin]&&reader.at==pinnedPage&&
                shown==reader.parts[pinnedPage]&&Board.rev==revision,"restore pinned card without playing a move");
            Snap("reader-hover-return",true);
            G.Drawn=null;G.Probe=noPointer;GUIReset();
        }

        IEnumerator RulesExamples(RulesFonts fonts)
        {
            string original=DuelLanguage.Code;
            int originalScale=profile.readerScale,resized=0;
            yield return DragSetup("duo",0);
            try{
                yield return ReaderHover(fonts);
                foreach(var (code,locale,scale) in new[]{("LK-E5","vi",0),("VC20","vi",0),("MM-01","vi",0),("Q15","vi",0),
                    ("LK-E5","de",2),("GS6","fr",2),("MM-01","ja",1)}){
                    int id=db.Id(code);
                    Verify(id>=0&&DuelLanguage.Select(locale),"reader sample "+locale+" "+code);
                    var card=db.cards[id];
                    bool recipe=!string.IsNullOrWhiteSpace(card.recipe),seenBody=false,seenRecipe=!recipe,seenTag=false;
                    int shown=-1,shownSize=0;
                    string key="reader-"+locale+"-"+code,styleError=null;
                    GUIReset();selectedId=id;profile.readerScale=scale;
                    G.Drawn=(_,text,area,style)=>{
                        if(G.Block)return;
                        if(overlay==Overlay.None&&text=="Triệu hồi và quy tắc")seenTag=true;
                        if(overlay==Overlay.None&&area.width==ReaderWidth&&area.height==ReaderHeight&&
                            text==reader.parts[reader.at]){
                            shown=reader.at;shownSize=style.fontSize;
                            styleError??=fonts.Error(style,text);
                        }
                        if(overlay!=Overlay.Inspect)return;
                        var body=DetailRules(recipe,false);
                        var summon=DetailRules(true,true);
                        if(area==body.area&&text==DuelLanguage.Exact(card.text))seenBody=true;
                        else if(recipe&&area==summon.area&&text==DuelLanguage.Exact(card.recipe))seenRecipe=true;
                        else return;
                        styleError??=fonts.Error(style,text);
                        var layout=area==body.area?body:summon;
                        if(style.fontSize<layout.min||style.fontSize>layout.size)styleError="detail size "+style.fontSize;
                    };
                    yield return Frames(3);
                    int pages=reader.parts.Count;
                    Verify(reader.id==id&&reader.language==DuelLanguage.Current&&pages>0,key);
                    for(int n=0;n<pages;n++){
                        if(n>0)yield return Press("Sau",0);
                        Verify(styleError==null,key+" "+styleError);
                        Verify(reader.id==id&&shown==n&&reader.at==n&&shownSize==expectedReaderSizes[scale],key+" page "+(n+1));
                        Snap(key+"-"+(n+1),true);
                        // The recipe must stay visible even when the effect before it
                        // gains or loses pages. Exercise the actual pause menu each time.
                        if(code=="LK-E5"&&locale=="vi"&&n==reader.recipeStart){
                            foreach(int target in new[]{1,2,0}){
                                int expected=expectedReaderSizes[target];
                                seenTag=false;
                                yield return ResizeReader(target);
                                Verify(styleError==null,key+" "+styleError);
                                Verify(seenTag&&reader.id==id&&reader.at==reader.recipeStart&&shown==reader.at&&shownSize==expected&&
                                    reader.parts[shown].Length>0&&card.recipe.StartsWith(reader.parts[shown],StringComparison.Ordinal),
                                    key+" keep recipe at size "+expected);
                                Snap(key+"-resize-"+expected,true);
                                resized++;
                            }
                        }
                    }
                    yield return Press("Đọc toàn bộ",0);
                    yield return Frames(3);
                    Verify(styleError==null,key+" "+styleError);
                    Verify(overlay==Overlay.Inspect&&inspectId==id&&seenBody&&seenRecipe,key+" detail");
                    Snap(key+"-detail",true);
                    ClosePopup();
                }
                Verify(resized==expectedReaderSizes.Length,"reader size changes on LK-E5 "+resized);
            }finally{
                G.Drawn=null;G.Probe=noPointer;GUIReset();profile.readerScale=originalScale;DuelLanguage.Select(original);
            }
        }
    }
}

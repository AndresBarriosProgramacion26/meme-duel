using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static MemeDuel.G;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        void VerifyMessageLanguage(string code,SortedSet<string> log)
        {
            if(!DuelLanguage.Native){
                foreach(string text in new[]{"Xoay 360°","Dừng xoay","Dùng trọn bộ","Theo bộ","Sân của bạn","Bộ sân",
                    "Đang dùng trọn bộ","Thử bệ","Dùng riêng linh thú","Góc trên sân","Góc mặc định","Ban đầu"})
                    Verify(DuelLanguage.Exact(text)!=text,code+" • wardrobe "+text);
                foreach(string name in DuelStage.Names){
                    string pick="CHỌN "+name.ToUpperInvariant(),saved="Đã chọn "+name+".";
                    Verify(DuelLanguage.Exact(pick)!=pick&&DuelLanguage.Exact(saved)!=saved,code+" • mate "+name);
                }
            }
            foreach(var item in db.cards){
                string name=item.Name;
                Verify(DuelLanguage.Display(name)==name,code+" • card name "+item.original.code);
                foreach(var raw in new[]{"Triệu hồi • "+name,name+" • 1800 công","Bị phá • "+name}){
                    string value=DuelLanguage.Display(raw);
                    Verify(value.Contains(name)&&(DuelLanguage.Native?value==raw:value!=raw),
                           code+" • "+raw+" => "+value);
                }
                if(!DuelLanguage.Native){
                    Verify(string.IsNullOrEmpty(item.text)||DuelLanguage.Exact(item.text)!=item.text,code+" • effect "+item.original.code);
                    Verify(string.IsNullOrEmpty(item.recipe)||DuelLanguage.Exact(item.recipe)!=item.recipe,code+" • recipe "+item.original.code);
                }
            }
            const string custom="Đồng bộ {0} • Test";
            foreach(string source in new[]{
                "Trả 800 LP","Đã dùng 2 nguyên liệu.","Loại Mèo Cau Có khỏi mộ để gọi đặc biệt.",
                "Lượt 23 • Rút bài","Chọn lá bỏ xuống mộ để còn 6 lá trên tay","Úp 1 quái ở thế thủ",
                "Mắt xích 2   /   Bị chặn","Bạn đánh trực tiếp từ ô quái 2 với 2200 công.",
                "Đối thủ đánh trực tiếp từ ô chung phải với 2400 công.","Thang 3 • Mèo Cau Có",
                "Triệu hồi • Mèo Cau Có","Mèo Cau Có • 1800 công","Mèo Cau Có đã về tay địch.",
                "Có 1.800 công. Bị phá lần đầu sẽ về bộ phụ.","Có 1.800 công. Khi đánh, tung 3 xu để tăng công.",
                "Vào sân với 2.000 công, 1.800 thủ. Rút 2 lá.","So 7.800 LP của bạn với 6.500 LP của địch.",
                "Mặt sấp. Rút 2 lá và mất 500 LP.","Xúc xắc • 5","3 mặt ngửa • +900 công","Xúc xắc ra 4, rút 1 lá.",
                "Nước 7     /     Mã bàn  A113 52F0","Bước 8 • Nước đi không còn hợp lệ.",
                "Mở bộ khác sẽ bỏ thay đổi chưa lưu trong “"+custom+"”."
            }){
                string value=DuelLanguage.Display(source);
                log.Add(code+"\t"+source+"\t"+value);
                Verify(DuelLanguage.Native?source==value:source!=value,code+" • "+source);
                foreach(string raw in new[]{"Mèo Cau Có","A113 52F0",custom})
                    Verify(!source.Contains(raw)||value.Contains(raw),code+" • verbatim "+value);
                if(!DuelLanguage.Native){
                    foreach(string token in new[]{"ô chung","ô quái","hàng sau","công.","Vào sân","công,","thủ.","Bị chặn","Nước đi","Mặt sấp","Đối thủ","Mã bàn"})
                        Verify(!value.Contains(token),code+" • "+value);
                }
                if(code=="en"&&source.StartsWith("Nước 7"))Verify(value.StartsWith("Move 7"),"water vs. move");
            }
        }

        IEnumerator LanguageTest()
        {
            Verify(page==Place.Home,"language landing");
            Verify(!DuelLanguage.Select("../unknown")&&DuelLanguage.Native,"invalid locale fallback");
            yield return Press("Ngôn ngữ");
            Snap("languages");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.None&&DuelLanguage.Native,"cancel language choice");
            var messages=new SortedSet<string>(StringComparer.Ordinal);
            var results=new SortedSet<string>(StringComparer.Ordinal);
            var seenText=new SortedSet<string>(StringComparer.Ordinal);
            var measurement=new GUIContent();
            string context="";
            G.Drawn=(source,rendered,area,style)=>{
                if(area.yMax<=0||area.yMin>=900||area.xMax<=0||area.xMin>=1600||string.IsNullOrWhiteSpace(source))return;
                string row=DuelLanguage.Code+"\t"+context+"\t"+source.Replace("\n"," ")+"\t"+rendered.Replace("\n"," ");
                if(source.Length>1)seenText.Add(row);
                measurement.text=rendered;
                bool wrap=style.wordWrap;
                float available=wrap?area.height:area.width;
                float needed=wrap?style.CalcHeight(measurement,area.width):style.CalcSize(measurement).x;
                if(needed>available+1.5f)results.Add(row+"\t"+style.fontSize+"\t"+Mathf.CeilToInt(needed)+" / "+Mathf.FloorToInt(available));
            };
            try{
                for(int i=1;i<=DuelLanguage.Codes.Length;i++){
                    string code=DuelLanguage.Codes[i%DuelLanguage.Codes.Length];
                    context="home";
                    yield return Press("Ngôn ngữ");
                    yield return Press("locale/"+code);
                    Verify(DuelLanguage.Code==code&&profile.language==code&&overlay==Overlay.None,"changed "+code);
                    Verify(ReadProfile().language==code,"persisted "+code);
                    if(!DuelLanguage.Native)Verify(DuelLanguage.LabelCount>450&&DuelLanguage.Display("Ngôn ngữ")!="Ngôn ngữ","loaded "+code);
                    VerifyMessageLanguage(code,messages);
                    Snap("home-"+code,true);
                    context="options";
                    yield return Press("Cài đặt");
                    Snap("options-"+code,true);
                    yield return Press("Ngôn ngữ");
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.Options,"options return "+code);
                    yield return Press("Đã xong");
                    context="dress";
                    yield return Press("Linh thú");
                    yield return Press("Xem thử sân");
                    yield return TrialStyle(FieldName(2),true);
                    yield return TrialStyle(FieldName(3),false);
                    yield return Frames(2);Snap("fields-"+code,true);
                    context="diorama";
                    yield return Press("Xem gần");
                    yield return Frames(2);Snap("diorama-"+code,true);
                    yield return Press("Trở về sân");
                    yield return Press("Quay lại");
                    Home();yield return Drawn;
                    context="academy";
                    yield return Press("HƯỚNG DẪN CHƠI");
                    Verify(book.lessons.Length==15&&page==Place.Guided,"academy "+code);
                    var lesson=book.lessons[studyPick];
                    Verify(DuelLanguage.Native||DuelLanguage.Display(lesson.question)!=lesson.question,"localized lesson "+code);
                    Snap("lesson-"+code,true);
                    yield return Press("Danh sách bài");
                    Verify(page==Place.Academy,"lesson list "+code);
                    Snap("academy-"+code,true);
                    yield return Press("Về sảnh");
                    context="chain";
                    yield return TranslatedChain(code);
                    context="table";
                    yield return DragSetup("duo",0);
                    context="roster";
                    ViewStartingList();
                    yield return Frames(3);
                    Verify(overlay==Overlay.Roster&&members.Count>0,"translated initial deck "+code);
                    Snap("roster-"+code,true);
                    ClosePopup();yield return Drawn;
                    context="reader";
                    Inspect(db.Id("MM-E1"));
                    yield return Frames(3);
                    Snap("reader-"+code,true);
                    ClosePopup();
                    yield return Drawn;
                    context="table";
                    var start=CardPoint(0);
                    var dst=stage.Bounds(stage.Find(Zone.Unit,0,1)).center;
                    yield return DragEvent(CardPointer.Press,start);
                    yield return DragEvent(CardPointer.Release,dst);
                    context="drop";
                    Verify(Board.rev==0&&Offered("summon",true)>=0,"guard option in "+code);
                    Snap("drop-"+code,true);
                    yield return DragEvent(CardPointer.Cancel,dst);
                    context="table";
                    yield return DragEvent(CardPointer.Press,start);
                    yield return DragEvent(CardPointer.Release,start);
                    Verify(hasChoice&&picked>=0&&Board.rev==0,"tap in "+code);
                    Snap("tap-"+code,true);
                    int guard=methods.FindIndex(m=>Board.actions[m.choices[0]].guard);
                    var button=controls.FindLast(c=>c.label==VerbLabel(methods[guard].choices[0])).rect;
                    yield return DragEvent(CardPointer.Press,button.center);
                    yield return DragEvent(CardPointer.Move,dst);
                    Snap("drag-"+code,true);
                    yield return DragEvent(CardPointer.Release,dst);
                    Verify(Board.rev==1&&Board.sides[0].units[1].hidden,"mixed input in "+code);
                    stage.CancelScene();Probe=noPointer;
                    yield return Drawn;
                    context="pause";
                    Pop(Overlay.Pause);
                    yield return Drawn;
                    yield return Press("Cài đặt");
                    yield return Press("Ngôn ngữ");
                    yield return Press("locale/"+code);
                    yield return Press("Đã xong");
                    Verify(overlay==Overlay.Pause&&Board.rev==1,"pause history "+code);
                    ClosePopup();Home();
                    yield return Drawn;
                    context="shared";
                    yield return Scenario("brainrot","ai-hoi",2466,1,5);
                    var shared=stage.Bounds(stage.Find(Zone.Unit,0,6)).center;
                    yield return DragEvent(CardPointer.Press,CardPoint(1));
                    yield return DragEvent(CardPointer.Release,shared);
                    Verify(pendingDrop!=null&&pendingDrop.pairByMonster,"paired fusion in "+code);
                    yield return Frames(2);
                    Snap("fusion-"+code,true);
                    yield return DragEvent(CardPointer.Cancel,shared);
                    Home();yield return Drawn;
                    context="status";
                    yield return DragSetup("chapter1",3);
                    OpenStatus();
                    yield return Frames(3);
                    Verify(overlay==Overlay.Status&&statusUnits.Count>0,"translated field status "+code);
                    Snap("status-"+code,true);
                    ClosePopup();
                    context="journal";
                    OpenLog();
                    yield return Frames(3);
                    Snap("journal-"+code,true);
                    ClosePopup();Home();
                    yield return Drawn;
                }
                Verify(results.Count==0,"text overflow in "+results.Count+" labels, see overflow.tsv");
            }finally{
                G.Drawn=null;
                File.WriteAllLines(Path.Combine(audit,"messages.tsv"),messages);
                File.WriteAllLines(Path.Combine(audit,"labels.tsv"),seenText);
                File.WriteAllLines(Path.Combine(audit,"overflow.tsv"),results);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        internal int CurrentReaderScale { get; set; }
    }

    internal sealed partial class DuelClient
    {
        // Measure after localization. A page ends on a complete line and concatenating
        // the pages recovers every character of the rules, including the last clause.
        const float ReaderWidth=256,ReaderHeight=210;
        internal sealed class RulesPages
        {
            readonly float width,height;
            public RulesPages(float width=ReaderWidth,float height=ReaderHeight)
            {
                this.width=width;
                this.height=height;
            }
            public readonly List<string> parts=new List<string>();
            readonly GUIContent measure=new GUIContent();
            public int id=-1,language=-1,recipeStart=0,at;
            public int size {get;private set;}
            public void Load(int cardId,Entry card,int scale)
            {
                int nextSize=ReaderPointSize(scale);
                bool same=id==cardId&&language==DuelLanguage.Current;
                if(same&&size==nextSize)return;
                // Keep the first character of the current page in view after resizing.
                int offset=0;
                if(same)for(int n=0;n<at;n++)offset+=parts[n].Length;
                language=DuelLanguage.Current;id=cardId;size=nextSize;parts.Clear();at=0;
                Append(DuelLanguage.Exact(card.text));
                recipeStart=parts.Count;
                if(!string.IsNullOrWhiteSpace(card.recipe))Append(DuelLanguage.Exact(card.recipe));
                if(parts.Count==0)parts.Add("");
                while(at+1<parts.Count&&offset>=parts[at].Length){
                    offset-=parts[at].Length;
                    at++;
                }
            }
            bool Fits(string text)
            {
                // Measure precisely what ReadOnBoard will draw. A page may use
                // a different font from the complete localized effect.
                measure.text=text;
                var style=TextStyle(size,Face.Plain,TextAnchor.UpperLeft,true,DuelLanguage.Script(text));
                return style.CalcHeight(measure,width)<=height-2;
            }
            void Append(string s)
            {
                while(s.Length>0){
                    if(Fits(s)){parts.Add(s);break;}
                    int lo=1,hi=s.Length;
                    while(hi>lo+1){
                        int mid=(lo+hi)/2;
                        if(char.IsHighSurrogate(s[mid-1]))mid=mid+1<hi?mid+1:mid-1;
                        if(mid<=lo)break;
                        if(Fits(s.Substring(0,mid)))lo=mid;else hi=mid;
                    }
                    int fit=lo;
                    int boundary=s.LastIndexOfAny(Stops,lo-1);
                    // A thousands separator belongs to its number (e.g. 1.700 ATK).
                    while(boundary>0&&s[boundary]=='.'&&char.IsDigit(s[boundary-1])&&
                          boundary+1<s.Length&&char.IsDigit(s[boundary+1]))
                        boundary=s.LastIndexOfAny(Stops,boundary-1);
                    if(boundary>=lo*2/3)lo=boundary+1;
                    else {
                        int word=s.LastIndexOf(' ',lo-1);
                        if(word>=lo*2/3)lo=word+1;
                    }
                    while(lo<fit&&s[lo]==' ')lo++;
                    // Cutting at punctuation or adding a trailing space can
                    // change Unity's wrapping. Validate the final slice too.
                    int min=char.IsSurrogatePair(s,0)?2:1;
                    lo=Math.Max(min,lo);
                    if(lo>min&&char.IsHighSurrogate(s[lo-1]))lo--;
                    while(lo>min&&!Fits(s.Substring(0,lo))){
                        int word=s.LastIndexOf(' ',lo-2);
                        lo=word>=lo*2/3?word+1:lo-1;
                        if(lo>min&&char.IsHighSurrogate(s[lo-1]))lo--;
                    }
                    parts.Add(s.Substring(0,lo));s=s.Substring(lo);
                }
            }
            static readonly char[] Stops={'.','!','?','。','！','？','\n'};
        }
        // Inspecting a possible target must not advance or rewind the selected
        // card's page. The two views never share a live command or a click target.
        readonly RulesPages reader=new RulesPages(),previewPages=new RulesPages();
        static Rect ReaderFrame=>R(18,82,284,411);
        Board readerBoard;
        (Zone zone,int side,int index,int id,bool aiming,bool hint) readerSelection;
        (int id,int unit,int side) preview=(-2,-1,0);
        float previewUntil,approachUntil,previousPointerX;
        int pointedUnit=-1,pointedSide;
        bool OverEffectReader=>!isReview&&ReaderFrame.Contains(Mouse)&&
            (selectedId>=0||Board.chain.Length>0||readerBoard==Board&&preview.id>=0);

        // -2 is empty space, -1 is a concealed card. A concealed card must
        // never inherit the face or live stats of the last visible card.
        void PointAtCard(int id,int unit=-1,int side=0)
        {
            cardUnderPointer=id;
            pointedUnit=unit;
            pointedSide=side;
        }
        void PointAtStation(Station s)
        {
            // The travelling mesh may still belong to the last observation.
            // Read only the face visible in the current player's projection.
            var owner=Board.sides[s.side];
            int id=s.zone switch{
                Zone.Unit=>owner.units[s.index].id,
                Zone.Back=>owner.supports[s.index].id,
                Zone.Ground=>owner.ground,
                Zone.Grave when owner.grave.Length>0=>owner.grave[owner.grave.Length-1],
                Zone.Extra when owner.high.Length>0=>owner.high[owner.high.Length-1],
                _=>-1
            };
            if(id<0||id!=s.id||s.side!=0&&s.concealed&&!s.shown)PointAtCard(-1);
            else PointAtCard(id,s.zone==Zone.Unit?s.index:-1,s.side);
        }
        void PointAtTarget(int action)
        {
            var a=Board.actions[action];
            var owner=Board.sides[a.side];
            switch(Aim(action)){
                case Target.Unit:
                    var unit=owner.units[a.to];
                    PointAtCard(a.side!=0&&unit.hidden?-1:unit.id,a.to,a.side);
                    break;
                case Target.Hand:PointAtCard(a.side==0?owner.hand[a.to]:-1);break;
                case Target.Grave:PointAtCard(owner.grave[a.to]);break;
                case Target.Support:
                    var support=owner.supports[a.to];
                    PointAtCard(a.side!=0&&support.hidden&&!support.exposed?-1:support.id);
                    break;
                case Target.Ground:PointAtCard(owner.ground);break;
                case Target.Overlay:PointAtCard(owner.units[a.from].overlay[a.to]);break;
            }
        }
        void ShowBoardRules()
        {
            var selection=(selectedZone,selectedSide,selectedIndex,selectedId,choosingTarget,isHint);
            if(readerBoard!=Board||readerSelection!=selection){
                if(readerBoard!=Board||readerSelection.zone!=selectedZone||
                   readerSelection.index!=selectedIndex||readerSelection.side!=selectedSide)reader.at=0;
                readerBoard=Board;readerSelection=selection;
                preview=(-2,-1,0);approachUntil=0;
                previewPages.at=0;
            }
            bool reading=ReaderFrame.Contains(Mouse);
            if(!Block&&overlay==Overlay.None&&(selectedId<0||selectedZone!=Zone.None)){
                bool selected=cardUnderPointer==selectedId&&selectedId>=0&&
                    (selectedZone==Zone.Unit?selectedIndex==pointedUnit&&selectedSide==pointedSide:pointedUnit<0);
                // A path from the action list on the right to the reader on the
                // left often crosses several other cards. Keep the original page
                // while moving left, then switch as soon as the pointer settles.
                // Paging within the reader is not a new approach. Returning
                // to the board must restore the pinned face on the first frame.
                if(Mouse.x<=ReaderFrame.xMax||Mouse.x>previousPointerX+2f)approachUntil=0;
                else if(preview.id>=0&&Mouse.x<previousPointerX-2f)approachUntil=uiTime+.10f;
                previousPointerX=Mouse.x;
                if(!reading&&(Consumed||Event.current.type==EventType.MouseDown)){
                    preview=(-2,-1,0);
                }else if(preview.id>=0&&(reading||uiTime<approachUntil)){
                    previewUntil=uiTime+1f;
                }else if(cardUnderPointer==-1||selected){
                    preview=(-2,-1,0);
                }else if(cardUnderPointer>=0){
                    preview=(cardUnderPointer,pointedUnit,pointedSide);
                    previewUntil=uiTime+1f;
                }else if(uiTime>=previewUntil||InsideCommands)preview=(-2,-1,0);
            }
            if(preview.id>=0&&cardUnderPointer!=-1)ReadOnBoard(preview.id,false,preview.unit,preview.side,previewPages);
            else if(selectedId>=0)ReadOnBoard(selectedId,true);
            else if(Board.chain.Length>0){
                var link=Board.chain[Board.chain.Length-1];
                ReadOnBoard(link.id,false,link.verb=="attack"?link.from:-1,link.side);
            }else ContextTips();
        }
        static string RuleTag(Entry c)
        {
            if(c.kind=="trap")return "Đáp trả khi đủ điều kiện";
            if(c.kind!="monster")return "HIỆU ỨNG";
            if(c.skill=="Plain")return "Quái không có hiệu ứng";
            return c.route=="Relay"||c.route=="Chase"||c.route=="Returnee"||c.style=="xyz"?
                "HIỆU ỨNG":"Tự áp dụng";
        }
        void ReadOnBoard(int id,bool pinned,int unitIndex=-1,int owner=0,RulesPages pages=null)
        {
            if(id<0)return;
            var c=db.cards[id];
            pages??=reader;
            pages.Load(id,c,profile.readerScale);
            bool many=pages.parts.Count>1;
            var frame=ReaderFrame;
            if(many)pages.at=Scroll(frame,pages.at,pages.parts.Count);
            var tone=c.kind=="trap"?C(0xff96c8):c.kind=="spell"?Mint:Sun;
            Border(frame,C(0x080f29,.985f),pinned?Alpha(tone,.78f):Thin,13,pinned?2:1);
            var thumb=R(32,96,58,93);
            prints.DrawFace(thumb,id,5);
            if(Hit(thumb,"Phóng to")){Inspect(id);return;}
            Text(R(103,92,183,50),c.Name,20,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
            string rank=c.style=="link"?"LINK":c.style=="xyz"?DuelLanguage.Exact("Hạng"):DuelLanguage.Exact("Cấp");
            string type=c.style=="quickplay"?"Phép nhanh":c.style=="counter"?"Bẫy phản công":c.Kind;
            string desc=DuelLanguage.Exact(type)+"  ·  "+(c.kind=="monster"?rank+" "+c.level:
                DuelLanguage.Exact("Tốc độ")+" "+c.speed);
            Text(R(103,141,183,23),desc,15,tone,Face.Bold,TextAnchor.MiddleLeft,false,12,true);
            string status=null;
            if(c.kind=="monster"){
                int atk=c.atk,def=c.def;
                int index=pinned?(selectedZone==Zone.Unit?selectedIndex:-1):unitIndex;
                int side=pinned?selectedSide:owner;
                if((uint)side<Board.sides.Length&&(uint)index<Board.sides[side].units.Length&&Board.sides[side].units[index].id==id){
                    var unit=Board.sides[side].units[index];atk=unit.atk;def=unit.def;
                    status=unit.hidden?"Lá úp":unit.muted?"KHÓA":null;
                }
                Text(R(103,164,181,28),"ATK "+atk+(c.style=="link"?"":"   DEF "+def),16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,14,true);
            }else Text(R(103,165,181,25),c.role,16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,13);
            Box(R(32,201,256,1),Thin);
            bool condition=pages.at>=pages.recipeStart;
            string tag=condition?"Triệu hồi và quy tắc":status??RuleTag(c);
            Text(R(32,205,256,26),tag,15,condition?Sun:status!=null?Rose:Mint,Face.Bold,TextAnchor.MiddleLeft,false,12);
            Text(R(32,233,ReaderWidth,ReaderHeight),pages.parts[pages.at],pages.size,Ivory,
                Face.Plain,TextAnchor.UpperLeft,true,0,true);
            if(many)pages.at=G.Page(R(29,441,126,40),pages.at,pages.parts.Count);
            if(Button(many?R(162,441,129,40):R(30,441,260,40),"Đọc toàn bộ",null,true,16)||
               Hit(frame,null,true,1))Inspect(id);
        }
    }
}

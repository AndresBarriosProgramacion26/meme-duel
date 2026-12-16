using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal enum Face { Plain, Bold, Smash, Number, Count }
    internal static class G
    {
        static readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        static readonly Dictionary<string,Texture2D> tiles=new Dictionary<string,Texture2D>();
        static Font[] fonts;
        static readonly Font[] scripts=new Font[6];
        static readonly string[] regions={"","","JP","KR","SC","TC"};
        public static Action<string,string,Rect,GUIStyle> Drawn;
        static Matrix4x4 save;
        public static Vector2 Mouse {get;private set;}
        public static float Scale {get;private set;}
        public static bool Block;
        public static bool Consumed {get;private set;}
        public static Vector2? Probe;
        public static bool ProbeClick;
        public static Action Touch;
        public static Action<string,Rect> Inspected;
        public static readonly Color Panel=C(0x0d193c,.968f),Thin=C(0x97b2ff,.22f),Mute=C(0xabbde6),Card=C(0x1a2b54);
        public static readonly Vector2 Size=new Vector2(1600,900);
        public static Rect R(float x,float y,float w,float h)=>new Rect(x,y,w,h);
        public static Rect Inset(Rect r,float delta)=>R(r.x+delta,r.y+delta,r.width-2*delta,r.height-2*delta);
        public static void Begin()
        {
            if(fonts==null)fonts=new[]{Font("BeVietnamPro-Medium"),Font("BeVietnamPro-ExtraBold"),
                Font("BeVietnamPro-BlackItalic"),Font("BarlowCondensed-BlackItalic"),Font("BarlowCondensed-ExtraBold")};
            save=GUI.matrix;
            Scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            float dx=(Screen.width-1600*Scale)*.5f,dy=(Screen.height-900*Scale)*.5f;
            GUI.matrix=Matrix4x4.TRS(new Vector3(dx,dy,0),Quaternion.identity,Vector3.one*Scale);
            Mouse=Probe??Event.current.mousePosition;
            Consumed=Block=false;
            GUI.color=Color.white;
            GUI.contentColor=Color.white;
        }
        public static void End()
        {
            if(ProbeClick&&Event.current.type==EventType.Repaint)ProbeClick=false;
            Box(R(-3200,0,3200,900),Color.black);Box(R(1600,0,3200,900),Color.black);
            Box(R(-3200,-3000,8000,3000),Color.black);Box(R(-3200,900,8000,3000),Color.black);
            GUI.matrix=save;
            GUI.color=GUI.contentColor=Color.white;
        }
        static Font Font(string file)=>Resources.Load<Font>("GameArt/"+file);
        public static Texture2D Tile(string id)
        {
            if(!tiles.TryGetValue(id,out var tex)){
                tex=Resources.Load<Texture2D>("GameArt/"+id);
                if(tex==null)throw new InvalidOperationException("Thiếu hình "+id);
                tiles.Add(id,tex);
            }
            return tex;
        }
        public static GUIStyle TextStyle(int size,Face f,TextAnchor align,bool wrap,int script=0)
        {
            int key=(script<<20)+(size<<9)+((int)f<<5)+((int)align<<1)+(wrap?1:0);
            if(!styles.TryGetValue(key,out var style)){
                if(script>0&&!scripts[script])scripts[script]=Font("MemeDuelSans"+regions[script]);
                Font selected=script>0&&scripts[script]?scripts[script]:fonts[(int)f];
                style=new GUIStyle(GUI.skin.label){
                    font=selected,fontSize=size,fontStyle=script>0&&f!=Face.Plain?FontStyle.Bold:FontStyle.Normal,
                    wordWrap=wrap,clipping=TextClipping.Clip,richText=false,
                    alignment=align,padding=new RectOffset(),margin=new RectOffset(),
                    contentOffset=Vector2.zero
                };
                style.normal.textColor=Color.white;
                styles.Add(key,style);
            }
            return style;
        }
        static readonly GUIContent copy=new GUIContent();
        public static float Width(string text,int px,Face face=Face.Plain)
        {
            copy.text=DuelLanguage.Display(text);
            return TextStyle(px,face,TextAnchor.MiddleLeft,false,DuelLanguage.Script(copy.text)).CalcSize(copy).x;
        }
        public static GUIStyle FitText(Rect r,GUIContent content,int size,Face font,TextAnchor anchor,bool wrap,int minSize)
        {
            int script=DuelLanguage.Script(content.text);
            var style=TextStyle(size,font,anchor,wrap,script);
            if(minSize>0){
                while(size>minSize&&(wrap?style.CalcHeight(content,r.width)>r.height-2:
                      style.CalcSize(content).x>r.width-3))
                    style=TextStyle(--size,font,anchor,wrap,script);
            }
            return style;
        }
        public static void Text(Rect r,string text,int size,Color color,Face font=Face.Plain,
                                TextAnchor anchor=TextAnchor.MiddleLeft,bool wrap=false,int minSize=0,bool verbatim=false)
        {
            if(string.IsNullOrEmpty(text)||Event.current.type!=EventType.Repaint)return;
            string source=text;
            if(!verbatim)text=DuelLanguage.Display(text);
            copy.text=text;
            if(!DuelLanguage.Native&&text!=source&&!verbatim)
                minSize=Math.Min(minSize>0?minSize:size,Mathf.Clamp(size*2/3,11,16));
            var style=FitText(r,copy,size,font,anchor,wrap,minSize);
            GUI.color=color;
            GUI.Label(r,copy,style);
            Drawn?.Invoke(source,text,r,style);
            GUI.color=Color.white;
        }
        // Narrow summaries have an adjacent detail action. Keep complete lines
        // visible and signal an excerpt instead of cutting the first or last row.
        public static void SummaryText(Rect r,string text,int px,Color color)
        {
            if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(text))return;
            text=DuelLanguage.Display(text);
            var style=TextStyle(px,Face.Plain,TextAnchor.MiddleLeft,true,DuelLanguage.Script(text));
            copy.text=text;
            if(style.CalcHeight(copy,r.width)>r.height-2){
                int lo=0,hi=text.Length;
                while(hi-lo>1){
                    int n=(lo+hi)/2;
                    copy.text=text.Substring(0,n)+"…";
                    if(style.CalcHeight(copy,r.width)<=r.height-2)lo=n;else hi=n;
                }
                int edge=text.LastIndexOf(' ',lo);
                if(edge>lo*2/3)lo=edge;
                if(lo>0&&char.IsHighSurrogate(text[lo-1]))lo--;
                text=text.Substring(0,lo).TrimEnd()+"…";
            }
            Text(r,text,px,color,Face.Plain,TextAnchor.MiddleLeft,true,0,true);
        }
        public static void Mid(Rect r,string text,int px,Color c,Face f=Face.Bold,int min=0)=>Text(r,text,px,c,f,TextAnchor.MiddleCenter,false,min);
        public static void Right(Rect r,string text,int px,Color c,Face f=Face.Bold,int min=0)=>Text(r,text,px,c,f,TextAnchor.MiddleRight,false,min);
        public static void Para(Rect r,string text,int px,Color c,Face f=Face.Plain,int min=0)=>Text(r,text,px,c,f,TextAnchor.UpperLeft,true,min);
        public static void Box(Rect r,Color color,float radius=0)
        {
            if(Event.current.type!=EventType.Repaint||r.width<=0||r.height<=0)return;
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        public static void Border(Rect r,Color fill,Color line,float radius=10,float weight=1)
        {
            Box(r,line,radius);
            Box(Inset(r,weight),fill,Mathf.Max(0,radius-weight));
        }
        public static void Picture(Rect r,Texture tex,Color? tint=null,float radius=0)
        {
            if(Event.current.type==EventType.Repaint && tex)
                GUI.DrawTexture(r,tex,ScaleMode.StretchToFill,true,0,tint??Color.white,0,radius);
        }
        // Compose the pivot in the same 1600x900 UI space even on letterboxed screens.
        public static void Rotate(float angle,Vector2 pivot)
        {
            var p=(Vector3)pivot;
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-p);
        }
        public static void Line(float x1,float y1,float x2,float y2,Color color,float width=2)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var v=new Vector2(x2-x1,y2-y1);
            if(v.sqrMagnitude<.001f)return;
            var old=GUI.matrix;
            G.Rotate(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,new Vector2(x1,y1));
            Box(R(x1,y1-width*.5f,v.magnitude,width),color);
            GUI.matrix=old;
        }
        public static void Chevron(Vector2 center,float sign,Color c,float size=7)
        {
            float x=center.x,y=center.y,s=sign*size;
            Line(x-s*.52f,y-size,x+s*.46f,y+.6f,c,3.4f);
            Line(x+s*.46f,y-.6f,x-s*.52f,y+size,c,3.4f);
        }
        public static void Racing(float x,float y,float h,Color c,int count=3)
        {
            for(int j=0;j<count;j++){
                float offset=h*.69f*j;
                Line(x+offset,y+h,x+offset+h*.44f,y,Alpha(c,c.a*(1-.21f*j)),h*.4f);
            }
        }
        public static void Diamond(float x,float y,float size,Color c)
        {
            var old=GUI.matrix;
            G.Rotate(45,new Vector2(x,y));
            Box(R(x-size*.5f,y-size*.5f,size,size),c);
            GUI.matrix=old;
        }
        public static bool Inside=>Mouse.x>=0&&Mouse.y>=0&&Mouse.x<Size.x&&Mouse.y<Size.y;
        public static bool Hot(Rect r)=>!Block&&Inside&&r.Contains(Mouse);
        public static void ConsumePointer()=>Consumed=true;
        public static bool Hit(Rect r,string note=null,bool quiet=false,int button=0)
        {
            if(note!=null && !Block && Event.current.type==EventType.Repaint)Inspected?.Invoke(note,r);
            var e=Event.current;
            bool click=Probe.HasValue?ProbeClick&&e.type==EventType.Repaint&&button==0:
                e.type==EventType.MouseDown&&e.button==button;
            if(!click||Consumed||!Hot(r))return false;
            Consumed=true;
            if(!Probe.HasValue)e.Use();else ProbeClick=false;
            GUI.FocusControl(null);
            if(!quiet)Touch?.Invoke();
            return true;
        }
        public static bool Button(Rect r,string label,Color? key=null,bool enabled=true,int size=17,bool arrow=false)
        {
            var target=r;
            bool hot=enabled&&Hot(r);
            if(hot)r.y-=2;
            Color b=key??Card;
            if(!enabled)b=C(0x18264b);
            else if(hot)b=Color.Lerp(b,Color.white,key.HasValue?.24f:.09f);
            Color c=enabled?key.HasValue?Ink:Ivory:Mute;
            Box(new Rect(r.x,r.y+4,r.width,r.height),C(0x000724,.68f),9);
            Border(r,b,hot?Ivory:key??C(0x3b5380),9,hot?2:1);
            if(arrow){
                Text(R(r.x+19,r.y+1,r.width-51,r.height),label,size,c,Face.Smash,TextAnchor.MiddleLeft,false,13);
                Chevron(new Vector2(r.xMax-26,r.center.y),1,c,Mathf.Min(r.height*.16f,10));
            }else Mid(Inset(r,3),label,size,c,key.HasValue&&size>=20?Face.Smash:Face.Bold,12);
            return enabled&&Hit(target,label);
        }
        public static bool Tab(Rect r,string label,bool selected)
        {
            bool hot=Hot(r);
            Box(r,selected?C(0x163d53):hot?C(0x21335a):C(0x111f41),6);
            if(selected)Box(R(r.x+4,r.yMax-3,r.width-8,3),Mint);
            Mid(Inset(r,2),label,16,selected?Mint:hot?Ivory:Pale,Face.Bold,11);
            return Hit(r,label);
        }
        public static bool Arrow(Rect r,int side,bool enabled=true)
        {
            bool hot=enabled&&Hot(r);
            Border(r,hot?C(0x24426a):Card,hot?Mint:Thin,8);
            Chevron(r.center,side,enabled?Ivory:Steel);
            return enabled&&Hit(r,side>0?"Sau":"Trước");
        }
        public static int Page(Rect r,int page,int count)
        {
            var key=R(r.x,r.y,r.height,r.height);
            if(Arrow(key,-1,page>0))return page-1;
            key.x=r.xMax-r.height;
            if(Arrow(key,1,page+1<count))return page+1;
            Mid(R(r.x+r.height,r.y,r.width-2*r.height,r.height),(page+1)+" / "+Math.Max(1,count),16,Pale);
            return page;
        }
        public static int Scroll(Rect r,int page,int count)
        {
            var e=Event.current;
            if(Hot(r)&&e.type==EventType.ScrollWheel){
                int change=Math.Sign(e.delta.y);e.Use();
                return Mathf.Clamp(page+change,0,Mathf.Max(0,count-1));
            }
            return page;
        }
    }
}

using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        const float SealLength=9.65f;
        static readonly string[] marks={"X1","X2","X3","X4","X5","X6"};
        static readonly int[] gems={0xffec54,0x39ffb7,0x42caff,0xff8753,0xff548d,0xffcd21};
        readonly int[] sealIds=new int[6];
        Material festival;
        SealSource selection;
        public SealSource Selection
        {
            get=>selection;
            set{selection=value;ClipUnavailable=false;}
        }
        public bool ClipUnavailable{get;private set;}
        // A rejected draft or an old decoder must not invalidate a later choice.
        internal void CheckSelectedClip(SealSource checkedClip,bool available)
        {
            if(checkedClip!=null&&checkedClip==selection)ClipUnavailable=!available;
        }
        public bool PrintsOnly{get;set;}
        SealVideo footage;
        internal AudioSource ClipOutput=>footage?.Output;
        public void MixClip(float gain)=>footage?.SetGain(OutroTime,gain);
        bool clinched;
        public bool SealHasFilm=>footage!=null&&footage.Ready;
        long previousFrame;
        public int SealFilmFrames{get;private set;}
        public int SealFilmChanges{get;private set;}
        public int VisibleSeals{get;private set;}
        public double SealSourceHit{get;private set;}
        public long SealSourceFrame{get;private set;}
        public float SealFirstFilm{get;private set;}
        public float SealClosestHit{get;private set;}
        internal Rect SealFilmArea{get;private set;}
        void OpenSeal()
        {
            CloseSeal();
            festival=new Material(Resources.Load<Shader>("Studio/Festival"));
            for(int i=0;i<marks.Length;i++)sealIds[i]=db.Id(marks[i]);
            if(!PrintsOnly){
                footage=new SealVideo(root,CheckSelectedClip);
                footage.Prepare(Selection);
            }
            sound?.BeginSealScore();
            SealSourceFrame=-1;SealSourceHit=-1;SealFirstFilm=-1;SealClosestHit=-1;
            clinched=false;previousFrame=-1;SealFilmChanges=SealFilmFrames=VisibleSeals=0;
        }
        void CloseSeal()
        {
            sealContactFrame=false;SealFilmArea=default;
            sound?.EndSealScore();
            footage?.Dispose();footage=null;
            if(festival)Object.Destroy(festival);
            festival=null;
        }
        void SealBeat()
        {
            float t=OutroTime;
            if(t<8)return;
            if(!clinched){
                clinched=true;sound?.Cue("finishHit");
            }
            Shock(t-8,Shake*1.26f,Vector3.forward);
        }
        // The reveal is a property of the adjudicated win. Draw the same six
        // public designs as the album. Never disclose hand order, hidden slots
        // or any of the winner's other cards, even during remote replays.
        void SealCards(float t,float fade,Color theme)
        {
            float curl=Ease(1.58f,2.04f,t);
            float gather=Ease(2.02f,2.435f,t);
            float heading=(1-Ease(1.61f,1.95f,t))*fade;
            Mid(R(276,71,1048,50),"PHONG ẤN     /     "+(goalView.winner==0?"BÊN BẠN":"ĐỐI THỦ"),21,Alpha(theme,heading));
            Mid(R(190,116,1220,89),"SÁU MẢNH HỢP NHẤT",62,Alpha(Ivory,heading),Face.Smash);
            VisibleSeals=0;
            for(int i=0;i<6;i++){
                float age=t-i*.20f;
                if(age<0)break;
                float x=i-2.5f;
                float toss=EaseOut(age/.47f);
                float side=i%2==0?-1:1;
                float orbit=Tau/6*(i-2.3f)+t*.52f+1.42f*gather;
                var at=Vector2.Lerp(new Vector2(800+x*273,447+side*789),new Vector2(800+x*229,415+8*x*x),toss);
                var flower=origin+new Vector2(Cos(orbit)*395,Sin(orbit)*252);
                at=Vector2.Lerp(at,flower,curl);
                at=Vector2.Lerp(at,origin,gather);
                float tilt=x*2.6f+(1-toss)*70*side+side*(curl*13+gather*85);
                float land=Throb(age,.258f,.463f,.64f);
                float size=(320+27*land-95*curl)*(1-gather*.89f);
                FlatPrint(sealIds[i],FaceRect(at,size),tilt,fade,C(gems[i]),.22f+.78f*land+.7f*gather);
                VisibleSeals|=1<<i;
                float tag=heading*Ease(.25f,.44f,age);
                if(tag<=0)continue;
                var label=Central(new Vector2(800+x*229,664),92,41);
                Border(label,Alpha(Ink,tag),Alpha(C(gems[i]),tag),7);
                Mid(label,marks[i],23,Alpha(C(gems[i]),tag),Face.Bold);
            }
            Mid(R(326,739,948,51),"Đủ 6 mảnh khác nhau trên tay và trên sân ngửa",21,Alpha(Paper,heading));
        }
        void SealName(float t,float fade)
        {
            float a=Ease(2.64f,3.14f,t)*(1-Ease(6.5f,7.17f,t))*fade;
            if(a<.005f)return;
            var at=new Vector2(379-(1-a)*527,396);
            var m=GUI.matrix;
            G.Rotate(-5,at);
            Box(Central(at+new Vector2(-100,-131),336,47),Alpha(Ink,.98f*a),8);
            Mid(Central(at+new Vector2(-100,-131),333,46),"X1   /   PHONG ẤN",20,Alpha(Sun,a));
            var top=at+new Vector2(-23,-49);
            var low=at+new Vector2(20,38);
            Mid(Central(top+new Vector2(6,8),610,115),"VŨ CÔNG",95,Alpha(Ink,a),Face.Smash);
            Mid(Central(low+new Vector2(6,8),652,119),"NGƯỜI BRAZIL",82,Alpha(Ink,a),Face.Smash);
            Mid(Central(top,610,115),"VŨ CÔNG",95,Alpha(Ivory,a),Face.Smash);
            Mid(Central(low,652,119),"NGƯỜI BRAZIL",82,Alpha(Sun,a),Face.Smash);
            for(int i=0;i<6;i++)Box(R(at.x-244+82*i,at.y+110,70,7),Alpha(C(gems[i]),a));
            GUI.matrix=m;
        }
        // Only the rectangular prints move. If a local clip exists, fit the
        // native frame, with neither a crop nor a substitute illustration.
        void SealReveal(float t,float fade,float bass,float split,Vector2 focus)
        {
            float assemble=Ease(2.413f,2.86f,t);
            float frameAlpha=(1-Ease(7.98f,8.17f,t))*fade;
            if(frameAlpha<.01f)return;
            float clipStart=footage?.SceneStart??SealVideo.Earliest;
            float clipEnd=clipStart+(footage?.Length??0);
            float outAt=clipEnd>8.05f?8.01f:clipEnd-.24f;
            float incoming=Mathf.Min(.25f,Mathf.Max(.05f,(clipEnd-clipStart)*.3f));
            float insert=Ease(clipStart+.06f,clipStart+.06f+incoming,t)*(1-Ease(outAt,clipEnd-.01f,t));
            float anticipate=Ease(6.78f,7.73f,t);
            float strike=Ease(7.834f,8.047f,t);
            var film=footage?.Frame(t-clipStart,sound?.ReplaySpeed??1);
            if(!film||film.width<1||film.height<1)insert=0;
            float move=Ease(3.0f,3.57f,t)*(1-Ease(6.25f,7.25f,t));
            for(int i=1;i<6;i++){
                float u=i-3, beat=Throb(t,3.05f+.6f*i,3.24f+.6f*i,3.61f+.6f*i);
                float angle=-1.5f+(i-1)*Tau/5+.236f*t;
                var side=focus+new Vector2(Cos(angle)*311,Sin(angle)*282)*assemble;
                var row=new Vector2(383+111*u,650+6*u*u-beat*24);
                var at=Vector2.Lerp(side,row,move);
                var centre=Vector2.Lerp(focus,at,1-Ease(6.72f,7.69f,t));
                var rect=FaceRect(centre,(175+24*beat)*assemble);
                FlatPrint(sealIds[i],rect,u*(8-4*move)+19*anticipate,frameAlpha,C(gems[i]),.43f+.43f*beat);
            }
            float height=(46+557*assemble+62*split+11*bass-213*anticipate+1210*strike);
            var card=FaceRect(focus,height);
            float bank=-38*(1-assemble)+4*split-22*anticipate+24*strike;
            if(insert<1)FlatPrint(sealIds[0],card,bank,frameAlpha*(1-insert),Sun,.94f);
            if(insert>0){
                var rotation=footage.Rotation;
                var rect=rotation.Fit(Central(focus,794,660),film);
                SealFilmArea=rect;
                Border(Inset(rect,-7),Alpha(Ink,insert),Alpha(Sun,insert),8,3);
                rotation.Draw(rect,film,Alpha(Color.white,insert),4);
                long current=footage.FrameIndex;
                if(SealFirstFilm<0)SealFirstFilm=t;
                if(Mathf.Abs(8-t)<Mathf.Abs(8-SealClosestHit)){
                    SealClosestHit=t;
                    SealSourceHit=footage.SourceTime;
                    SealSourceFrame=footage.FrameIndex;
                }
                if(current>previousFrame)SealFilmChanges++;
                previousFrame=current;
                SealFilmFrames++;
            }
            SealName(t,fade);
        }
        void DrawSeal(float t,float fade,Color theme)
        {
            if(!festival)return;
            float bass=Mathf.Exp(-Mathf.Repeat(t-3.2f,.4f)*11.4f);
            float punch=Throb(t,7.91f,8.023f,8.44f);
            float split=Ease(2.60f,3.15f,t)*(1-Ease(6.44f,7.23f,t));
            var at=new Vector2(800+337*split,448);
            if(!reduced&&Shake>0&&t>=8){
                float d=t-8;
                float kick=Mathf.Exp(-d*11.8f)*Shake;
                at.y+=77*kick*Cos(d*51);at.x+=42*kick*Sin(d*60);
            }
            festival.SetVector("_Trim",theme);
            festival.SetFloat("_Clock",t);
            festival.SetVector("_Mark",new Vector4(at.x/1600,.5f,bass,punch));
            Composite(festival,fade);
            if(t<2.421f)SealCards(t,fade,theme);
            else if(t<8.18f)SealReveal(t,fade,bass,split,at);
            if(t>7.94f)Stardust(origin,Mathf.Clamp01((t-7.94f)/1.32f),fade,661,false);
            float finish=Ease(8.19f,8.52f,t)*fade;
            if(finish<.01f)return;
            at=new Vector2(800,432-76*(1-finish));
            Mid(Central(at-Vector2.up*119,884,55),"VŨ CÔNG NGƯỜI BRAZIL",29,Alpha(Sun,finish),Face.Smash);
            string verdict=goalView.winner==0?"BẠN THẮNG":"ĐỐI THỦ THẮNG";
            Mid(Central(at+Vector2.up*7,1238,164),verdict,109,Alpha(Ink,finish),Face.Smash,67);
            Mid(Central(at,1238,164),verdict,109,Alpha(Ivory,finish),Face.Smash,67);
            Mid(Central(at+Vector2.up*116,973,61),"ĐỦ 6 MẢNH PHONG ẤN",29,Alpha(theme,finish),Face.Bold);
        }
    }
}

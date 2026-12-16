using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.Swatch;

namespace MemeDuel
{
#pragma warning disable CS0649
    [Serializable] internal sealed class StudyBook { public StudyLesson[] lessons; }
    [Serializable] internal sealed class StudyLesson
    {
        public int level,start,answer;
        public string key,title,intro,question,summary;
        public string[] choices,feedback;
        public StudyTask[] turns;
        public string Token=>key+"-"+start;
    }
    [Serializable] internal sealed class StudyTask { public string verb,code,goal,hint,result; }
#pragma warning restore CS0649

    // Recreate a checkpoint with Rust's pure review operation. It checks legality
    // and never replaces the active engine slot, a save, or an online room.
    internal sealed partial class DuelClient
    {
        enum StudyPart { Card, Method, Spell, Material, Destination, Result }
        StudyBook book;
        StudyPart studyPart;
        int studyPick,studyStep,studyAction,quizChoice=-1;
        ulong studyPaid;
        bool studyHint,studyExtra,studySummary,studyPlaced;
        string studyMistake;
        Moment studyLine;
        StudyLesson CurrentStudy=>book.lessons[studyPick];
        StudyTask Exercise=>CurrentStudy.turns[studyStep];
        Move Intended=>studyLine.tape.moves[CurrentStudy.start+studyStep];
        Color StudyColor=>CurrentStudy.level==0?Mint:CurrentStudy.level==1?Sky:Sun;
        static readonly string[] Levels={"Cơ bản","Phối hợp","Nâng cao"};

        bool StudyDone(StudyLesson item)=>Array.IndexOf(profile.lessonsDone,item.Token)>=0;
        int ResumeStep=>profile.lastLesson==CurrentStudy.Token&&profile.nextExercise>0
            &&profile.nextExercise<=CurrentStudy.turns.Length?profile.nextExercise-1:-1;
        int FirstStudy()
        {
            int cursor=Array.FindIndex(book.lessons,t=>t.Token==profile.lastLesson);
            if(cursor>=0)return cursor;
            int next=Array.FindIndex(book.lessons,t=>!StudyDone(t));
            return Math.Max(0,next);
        }
        void OpenAcademy()
        {
            if(book==null)book=JsonUtility.FromJson<StudyBook>(Resources.Load<TextAsset>("GameArt/academy").text);
            profile.lessonsDone??=Array.Empty<string>();
            ChooseLesson(FirstStudy());
            Change(Place.Academy);
        }
        void ChooseLesson(int index)
        {
            studyPick=index;quizChoice=-1;studySummary=false;
            studyLine=Array.Find(reel.clips,c=>c.key==CurrentStudy.key)
                ??Array.Find(tutorials.clips,c=>c.key==CurrentStudy.key)
                ??Array.Find(practice.clips,c=>c.key==CurrentStudy.key);
        }
        void StudyBack()
        {
            if(page==Place.Guided)LeaveStudy(false);
            else if(studySummary)ChooseLesson(studyPick);
            else Home();
        }
        void LeaveStudy(bool finished)
        {
            stage.CancelScene();waitingForSeal=false;
            match=null;packet=null;studySummary=finished;studyExtra=false;
            Change(Place.Academy);
            if(!finished)quizChoice=-1;
        }
        void StudyKeys()
        {
            if(page==Place.Academy){
                if(studySummary)return;
                if(Input.GetKeyDown(KeyCode.UpArrow)&&studyPick>0)ChooseLesson(studyPick-1);
                if(Input.GetKeyDown(KeyCode.DownArrow)&&studyPick+1<book.lessons.Length)ChooseLesson(studyPick+1);
                for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))quizChoice=i;
                if(Input.GetKeyDown(KeyCode.Return)&&(quizChoice==CurrentStudy.answer||ResumeStep>=0))StartStudy(Math.Max(0,ResumeStep));
                return;
            }
            if(stage.Busy){
                if(Input.GetKeyDown(KeyCode.Space))SkipStudyAnimation();
                return;
            }
            if(studyPart==StudyPart.Result){
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))AdvanceStudy();
                return;
            }
            if(Input.GetKeyDown(KeyCode.H))studyHint=!studyHint;
            if(Input.GetKeyDown(KeyCode.Backspace))ResetStudyChoice();
        }
        void StartStudy(int step)
        {
            stage.CancelScene();waitingForSeal=false;
            episode=-1;isReview=false;showResult=false;
            match=new MatchFile{home="Bạn",away="Máy tập",mine=profile.familiar,rival=(profile.familiar+1)%4};
            Change(Place.Guided);Apply();stage.ResetCompanions();
            studyStep=step;
            packet=Engine.Review(studyLine.tape,CurrentStudy.start+studyStep);
            stage.State(Board);
            PrepareStudy();
            if(page==Place.Guided)RememberStudy(studyPick,step+1);
        }
        void RememberStudy(int pick,int next)
        {
            profile.lastLesson=book.lessons[pick].Token;
            profile.nextExercise=next;
            SaveProfile();
        }
        void PrepareStudy()
        {
            var m=Intended;
            studyAction=Array.IndexOf(Board.actions,m);
            if(studyAction<0||Board.actor!=0||Exercise.verb!=m.verb||
                (!string.IsNullOrEmpty(Exercise.code)&&packet.source[studyAction]!=db.Id(Exercise.code))){
                LeaveStudy(false);
                Tell("Tình huống đã đổi trong bản luật này. Hãy chọn bài khác.",5);
                return;
            }
            studyHint=CurrentStudy.level==0;
            ResetStudyChoice();
        }
        void ResetStudyChoice()
        {
            studyPart=Source(Intended)==Zone.None?StudyPart.Method:StudyPart.Card;
            studyExtra=false;studyMistake=null;studyPaid=0;studyPlaced=false;
        }
        void PickStudyMethod()
        {
            studyMistake=null;
            if(Intended.via>=0)studyPart=StudyPart.Spell;
            else StudyMaterials();
        }
        void StudyMaterials()
        {
            if(studyPaid!=Intended.material)studyPart=StudyPart.Material;
            else if(!studyPlaced&&Aim(studyAction)!=Target.None)studyPart=StudyPart.Destination;
            else ResolveStudy();
        }
        void ResolveStudy()
        {
            var before=Board;
            packet=Engine.Review(studyLine.tape,before.rev+1);
            stage.Play(before,Board,Intended,!profile.shortEffects&&!profile.reduced);
            studyMistake=null;studyPart=StudyPart.Result;studyExtra=false;
            if(studyStep+1<CurrentStudy.turns.Length)RememberStudy(studyPick,studyStep+2);
            else{
                if(!StudyDone(CurrentStudy)){
                    var passed=new List<string>(profile.lessonsDone){CurrentStudy.Token};
                    profile.lessonsDone=passed.ToArray();
                }
                int next=FollowingStudy();
                RememberStudy(next<0?studyPick:next,0);
            }
        }
        int FollowingStudy()
        {
            for(int i=1;i<book.lessons.Length;i++){
                int k=(studyPick+i)%book.lessons.Length;
                if(!StudyDone(book.lessons[k]))return k;
            }
            return -1;
        }
        void SkipStudyAnimation()
        {
            waitingForSeal=false;stage.CancelScene();stage.State(Board);
        }
        void AdvanceStudy()
        {
            if(studyStep+1==CurrentStudy.turns.Length){LeaveStudy(true);return;}
            studyStep++;PrepareStudy();
        }
    }
}

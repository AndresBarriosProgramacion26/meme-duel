using System;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Separate process for an immediate first click. Running this in
        // PerformanceTest would prime fonts, file handles and search caches.
        IEnumerator FirstOpenTest()
        {
            G.Inspected=null;
            yield return Drawn;
            Verify(page==Place.Home&&G.Scale>0&&libraryRoom==null,"cold home");
            var clock=System.Diagnostics.Stopwatch.StartNew();
            OpenLibrary(false);
            yield return Drawn;
            double opened=clock.Elapsed.TotalMilliseconds;
            Verify(page==Place.Library&&libraryRoom.PerformanceCheck(0,new bool[db.cards.Length])==18,"first shelf visible");
            libraryRoom.CheckFirstShelf();
            clock.Restart();
            libraryRoom.SearchOnFirstFrame();
            yield return Drawn;
            double search=clock.Elapsed.TotalMilliseconds;
            Debug.Log(FormattableString.Invariant($"First binder • open {opened:0.0} ms • instant search {search:0.0} ms"));
            Snap("first-alias");
            libraryRoom.CheckQueries();
            Back();yield return Drawn;
            Verify(page==Place.Home,"return after first search");
            OpenLibrary(false);
            yield return Drawn;
            libraryRoom.CheckFirstShelf();
            Verify(libraryRoom.PerformancePages==(db.Playable+17)/18,"return to default collection");
        }

        // Dispatched before the screenshot suite's 14-frame delay. The first
        // timestamp precedes construction of the recorder and all large buffers.
        IEnumerator PerformanceTest()
        {
            G.Inspected=null;
            yield return Drawn;
            double homeMs=Time.realtimeSinceStartupAsDouble*1000;
            long firstUtc=DateTime.UtcNow.ToFileTimeUtc();
            Verify(page==Place.Home&&G.Scale>0&&overlay==Overlay.None,"first Home repaint");
            Verify(Time.captureFramerate==0&&reel.clips.Length>12,"real-time replay benchmark");

            var log=new PerformanceRecorder(prints,db.Playable,homeMs,firstUtc);
            try{
                yield return TimedIdle(log,"home_warm",2);
                yield return TimedIdle(log,"home_idle",7);

                // Use the real pager. Reading the cache alone would omit the draw,
                // caption generation, file I/O, JPEG decode, upload and eviction.
                log.Begin();
                OpenLibrary(false);
                yield return Drawn;
                log.End("library_open",1);
                int pages=libraryRoom.PerformancePages;
                var seen=new bool[db.cards.Length];
                for(int pass=0;pass<2;pass++){
                    Array.Clear(seen,0,seen.Length);
                    int visited=0;
                    for(int i=0;i<pages;i++){
                        int index=pass==0?i:pages-1-i;
                        if(i!=0){
                            log.Begin();
                            libraryRoom.PerformanceTurn(index);
                            yield return Drawn;
                            log.End(pass==0?"library_next":"library_previous",index+1);
                        }
                        visited+=libraryRoom.PerformanceCheck(index,seen);
                        yield return TimedIdle(log,pass==0?"library_read":"library_reread",pass==0?.25:.16,index+1);
                    }
                    Verify(visited==db.Playable,"rendered all card faces");
                    if(pass==0)log.forwardCards=visited;
                    else log.returnCards=visited;
                }
                yield return TimedIdle(log,"library_return",3,1);
                log.Begin();
                EscapeLibrary();
                yield return Drawn;
                log.End("library_exit");
                Verify(page==Place.Home,"library closed");
                yield return TimedIdle(log,"home_after_library",2);

                profile.coach=profile.shortEffects=profile.reduced=false;
                log.Begin();
                StartGame(0,true);
                yield return Drawn;
                log.End("match_open");
                Verify(page==Place.Arena&&!isReview&&Board!=null,"chapter one");
                while(waiting){
                    log.Begin();
                    yield return Drawn;
                    log.End("match_deal");
                }
                Verify(canPlay,"human idle turn");
                int revision=Board.rev;
                yield return TimedIdle(log,"match_idle",8);
                Verify(canPlay&&Board.rev==revision,"match remained stationary");

                log.Begin();
                Home();
                Change(Place.Archive);
                yield return Drawn;
                log.End("archive_open");
                yield return TimedIdle(log,"archive_idle",1);
                yield return TimedReplay(log,2,"summon_ce1_sv_e1","CE1-SV-E1");
                yield return TimedReplay(log,9,"summon_mm_e4","MM-E4");
                yield return TimedReplay(log,12,"attack",null);

                log.Begin();
                ExitReview();
                Home();
                yield return Drawn;
                log.End("home_return");
                yield return TimedIdle(log,"home_after_replays",4);
                for(int i=0;i<PerformanceRecorder.TimingDelay;i++){
                    yield return Drawn;
                    log.ReadDelayedTiming();
                }
                log.Write(audit,pages);
                sampleCount=log.Count;
            }finally{log.Dispose();}
        }

        IEnumerator TimedIdle(PerformanceRecorder log,string phase,double seconds,int currentPage=0)
        {
            double until=Time.realtimeSinceStartupAsDouble+seconds;
            do{
                log.Begin();
                yield return Drawn;
                log.End(phase,currentPage);
            }while(Time.realtimeSinceStartupAsDouble<until);
        }

        IEnumerator TimedReplay(PerformanceRecorder log,int index,string phase,string expected)
        {
            log.Begin();
            PlayClip(index);
            yield return Drawn;
            log.End("replay_open",clip:index);
            bool portrait=false,contact=false,strike=false;
            while(playingReplay||stage.Busy){
                log.Begin();
                yield return Drawn;
                bool reveal=stage.Spotlight;
                bool battle=stage.Striking;
                bool landing=stage.Impacting;
                string part=battle?"strike":landing?"landing":!reveal?"setup":
                    stage.PortraitOnScreen?"art":stage.Elapsed<1.06f?"charge":"card";
                log.End(reveal||battle||landing?phase:"replay_wait",clip:index,part:part);
                portrait|=reveal&&stage.PortraitOnScreen&&stage.SummonedCode==expected;
                contact|=landing;
                strike|=battle;
            }
            Verify(isReview&&Board.rev==endStep&&stage.AtRest,"completed performance replay");
            Verify(expected==null?strike:portrait&&contact,"expected action visible");
        }
    }

    internal sealed partial class CollectionRoom
    {
        internal void SearchOnFirstFrame()
        {
            if(indexedCards>=index.Length)throw new InvalidOperationException("Expected a cold index");
            query="Kẻ Nhảy Múa";
            Filter();
            if(results.Count!=6||indexedCards!=index.Length)throw new InvalidOperationException("First alias search "+results.Count);
            for(int i=1;i<=6;i++)if(!results.Contains(db.Id("X"+i)))throw new InvalidOperationException("Missing piece X"+i);
        }

        internal int PerformancePages=>(results.Count+Capacity-1)/Capacity;
        internal void PerformanceTurn(int index)=>SetPage(index);
        internal int PerformanceCheck(int index,bool[] seen)
        {
            if(page!=index||results.Count!=db.Playable||seen.Length!=db.cards.Length||isEditor||modal!=Window.None)
                throw new InvalidOperationException("Unexpected library view");
            int start=index*Capacity,end=Math.Min(results.Count,start+Capacity);
            for(int i=start;i<end;i++){
                int id=results[i];
                if(db.cards[id].original.held)
                    throw new InvalidOperationException("Retired card in active collection "+db.cards[id].original.code);
                if(seen[id]||!prints.PerformanceDisplayed(id))
                    throw new InvalidOperationException("Repeated or undrawn card "+db.cards[id].original.code);
                seen[id]=true;
            }
            return end-start;
        }
    }

    internal sealed partial class Prints
    {
        internal bool PerformanceDisplayed(int id)=>Pending(id)?
            ticketFrames!=null&&ticketFrames[id]==Time.frameCount:
            thumbnails.Displayed(id,Time.frameCount) ||
            (touched.TryGetValue(id,out int tick)&&tick==Time.frameCount);
        internal int PerformanceThumbnails(out int uploaded)
        {
            uploaded=thumbnails.Uploads;
            return thumbnails.Count;
        }

        // Compare cache membership at adjacent frame ends. No Get() calls, extra
        // references to Texture2D, or changes to the frame pins used by Trim().
        internal int PerformanceCache(int[] stamps,int generation,out int entered)
        {
            entered=0;
            foreach(var item in cache){
                int slot=item.Key+1; // index zero is the common back
                if(stamps[slot]!=generation-1)entered++;
                stamps[slot]=generation;
            }
            return cache.Count;
        }
    }
}

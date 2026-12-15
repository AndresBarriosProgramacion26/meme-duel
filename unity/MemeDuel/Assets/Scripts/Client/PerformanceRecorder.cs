using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Clock=System.Diagnostics.Stopwatch;

namespace MemeDuel
{
    // Only constructed by -scenario performance. Store value types while timing.
    // Sorting, labels, JSON serialization and file writes happen after the drain.
    internal sealed class PerformanceRecorder:IDisposable
    {
        internal const int TimingDelay=4;
        const double Missing=-1;
        static readonly double MsPerTick=1000.0/Clock.Frequency;
        readonly Prints prints;
        readonly int[] stamps;
        readonly FrameTiming[] latest=new FrameTiming[1];
        readonly bool allocationCounter,timing;
        readonly long startTick;
        readonly int firstHomeFrame;
        readonly double firstHomeMs,processHomeMs;
        ProfilerRecorder tracked,reserved,heap;
        Sample[] rows=new Sample[8192];
        long before,previousEnd,beforeAlloc,previousAlloc,beforeThread,beforeProcess;
        int gcBefore,priorCached,priorTiles,priorUploads;
        ulong lastTiming;
        public int Count{get;private set;}
        public int forwardCards,returnCards;

        struct Sample
        {
            internal int frame,page,clip,prints,added,removed,gc,readAt;
            internal int thumbnails,uploads,released;
            internal string phase,part;
            internal double elapsed,wall,work,probe,thread,process,cpu,main,render,wait,gpu;
            internal long allocated,probeAlloc,workingSet,privateBytes,managed,heap,allocator,used,reserved,textures,textureCount;
            internal ulong frameStamp;
        }

        internal PerformanceRecorder(Prints prints,int cards,double firstHomeMs,long homeUtc)
        {
            this.prints=prints;
            this.firstHomeMs=firstHomeMs;
            firstHomeFrame=Time.frameCount;
            Windows.Cpu(out _,out _,out long creation);
            processHomeMs=creation>0&&creation<homeUtc?(homeUtc-creation)/10000.0:Missing;
            stamps=new int[cards+1];
            priorCached=prints.PerformanceCache(stamps,1,out _);
            priorTiles=prints.PerformanceThumbnails(out priorUploads);
            allocationCounter=CanCountAllocations();
            tracked=Counter("Total Used Memory");
            reserved=Counter("Total Reserved Memory");
            heap=Counter("GC Reserved Memory");
            timing=FrameTimingManager.IsFeatureEnabled();
            startTick=previousEnd=Clock.GetTimestamp();
            previousAlloc=Allocation();
        }

        static ProfilerRecorder Counter(string name)
        {
            try{return ProfilerRecorder.StartNew(ProfilerCategory.Memory,name,1);}
            catch(ArgumentException){return default;}
        }
        static long Read(ProfilerRecorder value)=>value.Valid&&value.Count>0?value.LastValue:0;
        public void Dispose()
        {
            if(tracked.Valid)tracked.Dispose();
            if(reserved.Valid)reserved.Dispose();
            if(heap.Valid)heap.Dispose();
        }

        static bool CanCountAllocations()
        {
            // Some runtimes expose a stub. Verify an actual managed allocation
            // before reporting any zero-allocation frames.
            try{
                long baseline=GC.GetAllocatedBytesForCurrentThread();
                var bytes=new byte[1024];
                long difference=GC.GetAllocatedBytesForCurrentThread()-baseline;
                GC.KeepAlive(bytes);
                return difference>=bytes.Length;
            }catch(NotSupportedException){return false;}
            catch(NotImplementedException){return false;}
        }

        long Allocation()=>allocationCounter?GC.GetAllocatedBytesForCurrentThread():-1;
        static long Difference(long after,long start)=>start>=0&&after>=start?after-start:-1;

        internal void Begin()
        {
            Windows.Cpu(out beforeProcess,out beforeThread,out _);
            gcBefore=GC.CollectionCount(0);
            beforeAlloc=Allocation();
            before=Clock.GetTimestamp();
        }

        internal void End(string phase,int page=0,int clip=-1,string part="")
        {
            long now=Clock.GetTimestamp();
            long afterAlloc=Allocation();
            Windows.Cpu(out long process,out long thread,out _);
            if(Count==rows.Length)Array.Resize(ref rows,rows.Length*2);
            ref Sample s=ref rows[Count];
            s.frame=Time.frameCount;
            s.page=page;
            s.clip=clip;
            s.phase=phase;
            s.part=part;
            s.elapsed=(now-startTick)*MsPerTick;
            s.wall=(now-previousEnd)*MsPerTick;
            s.work=(now-before)*MsPerTick;
            s.probe=(before-previousEnd)*MsPerTick;
            s.allocated=Difference(afterAlloc,beforeAlloc);
            s.probeAlloc=Difference(beforeAlloc,previousAlloc);
            s.gc=GC.CollectionCount(0)-gcBefore;
            s.process=Difference(process,beforeProcess)/10000.0;
            s.thread=Difference(thread,beforeThread)/10000.0;
            s.cpu=s.main=s.render=s.wait=s.gpu=Missing;
            Windows.Memory(out s.workingSet,out s.privateBytes);
            s.managed=GC.GetTotalMemory(false);
            s.heap=Read(heap);
            s.allocator=Profiler.GetTotalAllocatedMemoryLong();
            s.used=Read(tracked);
            s.reserved=Read(reserved);
            s.textures=(long)Texture.currentTextureMemory;
            s.textureCount=(long)Texture.nonStreamingTextureCount+(long)Texture.streamingTextureCount;
            s.prints=prints.PerformanceCache(stamps,Count+2,out s.added);
            s.removed=priorCached+s.added-s.prints;
            priorCached=s.prints;
            s.thumbnails=prints.PerformanceThumbnails(out int totalUploads);
            s.uploads=totalUploads-priorUploads;
            s.released=priorTiles+s.uploads-s.thumbnails;
            priorTiles=s.thumbnails;
            priorUploads=totalUploads;
            previousAlloc=afterAlloc;
            previousEnd=now;
            Count++;
            ReadDelayedTiming();
        }

        // Unity 6.3 delivers the most recently completed timings four frames late.
        // Leave missing frames blank rather than reusing an earlier GPU result.
        internal void ReadDelayedTiming()
        {
            if(!timing)return;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,latest)==0||Count==0)return;
            var t=latest[0];
            if(t.frameStartTimestamp==0||t.frameStartTimestamp<=lastTiming)return;
            lastTiming=t.frameStartTimestamp;
            int origin=Time.frameCount-TimingDelay;
            int index=Count-1;
            while(index>=0&&rows[index].frame>origin)index--;
            if(index<0||rows[index].frame!=origin)return;
            ref Sample s=ref rows[index];
            s.frameStamp=t.frameStartTimestamp;
            s.readAt=Time.frameCount;
            s.cpu=Positive(t.cpuFrameTime);
            s.main=Positive(t.cpuMainThreadFrameTime);
            s.render=Positive(t.cpuRenderThreadFrameTime);
            s.wait=s.main>0?t.cpuMainThreadPresentWaitTime:Missing;
            s.gpu=Positive(t.gpuFrameTime);
        }

        static double Positive(double value)=>value>0&&!double.IsInfinity(value)?value:Missing;

        // PROCESS_MEMORY_COUNTERS_EX measures this player only. CPU counters are
        // cumulative kernel+user times in 100 ns units, with coarse OS granularity.
        static class Windows
        {
#if UNITY_STANDALONE_WIN
            [StructLayout(LayoutKind.Sequential)]
            struct MemoryInfo
            {
                public uint cb,faults;
                public UIntPtr peakWorking,currentWorking,pagedPeak,paged,nonPagedPeak,nonPaged,commit,peakCommit,privateUsage;
            }
            [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
            [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
            [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h,out long birth,out long end,out long kernel,out long user);
            [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr h,out long birth,out long end,out long kernel,out long user);
            [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr h,ref MemoryInfo info,uint length);
            static readonly uint bytes=(uint)Marshal.SizeOf<MemoryInfo>();
#endif
            internal static void Cpu(out long process,out long thread,out long creation)
            {
                process=thread=creation=-1;
#if UNITY_STANDALONE_WIN
                if(GetProcessTimes(GetCurrentProcess(),out creation,out _,out long k,out long u))process=k+u;
                if(GetThreadTimes(GetCurrentThread(),out _,out _,out k,out u))thread=k+u;
#endif
            }
            internal static void Memory(out long working,out long privateBytes)
            {
                working=privateBytes=-1;
#if UNITY_STANDALONE_WIN
                var info=new MemoryInfo{cb=bytes};
                if(!GetProcessMemoryInfo(GetCurrentProcess(),ref info,bytes))return;
                working=(long)info.currentWorking.ToUInt64();
                privateBytes=(long)info.privateUsage.ToUInt64();
#endif
            }
        }

        [Serializable] sealed class Metric
        {
            public string name;
            public int samples;
            public double mean,p50,p95,p99,max;
        }

        [Serializable] sealed class Phase
        {
            public string name,note;
            public int frames,over20Ms,over33Ms,over50Ms,loaded,evicted,gcCollections;
            public int thumbnailUploads,thumbnailEvictions;
            public double durationMs,framesPerSecond;
            public List<Metric> metrics=new List<Metric>();
        }

        [Serializable] sealed class Report
        {
            public int schema=1;
            public string unity=Application.unityVersion,driver=SystemInfo.graphicsDeviceVersion;
            public string cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName;
            public int width=Screen.width,height=Screen.height,antiAliasing=QualitySettings.antiAliasing;
            public int vsync=QualitySettings.vSyncCount,targetFps=Application.targetFrameRate;
            public int frames,pages,firstHomeFrame,forwardCards,returnCards,peakCachedPrints,frameTimingLag=TimingDelay;
            public int peakCachedThumbnails;
            public bool development=Debug.isDebugBuild,frameTimingEnabled,allocationsAvailable;
            public double unityToHomeMs,processToHomeMs,measuredMs;
            public string[] notes={
                "Home ends at the first WaitForEndOfFrame after GUI repaint, before display scan-out. Process time starts at Windows process creation. Unity time uses its startup clock.",
                "frame_ms is end-to-end cadence. window_ms covers game actions through the next rendered frame, including pacing. qa_ms measures recorder and driver work between those windows. No screenshots or report I/O during sampling.",
                "alloc_bytes and qa_alloc_bytes are main-thread managed allocations in the same two windows. Mono heap usage includes the preallocated sample buffer. GC runs were not forced.",
                "OS CPU deltas are coarse cumulative user plus kernel time. The process may run on multiple cores. Unity CPU frame includes waits. Timing results use the documented four-frame delay and unique frame timestamps.",
                "Working set and private commit are process values. Unity allocator and tracked memory overlap. Managed used is GC.GetTotalMemory(false). ProfilerRecorder values use the last completed counter sample.",
                "Texture bytes and count use Unity texture counters. Print loads and evictions count changes in card-cache membership between rendered frames, excluding transient changes within a frame.",
                "Thumbnail uploads count precompressed tiles separately from full prints. Evictions include disposal on leaving the gallery. Texture counters include both caches.",
                "Blank CSV cells and omitted metrics are unavailable, not zeros. A negative processToHomeMs means Windows creation time was unavailable. Percentiles use nearest rank. over33Ms counts intervals above 1000/30 ms."
            };
            public List<Phase> phases=new List<Phase>();
        }

        static string Meaning(string name)
        {
            switch(name){
                case "home_warm":return "First two seconds after initial Home, including one-time counter setup on the first samples.";
                case "home_idle":return "Home at rest, pointer parked and QA control strings disabled.";
                case "library_open":return "Construct search index, load presets and paint page 1.";
                case "library_next":return "First rendered frame on each successive page.";
                case "library_previous":return "First rendered frame on each page on the return trip.";
                case "library_read":return "Frames between forward page changes, including deferred cache trims.";
                case "library_reread":return "Frames between return page changes, including deferred cache trims.";
                case "library_return":return "Page 1 after every card has been displayed twice.";
                case "library_exit":return "Close the library and repaint Home.";
                case "home_after_library":return "Home after the full card sweep, before any match.";
                case "match_open":return "Chapter 1, deterministic Rust setup, initial save and first frame.";
                case "match_deal":return "Animated opening deal and turn readiness.";
                case "match_idle":return "Live board awaiting the player, no replay or overlay.";
                case "archive_open":return "Return from the live board and open the replay archive.";
                case "archive_idle":return "Replay archive without interaction.";
                case "replay_open":return "Initialize each replay from its recorded moves.";
                case "replay_wait":return "Replay setup moves, inter-action waits and recovery.";
                case "summon_ce1_sv_e1":return "Clip 2, Xyz with two overlays and the group project portrait, through landing.";
                case "summon_mm_e4":return "Clip 9, heavy cat cut-in, board impact and neighboring motion.";
                case "attack":return "Clip 12, attack and destruction in the shared zone.";
                case "home_return":return "Close replay and repaint Home.";
                case "home_after_replays":return "Final steady Home after the same player session.";
                default:throw new InvalidOperationException("Unknown performance phase "+name);
            }
        }

        static (string name,Func<Sample,double> get)[] Columns()=>new (string,Func<Sample,double>)[]{
            ("frame_ms",s=>s.wall), ("window_ms",s=>s.work), ("qa_ms",s=>s.probe),
            ("alloc_bytes",s=>s.allocated), ("qa_alloc_bytes",s=>s.probeAlloc),
            ("process_cpu_ms",s=>s.process), ("thread_cpu_ms",s=>s.thread),
            ("cpu_frame_ms",s=>s.cpu), ("cpu_main_ms",s=>s.main), ("cpu_render_ms",s=>s.render),
            ("cpu_present_wait_ms",s=>s.wait), ("gpu_ms",s=>s.gpu),
            ("working_set_bytes",s=>Positive(s.workingSet)), ("private_bytes",s=>Positive(s.privateBytes)),
            ("unity_allocator_bytes",s=>Positive(s.allocator)), ("unity_tracked_bytes",s=>Positive(s.used)),
            ("unity_reserved_bytes",s=>Positive(s.reserved)), ("managed_used_bytes",s=>Positive(s.managed)),
            ("managed_heap_bytes",s=>Positive(s.heap)), ("texture_bytes",s=>Positive(s.textures)),
            ("texture_count",s=>Positive(s.textureCount)), ("print_count",s=>s.prints),
            ("print_loads",s=>s.added), ("print_evictions",s=>s.removed), ("gc0",s=>s.gc),
            ("thumbnail_count",s=>s.thumbnails), ("thumbnail_uploads",s=>s.uploads), ("thumbnail_evictions",s=>s.released)
        };

        static double Percentile(double[] sorted,int count,int percent)=>sorted[(count*percent+99)/100-1];

        internal void Write(string directory,int pages)
        {
            var report=new Report{
                frames=Count,pages=pages,firstHomeFrame=firstHomeFrame,unityToHomeMs=firstHomeMs,processToHomeMs=processHomeMs,
                forwardCards=forwardCards,returnCards=returnCards,measuredMs=rows[Count-1].elapsed,
                frameTimingEnabled=timing,allocationsAvailable=allocationCounter
            };
            var byPhase=new Dictionary<string,Phase>();
            var columns=Columns();
            var culture=CultureInfo.InvariantCulture;
            var encoding=new UTF8Encoding(false);
            using(var file=new StreamWriter(Path.Combine(directory,"performance.csv"),false,encoding)){
                file.Write("frame,elapsed_ms,phase,page,clip,part,timing_read_frame,timing_start_tick");
                foreach(var c in columns){file.Write(',');file.Write(c.name);}
                file.WriteLine();
                for(int i=0;i<Count;i++){
                    ref Sample s=ref rows[i];
                    if(!byPhase.TryGetValue(s.phase,out var phase)){
                        phase=new Phase{name=s.phase,note=Meaning(s.phase)};
                        byPhase.Add(s.phase,phase);
                        report.phases.Add(phase);
                    }
                    phase.frames++;
                    phase.durationMs+=s.wall;
                    if(s.wall>20)phase.over20Ms++;
                    if(s.wall>1000.0/30)phase.over33Ms++;
                    if(s.wall>50)phase.over50Ms++;
                    phase.loaded+=s.added;
                    phase.evicted+=s.removed;
                    phase.thumbnailUploads+=s.uploads;
                    phase.thumbnailEvictions+=s.released;
                    phase.gcCollections+=s.gc;
                    report.peakCachedPrints=Math.Max(report.peakCachedPrints,s.prints);
                    report.peakCachedThumbnails=Math.Max(report.peakCachedThumbnails,s.thumbnails);
                    file.Write(s.frame);file.Write(',');file.Write(s.elapsed.ToString("0.######",culture));
                    file.Write(',');file.Write(s.phase);
                    file.Write(',');if(s.page>0)file.Write(s.page);
                    file.Write(',');if(s.clip>=0)file.Write(s.clip);
                    file.Write(',');file.Write(s.part);
                    file.Write(',');if(s.readAt>0)file.Write(s.readAt);
                    file.Write(',');if(s.frameStamp>0)file.Write(s.frameStamp);
                    foreach(var c in columns){
                        double x=c.get(s);
                        file.Write(',');
                        if(x>=0&&x<double.PositiveInfinity)file.Write(x.ToString("0.######",culture));
                    }
                    file.WriteLine();
                }
            }
            var sorted=new double[Count];
            foreach(var phase in report.phases){
                phase.framesPerSecond=phase.frames*1000.0/phase.durationMs;
                foreach(var column in columns){
                    int n=0;
                    double sum=0;
                    for(int i=0;i<Count;i++){
                        if(rows[i].phase!=phase.name)continue;
                        double x=column.get(rows[i]);
                        if(!(x>=0&&x<double.PositiveInfinity))continue;
                        sum+=x;
                        sorted[n++]=x;
                    }
                    if(n==0)continue;
                    Array.Sort(sorted,0,n);
                    phase.metrics.Add(new Metric{
                        name=column.name,samples=n,mean=sum/n,max=sorted[n-1],
                        p50=Percentile(sorted,n,50),p95=Percentile(sorted,n,95),p99=Percentile(sorted,n,99)
                    });
                }
            }
            File.WriteAllText(Path.Combine(directory,"performance.json"),JsonUtility.ToJson(report,true),encoding);
        }
    }
}

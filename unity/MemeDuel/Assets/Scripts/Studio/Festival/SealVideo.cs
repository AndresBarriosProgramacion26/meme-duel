using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Optional, silent, local footage. The normal six cards are always available
    // while the OS decoder starts, seeks or fails. This object owns no card art.
    internal sealed class SealVideo : IDisposable
    {
        const double Window=5.34; // Cut at the final flash when the supplied clip is long enough.
        const long MaxBytes=64L*1024*1024;
        readonly Transform owner;
        GameObject host;
        VideoPlayer player;
        bool started,disposed,primed,seeking;
        int tick=-1;
        float previous=-1;
        double end,tolerance,seekDeadline;

        public SealVideo(Transform owner){this.owner=owner;}
        public float Length=>(float)end;
        public long FrameIndex=>Ready?player.frame:-1;
        public bool Ready=>!disposed&&primed&&player&&player.isPrepared;

        // Only a regular file at the reserved name. In particular, do not pass
        // web addresses, network shares, links, playlists or empty files to Unity.
        static string LocalFile(string root)
        {
            if(string.IsNullOrEmpty(root)||!Path.IsPathRooted(root)||root.StartsWith(@"\\",StringComparison.Ordinal)
                ||root.StartsWith("//",StringComparison.Ordinal))return null;
            string file=Path.GetFullPath(Path.Combine(root,"Local","X1.mp4"));
            var uri=new Uri(file,UriKind.Absolute);
            if(!uri.IsFile||uri.IsUnc||!string.IsNullOrEmpty(uri.Host))return null;
            if(Path.DirectorySeparatorChar=='\\'&&new DriveInfo(Path.GetPathRoot(file)).DriveType==DriveType.Network)return null;
            var info=new FileInfo(file);
            const FileAttributes skip=FileAttributes.ReparsePoint|FileAttributes.Offline;
            if(!info.Directory.Exists||(info.Directory.Attributes&skip)!=0||!info.Exists
                ||(info.Attributes&skip)!=0||info.Length<16||info.Length>MaxBytes)return null;
            using(var stream=info.OpenRead()){
                stream.Position=4;
                if(stream.ReadByte()!='f'||stream.ReadByte()!='t'||stream.ReadByte()!='y'||stream.ReadByte()!='p')return null;
            }
            return uri.AbsoluteUri;
        }

        public async void Prepare()
        {
            if(started||disposed||!owner)return;
            started=true;
            try{
                string root=Application.streamingAssetsPath;
                string file=await Task.Run(()=>LocalFile(root));
                // Await resumes on the Unity thread. A skip or scene change may
                // have disposed the celebration while the file was being probed.
                if(disposed||!owner||file==null)return;
                host=new GameObject("X1");
                host.SetActive(false);
                host.transform.SetParent(owner,false);
                player=host.AddComponent<VideoPlayer>();
                player.playOnAwake=false;
                player.source=VideoSource.Url;
                player.renderMode=VideoRenderMode.APIOnly;
                // Also keeps offline recording in lockstep with captureFramerate.
                player.timeUpdateMode=VideoTimeUpdateMode.GameTime;
                player.audioOutputMode=VideoAudioOutputMode.None;
                player.controlledAudioTrackCount=0;
                player.isLooping=false;
                player.prepareCompleted+=Prepared;
                player.errorReceived+=Failed;
                player.seekCompleted+=Sought;
                player.frameReady+=FirstFrame;
                player.sendFrameReadyEvents=true;
                player.url=file;
                host.SetActive(true);
                player.Prepare();
            }catch(Exception){Dispose();}
        }

        void Prepared(VideoPlayer p)
        {
            if(disposed||p!=player)return;
            try{
                if(p.width==0||p.height==0||Math.Max(p.width,p.height)>1920||(ulong)p.width*p.height>1920*1080
                    ||!(p.length>0)||double.IsInfinity(p.length)||!(p.frameRate>0&&p.frameRate<=120)){
                    Dispose();return;
                }
                end=Math.Min(Window,p.length);
                tolerance=Math.Max(.13,1.5/p.frameRate);
                if(p.canSetSkipOnDrop)p.skipOnDrop=Time.captureFramerate==0;
                p.Play(); // Prime one frame during the opening cards.
            }catch(Exception){Dispose();}
        }
        void FirstFrame(VideoPlayer p,long index)
        {
            if(disposed||p!=player||index<0||primed)return;
            try{
                p.sendFrameReadyEvents=false;
                p.Pause();
                primed=true;
            }catch(Exception){Dispose();}
        }
        void Sought(VideoPlayer p){if(p==player)seeking=false;}
        void Failed(VideoPlayer p,string error){if(p==player)Dispose();}

        // The caller fits the native texture inside its rect without cropping.
        // Several IMGUI passes can request the same time in a single update.
        public Texture Frame(float elapsedSinceClipStart,float speed)
        {
            if(!Ready)return null;
            try{
                float t=elapsedSinceClipStart;
                if(!(t>=0&&t<end)){
                    if(player.isPlaying)player.Pause();
                    previous=-1;
                    return null;
                }
                if(tick!=Time.frameCount||previous!=t){
                    bool hold=t==previous||(previous<0&&t==0);
                    previous=t;
                    tick=Time.frameCount;
                    if(player.canSetPlaybackSpeed&&Mathf.Abs(player.playbackSpeed-speed)>.001f)player.playbackSpeed=speed;
                    if(hold){if(player.isPlaying)player.Pause();}
                    else if(!player.isPlaying)player.Play();
                    // Only seek on a discontinuity. A continuous queue of seeks
                    // would starve the decoder, especially during fast replay.
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(seeking&&now>=seekDeadline)seeking=false;
                    if(!seeking&&player.canSetTime&&Math.Abs(player.time-t)>tolerance){
                        seeking=true;
                        seekDeadline=now+.65;
                        player.time=t;
                    }
                }
                if(seeking||player.frame<0||!(Math.Abs(player.time-t)<=tolerance))return null;
                return player.texture;
            }catch(Exception){Dispose();return null;}
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(player){
                player.prepareCompleted-=Prepared;
                player.errorReceived-=Failed;
                player.seekCompleted-=Sought;
                player.frameReady-=FirstFrame;
                // Destruction is deferred, so this is also safe in callbacks.
            }
            if(host)Object.Destroy(host);
            player=null;host=null;
        }
    }
}

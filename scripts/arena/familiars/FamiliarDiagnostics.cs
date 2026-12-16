using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    /// <summary>Editor-only entry point for the isolated familiar project.</summary>
    public static class FamiliarDiagnostics
    {
        static string Option(string key)
        {
            string[] args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0&&i+1<args.Length?args[i+1]:null;
        }

        public static string Folder => Option("-familiarOutput")
            ?? throw new InvalidOperationException("Missing -familiarOutput");
        internal static string Encoder => Option("-familiarFFmpeg");

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            FamiliarCheck.Run();
            string floor=Option("-familiarFloor");
            if(floor!=null)DuelFamiliar.VerifyFloor(Path.Combine(Folder,"Floor"),floor=="sweep");
            HeroCheck.Run();
            PetStudio.Cover();
            HeroShow.Sheet();
            if(!string.IsNullOrEmpty(Encoder))
            {
                PetStudio.Movie();
                HeroShow.Movie();
            }
            UnityEngine.Debug.Log("Meme Duel familiar checks passed");
        }
    }

    /// <summary>Stream rendered RGB frames to the optional H.264 encoder.</summary>
    internal sealed class FamiliarMovie : IDisposable
    {
        readonly Process encoder;
        readonly Stream input;
        readonly byte[] rgb;

        public FamiliarMovie(string path,int width,int height)
        {
            rgb=new byte[width*height*3];
            string args=$"-n -loglevel error -nostdin -f rawvideo -pixel_format rgb24 "
                +$"-video_size {width}x{height} -framerate 30 -i pipe:0 -vf vflip,format=yuv420p "
                +$"-c:v libx264 -threads 8 -preset medium -crf 15 -movflags +faststart -an \"{path}\"";
            encoder=new Process
            {
                StartInfo=new ProcessStartInfo
                {
                    FileName=FamiliarDiagnostics.Encoder,Arguments=args,UseShellExecute=false,
                    CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true
                }
            };
            encoder.ErrorDataReceived+=(s,e)=>{ if(e.Data!=null)UnityEngine.Debug.LogError(e.Data); };
            encoder.Start();
            encoder.BeginErrorReadLine();
            input=encoder.StandardInput.BaseStream;
        }

        public void Write(Texture2D texture)
        {
            texture.GetRawTextureData<byte>().CopyTo(rgb);
            input.Write(rgb,0,rgb.Length);
        }

        public void Dispose()
        {
            using(encoder)
            {
                input.Close();
                encoder.WaitForExit();
                if(encoder.ExitCode!=0)throw new IOException("FFmpeg exited with code "+encoder.ExitCode);
            }
        }
    }
}

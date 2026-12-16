using System;
using UnityEngine;
using UnityEngine.Video;

namespace MemeDuel
{
    // Private to one decoder. Never route a file directly to the speakers,
    // to the game recorder, or to the pitch-controlled score channels.
    internal sealed class ClipSound
    {
        public const float Headroom=.55f;
        public AudioSource Output{get;private set;}
        public bool Available{get;private set;}

        public void Connect(VideoPlayer player)
        {
            try{
                var output=player.gameObject.AddComponent<AudioSource>();
                output.playOnAwake=false;
                output.loop=false;
                output.spatialBlend=0;
                output.dopplerLevel=0;
                output.mute=true;
                output.volume=0;
                Output=output;
                player.audioOutputMode=VideoAudioOutputMode.AudioSource;
                player.controlledAudioTrackCount=1;
                player.SetTargetAudioSource(0,output);
                player.EnableAudioTrack(0,true);
            }catch(Exception){
                player.audioOutputMode=VideoAudioOutputMode.None;
                player.controlledAudioTrackCount=0;
            }
        }

        public void Prepared(VideoPlayer player)
        {
            try{
                Available=Output&&player.audioTrackCount>0&&player.controlledAudioTrackCount>0
                    &&player.audioOutputMode==VideoAudioOutputMode.AudioSource
                    &&player.IsAudioTrackEnabled(0)&&player.GetTargetAudioSource(0)==Output
                    &&player.GetAudioChannelCount(0)>0;
            }catch(Exception){Available=false;}
        }

        public void Mix(float gain)
        {
            if(!Available||!Output)return;
            float level=gain>0?Mathf.Clamp01(gain)*Headroom:0;
            if(Output.volume!=level)Output.volume=level;
            bool silent=level==0;
            if(Output.mute!=silent)Output.mute=silent;
        }
    }
}

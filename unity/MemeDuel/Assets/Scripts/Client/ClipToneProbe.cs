using System;
using UnityEngine;

namespace MemeDuel
{
    // QA calibration only. Discard the samples on the audio thread and
    // publish a meter reading, never the user's PCM or a microphone.
    internal sealed class ClipToneProbe : MonoBehaviour
    {
        public volatile float power;
        public volatile int periods;
        public volatile int frames;
        public volatile int reads;
        void OnAudioFilterRead(float[] data,int channels)
        {
            if(channels<1||data.Length<channels)return;
            float sum=0;
            int count=0;
            for(int i=0;i<data.Length;i+=channels){
                float sample=data[i];sum+=sample*sample;
                if(i>=channels&&sample>0&&data[i-channels]<=0)count++;
            }
            int size=data.Length/channels;
            power=sum/size;
            periods=count;
            frames=size;
            reads++;
            Array.Clear(data,0,data.Length);
        }
    }
}

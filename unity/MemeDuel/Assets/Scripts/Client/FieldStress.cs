using System;
using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using Debug=UnityEngine.Debug;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Isolate the cost of entering the actual field picker from Rust
        // setup, initial save, replay inspection and opening twelve cards.
        IEnumerator AuditSceneryCache()
        {
            Home();
            profile.familiar=profile.skin=0;
            profile.reduced=false;
            profile.graphicsQuality=2;
            Apply();
            yield return Frames(3);
            var timer=new Stopwatch();
            timer.Start();
            Change(Place.Mascots);
            timer.Stop();
            Debug.Log($"First wardrobe: {timer.Elapsed.TotalMilliseconds:F3} ms, {stage.BakedCount} baked actors");
            yield return Frames(4);
            timer.Reset();
            int start=GC.CollectionCount(0);
            timer.Start();
            TryField();
            timer.Stop();
            Debug.Log($"New field: {timer.Elapsed.TotalMilliseconds:F3} ms, {GC.CollectionCount(0)-start} collections");
            yield return Drawn;
            var times=new double[128];
            int[] baseline=null;
            for(int round=0;round<=times.Length;round++){
                // Warm every near/far and gallery variant on the first pass.
                int count=round==0?4:1;
                for(int j=0;j<count;j++){
                    nearStyle=round==0?j:round%4;
                    farStyle=round==0?j:(round/4+round)%4;
                    timer.Restart();
                    ApplyTrial(0);
                    timer.Stop();
                    if(round>0)times[round-1]=timer.Elapsed.TotalMilliseconds;
                    else Debug.Log($"Load pair {j}: {timer.Elapsed.TotalMilliseconds:F3} ms");
                    ConfirmSeat(0,nearStyle,trialPet);
                    ConfirmSeat(1,farStyle,DuelStage.PackPet(farStyle));
                    if(round==0){
                        for(int i=0;i<DuelStage.ObjectCount;i++)OpenItem(i);
                    }else OpenItem(round%DuelStage.ObjectCount);
                    StrikeProp(stage.ViewKey,0);
                    yield return Drawn;
                    EndLook();
                    if(round>0&&round%8==0){
                        stage.SetPropDetail(round/8%2);
                        yield return Drawn;
                        stage.SetPropDetail(2);
                    }
                    yield return Drawn;
                }
                if(round==0||round==times.Length){
                    yield return Frames(4);
                    var loaded=SceneryCounts();
                    Debug.Log($"After {round} swaps: "+string.Join("/",loaded));
                    if(baseline==null)baseline=loaded;
                    else for(int i=0;i<loaded.Length;i++)Verify(loaded[i]==baseline[i],"stable field resource "+i);
                }
            }
            Array.Sort(times);
            LeaveField(false);
            yield return Frames(4);
            Verify(stage.Camera.GetCommandBuffers(CameraEvent.BeforeForwardOpaque).Length==1,"one wardrobe shadow buffer");
            Home();yield return Frames(4);
            Verify(stage.Camera.GetCommandBuffers(CameraEvent.BeforeForwardOpaque).Length==0,"reclaimed shadow buffer");
            Debug.Log($"Field cache PASS: {times.Length} swaps, median {times[64]:F3} ms, p95 {times[121]:F3} ms");
        }
        int[] SceneryCounts()
        {
            var world=stage.Camera.transform.parent;
            int textures=0;
            foreach(var texture in Resources.FindObjectsOfTypeAll<RenderTexture>())
                if(texture.name=="Meme Duel • ornaments")textures++;
            int buffers=stage.Camera.GetCommandBuffers(CameraEvent.BeforeForwardOpaque).Length;
            Verify(textures<=1&&buffers==textures,"one shadow buffer per map");
            return new[]{world.GetComponentsInChildren<Transform>(true).Length,
                world.GetComponentsInChildren<Renderer>(true).Length,
                Resources.FindObjectsOfTypeAll<Mesh>().Length,
                Resources.FindObjectsOfTypeAll<Material>().Length,
                textures,buffers};
        }
    }
}

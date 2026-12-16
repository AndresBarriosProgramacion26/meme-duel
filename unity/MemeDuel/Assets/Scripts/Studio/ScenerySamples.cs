#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // The local 3D viewer samples the same pivots, translations and
        // rotations as Xem gần. No additional animation curves in the player.
        public static void ExportCompanionAssets()
        {
            DuelFamiliar.ExportModels();
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../arena/out/guide/companions"));
            DuelAudio.ExportMateSounds(folder);
        }

        public static void ExportSceneryMotion()
        {
            const int rate=60, frames=98;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../arena/out/guide"));
            Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"scenery-motion.bin");
            using var memory=new MemoryStream();
            using var output=new BinaryWriter(memory);
            output.Write(0x3150444d); // MDP1
            output.Write(rate);
            output.Write(frames);
            output.Write(propMeshes.Length);
            for(int code=0;code<propMeshes.Length;code++){
                var holder=new GameObject("Scenery pose export");
                try{
                    var prop=new Prop(code,holder.transform,Color.white);
                    prop.Reset(false);
                    if(!prop.Start(0,false))throw new InvalidDataException(propMeshes[code]);
                    output.Write(propMeshes[code]);
                    output.Write(propLabels[code]);
                    var model=prop.carrier.Find(propMeshes[code]);
                    output.Write(model.childCount);
                    foreach(Transform pivot in model)output.Write(pivot.name);
                    for(int i=0;i<frames;i++){
                        prop.Frame(i==0?0:1f/rate,(float)i/rate,false);
                        foreach(Transform pivot in model){
                            var p=pivot.position;
                            var q=pivot.rotation;
                            var s=pivot.lossyScale;
                            output.Write(p.x);output.Write(p.y);output.Write(p.z);
                            output.Write(q.x);output.Write(q.y);output.Write(q.z);output.Write(q.w);
                            output.Write(s.x);output.Write(s.y);output.Write(s.z);
                        }
                    }
                }finally{Object.DestroyImmediate(holder);}
            }
            output.Flush();
            File.WriteAllBytes(path,memory.ToArray());
            DuelAudio.ExportScenerySounds(folder,propMeshes.Length);
            Debug.Log($"Exported {propMeshes.Length} scenery motions at {rate} fps to {path}");
        }
    }

    public sealed partial class DuelAudio
    {
        internal static void ExportMateSounds(string folder)
        {
            using var stream=new MemoryStream();
            using var writer=new BinaryWriter(stream);
            writer.Write(Rate);
            writer.Write(Variants("mate")+Variants("companion")+Variants("stand"));
            foreach(var kind in new[]{"mate","companion","stand"})
                for(int id=0;id<Variants(kind);id++)WritePCM(writer,Score.Sound(kind,id));
            writer.Flush();
            File.WriteAllBytes(Path.Combine(folder,"cues.bin"),stream.ToArray());
        }
        static void WritePCM(BinaryWriter writer,float[] pcm)
        {
            writer.Write(pcm.Length/2);
            foreach(float value in pcm)
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(value,-1,1)*32767));
        }
        internal static void ExportScenerySounds(string folder,int count)
        {
            if(Variants("prop")!=count)throw new InvalidDataException("Prop / sound count");
            using var buffer=new MemoryStream();
            using var writer=new BinaryWriter(buffer);
            writer.Write(Rate);
            writer.Write(count);
            for(int i=0;i<count;i++)WritePCM(writer,Score.Sound("prop",i));
            writer.Flush();
            File.WriteAllBytes(Path.Combine(folder,"scenery-audio.bin"),buffer.ToArray());
        }
    }
}
#endif

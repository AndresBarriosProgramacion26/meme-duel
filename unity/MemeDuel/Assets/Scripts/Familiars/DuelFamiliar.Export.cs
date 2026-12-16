#if UNITY_EDITOR
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace MemeDuel
{
    public sealed partial class DuelFamiliar
    {
        // Unity -batchmode -quit -projectPath unity/MemeDuel -executeMethod MemeDuel.DuelFamiliar.ExportModels
        // Then run node scripts/arena/familiars/export-glb.mjs. The bases are separate assets.
        internal static bool CollectingMeshes { get; private set; }

        public static void ExportModels()
        {
            if (Application.isPlaying || CollectingMeshes)
                throw new System.InvalidOperationException("Export familiars from the idle editor.");
            string[] ids = { "Muop", "Bit", "Yuzu", "Quac", "Turbo", "Lion", "Octopus", "Luna" };
            if (ids.Length != Count || Names.Length != Count)
                throw new InvalidDataException("Missing familiar export ID or display name.");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../arena/out/guide/companions"));
            byte[] rigs = SampleModels(ids, null);
            using var hash = SHA256.Create();
            byte[] gaze = SampleModels(ids, hash.ComputeHash(rigs));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "rigs.bin"), rigs);
            File.WriteAllBytes(Path.Combine(folder, "rigs.gaze"), gaze);
            Debug.Log($"Exported {Count} familiars, tap, defend and knockout at 22° and 60° to {folder}");
        }

        // Use fresh instances for each pass. Reusing a rig here would carry the
        // knockout clock and facial expression into frame zero of the next tap.
        static byte[] SampleModels(string[] ids, byte[] rigHash)
        {
            bool overhead = rigHash != null;
            const int hz = 60, samples = 98, contact = 30;
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            // MDF2 stays byte-compatible. MDG1 contains only matching joint names
            // and 60° poses bound to the exact MDF2 by its 32-byte SHA-256.
            writer.Write(overhead ? 0x3147444D : 0x3246444D);
            writer.Write(hz);
            writer.Write(samples);
            writer.Write(Count);
            writer.Write(contact);
            if (overhead) writer.Write(rigHash);
            for (int i = 0; i < Count; ++i)
            {
                var holder = new GameObject(ids[i]) { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    var rig = holder.AddComponent<DuelFamiliar>();
                    CollectingMeshes = !overhead;
                    rig.Setup(i);
                    CollectingMeshes = false;
                    if (overhead) rig.SetLookElevation(60f);
                    var parts = holder.GetComponentsInChildren<MeshFilter>(true);
                    if (rig.Model != i || parts.Length == 0)
                        throw new InvalidDataException("Empty familiar " + ids[i]);
                    writer.Write(ids[i]);
                    writer.Write(Names[i]);
                    writer.Write(parts.Length);
                    foreach (var part in parts)
                    {
                        if (overhead) writer.Write(part.name);
                        else WritePart(writer, part);
                    }
                    rig.React("tap");
                    for (int frame = 0; frame < samples; ++frame)
                    {
                        if (frame > 0)
                        {
                            rig.clock += 1f / hz;
                            rig.elapsed += 1f / hz;
                            rig.Pose();
                        }
                        WritePose(writer, holder.transform, parts);
                    }
                    // Each actor uses its own in-game guard and recovery. The second
                    // strike comes from the opposite side and ends in a defeat pose.
                    foreach (bool lethal in new[] { false, true })
                    {
                        for (int frame = 0; frame < samples; ++frame)
                        {
                            rig.Defend((frame - contact) / (float)hz, lethal ? 1.2f : 1f, lethal ? -.76f : .76f, lethal);
                            WritePose(writer, rig.root, parts);
                        }
                    }
                }
                finally
                {
                    CollectingMeshes = false;
                    DestroyImmediate(holder);
                }
            }
            writer.Flush();
            return stream.ToArray();
        }

        static void WritePose(BinaryWriter writer, Transform parent, MeshFilter[] parts)
        {
            // During impact the root squashes non-uniformly. Keep it as a separate
            // animated node, or the descendants' world-space TRS would lose shear.
            WriteTransform(writer, parent.position, parent.rotation, parent.lossyScale);
            var inverse = parent.worldToLocalMatrix;
            var inverseRotation = Quaternion.Inverse(parent.rotation);
            foreach (var part in parts)
            {
                var t = part.transform;
                var local = inverse * t.localToWorldMatrix;
                var p = inverse.MultiplyPoint3x4(t.position);
                var q = inverseRotation * t.rotation;
                var s = local.lossyScale;
                var rebuilt = Matrix4x4.TRS(p, q, s);
                for (int k = 0; k < 16; ++k)
                    if (Mathf.Abs(local[k] - rebuilt[k]) > .00005f)
                        throw new InvalidDataException("Unsupported shear at " + part.name);
                bool visible = part.gameObject.activeInHierarchy && part.GetComponent<MeshRenderer>().enabled;
                WriteTransform(writer, p, q, visible ? s : Vector3.one * .00001f);
            }
        }

        static void WriteTransform(BinaryWriter writer, Vector3 p, Quaternion q, Vector3 s)
        {
            WriteVec(writer, p);
            writer.Write(q.x); writer.Write(q.y); writer.Write(q.z); writer.Write(q.w);
            WriteVec(writer, s);
        }

        static void WritePart(BinaryWriter writer, MeshFilter part)
        {
            var mesh = part.sharedMesh;
            var p = mesh.vertices;
            var n = mesh.normals;
            var paint = mesh.colors32;
            var finish = mesh.uv;
            var indices = mesh.triangles;
            if (p.Length == 0 || n.Length != p.Length || paint.Length != p.Length || finish.Length != p.Length)
                throw new InvalidDataException("Invalid familiar mesh " + part.name);
            writer.Write(part.name);
            writer.Write(p.Length);
            writer.Write(indices.Length);
            for (int i = 0; i < p.Length; ++i)
            {
                WriteVec(writer, p[i]);
                WriteVec(writer, n[i]);
                writer.Write(paint[i].r); writer.Write(paint[i].g); writer.Write(paint[i].b);
                writer.Write(finish[i].x); writer.Write(finish[i].y);
            }
            foreach (int index in indices) writer.Write(index);
        }

        static void WriteVec(BinaryWriter writer, Vector3 p)
        {
            writer.Write(p.x); writer.Write(p.y); writer.Write(p.z);
        }
    }
}
#endif

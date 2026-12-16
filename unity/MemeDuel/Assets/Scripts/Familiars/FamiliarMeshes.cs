using UnityEngine;

namespace MemeDuel
{
    // One resource per character. Materials and animated joints stay local to the actor.
    [PreferBinarySerialization]
    public sealed class FamiliarMeshes : ScriptableObject
    {
        public const string Folder = "GeneratedFamiliars";
        public static string Key(int id) => Folder + "/Familiar-" + id;
        public int model;
        public Mesh[] parts;

        public static Mesh[] Load(int id)
        {
#if UNITY_EDITOR
            // Always draw the latest procedural art in Play Mode.
            return null;
#else
            if (!DuelFamiliar.Valid(id)) return null;
            var data = Resources.Load<FamiliarMeshes>(Key(id));
            if (!data || data.model != id || data.parts == null || data.parts.Length == 0) return null;
            foreach (var mesh in data.parts)
                if (!mesh) return null;
            foreach (var mesh in data.parts)
                if (mesh.isReadable) mesh.UploadMeshData(true);
            return data.parts;
#endif
        }
    }

#if UNITY_EDITOR
    public sealed partial class DuelFamiliar
    {
        // Joint() consumes parts in construction order, which can differ from tree order.
        // The callback must copy them while this temporary rig owns the readable meshes.
        public static void WithRigMeshes(int id, System.Action<System.Collections.Generic.IReadOnlyList<Mesh>> copy)
        {
            if (Application.isPlaying || CollectingMeshes || !Valid(id))
                throw new System.InvalidOperationException("Cannot bake familiar " + id);
            var holder = new GameObject("Bake " + Names[id]) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var rig = holder.AddComponent<DuelFamiliar>();
                CollectingMeshes = true;
                rig.Setup(id);
                CollectingMeshes = false;
                if (rig.Model != id || rig.allocated.Count == 0 || rig.allocated.Count != rig.partIndex)
                    throw new System.InvalidOperationException("Incomplete familiar geometry for " + Names[id]);
                copy(rig.allocated);
            }
            finally
            {
                CollectingMeshes = false;
                DestroyImmediate(holder);
            }
        }
    }
#endif
}

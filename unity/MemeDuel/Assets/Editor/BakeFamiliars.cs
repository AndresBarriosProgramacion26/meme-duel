using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Generated resources exist only while BuildPlayer packages them. Keep the next
    // release preflight clean, including when generation fails partway through.
    internal sealed class BakeFamiliars : IDisposable
    {
        const string ResourcesRoot = "Assets/Resources";
        const string Folder = ResourcesRoot + "/" + FamiliarMeshes.Folder;
        readonly List<(string path, string guid)> created = new List<(string, string)>();
        string folderGuid;

        public static BakeFamiliars ForBuild()
        {
            if (Environment.GetEnvironmentVariable("MEME_DUEL_BAKE_FAMILIARS") == "0") return null;
            var batch = new BakeFamiliars();
            try
            {
                if (!AssetDatabase.IsValidFolder(Folder))
                {
                    if (File.Exists(Folder) || Directory.Exists(Folder) || File.Exists(Folder + ".meta"))
                        throw new IOException("Reserved familiar cache folder already exists: " + Folder);
                    batch.folderGuid = AssetDatabase.CreateFolder(ResourcesRoot, FamiliarMeshes.Folder);
                    if (AssetDatabase.GUIDToAssetPath(batch.folderGuid) != Folder)
                        throw new IOException("Could not create " + Folder);
                }
                for (int id = 0; id < DuelFamiliar.Count; ++id) batch.Bake(id);
                Debug.Log($"Meme Duel • baked {batch.created.Count} familiar mesh sets");
                return batch;
            }
            catch
            {
                batch.Dispose();
                throw;
            }
        }

        void Bake(int id)
        {
            string path = ResourcesRoot + "/" + FamiliarMeshes.Key(id) + ".asset";
            if (File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta"))
                throw new IOException("Refusing to overwrite existing familiar asset: " + path);
            var data = ScriptableObject.CreateInstance<FamiliarMeshes>();
            data.model = id;
            try { AssetDatabase.CreateAsset(data, path); }
            finally
            {
                if (AssetDatabase.GetAssetPath(data) == path)
                    created.Add((path, AssetDatabase.AssetPathToGUID(path)));
                else Object.DestroyImmediate(data);
            }
            if (!data) throw new IOException("Could not create " + path);
            DuelFamiliar.WithRigMeshes(id, source =>
            {
                var parts = new Mesh[source.Count];
                for (int i = 0; i < source.Count; ++i)
                {
                    var mesh = Object.Instantiate(source[i]);
                    mesh.name = source[i].name;
                    try { AssetDatabase.AddObjectToAsset(mesh, data); }
                    finally { if (!AssetDatabase.Contains(mesh)) Object.DestroyImmediate(mesh); }
                    parts[i] = mesh;
                }
                data.parts = parts;
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var saved = AssetDatabase.LoadAssetAtPath<FamiliarMeshes>(path);
                if (!saved || saved.model != id || saved.parts?.Length != source.Count)
                    throw new InvalidDataException("Invalid familiar cache: " + path);
                for (int i = 0; i < source.Count; ++i)
                {
                    var mesh = saved.parts[i];
                    if (!mesh || mesh.name != source[i].name || mesh.vertexCount != source[i].vertexCount ||
                        mesh.GetIndexCount(0) != source[i].GetIndexCount(0))
                        throw new InvalidDataException($"Invalid familiar mesh {path} at part {i}");
                }
            });
        }

        public void Dispose()
        {
            foreach (var (path, guid) in created)
                if (File.Exists(path) && AssetDatabase.GUIDToAssetPath(guid) == path && !AssetDatabase.DeleteAsset(path))
                    Debug.LogError("Could not remove generated asset " + path);
            created.Clear();
            if (!string.IsNullOrEmpty(folderGuid) && AssetDatabase.GUIDToAssetPath(folderGuid) == Folder &&
                Directory.Exists(Folder) && !Directory.EnumerateFileSystemEntries(Folder).Any())
                AssetDatabase.DeleteAsset(Folder);
        }
    }
}

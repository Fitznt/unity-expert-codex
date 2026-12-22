using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityExpert.Editor
{
    // JsonUtility serializes fields. Their names form the on-disk report schema.
    [Serializable]
    internal class Report
    {
        public int schema_version = 1;
        public string editor_version = Application.unityVersion;
        public string captured_utc;
        public string scene = SceneManager.GetActiveScene().path;
    }

    [Serializable]
    internal class Counts
    {
        public int objects;
        public int active_objects;
        public int components;
        public int missing_scripts;
    }

    [Serializable]
    internal sealed class SceneCounts : Counts
    {
        public string name;
        public string path;
        public bool active;
    }

    [Serializable]
    internal sealed class MissingExample
    {
        public string path;
        public int count;
    }

    [Serializable]
    internal sealed class SelectedObject
    {
        public string path;
        public int components;
        public int missing_scripts;
    }

    [Serializable]
    internal sealed class EditorReport : Report
    {
        public bool play_mode = Application.isPlaying;
        public List<SceneCounts> scenes = new List<SceneCounts>();
        public int objects;
        public int active_objects;
        public int components;
        public int missing_scripts;
        public List<MissingExample> missing_examples = new List<MissingExample>();
        public List<SelectedObject> selection = new List<SelectedObject>();
    }

    public static partial class ExpertReports
    {
        private const int MaxExamples = 32;
        internal static EditorReport LastInspection { get; private set; }

        // Also usable via -executeMethod UnityExpert.Editor.ExpertReports.ExportEditor.
        public static void ExportEditor()
        {
            if (IsCapturing)
                throw new InvalidOperationException("Stop frame capture before scanning the hierarchy.");

            var report = new EditorReport();
            var active = SceneManager.GetActiveScene();
            var selected = new HashSet<GameObject>(Selection.gameObjects);
            var components = new List<Component>();
            var roots = new List<GameObject>();
            var pending = new Stack<GameObject>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || !scene.IsValid())
                    continue;

                var row = new SceneCounts { name = scene.name, path = scene.path, active = scene == active };
                scene.GetRootGameObjects(roots);
                for (int j = roots.Count - 1; j >= 0; j--)
                    pending.Push(roots[j]);

                while (pending.Count > 0)
                {
                    var item = pending.Pop();
                    var transform = item.transform;
                    for (int child = transform.childCount - 1; child >= 0; child--)
                        pending.Push(transform.GetChild(child).gameObject);

                    item.GetComponents(components);
                    int live = 0;
                    foreach (var component in components)
                        if (component != null)
                            live++;
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item);
                    row.objects++;
                    if (item.activeInHierarchy)
                        row.active_objects++;
                    row.components += live;
                    row.missing_scripts += missing;
                    if (missing > 0 && report.missing_examples.Count < MaxExamples)
                        report.missing_examples.Add(new MissingExample { path = HierarchyPath(item), count = missing });
                    if (selected.Contains(item) && report.selection.Count < MaxExamples)
                        report.selection.Add(new SelectedObject {
                            path = HierarchyPath(item), components = live, missing_scripts = missing
                        });
                }
                report.scenes.Add(row);
                report.objects += row.objects;
                report.active_objects += row.active_objects;
                report.components += row.components;
                report.missing_scripts += row.missing_scripts;
            }

            Save("editor.json", report);
            LastInspection = report;
            Debug.Log($"UNITY_EXPERT_EDITOR_EXPORT scenes={report.scenes.Count} objects={report.objects} " +
                      $"components={report.components} missing={report.missing_scripts} path=Library/UnityExpert/editor.json");
        }

        private static string HierarchyPath(GameObject item)
        {
            var names = new Stack<string>();
            for (var node = item.transform; node != null; node = node.parent)
                names.Push($"{node.name}[{node.GetSiblingIndex()}]");
            var scene = item.scene;
            var prefix = string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
            return prefix + "/" + string.Join("/", names);
        }

        private static void Save(string name, Report report)
        {
            string library = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library");
            string folder = Path.Combine(library, "UnityExpert");
            RejectLink(library);
            Directory.CreateDirectory(folder);
            RejectLink(folder);
            string path = Path.Combine(folder, name);
            if (File.Exists(path))
                RejectLink(path);
            string temporary = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            report.captured_utc = DateTime.UtcNow.ToString("O");
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(report), new UTF8Encoding(false));
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static void RejectLink(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Report export requires a local, unlinked Library/UnityExpert directory.");
        }
    }
}

using System;
using UnityEditor;
using UnityEngine;

namespace UnityExpert.Editor
{
    internal sealed class InspectorWindow : EditorWindow
    {
        private Vector2 scroll;
        private string error;

        [MenuItem("Tools/Unity Expert/Inspector")]
        private static void Open()
        {
            GetWindow<InspectorWindow>("Unity Expert");
        }

        private void OnInspectorUpdate()
        {
            if (ExpertReports.IsCapturing)
                Repaint();
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("Loaded scenes", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(ExpertReports.IsCapturing))
            {
                if (GUILayout.Button("Inspect and save editor.json"))
                    Run(ExpertReports.ExportEditor);
            }
            var report = ExpertReports.LastInspection;
            if (report != null)
            {
                GUILayout.Label("Snapshot " + report.captured_utc, EditorStyles.wordWrappedLabel);
                GUILayout.Label($"{report.active_objects} active of {report.objects} objects, " +
                                $"{report.components} components, {report.missing_scripts} missing scripts",
                                EditorStyles.wordWrappedLabel);
                foreach (var scene in report.scenes)
                    GUILayout.Label($"{scene.name} {(scene.active ? "(active)" : "")} · {scene.objects} objects",
                                    EditorStyles.wordWrappedLabel);
                foreach (var item in report.missing_examples)
                    EditorGUILayout.HelpBox($"{item.path} · {item.count} missing", MessageType.Warning);
                foreach (var item in report.selection)
                    GUILayout.Label($"Selected {item.path} · {item.components} components", EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.Space();
            GUILayout.Label("Play Mode frames", EditorStyles.boldLabel);
            if (ExpertReports.IsCapturing)
            {
                GUILayout.Label($"{ExpertReports.SampleCount} of {ExpertReports.Capacity} intervals");
                if (GUILayout.Button("Stop and save frames.json"))
                    Run(ExpertReports.StopCapture);
            }
            else
            {
                using (new EditorGUI.DisabledScope(!Application.isPlaying || EditorApplication.isPaused ||
                                                   EditorApplication.isCompiling))
                {
                    if (GUILayout.Button("Start capture"))
                        Run(ExpertReports.StartCapture);
                }
                if (!string.IsNullOrEmpty(ExpertReports.Status))
                    GUILayout.Label(ExpertReports.Status, EditorStyles.wordWrappedLabel);
            }
            GUILayout.Label("Enter Play Mode to record unscaled frame intervals and available GC counters. " +
                            "Editor overhead contributes to both measurements. Reports are saved in Library/UnityExpert.",
                            EditorStyles.wordWrappedLabel);
            if (!string.IsNullOrEmpty(error))
                EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.EndScrollView();
        }

        private void Run(Action operation)
        {
            error = null;
            try { operation(); }
            catch (Exception problem) { error = problem.Message; }
        }
    }
}

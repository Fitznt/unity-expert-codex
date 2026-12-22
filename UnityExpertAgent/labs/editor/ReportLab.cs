using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityExpert.Editor;

namespace UnityExpertLab
{
    // Only compiled in the temporary project created by check_editor.py.
    public static class ReportLab
    {
        private const string Pending = "UnityExpert.ReportLab.Pending";
        private static int firstFrame = -1;

        public static void Run()
        {
            if (!Application.isBatchMode || !File.Exists("UnityExpertScratch.flag"))
                throw new InvalidOperationException("Run through labs/check_editor.py.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var parent = new GameObject("Survey");
            var child = new GameObject("Hidden");
            child.transform.SetParent(parent.transform);
            child.SetActive(false);
            if (!EditorSceneManager.SaveScene(scene, "Assets/Survey.unity"))
                throw new InvalidOperationException("Cannot save the fixture.");
            Selection.activeGameObject = child;
            ExpertReports.ExportEditor();
            ExpertReports.ExportEditor();
            SessionState.SetBool(Pending, true);
            Schedule();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Schedule()
        {
            EditorApplication.update -= Tick;
            if (SessionState.GetBool(Pending, false) && Application.isBatchMode)
                EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || !Application.isPlaying || Time.frameCount < 5)
                return;
            try
            {
                if (firstFrame < 0)
                {
                    firstFrame = Time.frameCount;
                    ExpertReports.StartCapture();
                }
                if (Time.frameCount - firstFrame < 45)
                    return;
                ExpertReports.StopCapture();
                SessionState.EraseBool(Pending);
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}

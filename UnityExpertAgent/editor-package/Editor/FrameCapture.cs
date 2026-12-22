using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityExpert.Editor
{
    [Serializable]
    internal sealed class FrameReport : Report
    {
        public string stop_reason;
        public List<float> frame_ms = new List<float>(ExpertReports.Capacity);
        public bool gc_available;
        public List<long> gc_alloc_bytes = new List<long>(ExpertReports.Capacity);
    }

    public static partial class ExpertReports
    {
        internal const int Capacity = 1800;
        private static FrameReport capture;
        private static ProfilerRecorder allocated;
        private static int previousFrame;
        public static bool IsCapturing => capture != null;
        public static int SampleCount => capture?.frame_ms.Count ?? 0;
        internal static string Status { get; private set; }

        public static void StartCapture()
        {
            if (IsCapturing)
                throw new InvalidOperationException("A capture is already in progress.");
            if (!Application.isPlaying || EditorApplication.isPaused || EditorApplication.isCompiling)
                throw new InvalidOperationException("Start capture in unpaused Play Mode.");

            var report = new FrameReport();
            try
            {
                allocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
                report.gc_available = allocated.Valid;
            }
            catch (Exception error)
            {
                Debug.LogWarning("GC counter unavailable. Capturing frame intervals only. " + error.Message);
            }
            previousFrame = -1;
            capture = report;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            EditorApplication.pauseStateChanged += PauseChanged;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            EditorApplication.quitting += BeforeQuit;
            SceneManager.activeSceneChanged += ActiveSceneChanged;
            Measure(report);
        }

        // EditorApplication.update can tick independently of the player loop.
        // Await a game frame, then read the unscaled interval just completed.
        private static async void Measure(FrameReport report)
        {
            try
            {
                while (capture == report)
                {
                    await Awaitable.NextFrameAsync();
                    if (capture != report)
                        return;
                    if (!Application.isPlaying)
                    {
                        Finish("play_mode_exit");
                        return;
                    }

                    int frame = Time.frameCount;
                    bool consecutive = previousFrame >= 0 && frame == previousFrame + 1;
                    previousFrame = EditorApplication.isPaused ? -1 : frame;
                    if (!consecutive || EditorApplication.isPaused)
                        continue;

                    float ms = Time.unscaledDeltaTime * 1000f;
                    if (!(ms > 0) || float.IsInfinity(ms))
                        continue;
                    report.frame_ms.Add(ms);
                    if (report.gc_available)
                    {
                        long bytes = allocated.Valid && allocated.Count > 0 ? allocated.LastValue : -1;
                        if (bytes >= 0)
                            report.gc_alloc_bytes.Add(bytes);
                        else
                        {
                            report.gc_available = false;
                            report.gc_alloc_bytes.Clear();
                        }
                    }
                    if (report.frame_ms.Count >= Capacity)
                        Finish("sample_limit");
                }
            }
            catch (Exception error)
            {
                if (capture == report)
                    Finish("interrupted");
                Debug.LogException(error);
            }
        }

        private static void PauseChanged(PauseState state) => previousFrame = -1;
        private static void BeforeReload() => Finish("assembly_reload");
        private static void BeforeQuit() => Finish("editor_quit");
        private static void ActiveSceneChanged(Scene previous, Scene next) => Finish("scene_changed");
        private static void PlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
                Finish("play_mode_exit");
        }

        public static void StopCapture() => Finish("manual");

        private static void Finish(string reason)
        {
            var report = capture;
            if (report == null)
                return;
            capture = null;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.pauseStateChanged -= PauseChanged;
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeReload;
            EditorApplication.quitting -= BeforeQuit;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            if (allocated.Valid)
                allocated.Dispose();
            allocated = default;
            if (report.frame_ms.Count == 0)
            {
                Status = "No complete intervals. Any previous frame report is retained.";
                Debug.LogWarning(Status);
                return;
            }
            report.stop_reason = reason;
            try
            {
                Save("frames.json", report);
                Status = $"Saved {report.frame_ms.Count} intervals. GC data available: {report.gc_available}.";
                Debug.Log($"UNITY_EXPERT_FRAME_EXPORT count={report.frame_ms.Count} gc={report.gc_available} " +
                          $"reason={reason} path=Library/UnityExpert/frames.json");
            }
            catch (Exception error)
            {
                Status = "Export failed. " + error.Message;
                Debug.LogException(error);
            }
        }
    }
}

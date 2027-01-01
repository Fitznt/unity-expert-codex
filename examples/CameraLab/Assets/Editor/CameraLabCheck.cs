using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Optional batch entry point. Opening the sample in the Editor never starts a test.
public static class CameraLabCheck
{
    const string Key = "CameraLabCheck.Running";
    static double deadline;
    static int stage;

    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Run the check from the command line in batch mode.");

        EditorSceneManager.OpenScene("Assets/CameraLab.unity");
        SessionState.SetBool(Key, true);
        deadline = EditorApplication.timeSinceStartup + 1.5;
        EditorApplication.update += StartWhenReady;
    }

    static void StartWhenReady()
    {
        if (EditorApplication.isUpdating || EditorApplication.isCompiling ||
            EditorApplication.timeSinceStartup < deadline) return;
        EditorApplication.update -= StartWhenReady;
        Watch();
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Watch()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Key, false)) return;
        deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update -= Poll;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("Camera Lab did not finish in 90 seconds.");
            if (!EditorApplication.isPlaying) return;

            var run = UnityEngine.Object.FindFirstObjectByType<FollowTest>();
            if (!run || !run.Complete) return;
            if (stage == 0)
            {
                run.WriteCsv(Path.Combine("Library", "camera.csv"));
                run.Seek(182);
                stage++;
                return;
            }
            if (stage == 1 && run.Frame == 182 && !run.Playing)
            {
                var sample = run.GetSample(run.Frame);
                CheckPosition("A", sample.offX);
                CheckPosition("B", sample.onX);
                run.Seek(run.Frame + 1);
                stage++;
                return;
            }
            if (stage == 2 && run.Frame == 183)
            {
                run.ToggleSpeed();
                run.TogglePlay();
                stage++;
                return;
            }
            if (stage == 3 && run.Frame > 183 && run.Playing && !run.Slow)
            {
                Debug.Log("Camera Lab OK. Replay and both camera offsets checked. Wrote Library/camera.csv");
                Finish(0);
            }
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    static void CheckPosition(string id, float x)
    {
        var camera = GameObject.Find("Follow Camera " + id).transform;
        var truck = GameObject.Find("Summit runner " + id).transform;
        if (Mathf.Abs(truck.position.x - x) > .0001f ||
            Vector3.Distance(camera.position, new Vector3(x - 5.15f, 2.93f, -10.25f)) > .0001f)
            throw new InvalidOperationException("Incorrect truck or camera position in view " + id);
    }

    static void Finish(int code)
    {
        EditorApplication.update -= Poll;
        SessionState.EraseBool(Key);
        EditorApplication.Exit(code);
    }
}

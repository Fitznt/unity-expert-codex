using System;
using System.IO;
using UnityEngine;

// The two scene bodies differ in exactly one setting, Rigidbody.interpolation.
public sealed class FollowTest : MonoBehaviour
{
    [SerializeField] Rigidbody baseline;
    [SerializeField] Rigidbody solution;

    public const int SampleCount = 451;
    public const int SampleRate = 60;
    const int Warmup = 48;
    const float Speed = 12f;

    public readonly struct Sample
    {
        public readonly int tick;
        public readonly float physicsX, offX, onX;

        public Sample(int tick, Rigidbody a, Rigidbody b)
        {
            this.tick = tick;
            physicsX = a.position.x;
            offX = a.transform.position.x;
            onX = b.transform.position.x;
        }
    }

    readonly Sample[] samples = new Sample[SampleCount];
    int tick, frames;
    float oldFixedTime, oldCaptureTime;
    double cursor, lastUpdate;
    Scenery.View left, right;
    LabPanel panel;

    public bool Complete => frames >= Warmup + SampleCount;
    public int Frame { get; private set; }
    public bool Playing { get; private set; } = true;
    public bool Slow { get; private set; } = true;
    public Sample GetSample(int frame) => samples[frame];

    void Awake()
    {
        oldCaptureTime = Time.captureDeltaTime;
        oldFixedTime = Time.fixedDeltaTime;
        Time.captureFramerate = SampleRate;
        Time.fixedDeltaTime = 1f / 20f;
        Scenery.Build(out left, out right);
        panel = new LabPanel(this, baseline, solution);
    }

    void OnDestroy()
    {
        Time.captureDeltaTime = oldCaptureTime;
        Time.fixedDeltaTime = oldFixedTime;
    }

    void FixedUpdate()
    {
        if (Complete) return;
        var position = Vector3.right * (++tick * Speed * Time.fixedDeltaTime);
        baseline.MovePosition(position);
        solution.MovePosition(position);
    }

    void LateUpdate()
    {
        // Sample the displayed Transforms, not the physics poses, after interpolation.
        if (!Complete)
        {
            int index = frames++ - Warmup;
            if (index < 0)
            {
                Show(baseline.transform.position.x, solution.transform.position.x);
                return;
            }
            Frame = index;
            samples[index] = new Sample(tick, baseline, solution);
            if (Complete)
            {
                Time.captureDeltaTime = oldCaptureTime;
                Time.fixedDeltaTime = oldFixedTime;
                cursor = 0;
                lastUpdate = Time.realtimeSinceStartupAsDouble;
            }
        }
        else
        {
            // Replay only the poses just measured in this Play session.
            double now = Time.realtimeSinceStartupAsDouble;
            if (Playing)
                cursor = (cursor + (now - lastUpdate) * (Slow ? SampleRate / 3 : SampleRate)) % SampleCount;
            lastUpdate = now;
            Frame = (int)cursor;
        }

        var sample = samples[Frame];
        Show(sample.offX, sample.onX);
    }

    void Show(float a, float b)
    {
        left.Follow(a, LabPanel.Viewport(false));
        right.Follow(b, LabPanel.Viewport(true));
    }

    public void Seek(int index)
    {
        if (!Complete) return;
        Playing = false;
        cursor = Mathf.Clamp(index, 0, SampleCount - 1);
    }

    public void TogglePlay()
    {
        if (!Complete) return;
        Playing = !Playing;
        lastUpdate = Time.realtimeSinceStartupAsDouble;
    }

    public void ToggleSpeed() => Slow = !Slow;

    public void WriteCsv(string path)
    {
        if (!Complete) throw new InvalidOperationException("The capture is still running.");
        using var output = new StreamWriter(path);
        output.WriteLine("frame,fixed_step,physics_x,off_x,on_x");
        for (int i = 0; i < samples.Length; i++)
        {
            var s = samples[i];
            output.WriteLine(FormattableString.Invariant($"{i},{s.tick},{s.physicsX:R},{s.offX:R},{s.onX:R}"));
        }
    }

    void OnGUI() => panel.Draw();
}

using UnityEngine;

// A fixed 16:9 board keeps the two views at the same scale in any Game view.
public sealed class LabPanel
{
    const float Width = 1200, Height = 675, Top = 128, Bottom = 448;
    const int Last = FollowTest.SampleCount - 1;
    static float Scale => Mathf.Min(Screen.width / Width, Screen.height / Height);
    static Vector2 Origin => new Vector2((Screen.width - Width * Scale) / 2, (Screen.height - Height * Scale) / 2);

    readonly Color ink = World.RGB("101924"), paper = World.RGB("FFF6E5"), muted = World.RGB("ADBED0");
    readonly Color line = World.RGB("2B394B"), gold = World.RGB("FFBB42");
    readonly Color coral = World.RGB("FF876E"), mint = World.RGB("65E4C0");
    readonly FollowTest run;
    readonly Rigidbody a, b;
    GUIStyle text;

    public LabPanel(FollowTest run, Rigidbody a, Rigidbody b)
    {
        this.run = run;
        this.a = a;
        this.b = b;
    }

    public static Rect Viewport(bool right)
    {
        float s = Scale;
        var origin = Origin;
        return new Rect((origin.x + (right ? 608 : 24) * s) / Screen.width,
                        1 - (origin.y + Bottom * s) / Screen.height,
                        568 * s / Screen.width, (Bottom - Top) * s / Screen.height);
    }

    static void Fill(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Label(float x, float y, float w, string value, Color color, int size = 18,
               TextAnchor align = TextAnchor.MiddleLeft)
    {
        text.fontSize = size;
        text.alignment = align;
        text.normal.textColor = color;
        GUI.Label(new Rect(x, y - 20, w, 40), value, text);
    }

    bool Button(float x, float w, string label, bool primary = false)
    {
        var rect = new Rect(x, 595, w, 52);
        Color color = primary ? gold : line;
        if (rect.Contains(Event.current.mousePosition)) color = Color.Lerp(color, paper, .16f);
        Fill(rect.x, rect.y, rect.width, rect.height, color);
        Label(x, rect.center.y, w, label, primary ? ink : paper, 20, TextAnchor.MiddleCenter);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    public void Draw()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        text ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
        var original = GUI.matrix;
        var origin = Origin;
        float s = Scale;
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(s, s, 1));
        float dx = origin.x / s, dy = origin.y / s;
        Fill(-dx, -dy, Width + dx * 2, Top + dy, ink);
        Fill(-dx, Bottom, Width + dx * 2, Height - Bottom + dy, ink);
        Fill(-dx, Top, dx + 24, Bottom - Top, ink);
        Fill(592, Top, 16, Bottom - Top, ink);
        Fill(1176, Top, dx + 24, Bottom - Top, ink);

        for (int i = 0; i < 3; i++)
            Fill(24 + i * 10, 40 - i * 8, 7, 11 + i * 8, gold);
        Label(66, 36, 265, "Camera Lab", paper, 31);
        Label(345, 37, 831, "20 Hz physics     /     60 samples per second     /     12 m/s", muted, 19, TextAnchor.MiddleRight);
        Fill(24, 70, 1152, 1, line);
        Panel(24, "A", a, coral, false);
        Panel(608, "B", b, mint, true);
        Timeline();
        GUI.matrix = original;
    }

    void Panel(int x, string id, Rigidbody body, Color color, bool right)
    {
        Fill(x, 84, 30, 30, color);
        Label(x, 99, 30, id, ink, 19, TextAnchor.MiddleCenter);
        Label(x + 43, 99, 255, body.interpolation.ToString(), paper, 24);

        int frame = run.Frame;
        string distance = frame > 0 ? $"{Delta(frame, right)} cm" : "--";
        Label(x + 260, 100, 205, "TRAVEL / FRAME", muted, 15, TextAnchor.MiddleRight);
        Label(x + 465, 99, 103, distance, color, 24, TextAnchor.MiddleRight);

        // Last 30 frame-to-frame distances on a shared 0–60 cm scale.
        for (int i = 0; i < 30; i++)
        {
            int sample = frame - 29 + i;
            float height = sample < 1 ? 0 : Mathf.Clamp(Delta(sample, right), 0, 60);
            int px = x + 19 * i;
            Fill(px, 467, 16, 60, line);
            if (sample >= 1) Fill(px, 527 - Mathf.Max(height, 3), 16, Mathf.Max(height, 3), color);
        }
    }

    int Delta(int index, bool right)
    {
        var current = run.GetSample(index);
        var previous = run.GetSample(index - 1);
        return Mathf.RoundToInt(100 * (right ? current.onX - previous.onX : current.offX - previous.offX));
    }

    void Timeline()
    {
        var track = new Rect(24, 544, 1152, 36);
        float offset = track.width * run.Frame / Last;
        Fill(track.x, 559, track.width, 6, line);
        Fill(track.x, 559, offset, 6, gold);
        Fill(track.x + offset - 5, 550, 10, 24, gold);

        if (!run.Complete)
        {
            Label(24, 621, 390, $"Measuring    {run.Frame + 1} / {FollowTest.SampleCount}", gold, 22);
            Label(420, 621, 756, "Slow replay starts when the run finishes.", muted, 20, TextAnchor.MiddleRight);
            return;
        }

        var e = Event.current;
        if (e.button == 0 && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
            && track.Contains(e.mousePosition))
        {
            run.Seek(Mathf.RoundToInt((e.mousePosition.x - track.x) * Last / track.width));
            e.Use();
        }
        if (Button(24, 125, run.Playing ? "Pause" : "Play", true)) run.TogglePlay();
        if (Button(159, 84, "-1")) run.Seek(run.Frame - 1);
        if (Button(253, 84, "+1")) run.Seek(run.Frame + 1);
        if (Button(347, 110, run.Slow ? "1/3x" : "1x")) run.ToggleSpeed();
        Label(494, 621, 496, $"Frame  {run.Frame:000} / {Last}      ·      Physics tick  {run.GetSample(run.Frame).tick}", muted, 20);
#if UNITY_EDITOR
        if (Button(998, 178, "Export CSV"))
        {
            var path = UnityEditor.EditorUtility.SaveFilePanel("Export camera samples", "", "camera", "csv");
            if (!string.IsNullOrEmpty(path)) run.WriteCsv(path);
        }
#endif
    }
}

using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// An alpine causeway, built once in world coordinates. All movement in the recording
// comes from the two Play Mode rigidbodies and their associated camera positions.
public sealed class Scenery
{
    readonly System.Random rng = new System.Random(1845);
    float R(float a = 0, float b = 1) => a + (b - a) * (float)rng.NextDouble();
    Color C(string value) => World.RGB(value);
    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector3> norms = new List<Vector3>();
    readonly List<Color> cols = new List<Color>();
    readonly List<int> idx = new List<int>();
    void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, bool unlit = false)
    {
        var n = Vector3.Cross(b - a, c - a).normalized;
        if (unlit) color.a = 0; else color.a = 1;
        idx.Add(v.Count); idx.Add(v.Count + 1); idx.Add(v.Count + 2);
        v.Add(a); v.Add(b); v.Add(c);
        for (int i = 0; i < 3; i++) { norms.Add(n); cols.Add(color); }
    }
    void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, bool unlit = false)
    {
        Tri(a, b, c, color, unlit); Tri(a, c, d, color, unlit);
    }
    void Ground(float x, float y, float z, float w, float h, Color c, bool raw = false)
    {
        Q(P(x, y, z), P(x, y, z + h), P(x + w, y, z + h), P(x + w, y, z), c, raw);
    }
    void Block(float x, float y, float z, float w, float h, float d, Color c)
    {
        float a = x - w / 2f, b = x + w / 2f, t = y + h, f = z - d / 2, g = z + d / 2;
        Ground(a, t, f, w, d, c);
        Q(P(a, y, f), P(a, t, f), P(b, t, f), P(b, y, f), c);
        Q(P(b, y, g), P(b, t, g), P(a, t, g), P(a, y, g), c);
        Q(P(a, y, g), P(a, t, g), P(a, t, f), P(a, y, f), c);
        Q(P(b, y, f), P(b, t, f), P(b, t, g), P(b, y, g), c);
    }
    void Flush(string name, Material mat = null, Transform parent = null)
    {
        var obj = new GameObject(name);
        if (parent) obj.transform.SetParent(parent, false);
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = name };
        mesh.SetVertices(v); mesh.SetNormals(norms); mesh.SetColors(cols); mesh.SetTriangles(idx, 0);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat ? mat : World.Mat("ffffff");
        v.Clear(); norms.Clear(); cols.Clear(); idx.Clear();
    }
    // Radial facets on the slopes and the pine branches.
    void Cone(Vector3 p, float w, float h, float d, Color tint, int count = 7, float skew = 0)
    {
        var apex = p + P(skew, h, 0);
        Vector3 prev = default, first = default;
        float offset = R(0, 6);
        for (int i = 0; i <= count; i++)
        {
            float a = offset + i * 2 * PI / count;
            var edge = i == count ? first : p + P(w * Cos(a) * R(.83f, 1.14f), R(-.12f, .09f) * h, d * Sin(a) * R(.83f, 1.13f));
            if (i == 0) first = edge;
            else { Tri(prev, apex, edge, tint * R(.82f, 1.13f)); Tri(p, prev, edge, tint * .55f); }
            prev = edge;
        }
    }
    void Fir(float x, float y, float z, float h, Color tint)
    {
        if (h > 4) Block(x, y, z, h * .045f, h * .65f, h * .042f, C("543738"));
        float a = R(.13f, .19f) * h;
        for (int i = 0; i < 4; i++)
        {
            float r = a * (1f - i * .154f);
            Cone(P(x, y + h * (.15f + .17f * i), z), r, h * (.45f - i * .035f), r, tint * (.73f + .14f * i), 7, R(-.04f, .04f) * h);
        }
    }
    void Range(int layer, float z, float baseH, float amplitude, string dark, string light)
    {
        int count = 86;
        Vector3[] summit = new Vector3[count], ridge = new Vector3[count], baseLine = new Vector3[count], snow = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float x = -225 + i * 10 + R(-2.2f, 2.2f);
            float peak = Abs(Sin(x * .037f + layer * 11)) * .45f + Abs(Cos(x * .078f + layer)) * .25f + R(0, .35f);
            float pass = SmoothStep(.3f, 1, Clamp01(Abs(x - (39 + .185f * z)) / 70f));
            float height = baseH + peak * amplitude * pass;
            summit[i] = P(x, height, z + R(-3, 4));
            ridge[i] = P(x + R(-8, 8), height * R(.32f, .74f), z - R(4, 17));
            snow[i] = Vector3.Lerp(summit[i], ridge[i], R(.15f, .57f));
            baseLine[i] = P(x, -7, z - R(3, 14));
            if (i == 0) continue;
            var tint = Color.Lerp(C(dark), C(light), R(.06f, .65f));
            int j = i - 1;
            Tri(summit[j], summit[i], ridge[i], tint);
            Tri(summit[j], ridge[i], ridge[j], Color.Lerp(C(light), C(dark), R(.41f, 1)));
            Tri(ridge[j], ridge[i], baseLine[j], C(dark) * R(.79f, 1));
            Tri(baseLine[i], baseLine[j], ridge[i], C(dark) * R(.82f, 1));
            if (layer == 0 && Max(summit[i].y, summit[j].y) > 35)
            {
                Vector3 bias = Vector3.back * .22f;
                Tri(summit[j] + bias, summit[i] + bias, snow[i] + bias, C("ffe0cf") * R(.69f, 1.01f));
                Tri(summit[j] + bias, snow[i] + bias, snow[j] + bias, C("bbc0de") * R(.6f, 1));
            }
        }
        Flush("Range " + layer);
    }
    void Valley()
    {
        Ground(-550, -3.85f, -15, 1250, 440, Color.white);
        Flush("Alpine lake", new Material(Shader.Find("Mountain/Lake")));
        var sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sky.GetComponent<Collider>().enabled = false;
        sky.transform.localScale = Vector3.one * 1600;
        sky.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Mountain/Alpine"));
        Range(0, 233, 6, 56, "303967", "9d6775");
        Range(1, 159, 1, 26, "253859", "804b66");
        Range(2, 106, -3, 14, "183552", "585176");
        for (int i = 0; i < 670; i++)
        {
            float x = R(-85, 340);
            float z = R(83, 94);
            float h = R(1.7f, 6f);
            Cone(P(x, -4, z), .85f, h, .9f, C("263856"), 4);
        }
        Flush("Far shore");
        var tower = new GameObject("High country lookout").transform;
        tower.position = P(73, 5.1f, 42);
        tower.rotation = Quaternion.Euler(0, 18, 0);
        tower.localScale = Vector3.one * .76f;
        Lookout.Build(tower);
        Cone(P(73, -5.7f, 42), 27, 13, 16, C("70545f"), 13);
        Cone(P(72, 3, 42), 10, 3.8f, 9, C("786052"), 12);
        for (int j = 0; j < 90; j++)
        {
            float t = R(0, 2 * PI), r = R(.3f, .93f);
            float x = 73 + 22 * r * Cos(t), z = 42 + 12 * r * Sin(t);
            float y = 6.9f - r * 11f;
            Cone(P(x, y - 3, z), R(1.4f, 5.7f), R(2.4f, 5f), R(2, 5), C("635560"));
            if (j % 2 == 0) Fir(x, y - 1.6f, z, R(3, 6.8f), C("153f42"));
        }
        Flush("Lookout ridge");
    }
    void Road()
    {
        Ground(-60, -.04f, -10, 330, 25, C("67463e"));
        Ground(-60, 0, -1.92f, 330, 7.55f, C("494254"));
        Ground(-60, .002f, -1.7f, 330, .115f, C("ffddae"));
        Ground(-60, .001f, -1.86f, 330, .055f, C("d4a875"));
        Ground(-60, .002f, 5.24f, 330, .11f, C("ffddae"));
        for (int i = -4; i < 33; i++)
        {
            Ground(i * 6, .003f, 1.76f, 3.8f, .126f, C("ffb14f"));
            Ground(i * 6, .003f, 2.01f, 3.8f, .068f, C("ffb14f"));
        }
        for (int i = 0; i < 5700; i++)
        {
            float z = R(-2.2f, 5.85f);
            Ground(R(-12, 135), .001f, z, R(.025f, .23f), R(.012f, .056f), C("534b56") * R(.7f, 1.17f));
        }
        for (int i = -5; i < 47; i++)
        {
            float x = i * 3.6f;
            Block(x, 0, 5.85f, .2f, .74f, .2f, C("79605b"));
            Block(x, .59f, 5.74f, .15f, .12f, .03f, C("ffad49"));
            Block(x, .74f, 5.85f, .215f, .03f, .215f, C("e6ad7d"));
            Q(P(x - .11f, .003f, 5.88f), P(x + .11f, .003f, 5.88f), P(x - .18f, .003f, 4.96f), P(x - .44f, .003f, 4.96f), C("37303f"), true);
            if (i % 2 == 0)
            {
                Block(x, -.05f, -2.36f, .118f, .81f, .126f, C("fff1cb"));
                Block(x, .44f, -2.36f, .127f, .23f, .135f, C("172135"));
                Block(x, .49f, -2.288f, .09f, .112f, .02f, C("ff7331"));
                Q(P(x - .08f, -.031f, -2.28f), P(x + .08f, -.031f, -2.28f), P(x - .30f, -.031f, -3.38f), P(x - .49f, -.031f, -3.38f), C("4c3841"), true);
            }
        }
        Block(68, .39f, 5.82f, 180, .14f, .13f, C("98909a"));
        Block(68, .5f, 5.82f, 180, .036f, .16f, C("ffc090"));
        for (int i = 0; i < 2400; i++)
        {
            float x = R(-8, 144);
            float z = i % 3 == 0 ? R(6.6f, 12) : R(-5.4f, -2.38f);
            var grass = Color.Lerp(C("973b24"), C("ffd359"), R());
            if (i % 7 == 0) Cone(P(x, -.06f, z), R(.14f, .42f), R(.14f, .45f), .31f, C("715255"), 5);
            else for (int j = 0; j < 4; j++) Cone(P(x + R(-.2f, .2f), -.09f, z + R(-.13f, .13f)), .092f, R(.17f, .43f), .08f, grass, 3, R(-.15f, .15f));
        }
        for (int i = 0; i < 380; i++)
            Cone(P(R(-10, 160), -1.6f, R(7.5f, 14)), R(1, 2.8f), R(1.3f, 2.65f), R(1, 2.5f), C("835d50"), 6);
        for (int k = 0; k < 8; k++)
        {
            float start = new float[] { 4, 22, 32, 55, 72, 93, 105, 126 }[k];
            for (int j = 0; j < 8; j++)
            {
                float h = j == 0 ? R(6, 10.5f) : R(1.6f, 6.8f);
                Fir(start + R(-2.4f, 2.4f), -.9f, R(8.7f, 13.4f), h, Color.Lerp(C("123337"), C("33665d"), R()));
            }
        }
        Flush("Summit road");
    }
    void Shadow(Transform truck)
    {
        Color low = C("232135");
        Ground(-2.12f, .007f, -1.1f, 4.14f, 2.16f, low, true);
        Q(P(-2.13f, .005f, .86f), P(2.07f, .005f, 1), P(1.5f, .005f, -1.54f), P(-2.74f, .005f, -1.54f), C("363243"), true);
        Q(P(-2.74f, .005f, -1.54f), P(.55f, .005f, -1.54f), P(.28f, .005f, -2.18f), P(-2.6f, .005f, -2.18f), C("363243"), true);
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -1.4f : 1.4f, z = i % 2 == 0 ? -.86f : .86f;
            Ground(x - .28f, .01f, z - .21f, .54f, .43f, C("110f1b"), true);
        }
        Flush("Road contact", null, truck);
    }

    public static void Build(out View left, out View right)
    {
        var scene = new Scenery();
        scene.Valley();
        scene.Road();
        // The road is shared. Each camera sees only its own truck and contact shadow.
        left = new View(scene, "A", 8);
        right = new View(scene, "B", 9);
    }

    public sealed class View
    {
        readonly Transform truck;
        readonly Transform[] wheels;
        readonly Camera camera;

        internal View(Scenery scene, string label, int layer)
        {
            truck = new GameObject("Summit runner " + label).transform;
            wheels = TrailTruck.Build(truck);
            scene.Shadow(truck);
            foreach (var part in truck.GetComponentsInChildren<Transform>())
                part.gameObject.layer = layer;

            camera = new GameObject("Follow Camera " + label).AddComponent<Camera>();
            camera.cullingMask = 1 | (1 << layer);
            camera.nearClipPlane = .15f;
            camera.farClipPlane = 1200;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.9f, .53f, .49f);
            camera.fieldOfView = 37;
            camera.allowHDR = false;
            camera.transform.rotation = Quaternion.Euler(4.3f, 31, 0);
        }

        public void Follow(float x, Rect viewport)
        {
            truck.position = P(x, 0, 0);
            var rotation = Quaternion.AngleAxis(-x / TrailTruck.TireRadius * Rad2Deg, Vector3.forward);
            foreach (var tire in wheels) tire.localRotation = rotation;
            camera.rect = viewport;
            camera.transform.position = P(x - 5.15f, 2.93f, -10.25f);
        }
    }
}

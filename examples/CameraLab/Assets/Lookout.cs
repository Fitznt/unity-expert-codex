using System.Collections.Generic;
using UnityEngine;

// Model in metres, with its origin at the centre of the four tower feet.
public static class Lookout
{
    const string Timber = "633623", EndGrain = "9A5730", Trim = "342128";
    const string Rail = "CA7136", Metal = "34303C", Roof = "C52F20";
    const float Deck = 7.4f;

    public static void Build(Transform parent)
    {
        var m = new Structure();
        m.Box(new Vector3(0, Deck - .16f, 0), 6.6f, .32f, 6.6f, Timber);
        m.Box(new Vector3(0, Deck + .43f, 0), 4.4f, .86f, 4.4f, EndGrain);
        m.Box(new Vector3(0, 9.91f, 0), 4.54f, .32f, 4.54f, Trim);

        for (int face = 0; face < 4; face++)
        {
            var rotation = Quaternion.Euler(0, face * 90f, 0);
            Vector3 P(float x, float y, float z) => rotation * new Vector3(x, y, z);

            var foot = P(-2.44f, .18f, -2.44f);
            var knee = P(-1.83f, 7.15f, -1.83f);
            m.Box(foot, .86f, .78f, .86f, "78747A");
            m.Beam(foot, knee, .46f, Timber);
            m.Beam(knee, P(-1.83f, 7.15f, 1.83f), .46f, Trim);
            m.Beam(P(-1.96f, 5.85f, -1.96f), P(-3.13f, 7.12f, -3.13f), .23f, EndGrain);
            // Stagger the crosses on opposite faces of the same upright.
            m.Beam(P(-2.4f, .54f, -2.6f), P(1.86f, 6.96f, -2.03f), .22f, EndGrain);
            m.Beam(P(2.4f, .54f, -2.25f), P(-1.86f, 6.96f, -1.68f), .22f, Timber);
            m.Beam(P(-2.16f, 3.58f, -2.13f), P(2.16f, 3.58f, -2.13f), .21f, Timber);

            // Keep the south-east railing open for the stair landing.
            float stop = face == 0 ? 1.92f : 3.2f;
            m.Beam(P(-3.3f, 7.29f, -3.29f), P(3.3f, 7.29f, -3.29f), .18f, EndGrain);
            m.Beam(P(-3.2f, 8.44f, -3.2f), P(stop, 8.44f, -3.2f), .135f, Rail);
            m.Beam(P(-3.2f, 7.91f, -3.2f), P(stop, 7.91f, -3.2f), .095f, EndGrain);
            for (int n = 0; n < 5; n++)
            {
                float x = -3.2f + n * 1.28f;
                m.Beam(P(x, Deck, -3.2f), P(x, 8.5f, -3.2f), .13f, Timber);
            }

            // Glazed cabin, with warm lower panes and a darker band under the eaves.
            for (int n = 0; n < 4; n++)
            {
                float x = -2.18f + n * 1.09f;
                bool door = face == 0 && n == 3;
                m.Beam(P(x, 7.4f, -2.18f), P(x, 10.02f, -2.18f), .14f, Trim);
                if (door)
                    m.Beam(P(x, 7.82f, -2.24f), P(x + 1.09f, 7.82f, -2.24f), .075f, Timber, .82f);
                string pane = (n + face) % 3 == 0 ? "FFAE38" : "FFE27A";
                m.Beam(P(x, 8.88f, -2.16f), P(x + 1.09f, 8.88f, -2.16f), .055f, pane, 1.23f);
                m.Beam(P(x, 9.64f, -2.16f), P(x + 1.09f, 9.64f, -2.16f), .055f, "ED7B27", .3f);
            }
            foreach (float y in new[] { 8.26f, 9.49f, 9.83f })
                m.Beam(P(-2.25f, y, -2.2f), P(2.25f, y, -2.2f), .105f, Timber);
            m.Beam(P(-2.18f, 9.41f, -2.18f), P(-3.02f, 9.99f, -3.02f), .14f, Timber);

            var left = P(-3.4f, 10.18f, -3.4f);
            var right = P(3.4f, 10.18f, -3.4f);
            var apex = P(0, 11.59f, 0);
            m.Triangle(left, apex, right, Roof);
            m.Triangle(left, right, apex, Trim);
            m.Beam(left, right, .2f, "882622");
            m.Beam(left, apex, .12f, "EF5029");
            for (int n = 1; n <= 7; n++)
            {
                float f = n / 8f;
                var seam = Vector3.Lerp(left, right, f);
                m.Beam(seam, Vector3.Lerp(seam, apex, 1 - Mathf.Abs(2 * f - 1)), .049f, "E24C27");
            }
        }

        // Two switchback flights, outside the bracing.
        for (int flight = 0; flight < 2; flight++)
        {
            float sign = flight == 0 ? 1 : -1;
            Vector3 Step(float t, float z) =>
                new Vector3(sign * (2 - 4 * t), (flight + t) * (Deck / 2), z);
            m.Box(Step(1, -3.87f) + new Vector3(-sign * .59f, -.092f, 0), 1.2f, .184f, 1.2f, EndGrain);
            for (int n = 1; n <= 18; n++)
                m.Box(Step(n / 18f, -3.87f) + new Vector3(sign / 9, -.05f, 0), .25f, .1f, 1.17f, Rail);
            foreach (float z in new[] { -3.33f, -4.41f })
            {
                m.Beam(Step(0, z), Step(1, z), .18f, Timber);
                m.Beam(Step(0, z) + Vector3.up, Step(1, z) + Vector3.up, .1f, Rail);
                for (int n = 0; n <= 4; n++)
                {
                    var post = Step(n / 4f, z);
                    m.Beam(post, post + Vector3.up, .08f, Timber);
                }
            }
            m.Beam(Step(1, -4.41f) + Vector3.up, Step(1, -4.41f) + new Vector3(-sign * 1.12f, 1, 0), .1f, Rail);
            m.Beam(Step(1, -4.41f) + new Vector3(-sign * 1.12f, 1, 0), new Vector3(-sign * 3.12f, 0, -4.41f), .17f, Timber);
        }
        m.Beam(new Vector3(-3.12f, 0, -3.35f), new Vector3(-3.12f, 4.7f, -3.35f), .17f, Timber);
        m.Beam(new Vector3(-3.12f, 4.7f, -3.35f), new Vector3(-3.12f, 4.7f, -4.41f), .1f, Rail);

        // Lattice radio mast and a smaller TV aerial.
        var tip = new Vector3(-1.53f, 13.94f, .4f);
        for (int n = 0; n < 3; n++)
        {
            Vector3 Leg(int i) => new Vector3(tip.x, 10.42f, tip.z)
                + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * .59f;
            m.Beam(Leg(n), tip, .088f, Metal);
            for (int k = 0; k < 4; k++)
                m.Beam(Vector3.Lerp(Leg(n), tip, k * .2f), Vector3.Lerp(Leg(n + 1), tip, (k + 1) * .2f), .052f, Metal);
        }
        m.Box(tip, .21f, .33f, .21f, "FF4322");
        m.Beam(new Vector3(.94f, 10.8f, -.2f), new Vector3(.94f, 12.63f, -.2f), .075f, Metal);
        m.Beam(new Vector3(.02f, 12.42f, -.2f), new Vector3(1.86f, 12.42f, -.2f), .06f, Metal);
        for (int n = 0; n < 6; n++)
            m.Box(new Vector3(.16f + .31f * n, 12.42f, -.2f), .055f, .55f, .055f, Metal);
        m.Finish(parent);
    }

    sealed class Structure
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly Dictionary<string, List<int>> faces = new Dictionary<string, List<int>>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, string color)
        {
            if (!faces.TryGetValue(color, out var indices))
                faces[color] = indices = new List<int>();
            indices.Add(vertices.Count); vertices.Add(a);
            indices.Add(vertices.Count); vertices.Add(b);
            indices.Add(vertices.Count); vertices.Add(c);
        }

        void Face(Vector3 center, Vector3 s, Vector3 t, string color)
        {
            Triangle(center - s - t, center + s - t, center + s + t, color);
            Triangle(center - s - t, center + s + t, center - s + t, color);
        }

        public void Box(Vector3 center, float width, float height, float depth, string color)
        {
            var offset = Vector3.right * (width * .5f);
            Beam(center - offset, center + offset, depth, color, height);
        }

        public void Beam(Vector3 a, Vector3 b, float width, string color, float height = 0)
        {
            Vector3 c = (a + b) * .5f, axis = (b - a) * .5f;
            var reference = Mathf.Abs(axis.normalized.y) < .99f ? Vector3.up : Vector3.forward;
            var s = Vector3.Cross(axis, reference).normalized * (width * .5f);
            var t = Vector3.Cross(axis, s).normalized * ((height > 0 ? height : width) * .5f);
            Face(b, s, t, color); Face(a, t, s, color);
            Face(c + s, t, axis, color); Face(c - s, axis, t, color);
            Face(c + t, axis, s, color); Face(c - t, s, axis, color);
        }

        public void Finish(Transform parent)
        {
            var building = new GameObject("Fire lookout", typeof(MeshFilter), typeof(MeshRenderer));
            building.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "Fire lookout" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = faces.Count;
            var materials = new Material[faces.Count];
            int i = 0;
            foreach (var group in faces)
            {
                mesh.SetTriangles(group.Value, i, false);
                materials[i++] = World.Mat(group.Key);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            building.GetComponent<MeshFilter>().sharedMesh = mesh;
            building.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }
    }
}

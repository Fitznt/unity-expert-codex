using System;
using System.Collections.Generic;
using UnityEngine;

// Model space: +X forward, +Y up, the road surface is at zero.
public static class TrailTruck
{
    public const float TireRadius = 0.46f;
    const string Gold = "FFB622", Honey = "DA731C", Ivory = "FFF2C4";
    const string Ink = "151E2B", Slate = "303D4C", Metal = "A8BEC2";
    const string Glass = "18394E", Sky = "487C91", Coral = "FE542E";

    public static Transform[] Build(Transform parent)
    {
        var truck = new Model();
        truck.Body();
        truck.Rack();
        truck.Attach("Ridgeway / expedition body", parent);
        var wheel = new Model();
        wheel.Wheel();
        var tire = wheel.Attach("Rear left", parent);
        var hubs = new Transform[4];
        string[] labels = { "Rear left", "Rear right", "Front left", "Front right" };
        for (int i = 0; i < hubs.Length; i++)
        {
            Transform hub = i == 0 ? tire : UnityEngine.Object.Instantiate(tire, parent, false);
            hub.name = labels[i];
            hub.localPosition = new Vector3(i < 2 ? -1.4f : 1.4f, TireRadius, i % 2 == 0 ? -.86f : .86f);
            hubs[i] = hub;
        }
        Transform spare = UnityEngine.Object.Instantiate(tire, parent, false);
        spare.name = "Tailgate spare";
        spare.localPosition = new Vector3(-2.159f, 1.25f, 0);
        spare.localRotation = Quaternion.Euler(0, -90, 0);
        return hubs;
    }

    // Each model is one flat-shaded mesh, with one submesh per paint.
    sealed class Model
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly Dictionary<string, List<int>> faces = new Dictionary<string, List<int>>();

        public Transform Attach(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            var white = new Color32[vertices.Count];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            mesh.colors32 = white;
            mesh.subMeshCount = faces.Count;
            var materials = new Material[faces.Count];
            int sub = 0;
            foreach (var group in faces)
            {
                mesh.SetTriangles(group.Value, sub);
                materials[sub++] = World.Mat(group.Key);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }

        void Face(string color, Vector3 outside, params Vector3[] p)
        {
            if (!faces.TryGetValue(color, out var indices))
                faces.Add(color, indices = new List<int>());
            if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), outside) < 0)
                Array.Reverse(p);
            int first = vertices.Count;
            vertices.AddRange(p);
            for (int i = 2; i < p.Length; i++)
            {
                indices.Add(first);
                indices.Add(first + i - 1);
                indices.Add(first + i);
            }
        }

        void Bridge(string color, Vector3[] a, Vector3[] b, Vector3 inside)
        {
            for (int i = 0; i < a.Length; i++)
            {
                int j = (i + 1) % a.Length;
                Face(color, (a[i] + a[j] + b[j] + b[i]) * .25f - inside, a[i], a[j], b[j], b[i]);
            }
        }

        // Octagonal barrels and beveled end caps keep highlights on the vehicle silhouette.
        void Box(string c, float x, float y, float z, float length, float height, float width,
                 float bevel = 0, float degrees = 0)
        {
            var center = new Vector3(x, y, z);
            var rotation = Quaternion.AngleAxis(degrees, Vector3.forward);
            float a = length * .5f, b = height * .5f, d = width * .5f;
            float r = Mathf.Min(bevel, Mathf.Min(a, b) * .72f, d * .72f);
            Vector3[] Ring(float offset, float cut)
            {
                float l = a - cut, h = b - cut, t = r - cut * .65f;
                Vector3 P(float u, float v) => center + rotation * new Vector3(u, v, offset);
                if (r <= 0) return new[] { P(-l, -h), P(l, -h), P(l, h), P(-l, h) };
                return new[] { P(-l+t,-h), P(l-t,-h), P(l,-h+t), P(l,h-t),
                               P(l-t,h), P(-l+t,h), P(-l,h-t), P(-l,-h+t) };
            }
            var near = Ring(r - d, 0);
            var far = Ring(d - r, 0);
            Bridge(c, near, far, center);
            for (int s = -1; s <= 1; s += 2)
            {
                var cap = Ring(s * d, r);
                if (r > 0) Bridge(c, s < 0 ? near : far, cap, center);
                Face(c, Vector3.forward * s, cap);
            }
        }

        void Drum(string c, float x, float y, float z, float radius, float width,
                  int count = 16, bool longitudinal = false)
        {
            Vector3 axis = longitudinal ? Vector3.right : Vector3.forward;
            Vector3 rim = longitudinal ? Vector3.forward : Vector3.right;
            var center = new Vector3(x, y, z);
            var a = new Vector3[count];
            var b = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float t = 2 * Mathf.PI * i / count;
                Vector3 p = center + radius * (Mathf.Cos(t) * rim + Mathf.Sin(t) * Vector3.up);
                a[i] = p - axis * width * .5f;
                b[i] = p + axis * width * .5f;
            }
            Bridge(c, a, b, center);
            Face(c, -axis, a);
            Face(c, axis, b);
        }

        public void Wheel()
        {
            Drum(Ink, 0, 0, 0, .433f, .306f, 24);
            for (int k = 0; k < 20; k++)
            {
                float angle = k * 18;
                float t = angle * Mathf.Deg2Rad;
                Box("232A36", .439f * Mathf.Cos(t), .439f * Mathf.Sin(t), 0, .042f, .094f, .315f, .009f, angle);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Drum("242F3C", 0, 0, s * .153f, .389f, .022f, 24);
                Drum(Ink, 0, 0, s * .166f, .336f, .014f, 24);
                Drum(Metal, 0, 0, s * .173f, .257f, .018f);
                Drum(Slate, 0, 0, s * .182f, .229f, .012f);
                Drum(Ivory, 0, 0, s * .19f, .194f, .015f);
                for (int k = 0; k < 6; k++)
                {
                    float t = k * Mathf.PI / 3;
                    Drum(Ink, .141f * Mathf.Cos(t), .141f * Mathf.Sin(t), s * .198f, .033f, .008f, 8);
                }
                Drum(Slate, 0, 0, s * .208f, .092f, .04f, 8);
                Drum(Gold, 0, 0, s * .229f, .05f, .01f, 6);
            }
        }

        void Arch(float x, int sign)
        {
            const int count = 8;
            Vector3 normal = Vector3.forward * sign;
            Vector3 P(int i, float r, float w)
            {
                float angle = i * Mathf.PI / count;
                return new Vector3(x + Mathf.Cos(angle) * r, TireRadius + Mathf.Sin(angle) * r, w * sign);
            }
            for (int i = 0; i < count; i++)
            {
                Vector3 a = P(i, .519f, .88f), b = P(i + 1, .519f, .88f);
                Face(Gold, normal, a, b, new Vector3(b.x, 1.116f, b.z), new Vector3(a.x, 1.116f, a.z));
                Vector3 p = P(i, .503f, 1.054f), q = P(i + 1, .503f, 1.054f);
                Vector3 u = P(i, .593f, 1.054f), v = P(i + 1, .593f, 1.054f);
                Vector3 radial = (p + q) * .5f - new Vector3(x, TireRadius, p.z);
                Face(Ink, normal, p, q, v, u);
                Face(Slate, radial, u, v, P(i + 1, .593f, .79f), P(i, .593f, .79f));
                Face(Ink, -radial, p, q, P(i + 1, .503f, .66f), P(i, .503f, .66f));
            }
        }

        void Window(int s, float a, float b, float c, float d)
        {
            // Corners run clockwise from the bottom left, on the outside of the cabin.
            Vector3 normal = Vector3.forward * s;
            Vector3 W(float u, float v, float z) =>
                new Vector3(Mathf.Lerp(Mathf.Lerp(a, b, v), Mathf.Lerp(d, c, v), u), 1.27f + v * .621f, z * s);
            void Panel(string paint, float l, float bottom, float r, float top, float z) =>
                Face(paint, normal, W(l, bottom, z), W(l, top, z), W(r, top, z), W(r, bottom, z));
            Panel(Ink, 0, 0, 1, 1, .856f);
            Panel(Glass, .043f, .069f, .957f, .943f, .861f);
            Panel("2D576E", .043f, .53f, .957f, .943f, .865f);
            Face(Sky, normal, W(.08f, .07f, .868f), W(.44f, .943f, .868f), W(.61f, .943f, .868f), W(.25f, .07f, .868f));
            Face(Sky, normal, W(.32f, .07f, .868f), W(.68f, .943f, .868f), W(.72f, .943f, .868f), W(.36f, .07f, .868f));
        }

        public void Body()
        {
            Box(Ink, 0, .485f, 0, 3.98f, .3f, 1.24f, .05f);
            Box(Gold, 0, .792f, 0, 1.77f, .65f, 1.76f);
            Box(Gold, -1.976f, .792f, 0, .12f, .65f, 1.76f);
            Box(Gold, 2.01f, .792f, 0, .19f, .65f, 1.76f);
            Box(Gold, .035f, 1.161f, 0, 4.145f, .195f, 1.764f, .039f);
            Box(Gold, 1.50f, 1.242f, 0, 1.151f, .091f, 1.54f, .042f);
            Box(Ink, 0, .987f, 0, 3.79f, .24f, 1.25f);
            // Body shell, upright tailgate and sloped windscreen.
            Vector3[] Cabin(float z) => new[] { new Vector3(-2.03f,1.21f,z),new Vector3(1.05f,1.21f,z),
                                                new Vector3(.616f,1.935f,z),new Vector3(-1.948f,1.935f,z) };
            var left = Cabin(-.85f);
            var right = Cabin(.85f);
            Bridge(Gold, left, right, new Vector3(-.6f, 1.56f, 0));
            Face(Gold, Vector3.back, left);
            Face(Gold, Vector3.forward, right);
            Box(Ink, .84f, 1.585f, 0, .744f, .044f, 1.597f, .016f, 121);
            Box(Glass, .859f, 1.595f, 0, .674f, .037f, 1.52f, .01f, 121);
            Box(Ink, -2f, 1.578f, 0, .623f, .036f, 1.57f, .017f, 83.5f);
            Box(Glass, -2.015f, 1.578f, 0, .543f, .028f, 1.49f, .011f, 83.5f);
            Box(Ink, -.661f, 1.938f, 0, 2.72f, .063f, 1.808f, .025f);
            Box(Ivory, -.665f, 1.983f, 0, 2.735f, .092f, 1.826f, .033f);
            for (int s = -1; s <= 1; s += 2)
            {
                Arch(-1.4f, s);
                Arch(1.4f, s);
                Window(s, -1.937f, -1.87f, -1.232f, -1.232f);
                Window(s, -1.177f, -1.177f, -.351f, -.351f);
                Window(s, -.252f, -.252f, .549f, .927f);
                Box(Honey, -.30f, .84f, s * .884f, .021f, .79f, .016f);
                Box(Honey, .786f, 1.036f, s * .884f, .018f, .391f, .016f);
                Box(Ink, -.099f, 1.144f, s * .902f, .213f, .049f, .043f, .012f);
                Box(Ink, -1.02f, 1.144f, s * .902f, .191f, .049f, .043f, .012f);
                Box(Ink, 0, .518f, s * .895f, 1.762f, .142f, .064f, .025f);
                Box(Slate, 0, .461f, s * .953f, 1.574f, .078f, .189f, .02f);
                Box(Honey, 0, .64f, s * .891f, 1.568f, .095f, .013f);
                Box(Ivory, 0, .702f, s * .898f, 1.562f, .036f, .013f);
                Box(Ink, .768f, 1.35f, s * .952f, .073f, .059f, .262f, .013f);
                Box(Ink, .757f, 1.43f, s * 1.099f, .105f, .205f, .158f, .031f);
                Box(Sky, .698f, 1.43f, s * 1.099f, .024f, .152f, .111f, .011f);
                for (int i = 0; i < 3; i++) Box(Ink, 1.18f + .061f * i, 1.152f, s * .888f, .022f, .088f, .016f, 0, -13);
                // Two snow peaks on the front door.
                Vector3 P(float x, float y) => new Vector3(x, y, s * .900f);
                Face(Ivory, Vector3.forward * s, P(-.036f, .795f), P(.165f, 1.05f), P(.364f, .795f));
                Face(Ivory, Vector3.forward * s, P(.25f, .795f), P(.425f, .995f), P(.593f, .795f));
                // Exposed rear corner lamps and bumper guards.
                Box(Ink, -2.054f, .905f, s * .735f, .087f, .49f, .231f, .024f);
                Box("FF3425", -2.105f, .99f, s * .735f, .046f, .224f, .171f, .016f);
                Box("FF992A", -2.105f, .815f, s * .735f, .046f, .083f, .171f, .011f);
                Box(Ivory, -2.105f, .732f, s * .735f, .04f, .05f, .17f);
                Box(Ink, 2.111f, .93f, s * .68f, .073f, .502f, .393f, .03f);
                Drum(Metal, 2.155f, 1.012f, s * .67f, .154f, .052f, 12, true);
                Drum(Ivory, 2.188f, 1.012f, s * .67f, .118f, .028f, 12, true);
                Box(Coral, 2.16f, .783f, s * .68f, .043f, .065f, .22f);
                Box(Slate, 2.163f, .633f, s * .502f, .142f, .332f, .113f, .021f);
            }
            Box(Ink, 2.11f, .976f, 0, .044f, .462f, .921f);
            for (int i = -3; i <= 3; i++) Box(Slate, 2.14f, .972f, i * .124f, .017f, .348f, .046f);
            Box(Ink, 2.082f, .561f, 0, .23f, .22f, 1.951f, .046f);
            Box(Ink, -2.043f, .565f, 0, .252f, .222f, 1.951f, .043f);
            Box(Metal, -2.182f, .561f, 0, .04f, .124f, .524f, .013f);
            Box("ED432D", -1.989f, 1.884f, 0, .069f, .053f, .485f);
        }

        public void Rack()
        {
            foreach (float x in new[] { -1.49f, .147f })
            {
                for (int s = -1; s <= 1; s += 2) Box(Ink, x, 2.083f, s * .732f, .124f, .119f, .094f, .014f);
                Box(Slate, x, 2.143f, 0, .092f, .064f, 1.82f, .02f);
                Box(Ink, x, 2.254f, -.332f, .067f, .234f, .724f, .016f);
            }
            // A slim upside-down touring kayak, with a raised keel and pointed ends.
            Vector3[] Hull(float x, float halfWidth, float lift, float height)
            {
                Vector3 V(float z, float y) => new Vector3(x, 2.174f + lift + y * height, -.33f + halfWidth * z);
                return new[] { V(-1, 0), V(-.88f, .54f), V(-.52f, .89f), V(0, 1), V(.52f, .89f), V(.88f, .54f), V(1, 0) };
            }
            var ribs = new[] {
                Hull(-2.48f,.012f,.114f,.041f),Hull(-2.033f,.209f,.037f,.13f),
                Hull(-1.46f,.323f,0,.163f),Hull(-.62f,.353f,0,.18f),
                Hull(.21f,.31f,0,.165f),Hull(.85f,.18f,.035f,.138f),Hull(1.32f,.012f,.132f,.052f)
            };
            for (int i = 0; i < ribs.Length - 1; i++)
            {
                var a = ribs[i]; var b = ribs[i + 1];
                Bridge(Coral, a, b, (a[0] + a[6] + a[3] + b[0] + b[6] + b[3]) / 6);
            }
            Face(Coral, Vector3.left, ribs[0]);
            Face(Coral, Vector3.right, ribs[ribs.Length - 1]);
            Box("268589", -.589f, 2.275f, .436f, 1.561f, .245f, .55f, .08f);
            foreach (float x in new[] { -1.032f, -.168f }) Box(Ink, x, 2.275f, .436f, .069f, .27f, .565f, .024f);
        }
    }
}

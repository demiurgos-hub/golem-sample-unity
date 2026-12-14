using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Mesh source in metres, Y up. Creatures face local +X.
// One vertex-painted mesh per articulated part.
public static partial class Foundry
{
    const string Studio = "Assets/Workshop/";
    static Vector3 V(float x = 0, float y = 0, float z = 0) => new Vector3(x, y, z);
    static Vector3 Y(float y) => Vector3.up * y;
    static Vector3 Rad(float a) => V(Cos(a), 0, Sin(a));
    static Quaternion R(float x = 0, float y = 0, float z = 0) => Quaternion.Euler(x, y, z);
    static Color C(string code, float gloss = .25f)
    {
        ColorUtility.TryParseHtmlString("#" + code, out var c);
        c.a = gloss;
        return c;
    }
    static readonly Color Ink = C("102832", .8f), Cream = C("FFF1D0", .6f), Teal = C("11636A", .82f),
        Jade = C("39CCAA"), Coral = C("F57558", .5f), Red = C("B33631"), Sea = C("258987"),
        Gold = C("CA8642", 1), Light = C("F7CE88", 1), Bronze = C("84462C", .9f), Black = C("081724"),
        Yellow = C("FFB52E", .66f), Stone = C("D5AC85"), Chalk = C("F7DAB2"), Slate = C("456374");
    static readonly int[] Both = { -1, 1 };
    static readonly Dictionary<string, Material> Paint = new Dictionary<string, Material>();
    static Material Finish(string shader)
    {
        if (Paint.TryGetValue(shader, out var material)) return material;
        string path = Studio + shader + ".mat";
        material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Dispatch/" + shader));
            AssetDatabase.CreateAsset(material, path);
        }
        Paint[shader] = material;
        return material;
    }
    static Transform Child(Transform parent, string name, Vector3 position = default)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    sealed class Part
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        public Transform Save(Transform parent, string name, Vector3 pos = default, string paint = "Enamel")
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string path = Studio + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved)
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
                mesh = saved;
                EditorUtility.SetDirty(mesh);
            }
            else AssetDatabase.CreateAsset(mesh, path);
            var t = Child(parent, name, pos);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Finish(paint);
            if (paint != "Enamel") renderer.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        public void TrimCourse(int first)
        {
            for (int i = first; i < vertices.Count; i++)
            {
                var p = vertices[i];
                float z = Max(0, Abs(p.z + .482f) - 2.98f);
                float edge = 9.33f * Sqrt(Max(0, 1 - z * z / (2.795f * 2.795f)));
                vertices[i] = V(Clamp(p.x, -edge, edge), p.y, p.z);
            }
        }
        public int Count => vertices.Count;
        int Point(Vector3 p, Color c, float u = 0, float v = 0)
        {
            int i = vertices.Count;
            vertices.Add(p); colors.Add(c); uv.Add(new Vector2(u, v));
            return i;
        }
        void Face(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color paint, float f = 0, float g = 0)
        {
            Face(Point(a, paint, f), Point(b, paint, f), Point(c, paint, g), Point(d, paint, g));
        }
        public void Occlusion(Vector3 p, float x, float z, float opacity = .55f)
        {
            var c = C("251B28", opacity);
            Face(Point(p + V(-x, 0, -z), c, -1, -1), Point(p + V(-x, 0, z), c, -1, 1),
                 Point(p + V(x, 0, z), c, 1, 1), Point(p + V(x, 0, -z), c, 1, -1));
        }

        // Sweep successive rings, bottom to top.
        public void Turn(Vector3 p, Color c, int n, Vector3 scale, Quaternion rot, params (float y, float radius)[] rings)
        {
            for (int j = 0; j < rings.Length; j++)
            {
                var (y, r) = rings[j];
                for (int i = 0; i < n; i++)
                {
                    int a = Point(p + rot * Vector3.Scale(Y(y) + Rad(i * 2 * PI / n) * r, scale), c);
                    if (j == 0) continue;
                    int b = i == n - 1 ? a - n + 1 : a + 1;
                    Face(a - n, a, b, b - n);
                }
            }
        }
        public void Orb(Vector3 p, Vector3 size, Color c, Quaternion rot = default, int n = 16)
        {
            if (rot == default) rot = Quaternion.identity;
            var profile = new (float, float)[n / 2 + 1];
            for (int i = 0; i < profile.Length; i++)
            {
                float a = i * PI / (n / 2) - PI / 2;
                profile[i] = (Sin(a), Cos(a));
            }
            Turn(p, c, n, size * .5f, rot, profile);
        }
        public void Tube(Vector3 a, Vector3 b, float r, Color c, float end = -1, int n = 12)
        {
            if (end < 0) end = r;
            float h = (b - a).magnitude;
            var rot = Quaternion.FromToRotation(Vector3.up, b - a);
            Turn(a, c, n, Vector3.one, rot, (0, 0), (0, r), (h, end), (h, 0));
        }
        public void Disc(Vector3 p, float radius, float height, Color c, int n = 32)
            => Tube(p - Y(height / 2), p + Y(height / 2), radius, c, radius, n);
        public void Ring(Vector3 p, float radius, float width, Color c, int n = 48)
        {
            var profile = new (float, float)[9];
            for (int i = 0; i < 9; i++)
            {
                float a = i * PI / 4;
                profile[i] = (width * Sin(a), radius + width * Cos(a));
            }
            Turn(p, c, n, Vector3.one, R(), profile);
        }
        public void Box(Vector3 p, Vector3 size, Color c, float bevel = .018f, Quaternion rot = default)
        {
            if (rot == default) rot = R();
            var h = size * .5f;
            float b = Min(bevel, Min(h.x, Min(h.y, h.z)) * .88f);
            Vector3 T(Vector3 v) => p + rot * v;
            for (int i = 0; i < 3; i++)
            {
                var a = i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                var u = V(a.z, a.x, a.y);
                var v = Vector3.Cross(a, u);
                var A = a * h[i]; var U = u * (h[(i + 1) % 3] - b); var W = v * (h[(i + 2) % 3] - b);
                foreach (int s in Both)
                {
                    var q = A * s;
                    Quad(T(q - U - s * W), T(q + U - s * W), T(q + U + s * W), T(q - U + s * W), c);
                    if (b == 0) continue;
                    foreach (int j in Both)
                    {
                        var e = q + U * j;
                        var f = e + (j * u - s * a) * b;
                        var w = W * (s * j);
                        Quad(T(e - w), T(f - w), T(f + w), T(e + w), c);
                        if (i != 0) continue;
                        foreach (int k in Both)
                        {
                            var corner = e + W * k;
                            var corner2 = f + W * k;
                            var corner3 = corner + (v * k - a * s) * b;
                            if (s * j * k > 0) Quad(T(corner), T(corner2), T(corner3), T(corner), c);
                            else Quad(T(corner), T(corner3), T(corner2), T(corner), c);
                        }
                    }
                }
            }
        }
        public void Banner(Vector3 at, float length, float width, Color c)
        {
            Vector3 P(int j, int sign)
            {
                float f = j / 32f;
                return at + V(f * length, -.27f * Sin(f * 3) + sign * width * (.5f - .25f * f), .22f * Sin(f * 6));
            }
            for (int j = 0; j < 32; j++)
                Quad(P(j, 1), P(j, -1), P(j + 1, -1), P(j + 1, 1), j == 4 || j == 6 || j == 26 ? Cream : c, j / 32f, (j + 1) / 32f);
        }
    }
}

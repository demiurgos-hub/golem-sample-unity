using UnityEngine;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

public static partial class Foundry
{
    static void Pad(Part p, Vector3 at)
    {
        p.Disc(at + Y(.016f), 1.205f, .067f, Bronze, 48);
        p.Disc(at + Y(.054f), 1.146f, .03f, Teal, 48);
        p.Disc(at + Y(.071f), .855f, .02f, Gold, 48);
        p.Ring(at + Y(.061f), 1.145f, .037f, Light);
        p.Ring(at + Y(.071f), .884f, .021f, Light);
        p.Ring(at + Y(.077f), .72f, .016f, Bronze);
        for (int i = 0; i < 32; i++)
        {
            float a = i * PI / 16;
            if (i % 4 == 0) p.Box(at + Rad(a) * 1.01f + Y(.076f), V(.143f, .015f, .143f), Cream, 0, R(0, 45 - a * Rad2Deg));
            else p.Box(at + Rad(a) * 1.01f + Y(.076f), V(.071f, .015f, .032f), Gold, 0, R(0, -a * Rad2Deg));
        }
        p.Box(at + Y(.088f), V(.72f, .012f, .72f), Bronze, 0, R(0, 45));
        p.Box(at + Y(.098f), V(.55f, .015f, .55f), Light, 0, R(0, 45));
        p.Box(at + Y(.11f), V(.235f, .014f, .235f), Teal, 0);
    }

    static void Planter(Transform root)
    {
        var p = new Part();
        p.Box(Y(.112f), V(2.07f, .226f, 3.83f), Slate, .095f);
        p.Box(Y(.25f), V(1.97f, .118f, 3.78f), Gold, .043f);
        p.Box(Y(.464f), V(1.767f, .526f, 3.58f), Teal, .119f);
        p.Box(Y(.75f), V(1.99f, .211f, 3.8f), Chalk, .083f);
        p.Box(Y(.84f), V(1.78f, .128f, 3.622f), Ink, .062f);
        foreach (int s in Both)
        {
            for (int j = -3; j <= 3; j++) p.Box(V(.875f * s, .48f, j * .45f), V(.074f, .291f, .076f), Sea);
            for (int j = -1; j <= 1; j++) p.Box(V(j * .466f, .47f, s * 1.784f), V(.151f, .151f, .072f), Light, .018f, R(0, 0, 45));
            // Low fluted gateposts, with a ceramic cap.
            var foot = V(0, .84f, 1.31f * s);
            p.Disc(foot + Y(.117f), .377f, .196f, Gold, 8);
            p.Tube(foot + Y(.204f), foot + Y(.749f), .273f, Cream, .209f);
            for (int j = 0; j < 10; j++)
                p.Tube(foot + Rad(j * PI / 5) * .24f + Y(.204f), foot + Rad(j * PI / 5) * .2f + Y(.744f), .038f, Stone, .033f, 6);
            p.Disc(foot + Y(.748f), .296f, .105f, Bronze);
            p.Disc(foot + Y(.869f), .387f, .18f, Chalk, 8);
            p.Disc(foot + Y(.982f), .294f, .065f, Teal);
            p.Orb(foot + Y(1.065f), V(.334f, .216f, .334f), Light);
        }
        for (int i = 0; i < 74; i++)
        {
            var a = V(Random.Range(-.755f, .755f), .877f, Random.Range(-1.68f, 1.68f));
            var d = Rad(Random.value * PI * 2);
            var col = new[] { C("17514A"), C("36997A"), C("659F65"), C("A2C575") }[i % 4];
            var tip = a + d * Random.Range(.2f, .47f) + Y(Random.Range(.27f, .617f));
            p.Tube(a, tip, .142f, col, .006f, 5);
            if (i % 3 == 0)
            {
                var bud = tip + Y(.113f);
                p.Tube(a, bud, .024f, Teal);
                for (int j = 0; j < 5; j++)
                    p.Orb(bud + Rad(j * PI * .4f) * .076f, V(.113f, .157f, .112f), i % 4 == 0 ? Cream : Coral, n: 6);
                p.Orb(bud + Y(.07f), Vector3.one * .124f, Light, n: 6);
            }
        }
        p.Save(root, "Colonnade - rose garden");
        var shade = new Part();
        for (int i = -1; i <= 1; i++) shade.Occlusion(V(0, .043f, i * 1.22f), 1.933f, 1.72f, .386f);
        shade.Save(root, "Colonnade - shade", default, "Contact");
    }

    static void Deck(Transform root)
    {
        var p = new Part();
        var banners = new Part();
        var shadows = new Part();
        // Straight aisles between two semicircular end bays.
        const int steps = 96;
        for (int i = 0; i < steps; i++)
        {
            // Keep the side edges straight across the sign transition.
            Vector3 E(float t, float inset = 0, float y = 0)
            {
                var a = Rad((i + t) * PI / 48);
                float z = Sign(Sin((i + .5f) * PI / 48)) * (2.98f + Abs(a.z) * (2.802f - inset));
                return V(a.x * (9.48f - inset), y, z - .482f);
            }
            p.Quad(V(0, -.045f), E(1, 0, -.045f), E(0, 0, -.045f), V(0, -.045f), Slate);
            p.Quad(E(0), E(1), E(1, 0, -1.7f), E(0, 0, -1.7f), i % 4 == 0 ? Ink : Teal);
            if (i % 4 == 0)
            {
                p.Tube(E(.5f, -.044f, -1.48f), E(.5f, -.044f, -.13f), .073f, Bronze);
                p.Orb(E(.5f, -.098f, -.822f), V(.216f, .261f, .172f), Gold, n: 8);
            }
            if (i >= 48 && i % 2 == 0)
            {
                var pos = E(1, -.059f, -.934f);
                p.Box(pos, V(.237f, .237f, .067f), Light, .015f, R(0, 0, 45));
                p.Box(pos + V(0, 0, -.03f), V(.145f, .145f, .101f), Ink, .014f, R(0, 0, 45));
            }
            if (i == 0 || i == 48)
            {
                var a = E(0);
                var mid = V(a.x, 0, -.482f);
                p.Box(mid - Y(.82f), V(.47f, 1.58f, 5.99f), Ink);
                p.Box(mid + V(-.166f * Sign(a.x), -.035f), V(.757f, .144f, 6.11f), Chalk, .04f);
                foreach (int j in Both)
                    p.Box(mid + V(j * .305f - .166f * Sign(a.x), .048f), V(.074f, .054f, 6.13f), Gold);
                foreach (int j in new[] { -1, 0, 1 })
                {
                    var basePost = mid + V(0, 0, j * 2.88f);
                    p.Disc(basePost + Y(.24f), .307f, .488f, Teal, 8);
                    p.Disc(basePost + Y(.48f), .348f, .092f, Light, 8);
                    p.Disc(basePost + Y(.75f), .227f, .46f, Cream, 8);
                    for (int k = 0; k < 6; k++)
                    {
                        var d = Rad(k * PI / 3) * .233f;
                        p.Tube(basePost + d + Y(.5f), basePost + d + Y(.985f), .026f, Bronze);
                    }
                    p.Tube(basePost + Y(.981f), basePost + Y(1.24f), .363f, Teal, .045f, 8);
                    p.Orb(basePost + Y(1.245f), Vector3.one * .136f, Gold, n: 8);
                    if (j == 0) continue;
                    for (int k = 0; k < 12; k++)
                    {
                        Vector3 Rope(int seg) => mid + V(0, .692f - .264f * Sin(PI * seg / 12), seg * .24f * j);
                        p.Tube(Rope(k), Rope(k + 1), .038f, Bronze);
                    }
                }
            }
            p.Quad(E(0, 0, .026f), E(0, .52f, .026f), E(1, .52f, .026f), E(1, 0, .026f), i % 4 == 0 ? Light : Chalk);
            foreach (float y in new[] { -.091f, -.41f, -1.467f })
                p.Tube(E(0, 0, y), E(1, 0, y), y < -.2f ? .086f : .118f, y < -.2f ? Gold : Stone, -1, 8);
            if (i % 4 == 0)
            {
                var a = E(0, .205f);
                bool back = i < 48;
                float h = back ? .754f : .245f;
                p.Disc(a + Y(.13f), .248f, .273f, Slate, 8);
                p.Disc(a + Y(h * .51f), .137f, h, Teal, 8);
                p.Disc(a + Y(h), .198f, .094f, Gold, 8);
                p.Orb(a + Y(h + .085f), Vector3.one * .219f, Light, n: 8);
                if (i != 44 && i != 92)
                {
                    p.Tube(a + Y(h - .077f), E(4, .205f, h - .077f), .048f, Gold);
                    if (back) p.Tube(a + Y(.369f), E(4, .205f, .369f), .036f, Ink);
                }
                if ((i == 8 || i == 24 || i == 40) && back)
                {
                    float pole = i == 8 || i == 40 ? 2.89f : 2.21f;
                    var top = a + Y(pole);
                    p.Tube(a, top, .072f, Ink, .038f);
                    p.Disc(top, .116f, .111f, Gold);
                    p.Orb(top + Y(.164f), V(.158f, .321f, .158f), Light);
                    banners.Banner(top - Y(.219f), i % 16 == 0 ? 2.447f : 3.26f, .353f, i % 16 == 0 ? Teal : Coral);
                    banners.Banner(top - Y(.524f), 1.566f, .096f, Cream);
                }
            }
        }

        // Cut each course to the parapet. The shorter dark apron is for keepers.
        for (int row = 0; row < 14; row++)
        {
            int first = p.Count;
            float z = -5.81f + row * .82f;
            float ext = 9.14f * Sqrt(Max(0, 1 - Pow(Max(0, Abs(z + .482f) - 2.91f) / 2.832f, 2)));
            int count = RoundToInt(ext * 1.46f) + row % 2;
            float w = 2 * ext / count;
            p.Box(V(0, -.108f, z), V(2 * ext, .176f, .829f), row < 3 ? Ink : C("A3826C"), 0);
            for (int i = 0; i < count; i++)
            {
                var c = Color.Lerp(C("C0967A"), C("F8DDB6"), Random.Range(.35f, .86f));
                if (row < 3) c = Color.Lerp(C("305261"), C("557785"), Random.value);
                p.Box(V(-ext + (i + .5f) * w, -.113f, z), V(w - .017f, .228f, .802f), c, .024f);
            }
            p.TrimCourse(first);
        }
        foreach (float z in new[] { -5.77f, -3.748f, 3.897f })
        {
            float len = z < -5 ? 10.3f : 16.68f;
            p.Box(V(0, .012f, z), V(len, .036f, .139f), Gold, .012f);
            p.Box(V(0, .023f, z + .113f), V(len, .023f, .039f), Light, 0);
        }
        for (int i = -9; i <= 9; i++)
            p.Box(V(.78f * i, .02f, -3.978f), V(.125f, .024f, .125f), Cream, 0, R(0, 45));
        foreach (int s in Both)
        {
            for (int j = -7; j <= 7; j++)
            {
                float x = j * .575f;
                float z = s * (2.963f - Max(0, Abs(x) - 2.91f) * .46f);
                p.Box(V(x, .016f, z), V(j % 4 == 0 ? .228f : .12f, .023f, j % 4 == 0 ? .228f : .12f), Teal, 0, R(0, 45));
                if (j % 4 == 0) p.Box(V(x, .031f, z), V(.106f, .021f, .106f), Light, 0, R(0, 45));
            }
            foreach (int j in Both)
            {
                var at = V(6.15f * s, 0, 1.57f * j);
                Pad(p, at);
                shadows.Occlusion(at + Y(.035f), 1.836f, 1.836f, .37f);
            }
            // End stops and cascades of trumpet flowers.
            p.Disc(V(7.46f * s, .146f, -4.61f), .445f, .327f, Teal, 8);
            p.Disc(V(7.46f * s, .353f, -4.61f), .443f, .096f, Gold, 8);
            p.Orb(V(7.46f * s, .57f, -4.61f), V(.44f, .517f, .44f), Cream);
            foreach (int side in Both)
            {
                var basePoint = V(8.17f * s, .072f, side * 3.98f - .482f);
                for (int j = 0; j < 39; j++)
                {
                    var bud = basePoint + V(Random.Range(-.65f, .72f), Random.Range(-.172f, .2f), Random.Range(-.37f, .37f));
                    var end = bud + Y(Random.Range(.33f, .92f)) + Rad(j * 2.4f) * .49f;
                    p.Orb((bud + end) / 2, V(.221f, (end - bud).magnitude, .184f), j % 2 == 0 ? C("398B76") : Teal, Quaternion.FromToRotation(Vector3.up, end - bud), 8);
                    if (j % 3 == 0) p.Tube(end - Y(.177f), end, .021f, j % 4 == 0 ? Cream : Coral, .11f, 5);
                }
            }
        }
        p.Save(root, "Terrace - masonry and pads");
        banners.Save(root, "Terrace - pennants", default, "Silk");
        shadows.Save(root, "Terrace - shade", default, "Contact");
    }
}


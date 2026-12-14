using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Foundry
{
    static Transform Swift(Transform root)
    {
        var b = new Part();
        b.Orb(V(0, 1.12f), V(1.13f, .77f, .74f), Cream, R(0, 0, 20), 24);
        b.Orb(V(-.06f, 1.22f), V(1.22f, .61f, .8f), Teal, R(0, 0, 16));
        b.Tube(V(.26f, 1.22f), V(.44f, 1.66f), .22f, Gold, .175f);
        b.Orb(V(.36f, 1.43f), V(.69f, .27f, .67f), Red);
        b.Ring(V(.38f, 1.48f), .286f, .06f, Coral);
        b.Orb(V(.44f, 1.79f), V(.84f, .77f, .8f), Cream, n: 24);
        b.Orb(V(.39f, 1.94f), V(.94f, .57f, .86f), Ink, n: 24);
        b.Tube(V(.73f, 1.76f), V(1.28f, 1.69f), .165f, Gold, .012f, 8);
        b.Tube(V(.76f, 1.8f), V(1.28f, 1.7f), .128f, Light, .005f, 8);
        for (int i = 0; i < 3; i++)
            b.Orb(V(.08f + i * .12f, 2.1f + i * .056f), V(.74f - i * .11f, .155f, .18f), i == 1 ? Coral : Red, R(0, 0, -18));
        foreach (int s in Both)
        {
            b.Orb(V(.56f, 1.87f, s * .337f), V(.45f, .45f, .18f), Gold);
            b.Orb(V(.58f, 1.87f, s * .38f), V(.33f, .34f, .18f), Ink);
            b.Orb(V(.62f, 1.885f, s * .463f), V(.128f, .185f, .048f), Jade);
            b.Orb(V(.65f, 1.936f, s * .482f), Vector3.one * .067f, Cream, n: 8);
            for (int j = 0; j < 3; j++)
            {
                b.Orb(V(-.33f + j * .094f, 1.28f - j * .109f, s * (.314f + .03f * j)), V(1.08f - j * .14f, .22f, .19f),
                    j == 0 ? Sea : j == 1 ? Teal : Ink, R(0, s * 7, -7 + j * 6));
            }
            b.Tube(V(.12f, 1.21f, s * .35f), V(.12f, 1.21f, s * .51f), .155f, Gold, .14f);
            b.Orb(V(.12f, 1.21f, s * .51f), V(.163f, .163f, .07f), Light);
            b.Orb(V(-.85f, 1.2f, s * .135f), V(1.18f, .128f, .222f), Ink, R(0, s * 12, -21));
            b.Orb(V(-.99f, 1.304f, s * .15f), V(.79f, .075f, .171f), Jade, R(0, s * 12, -20));
        }
        var silk = new Part();
        silk.Banner(V(-.12f, 1.52f), -1.42f, .19f, Coral);
        var body = b.Save(root, "Swift - porcelain breast");
        silk.Save(body, "Swift - scarf", default, "Silk");
        return body;
    }

    static Transform Porter(Transform root)
    {
        var b = new Part();
        b.Orb(V(-.07f, .48f), V(1.96f, .72f, 1.46f), Ink, n: 24);
        b.Orb(V(-.11f, .66f), V(1.98f, .63f, 1.57f), Gold, n: 24);
        b.Orb(V(-.14f, .73f), V(1.97f, .84f, 1.59f), Cream, n: 28);
        b.Orb(V(.75f, .6f), V(.97f, .81f, 1.16f), Teal, n: 24);
        b.Orb(V(.74f, .79f), V(.88f, .51f, 1.07f), Sea, n: 24);
        b.Box(V(-.14f, 1.075f), V(1.44f, .14f, 1.03f), Bronze, .06f);
        b.Box(V(-.14f, 1.14f), V(1.4f, .115f, 1), Ink, .04f);
        foreach (int s in Both)
        {
            b.Orb(V(.99f, .64f, s * .414f), V(.45f, .44f, .32f), Gold);
            b.Orb(V(1.065f, .68f, s * .46f), V(.38f, .34f, .31f), Black);
            b.Orb(V(1.153f, .73f, s * .571f), V(.191f, .213f, .136f), Jade);
            b.Orb(V(1.17f, .8f, s * .612f), Vector3.one * .079f, Cream, n: 8);
            var tip = V(1.32f, 1.35f, .48f * s);
            b.Tube(V(.86f, .93f, s * .26f), tip, .034f, Ink, .021f);
            b.Orb(tip, Vector3.one * .155f, Coral);
            b.Tube(V(1.06f, .48f, s * .29f), V(1.29f, .42f, s * .16f), .092f, Gold, .046f);
            for (int j = -1; j < 2; j++)
            {
                b.Orb(V(j * .39f - .14f, .82f, s * (.76f - .068f * Abs(j))), V(.22f, .22f, .11f), Teal);
                b.Orb(V(j * .39f - .14f, .82f, s * (.8f - .068f * Abs(j))), V(.1f, .1f, .08f), Light);
            }
            foreach (int j in Both)
                b.Tube(V(-.14f + j * .45f, 1.18f, s * .42f), V(-.14f + j * .45f, .65f, s * .745f), .057f, Bronze);
        }
        var body = b.Save(root, "Porter - carapace");
        var parcel = new Part();
        parcel.Box(V(), V(1.29f, .86f, .86f), Yellow, .08f);
        foreach (int i in Both)
        {
            parcel.Box(V(.406f * i), V(.106f, .89f, .89f), Ink, .03f);
            foreach (int j in Both) foreach (int k in Both)
                    parcel.Box(V(i * .584f, j * .37f, k * .37f), V(.177f, .164f, .164f), Cream, .032f);
        }
        for (int face = -1; face <= 1; face++)
            for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++)
                {
                    if (Insignia.Rows[y][x] != '#') continue;
                    var p = V((x - 4) * .068f, .441f, (4 - y) * .068f);
                    var rot = R(90 * face);
                    parcel.Box(rot * p, V(.071f, .023f, .071f), x == 4 && y == 4 ? Cream : Ink, 0, rot);
                }
        parcel.Save(body, "D-07", V(-.14f, 1.615f));
        return body;
    }

    static Transform Keeper(Transform root)
    {
        var b = new Part();
        b.Turn(V(), Teal, 20, Vector3.one, R(), (.26f, 0), (.28f, .42f), (.41f, .43f), (.84f, .295f), (.94f, .2f), (.94f, 0));
        b.Ring(Y(.36f), .42f, .028f, Light);
        b.Orb(Y(.79f), V(.78f, .37f, .72f), Sea);
        b.Ring(Y(.91f), .285f, .081f, Coral);
        b.Orb(Y(1.19f), V(.83f, .68f, .78f), Cream);
        b.Orb(V(.247f, 1.165f), V(.43f, .42f, .72f), Ink);
        b.Orb(V(.122f, 1.409f), V(1.025f, .14f, .92f), Gold);
        b.Orb(Y(1.475f), V(.95f, .394f, .91f), Teal);
        b.Ring(Y(1.474f), .45f, .037f, Ink);
        b.Box(V(.464f, 1.514f), V(.064f, .173f, .173f), Light, .014f, R(45));
        b.Box(V(-.348f, .663f), V(.28f, .502f, .604f), Bronze, .046f);
        b.Box(V(-.475f, .745f), V(.119f, .267f, .641f), Gold, .04f);
        foreach (int s in Both)
        {
            b.Orb(V(.438f, 1.176f, .133f * s), V(.06f, .167f, .084f), Jade);
            b.Orb(V(.033f, .686f, .371f * s), V(.26f, .426f, .226f), Teal, R(s * -16));
            b.Orb(V(.103f, .484f, .422f * s), Vector3.one * .205f, Gold);
        }
        return b.Save(root, "Post - cap and cape");
    }

    static void Feet(Transform root, Clockwork rig, int count, string name)
    {
        var shadow = new Part();
        bool beetle = count == 6, bird = name == "Swift";
        shadow.Occlusion(Y(.104f), beetle ? 1.52f : 1, beetle ? 1.19f : .72f, .62f);
        rig.legs = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            int s = i % 2 == 0 ? 1 : -1;
            float x = beetle ? i / 2 - 1 : 0;
            var foot = V(x * .22f, bird ? -.87f : beetle ? -.41f : -.305f, s * (beetle ? .465f : .066f));
            var knee = V(beetle ? x * .16f : bird ? -.15f : .015f, bird ? -.4f : beetle ? .056f : -.1f, beetle ? s * .345f : 0);
            var b = new Part();
            b.Tube(V(), knee, bird ? .062f : .094f, Gold);
            b.Tube(knee, foot, bird ? .056f : .09f, beetle ? Teal : Bronze, .051f);
            b.Orb(knee, Vector3.one * (bird ? .201f : .249f), Ink, n: 12);
            b.Orb(knee + V(0, 0, s * .081f), Vector3.one * .139f, Light, n: 12);
            b.Orb(foot, V(bird ? .485f : .306f, .168f, .214f), bird ? Gold : Ink);
            b.Tube(foot, Vector3.Lerp(foot, knee, .41f), .081f, Gold);
            if (bird) foreach (int sign in Both) b.Tube(foot, foot + V(.281f, -.044f, .122f * sign), .046f, Light, .021f);
            var pivot = V(x * .54f, .09f - foot.y, s * (beetle ? .527f : .155f));
            rig.legs[i] = b.Save(root, name + " - leg " + i, pivot);
            shadow.Occlusion(pivot + foot + Y(.016f), .38f, .226f, .48f);
        }
        shadow.Save(root, name + " - shade", default, "Contact");
    }
}

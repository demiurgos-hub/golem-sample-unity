using UnityEngine;
using static UnityEngine.Mathf;
using Random = UnityEngine.Random;

public static partial class Foundry
{
    static void Horizon(Transform root)
    {
        var clouds = new Part();
        var mountains = new Part();
        for (int i = 0; i < 66; i++)
        {
            var p = V(Random.Range(-20f, 20f), Random.Range(-15f, -10.9f), Random.Range(-1f, 25f));
            for (int j = 0; j < 8; j++)
            {
                float h = Random.Range(2f, 5f);
                clouds.Orb(p + V(Random.Range(-4f, 4f), 0, Random.Range(-2f, 2f)), V(h * 2.15f, h * .902f, h * 1.09f), Color.white, n: 16);
            }
        }
        clouds.Save(root, "Cloud sea", default, "Cumulus");
        for (int i = 0; i < 24; i++)
        {
            var top = V(Random.Range(-16f, 16f), Random.Range(-10.2f, -6.8f), Random.Range(10.9f, 16.9f));
            float r = Random.Range(.9f, 3.8f);
            mountains.Tube(top - Y(13), top, r * 1.58f, Slate, r * .19f, 7);
            mountains.Tube(top - Y(2.4f), top + Y(.168f), r * .45f, Cream, r * .113f, 7);
        }
        foreach (int s in Both)
        {
            var top = V(s * 10.67f, -4.527f, 8.35f + s * .946f);
            for (int j = 0; j < 14; j++)
            {
                var a = Rad(j * 2.4f) * Random.Range(.44f, 2.13f) + top - Y(Random.value * 2);
                mountains.Tube(a - Y(11), a, 1.53f, j % 2 == 0 ? Teal : Slate, .67f, 6);
                mountains.Orb(a, V(1.47f, .58f, 1.47f), Sea, n: 8);
            }
            mountains.Disc(top, 1.33f, .281f, Chalk);
            mountains.Tube(top, top + Y(2.297f), .69f, Cream, .423f);
            mountains.Disc(top + Y(2.179f), .686f, .236f, Red);
            mountains.Disc(top + Y(2.714f), .377f, .95f, Ink);
            mountains.Tube(top + Y(3.094f), top + Y(3.79f), .666f, Teal, 0);
            for (int j = 0; j < 10; j++)
                mountains.Tube(top + Rad(j * PI / 5) * .484f + Y(2.21f), top + Rad(j * PI / 5) * .484f + Y(3.132f), .047f, Gold);
        }
        mountains.Save(root, "Distant beacons");
        for (int j = 0; j < 3; j++)
        {
            var p = new Part();
            var silk = new Part();
            p.Orb(V(), V(3.44f, .592f, .813f), Bronze);
            p.Box(Y(.137f), V(2.982f, .16f, .779f), Teal);
            p.Tube(V(-1.48f, .128f), V(2, .407f), .044f, Gold);
            p.Tube(V(), Y(2.767f), .047f, Ink);
            silk.Banner(Y(2.72f), 1.26f, .253f, Coral);
            foreach (int s in Both)
            {
                Vector3 Sail(int k, float u)
                {
                    float t = k / 10f;
                    return V(s * (.087f + u * (1 - t * .926f) * (s < 0 ? .89f : 1.324f)), .422f + t * (s < 0 ? 1.622f : 2.046f), -.316f * Sin(u * PI) * (1 - t));
                }
                for (int k = 0; k < 10; k++)
                    for (int i = 0; i < 6; i++)
                    {
                        float l = i / 6f, r = (i + 1) / 6f;
                        silk.Quad(Sail(k, l), Sail(k + 1, l), Sail(k + 1, r), Sail(k, r), k == 1 || k == 7 || i == 0 ? (j == 1 ? Teal : Coral) : Cream);
                    }
            }
            var boat = p.Save(root, "Sky skiff " + j, j == 0 ? V(-5.3f, -3.8f, 9.43f) : j == 1 ? V(2.84f, -3.54f, 10.76f) : V(9, -3.72f, 6));
            boat.localScale = Vector3.one * (j == 0 ? .79f : j == 1 ? .96f : .64f);
            silk.Save(boat, "Reefed sails " + j, default, "Silk");
            boat.gameObject.AddComponent<AirCurrent>().offset = 2.7f * j;
        }
    }
}

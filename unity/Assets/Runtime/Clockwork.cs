using UnityEngine;
using static UnityEngine.Mathf;

public static class Insignia
{
    public static readonly string[] Rows ={
        "....#....","...###...","..##.##..",".##...##.","##..#..##",
        ".##...##.","..##.##..","...###...","....#...."
    };
}

public sealed class Clockwork : MonoBehaviour
{
    public Transform body;
    public Transform[] legs;
    public float restingYaw;
    public GameObject localMarker;
    public Transform FaceTarget { get; set; }
    Vector3 previous;
    Vector3[] hinges;
    float phase, gait;
    Quaternion facing;

    void Start()
    {
        previous = transform.position;
        hinges = System.Array.ConvertAll(legs, t => t.localPosition);
        facing = Quaternion.Euler(0, restingYaw, 0);
        transform.rotation = facing;
    }

    void LateUpdate()
    {
        var d = transform.position - previous;
        previous = transform.position;
        d.y = 0;
        bool beetle = legs.Length == 6;
        float dt = Time.deltaTime;
        gait = MoveTowards(gait, d.magnitude > dt * .1f ? 1 : 0, dt * 9);
        var direction = FaceTarget ? FaceTarget.position - transform.position : d;
        direction.y = 0;
        if (direction.sqrMagnitude > .000001f) facing = Quaternion.FromToRotation(Vector3.right, direction.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, dt * (beetle ? 240 : 440));
        phase += d.magnitude * (beetle ? 5.8f : 7.6f);
        for (int i = 0; i < legs.Length; i++)
        {
            float p = phase + (i + i / 2) * PI;
            legs[i].localPosition = hinges[i] + gait * new Vector3(Cos(p) * (beetle ? .175f : .135f), Max(0, Sin(p)) * .142f, 0);
            legs[i].localRotation = Quaternion.Euler(0, 0, Cos(p) * gait * (beetle ? 10 : 17));
        }
        float bob = Sin(Time.time * 3 + previous.x) * .018f - gait * Cos(phase * 2) * (beetle ? .019f : .051f);
        body.localPosition = Vector3.up * bob;
        body.localRotation = Quaternion.Euler(gait * Sin(phase) * 4, 0, Sin(Time.time * 2) * 1.3f - gait * 3);
    }
}

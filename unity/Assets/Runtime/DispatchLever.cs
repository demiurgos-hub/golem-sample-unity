using Roost.Net;
using UnityEngine;

// A trip change is the acknowledgement. Rejoining only sets the resting pose.
public sealed class DispatchLever : LeverView
{
    public Transform arm;
    public AudioSource ratchet;
    public int Pulls { get; private set; }
    int seen;
    float start, end, elapsed;

    static float Angle(int trip) => (trip & 1) == 0 ? 39 : -39;

    protected override void OnSpawned(SyncedLever state)
    {
        seen = state.Trip;
        end = Angle(seen);
        elapsed = 1;
        arm.localRotation = Quaternion.Euler(0, 0, end);
    }

    protected override void OnUpdated(SyncedLever state)
    {
        if (state.Trip == seen) return;
        start = end;
        seen = state.Trip;
        end = Angle(seen);
        elapsed = 0;
        Pulls++;
        ratchet.Play();
    }

    void Update()
    {
        if (elapsed >= .72f) return;
        elapsed += Time.deltaTime;
        var angle = Mathf.SmoothStep(start, end, elapsed / .29f);
        float impact = Mathf.Max(0, elapsed - .29f);
        angle += Mathf.Sign(end) * 6 * Mathf.Sin(impact * 49) * Mathf.Exp(-impact * 14);
        arm.localRotation = Quaternion.Euler(0, 0, angle);
    }
}

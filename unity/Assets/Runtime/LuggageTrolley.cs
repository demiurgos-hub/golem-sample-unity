using Roost.Net;
using UnityEngine;

public sealed class LuggageTrolley : TrolleyView
{
    public Transform[] casters;
    public Transform luggage;
    public GameObject grip;
    Vector3 previous;
    float phase, roll;

    protected override void OnSpawned(SyncedTrolley state)
    {
        previous = transform.position;
        grip.SetActive(state.DriverId != 0);
    }

    protected override void OnUpdated(SyncedTrolley state) => grip.SetActive(state.DriverId != 0);

    void LateUpdate()
    {
        var delta = transform.position - previous;
        previous = transform.position;
        phase += delta.magnitude / .158f;
        roll = Mathf.MoveTowards(roll, delta.sqrMagnitude > .000001f ? 1 : 0, Time.deltaTime * 10);
        if (delta.sqrMagnitude > .000001f)
        {
            var direction = Quaternion.LookRotation(delta.normalized);
            foreach (var t in casters)
            {
                t.localRotation = Quaternion.RotateTowards(t.localRotation, direction, 720 * Time.deltaTime);
                t.GetChild(0).localRotation = Quaternion.Euler(phase * Mathf.Rad2Deg, 0, 0);
            }
        }
        luggage.localRotation = Quaternion.Euler(roll * Mathf.Sin(phase) * 1.5f, 0, roll * Mathf.Cos(phase * .8f));
    }
}

using GolemEngine.Unity;
using UnityEngine;

[GolemEntity("Trolley", Global = true, Persistent = false)]
public sealed class TrolleySchema : MonoBehaviour
{
    [GolemVar(1)] public long DriverId;
    [GolemVar(2)] public int SurfaceRevision;
    [GolemVar(3)] public bool Updating;
}

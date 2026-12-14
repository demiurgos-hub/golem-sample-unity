using GolemEngine.Unity;
using UnityEngine;

[GolemEntity("Lever", Global = true, Persistent = false)]
public sealed class LeverSchema : MonoBehaviour
{
    [GolemVar(1)] public int Trip;
    [GolemVar(2)] public bool Active;
    [GolemVar(3)] public bool Blocked;
}

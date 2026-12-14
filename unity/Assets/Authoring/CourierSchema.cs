using GolemEngine.Unity;
using UnityEngine;

[GolemEntity("Courier", Global = true, Persistent = false)]
public sealed class CourierSchema : MonoBehaviour
{
    [GolemVar(1, GolemSync.Once)] public string DefinitionId;
    [GolemVar(2, GolemSync.Once)] public float Speed;
    [GolemVar(3)] public float GoalX;
    [GolemVar(4)] public float GoalZ;
    [GolemVar(5)] public bool Travelling;
}

using GolemEngine.Unity;
using UnityEngine;

[GolemEntity("Keeper", Global = true, Persistent = false)]
public sealed class KeeperSchema : MonoBehaviour
{
    [GolemVar(1, GolemSync.Once)] public int Badge;
}

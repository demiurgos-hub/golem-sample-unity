using UnityEngine;

public sealed class AirCurrent : MonoBehaviour
{
    public float offset;
    Vector3 home;
    void Start() => home = transform.localPosition;
    void Update()
    {
        float t = Time.time + offset;
        transform.localPosition = home + new Vector3(Mathf.Sin(t * .17f) * .92f, Mathf.Sin(t * .73f) * .177f, 0);
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t) * 4);
    }
}

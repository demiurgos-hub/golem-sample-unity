using System;
using UnityEngine;
using GolemEngine.Unity;

public sealed class TerraceLayout : MonoBehaviour
{
    [Serializable] public class Placement { public string id, template; public float x, z; }
    [Serializable] public class Layout { public Placement[] placements; }
    public TextAsset source;
    public void Awake()
    {
        foreach (var p in JsonUtility.FromJson<Layout>(source.text).placements)
        {
            var t = transform.Find(p.id);
            if (!t || t.GetComponent<GolemObjectTemplate>().TemplateID != p.template)
                throw new InvalidOperationException("Rebuild station for placement " + p.id);
            t.localPosition = new Vector3(p.x, 0, p.z);
        }
    }
}

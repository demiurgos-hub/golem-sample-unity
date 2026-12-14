using System;
using System.Collections.Generic;
using GolemEngine.Unity.Editor;
using UnityEngine;

public sealed class CourierSettings : ScriptableObject
{
    public string Key;
    [Range(.5f, 6f)] public float MetresPerSecond;
}

[UnityEditor.InitializeOnLoad]
public sealed class CourierAdapter : IGolemContentAdapter
{
    public const string Id = "dispatch-courier";
    static CourierAdapter() => GolemContentAdapters.Register(Id, new CourierAdapter());

    public void Capture(UnityEngine.Object source, GolemContentBuilder builder)
    {
        var settings = (CourierSettings)source;
        var speed = settings.MetresPerSecond;
        if (!(speed >= .5f && speed <= 6f)) throw new ArgumentException("Expected 0.5 to 6 m/s");
        var type = new GolemContentType { Name = "Courier", Definition = true, Entity = "Courier" };
        type.Fields.Add(new GolemContentField("speed", "float32"));
        builder.Type(type);
        builder.Definition(type.Name, settings.Key, new Dictionary<string, object> { ["speed"] = speed }, "courier");
    }
}

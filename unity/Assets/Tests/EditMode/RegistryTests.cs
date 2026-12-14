using GolemEngine.Unity;
using GolemEngine.Unity.Editor;
using NUnit.Framework;
using Roost.Net;
using UnityEditor;
using UnityEngine;

public sealed class RegistryTests
{
    [Test]
    public void FreightIsBoundToTheSharedRegistry()
    {
        var registry = AssetDatabase.LoadAssetAtPath<GolemPrefabRegistry>("Assets/Authoring/Entities.asset");
        var lever = registry.GetPrefab("Lever").GetComponent<DispatchLever>();
        Assert.IsNotNull(lever.arm);
        Assert.IsFalse(lever.ratchet.playOnAwake);
        Assert.Greater(lever.ratchet.clip.samples, 12000);
        var cart = registry.GetPrefab("Trolley");
        Assert.IsNotNull(cart.GetComponent<GolemTransformBinding>());
        Assert.IsNotNull(cart.GetComponent<GolemNavigationSource>());
        Assert.IsNotNull(cart.GetComponent<BoxCollider>());
        Assert.That(cart.GetComponent<LuggageTrolley>().casters, Has.Length.EqualTo(4));
    }

    [Test]
    public void EverySelectedCourierHasItsOwnBoundPresentation()
    {
        Dispatch.Validate();
        var set = AssetDatabase.LoadAssetAtPath<GolemContentExportSet>("Assets/Editor/Dispatch.asset");
        var registry = AssetDatabase.LoadAssetAtPath<GolemDefinitionPrefabRegistry>("Assets/Authoring/Definitions.asset");
        registry.Validate();
        Assert.That(set.Roots, Has.Count.EqualTo(2));
        var prefabs = new System.Collections.Generic.HashSet<GameObject>();
        foreach (var root in set.Roots)
        {
            var id = set.Namespace + "/Courier/" + ((CourierSettings)root.Source).Key;
            var prefab = registry.GetPrefab("Courier", id);
            Assert.That(prefabs.Add(prefab), Is.True);
            Assert.IsNotNull(prefab.GetComponent<GolemTransformBinding>());
            Assert.IsNotNull(prefab.GetComponent<CourierView>());
            Assert.IsNull(prefab.GetComponent<CourierSchema>());
            Assert.That(prefab.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(2));
        }
        Assert.That(registry.GetPrefab("Courier", StationClient.SwiftId).GetComponent<Clockwork>().legs, Has.Length.EqualTo(2));
        var porter = registry.GetPrefab("Courier", StationClient.PorterId).GetComponent<Clockwork>();
        Assert.That(porter.legs, Has.Length.EqualTo(6));
        Assert.IsNotNull(porter.body.Find("D-07"));
    }
}

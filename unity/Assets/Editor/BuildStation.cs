using GolemEngine.Unity;
using GolemEngine.Unity.Editor;
using Roost.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class Foundry
{
    const string ScenePath = "Assets/CloudRoost.unity";
    static T Asset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/" + path);

    static GameObject Creature(string name)
    {
        bool keeper = name == "Keeper", swift = name == "Swift";
        string path = keeper ? "Assets/Authoring/Keeper.prefab" : Studio + name + ".prefab";
        var go = keeper ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
        if (keeper)
        {
            StripArt(go);
            if (!go.GetComponent<KeeperView>()) go.AddComponent<KeeperView>();
        }
        else
        {
            go.AddComponent<GolemTransformBinding>();
            go.AddComponent<CourierView>();
        }
        var rig = go.AddComponent<Clockwork>();
        rig.restingYaw = keeper ? 62 : 17;
        var root = go.transform;
        rig.body = keeper ? Keeper(root) : swift ? Swift(root) : Porter(root);
        Feet(root, rig, keeper || swift ? 2 : 6, name);
        if (keeper)
        {
            var marker = new Part();
            marker.Ring(Y(.058f), .587f, .033f, Jade);
            marker.Tube(Y(1.796f), Y(2.006f), .006f, Jade, .143f, 4);
            rig.localMarker = marker.Save(root, "Post - local badge").gameObject;
            rig.localMarker.SetActive(false);
        }
        var result = PrefabUtility.SaveAsPrefabAsset(go, path);
        if (keeper) PrefabUtility.UnloadPrefabContents(go);
        else Object.DestroyImmediate(go);
        return result;
    }
    static void StripArt(GameObject go)
    {
        while (go.transform.childCount > 0) Object.DestroyImmediate(go.transform.GetChild(0).gameObject);
        foreach (var c in go.GetComponents<Component>())
            if (c is Clockwork || c is DispatchLever || c is LuggageTrolley || c is AudioSource) Object.DestroyImmediate(c);
    }
    static void Decorate(string path, System.Action<Transform> paint)
    {
        var go = PrefabUtility.LoadPrefabContents(path);
        try
        {
            StripArt(go);
            paint(go.transform);
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
    }

    [MenuItem("Cloud Roost/Rebuild lever and trolley")]
    public static void RebuildFreight()
    {
        Paint.Clear();
        GolemScribeScheduler.RunSuppressed(PaintFreight);
        Dispatch.Export();
    }

    static void PaintFreight()
    {
        Decorate("Assets/Authoring/Lever.prefab", Lever);
        Decorate("Assets/Authoring/Trolley.prefab", Trolley);
    }

    [MenuItem("Cloud Roost/Rebuild artwork and scene")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild Cloud Roost",
            "Replace the saved sample scene and model artwork from the Foundry recipes?", "Rebuild", "Cancel")) return;
        if (!AssetDatabase.IsValidFolder("Assets/Workshop")) AssetDatabase.CreateFolder("Assets", "Workshop");
        var prev = Random.state;
        try
        {
            Random.InitState(307);
            GolemScribeScheduler.RunSuppressed(Assemble);
        }
        finally { Random.state = prev; }
        Dispatch.Validate();
    }

    static void Assemble()
    {
        Paint.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var registry = Asset<GolemDefinitionPrefabRegistry>("Authoring/Definitions.asset");
        registry.Upsert("Courier", StationClient.SwiftId, Creature("Swift"));
        registry.Upsert("Courier", StationClient.PorterId, Creature("Porter"));
        EditorUtility.SetDirty(registry);
        Creature("Keeper");
        PaintFreight();
        Decorate("Assets/World/deck.prefab", Deck);
        Decorate("Assets/World/planter.prefab", Planter);
        var layout = new GameObject("Cloud Roost").AddComponent<TerraceLayout>();
        layout.source = Asset<TextAsset>("World/placements.json");
        foreach (var p in JsonUtility.FromJson<TerraceLayout.Layout>(layout.source.text).placements)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("World/" + p.template + ".prefab"), layout.transform);
            go.name = p.id;
            go.transform.localPosition = V(p.x, 0, p.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        }
        Horizon(Child(null, "The cloud line"));

        var camera = new GameObject("Station overlook").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();
        camera.orthographic = true;
        camera.orthographicSize = 6.39f;
        camera.transform.rotation = R(41, -9);
        camera.transform.position = Y(.47f) - camera.transform.forward * 26;
        camera.farClipPlane = 85;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = C("97CADA", 1);
        var sun = new GameObject("Late afternoon").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .87f;
        sun.shadowResolution = LightShadowResolution.VeryHigh;
        sun.shadowBias = .035f;
        sun.shadowNormalBias = .18f;
        sun.transform.rotation = R(48, 68);
        sun.transform.position = Y(6);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = C("B6DCE5");

        var station = new GameObject("Dispatch").AddComponent<StationClient>();
        station.overlook = camera;
        station.definitions = registry;
        station.entities = Asset<GolemPrefabRegistry>("Authoring/Entities.asset");
        var so = new SerializedObject(station.GetComponent<GolemEntitySpawner>());
        so.FindProperty("prefabRegistry").objectReferenceValue = station.entities;
        so.ApplyModifiedPropertiesWithoutUndo();
        var hud = station.gameObject.AddComponent<Postmark>();
        hud.link = station;
        hud.title = Asset<Font>("Lettering/Barlow-Bold.ttf");
        hud.mono = Asset<Font>("Lettering/IBMPlexMono-Medium.ttf");

        PlayerSettings.companyName = "Golem Dispatch";
        PlayerSettings.productName = "Cloud Roost";
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.SplashScreen.show = false;
        QualitySettings.antiAliasing = 4;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 55;
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }
}

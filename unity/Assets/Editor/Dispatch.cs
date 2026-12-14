using System;
using System.IO;
using GolemEngine.Unity;
using GolemEngine.Unity.Editor;
using UnityEditor;
using UnityEngine;

public static class Dispatch
{
    const string SetPath = "Assets/Editor/Dispatch.asset";
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
    static GolemContentExportSet Set => AssetDatabase.LoadAssetAtPath<GolemContentExportSet>(SetPath);

    [MenuItem("Cloud Roost/Export station")]
    public static void Export()
    {
        AssetDatabase.SaveAssets();
        var result = GolemScribeScheduler.ExportAllImmediate(false);
        if (result.HasErrors) throw new Exception(string.Join("\n", result.Errors));
        Selection.activeObject = Set;
        ExportSelected();
        Validate();
    }

    [MenuItem("Cloud Roost/Export selected content set")]
    public static void ExportSelected()
    {
        if (!Set || Selection.activeObject != Set) throw new Exception("Select " + SetPath);
        AssetDatabase.SaveAssets();
        var result = GolemContentExporter.Export(Set, Root);
        if (result.Errors.Count > 0) throw new Exception(string.Join("\n", result.Errors));
        ValidateContent();
    }

    static void ValidateContent()
    {
        var check = GolemContentExporter.Validate(Set, Root);
        if (check.Errors.Count > 0) throw new Exception(string.Join("\n", check.Errors));
        Debug.Log("Validated selected Dispatch content set");
    }

    [MenuItem("Cloud Roost/Validate station")]
    public static void Validate()
    {
        var check = GolemScribeValidator.Validate();
        GolemScribeValidator.LogResult(check);
        if (check.HasFailures) throw new Exception("Scribe validation failed");
        ValidateContent();
    }
}

// IN309 Week 13 - export the whole puzzle room (scene, scripts, sounds, UI, NPC) as one package.
// Menu: IN309 > Export Week 13 Package
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExportWeek13
{
    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Temp/in309_export"))
            {
                File.Delete("Temp/in309_export");
                Export();
            }
        };
    }

    [MenuItem("IN309/Export Week 13 Package")]
    public static void Export()
    {
        // Unsaved scene changes are NOT saved here: the package uses the scene as it is on disk.
        if (EditorSceneManager.GetActiveScene().isDirty)
            Debug.LogWarning("IN309 EXPORT: the open scene has unsaved changes; they are not in the package.");

        string outPath = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
                                      "Downloads", "1133519-week13.unitypackage");
        var roots = new[]
        {
            "Assets/Scenes", "Assets/Scripts", "Assets/Sounds", "Assets/Materials", "Assets/Editor",
            "Assets/NPC Textures", "Assets/TextMesh Pro", "Assets/Samples", "Assets/XR", "Assets/XRI", "Assets/Settings",
        }.Where(AssetDatabase.IsValidFolder).ToArray();
        var files = AssetDatabase.FindAssets("", roots).Select(AssetDatabase.GUIDToAssetPath)
            .Concat(new[] { "Assets/NPC.fbx", "Assets/Idle.fbx", "Assets/NPC_Animator.controller", "Assets/UniversalRenderPipelineGlobalSettings.asset" })
            .Where(p => !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(p)));
        var all = AssetDatabase.GetDependencies(files.ToArray(), true).Concat(files)
            .Where(p => p.StartsWith("Assets/")).Distinct().ToArray();

        AssetDatabase.ExportPackage(all, outPath, ExportPackageOptions.Default);
        Debug.Log("IN309 EXPORT done: " + all.Length + " files -> " + outPath);
        EditorUtility.RevealInFinder(outPath);
    }
}

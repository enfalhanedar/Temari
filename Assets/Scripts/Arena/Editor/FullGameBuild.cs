using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Tam oyun build'i (Adventure + Challenge): Build Settings'teki etkin sahneler (MainMenu → Level01 → Level02)
/// ve Challenge arenası. EditorBuildSettings ve LevelList değişmez; arena yalnız bu build'in sahne listesine eklenir.
/// SE417 teslim build'i (yalnız SE417_MainMenu + arena) ayrı kalır: Temari > SE417 > Build.
/// </summary>
public static class FullGameBuild
{
    const string BuildFolder = "../Builds/Temari_Full_Windows";   // proje dışında: git'e girmez
    const string ExeName = "Temari.exe";

    [MenuItem("Temari/Build/Full Game (Adventure + Challenge)/Windows Development Build")]
    static void BuildDev() => Debug.Log(Build(true));

    [MenuItem("Temari/Build/Full Game (Adventure + Challenge)/Windows Release Build")]
    static void BuildRelease() => Debug.Log(Build(false));

    /// <summary>Build'e girecek sahneler: önce Build Settings'tekiler (sıra korunur, ilk sahne açılış menüsü), sonra arena.</summary>
    public static string[] Scenes()
    {
        var list = new List<string>(EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path));
        if (!list.Contains(ArenaArtTools.ArenaScenePath)) list.Add(ArenaArtTools.ArenaScenePath);
        return list.ToArray();
    }

    public static string Build(bool development)
    {
        string[] scenes = Scenes();
        if (scenes.Length == 0 || Path.GetFileNameWithoutExtension(scenes[0]) != "MainMenu")
            return "Full game build: the first enabled scene in Build Settings must be MainMenu.";
        if (!File.Exists(ArenaArtTools.ArenaScenePath)) return "Full game build: missing " + ArenaArtTools.ArenaScenePath;
        string folder = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), BuildFolder + (development ? "_Dev" : "")));
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, ExeName),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = development ? BuildOptions.Development : BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var sum = report.summary;
        return $"Full game build {sum.result}: {options.locationPathName} · {sum.totalSize / (1024 * 1024)} MB · " +
               $"{sum.totalErrors} errors · {sum.totalTime.TotalSeconds:F0} s. Scenes: {string.Join(", ", scenes.Select(Path.GetFileNameWithoutExtension))}";
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AbyssalBuild
{
    private const string Root = "Assets/!AbyssalSurvivalAI/";

    private static void Require(bool valid, string message)
    {
        if (!valid)
            throw new InvalidOperationException("Error: Ошибка проверки игры. " + message);
    }

    [MenuItem("Abyssal/Проверить сборку WebGL")]
    public static void WebGL() => Build(false);

    [MenuItem("Abyssal/Собрать WebGL для диагностики мыши")]
    public static void TraceWebGL() => Build(true);

    private static void Build(bool trace)
    {
        Require(Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") &&
                    !EditorApplication.isPlayingOrWillChangePlaymode,
                "Проверьте проект и выйдите из Play.");
        Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL, "Выберите платформу WebGL.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            Require(!SceneManager.GetSceneAt(i).isDirty, "Сначала сохраните открытые сцены.");

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Require(scenes.SequenceEqual(
                    new[] { "Preload", "MainMenu", "Game" }.Select(name => Root + "Scenes/" + name + ".unity")),
                "Проверьте порядок сцен в профиле сборки.");
        foreach (var path in scenes)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene(path);
            try
            {
                var roots = scene.GetRootGameObjects();
                var components = roots.SelectMany(go => go.GetComponentsInChildren<Component>(true)).ToArray();
                Require(components.All(c => c), path + " содержит отсутствующий скрипт.");
                if (scene.name != "Preload")
                    Require(components.OfType<EventSystem>().Single().GetComponent<InputSystemUIInputModule>(), path);
                if (scene.name == "Game")
                {
                    var controls = components.OfType<CockpitControl>().ToArray();
                    Require(controls.Select(c => c.ControlType).Distinct().Count() ==
                                    Enum.GetValues(typeof(CockpitControlType)).Length &&
                                controls.All(c => c.GetComponent<Collider>().isTrigger),
                            "Проверьте приборы и их триггеры.");
                    Require(components.OfType<SwimmerHUD>().Single().GetComponentInChildren<Button>(true) == null,
                            "Действия в кабине выполняются приборами.");
                    var pause = components.OfType<UIWindowPause>().Single();
                    Require(pause.GetComponentsInChildren<Button>(true).Length == 2 &&
                                !pause.gameObject.activeSelf, "Проверьте окно паузы.");
                    Require(components.OfType<BathyscapheController>().Single().transform.Find("SafeField")
                                .TryGetComponent<MeshRenderer>(out var field) && field.sharedMaterial,
                            "Отсутствует граница защиты.");
                    Require(controls.Length == Enum.GetValues(typeof(CockpitControlType)).Length &&
                            controls.Single(c => c.ControlType == CockpitControlType.DiveSuit).GetComponent<Renderer>(),
                            "Проверьте скафандр и отсутствие дублирующих приборов.");
                    var slots = components.OfType<ModuleSlot>().ToArray();
                    Require(slots.Length == 10 && slots.Count(s => s.Definition.Interior && s.Definition.Cost == 15) == 1 && slots.All(s => s.Definition && s.Definition.Prefab) &&
                                slots.Select(s => s.Definition.Id).Distinct().Count() == slots.Length,
                            "Проверьте слоты модулей.");
                }
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        var world =
            AssetDatabase.LoadAssetAtPath<WorldContentDefinition>(Root + "Settings/WorldContentDefinition.asset");
        Require(world.Sites.Length == Enum.GetValues(typeof(SiteKind)).Length &&
                world.Sites.All(t => t && t.GetComponent<MeshCollider>().sharedMesh && t.GetComponent<Renderer>().sharedMaterial),
                "Проверьте места для исследования.");
        Require(world.ChestPrefab && world.PlantPrefabs.All(p => p) && world.ReefPrefabs.Length > 0 &&
                    world.ReefPrefabs.All(p => p && p.GetComponentInChildren<BoxCollider>()) &&
                    world.Gardens.Length > 0 && world.Gardens.All(p => p && p.GetComponent<ReefSchool>()),
                "Неполный набор префабов мира.");
        Require(world.FishDefinitions.Length >= 10 &&
                    world.FishDefinitions.All(f => f && f.Prefab &&
                                                   f.Prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh &&
                                                   f.Prefab.GetComponent<Animator>().runtimeAnimatorController),
                "Проверьте определения, скелеты и анимацию рыб.");

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.template = "PROJECT:Abyssal";
        string output = trace ? "Builds/Input/docs" : "Builds/docs";
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
            extraScriptingDefines = trace ? new[] { "ABYSS_INPUT_TRACE" } : Array.Empty<string>()
        });
        Require(report.summary.result == BuildResult.Succeeded && report.summary.totalErrors == 0,
                $"Результат сборки {report.summary.result}, ошибок {report.summary.totalErrors}");
        File.WriteAllText(Path.Combine(output, ".nojekyll"), "");
        Debug.Log(
            $"[WebGL] {report.summary.totalSize} байт, ошибок {report.summary.totalErrors}, предупреждений {report.summary.totalWarnings}");
    }
}

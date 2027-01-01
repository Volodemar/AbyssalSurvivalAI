using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class AbyssalSites
{
    private const string Root = "Assets/!AbyssalSurvivalAI/";
    private const string Folder = Root + "Prefabs/World/Sites/";

    [MenuItem("Abyssal/Обновить точки интереса")]
    public static void Refresh()
    {
        if (!Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Error: Ошибка выбора проекта или режима");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Error: Ошибка обновления, сначала сохраните сцены");
        if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/')))
            AssetDatabase.CreateFolder(Root + "Prefabs/World", "Sites");
        var data = AssetDatabase.LoadAssetAtPath<WorldContentDefinition>(Root + "Settings/WorldContentDefinition.asset");
        var settings = new SerializedObject(data);
        var sites = settings.FindProperty("sites");
        sites.arraySize = Enum.GetValues(typeof(SiteKind)).Length;
        foreach (SiteKind kind in Enum.GetValues(typeof(SiteKind)))
            sites.GetArrayElementAtIndex((int)kind).objectReferenceValue = Bake(kind, data);
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static T Ensure<T>(GameObject model) where T : Component =>
        model.TryGetComponent<T>(out var component) ? component : model.AddComponent<T>();

    private static Mesh Mesh(string name, bool collision = false)
    {
        var models = AssetDatabase.LoadAllAssetsAtPath(Root + "Models/World/" + name + ".fbx").OfType<Mesh>();
        return models.Single(m => m.name.StartsWith("Structure") == collision);
    }

    private static void Surface(GameObject model, string name, string material)
    {
        var filter = Ensure<MeshFilter>(model);
        filter.sharedMesh = Mesh(name);
        var renderer = Ensure<MeshRenderer>(model);
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + material + ".mat");
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    public static void BindThorn(GameObject thorn)
    {
        var box = Ensure<BoxCollider>(thorn);
        var bounds = thorn.GetComponent<MeshFilter>().sharedMesh.bounds;
        box.center = bounds.center;
        box.size = bounds.size;
        box.isTrigger = true;
        Ensure<ResourceCollectible>(thorn);
    }

    private static SurveySite Bake(SiteKind kind, WorldContentDefinition data)
    {
        string path = Folder + kind + ".prefab";
        bool exists = File.Exists(path);
        var root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(kind.ToString());
        try
        {
            var site = Ensure<SurveySite>(root);
            Surface(root, kind.ToString(), "Wreck");
            var collider = Ensure<MeshCollider>(root);
            collider.sharedMesh = Mesh(kind.ToString(), true);
            var contents = root.transform.Find("Finds");
            if (contents)
                Object.DestroyImmediate(contents.gameObject);
            contents = new GameObject("Finds").transform;
            contents.SetParent(root.transform, false);

            Transform Place(string name, Vector3 position, GameObject prefab = null)
            {
                var item = prefab ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, contents) : new GameObject(name);
                item.name = name;
                item.transform.SetParent(contents, false);
                item.transform.localPosition = position;
                return item.transform;
            }

            void Pickup(string label, string mesh, Vector3 position, float angle)
            {
                var node = Place(label, position);
                node.localRotation = Quaternion.Euler(0, angle, 0);
                Surface(node.gameObject, mesh, mesh is "Shard" or "Cipher" ? "Luminous" : "Wreck");
                var trigger = node.gameObject.AddComponent<BoxCollider>();
                var bounds = node.GetComponent<MeshFilter>().sharedMesh.bounds;
                trigger.size = bounds.size;
                trigger.center = bounds.center;
                trigger.isTrigger = true;
                node.gameObject.AddComponent<ResourceCollectible>();
            }

            if (kind is SiteKind.Brig or SiteKind.Steamer)
            {
                Pickup("WoodA", "Timber", new Vector3(-1.6f, .61f, 4.7f), 67);
                Pickup("MetalA", "Scrap", new Vector3(1.7f, .61f, -3.1f), 17);
                if (kind == SiteKind.Brig)
                    Pickup("WoodB", "Timber", new Vector3(.3f, .61f, -7.5f), -21);
                else
                    Pickup("MetalB", "Scrap", new Vector3(.25f, .61f, 8.6f), 7);
            }
            else if (kind is SiteKind.Temple or SiteKind.Rotunda or SiteKind.Arcade)
            {
                Place("Cache", new Vector3(0, .776f, 1.2f), data.ChestPrefab);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * .2f;
                    Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var plant = Place("Bloom" + i, radial * 4.87f + Vector3.up * .78f,
                                      data.PlantPrefabs[i % data.PlantPrefabs.Length]);
                    plant.localScale = Vector3.one * .86f;
                    if (i % 2 == 0)
                        Place("School" + i, radial * 11.34f, data.Gardens[i % data.Gardens.Length]);
                }
            }
            else if (kind is SiteKind.Impact or SiteKind.Rift or SiteKind.Saucer)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.0944f + (int)kind * .51f;
                    Vector3 v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 tangent = new Vector3(-v.z, 0, v.x);
                    Pickup("Crystal" + i, "Shard", v * 12.92f, i * 71);
                    var thorn = Place("Venom" + i, v * 12.58f + tangent * 2.68f);
                    Surface(thorn.gameObject, "Thorn", "Luminous");
                    BindThorn(thorn.gameObject);
                }
            }
            else
            {
                Pickup("Cipher", "Cipher", new Vector3(3.96f, .03f, 2.2f), -37);
            }
            var so = new SerializedObject(site);
            Transform[] thorns = contents.Cast<Transform>().Where(t => t.name.StartsWith("Venom")).ToArray();
            var array = so.FindProperty("thorns");
            array.arraySize = thorns.Length;
            for (int i = 0; i < thorns.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = thorns[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<SurveySite>();
        }
        finally
        {
            if (exists)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);
        }
    }
}

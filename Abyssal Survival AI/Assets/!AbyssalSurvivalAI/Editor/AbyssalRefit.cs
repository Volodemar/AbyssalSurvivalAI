using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AbyssalRefit
{
    private const string Root = "Assets/!AbyssalSurvivalAI/";
    private const string Models = Root + "Models/Modules/";
    private const string Helm = Root + "Prefabs/Modules/Helm.prefab";
    private const string Definition = Root + "Settings/Modules/Helm.asset";

    [MenuItem("Abyssal/Обновить пульт, наведение и звук погони")]
    public static void Refresh()
    {
        if (!Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Error: Ошибка выбора проекта или режима");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Error: Ошибка обновления, сначала сохраните сцены");

        foreach (string name in new[] {"HelmBase", "HelmModule"})
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Models + name + ".fbx");
            importer.globalScale = 1;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }
        MarkGrowth();

        BuildKeyboard();
        Edit("Vehicles/Bathyscaphe", Mount);
        Edit("UI/UIWindowGame", Prompt);
        foreach (var site in new[] {"Impact", "Rift", "Saucer"})
            Edit("World/Sites/" + site, root =>
            {
                foreach (Transform item in root.transform.Find("Finds"))
                    if (item.name.StartsWith("Venom"))
                        AbyssalSites.BindThorn(item.gameObject);
            });
        UpdateAudio();
    }

    public static void UpdateAudio()
    {
        if (!Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Error: Ошибка выбора проекта или режима");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Error: Ошибка обновления, сначала сохраните сцены");
        var scene = EditorSceneManager.OpenScene(Root + "Scenes/Game.unity");
        var feedback = scene.GetRootGameObjects().SelectMany(t => t.GetComponentsInChildren<DiveFeedback>(true)).Single();
        var binding = new SerializedObject(feedback);
        var field = binding.FindProperty("pursuit");
        var music = field.objectReferenceValue as AudioSource;
        if (!music)
            music = feedback.gameObject.AddComponent<AudioSource>();
        music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/Pursuit.wav");
        if (!music.clip)
            throw new InvalidOperationException("Error: Ошибка загрузки музыки погони");
        music.volume = 0;
        music.loop = false;
        music.playOnAwake = false;
        music.spatialBlend = 0;
        field.objectReferenceValue = music;
        binding.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Error: Ошибка записи игровой сцены");
        AssetDatabase.SaveAssets();
    }

    public static void MarkGrowth()
    {
        foreach (var name in new[] {"Reef", "Kelp"})
        {
            var surface = Material(name);
            surface.SetFloat("_Growth", 1f);
            EditorUtility.SetDirty(surface);
            AssetDatabase.SaveAssetIfDirty(surface);
        }
    }

    private static Material Material(string name) =>
        AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + name + ".mat");

    private static T Ensure<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var value) ? value : go.AddComponent<T>();

    private static MeshRenderer Surface(GameObject go, string name)
    {
        var mesh = AssetDatabase.LoadAllAssetsAtPath(Models + name + ".fbx").OfType<Mesh>().Single();
        Debug.Log("[Пульт] " + mesh.name + " " + mesh.bounds.ToString("F4"));
        Ensure<MeshFilter>(go).sharedMesh = mesh;
        var renderer = Ensure<MeshRenderer>(go);
        renderer.sharedMaterial = Material("Steel");
        return renderer;
    }

    private static void Edit(string name, Action<GameObject> apply)
    {
        string path = Root + "Prefabs/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            apply(root);
            PrefabUtility.SaveAsPrefabAsset(root, path, out var saved);
            if (!saved)
                throw new InvalidOperationException(path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void BuildKeyboard()
    {
        var prefab = new GameObject("Helm");
        try
        {
            Surface(prefab, "HelmModule");
            PrefabUtility.SaveAsPrefabAsset(prefab, Helm);
        }
        finally
        {
            Object.DestroyImmediate(prefab);
        }

        var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(Definition);
        if (!definition)
        {
            definition = ScriptableObject.CreateInstance<ModuleDefinition>();
            AssetDatabase.CreateAsset(definition, Definition);
        }
        var so = new SerializedObject(definition);
        so.FindProperty("id").stringValue = "helm";
        so.FindProperty("displayName").stringValue = "Пульт WASD";
        so.FindProperty("description").stringValue = "W — увеличить ход, S — тормозить.\nA и D — поворот. Рычаги остаются доступны.";
        so.FindProperty("cost").intValue = 15;
        so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Helm);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void BindHull()
    {
        Edit("Vehicles/Bathyscaphe", BindEntry);
    }

    private static void BindEntry(GameObject ship)
    {
        var outer = ship.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.name == "OuterHull");
        var so = new SerializedObject(ship.GetComponent<BathyscapheController>());
        so.FindProperty("outerHull").objectReferenceValue = outer;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Mount(GameObject ship)
    {
        BindEntry(ship);
        var bank = ship.transform.Find("InstrumentBank");
        var mount = bank.Find("HelmSlot");
        if (!mount)
        {
            mount = new GameObject("HelmSlot").transform;
            mount.SetParent(bank, false);
        }
        mount.SetLocalPositionAndRotation(new Vector3(-.836f, -.189f, 1.054f), Quaternion.identity);
        Surface(mount.gameObject, "HelmBase");
        var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(Definition);
        var model = mount.Find("Helm");
        if (!model)
            model = ((GameObject)PrefabUtility.InstantiatePrefab(definition.Prefab, mount)).transform;
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.identity;
        model.gameObject.SetActive(false);

        var box = Ensure<BoxCollider>(mount.gameObject);
        box.center = new Vector3(0, .057f, 0);
        box.size = new Vector3(.523f,.128f,.369f);
        box.isTrigger = true;
        var control = new SerializedObject(Ensure<CockpitControl>(mount.gameObject));
        control.FindProperty("controlType").enumValueIndex = (int)CockpitControlType.Keypad;
        control.FindProperty("targetRenderer").objectReferenceValue = model.GetComponent<MeshRenderer>();
        control.ApplyModifiedPropertiesWithoutUndo();
        var slot = Ensure<ModuleSlot>(mount.gameObject);
        var socket = new SerializedObject(slot);
        socket.FindProperty("definition").objectReferenceValue = definition;
        socket.FindProperty("visual").objectReferenceValue = model.gameObject;
        socket.FindProperty("targetCollider").objectReferenceValue = box;
        socket.FindProperty("previewMaterial").objectReferenceValue = Material("Preview");
        socket.ApplyModifiedPropertiesWithoutUndo();

        var controller = new SerializedObject(ship.GetComponentInChildren<ModuleController>(true));
        var slots = controller.FindProperty("slots");
        for (int i = 0; i < slots.arraySize; i++)
            if (slots.GetArrayElementAtIndex(i).objectReferenceValue == slot)
                return;
        int n = slots.arraySize;
        slots.arraySize++;
        slots.GetArrayElementAtIndex(n).objectReferenceValue = slot;
        controller.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var node = parent.Find(name) as RectTransform;
        if (!node)
        {
            node = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            node.SetParent(parent, false);
        }
        node.anchorMin = node.anchorMax = node.pivot = Vector2.one * .5f;
        node.sizeDelta = new Vector2(w,h);
        node.anchoredPosition = new Vector2(x,y);
        return node;
    }

    private static Image Ink(RectTransform rect, Color color)
    {
        var image = Ensure<Image>(rect.gameObject);
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    private static void Prompt(GameObject root)
    {
        var hud = new SerializedObject(root.GetComponentInChildren<SwimmerHUD>(true));
        var original = root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "InteractionText");
        var card = Rect(root.transform, "FocusCard", 0,-143,416,88);
        Ink(card, new Color32(3,22,32,231));
        var cap = Ink(Rect(card,"Key",-165,0,55,55), Color.white);
        var accent = Ink(Rect(card,"Accent",-206,0,4,88),Color.white);
        Ink(Rect(card,"Hairline",-125,0,2,52),new Color32(170,218,219,94));

        TMP_Text Label(string name, int size, float x, float y, float width, float height, bool center)
        {
            var text = name == "InteractionText" ? original : card.Find(name)?.GetComponent<TMP_Text>();
            if (!text)
                text = Object.Instantiate(original, card, false);
            text.name = name;
            text.transform.SetParent(card, false);
            Rect(card, name, x,y,width,height);
            text.gameObject.SetActive(true);
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.fontStyle = name == "Detail" ? FontStyles.Normal : FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
            text.margin = Vector4.zero;
            text.raycastTarget = false;
            text.color = center ? new Color32(3,22,32,255) : Color.white;
            text.text = center ? "E" : "";
            return text;
        }

        hud.FindProperty("focusCard").objectReferenceValue = card;
        hud.FindProperty("focusCap").objectReferenceValue = cap;
        hud.FindProperty("focusAccent").objectReferenceValue = accent;
        hud.FindProperty("focusKey").objectReferenceValue = Label("Binding",33,-165,0,52,54,true);
        hud.FindProperty("focusDetail").objectReferenceValue = Label("Detail",20,42,-17,304,30,false);
        hud.FindProperty("focusTitle").objectReferenceValue = Label("InteractionText",27,42,14,304,34,false);
        hud.ApplyModifiedPropertiesWithoutUndo();
        card.gameObject.SetActive(false);
    }
}

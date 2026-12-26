using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AbyssalDiveKit
{
    private const string Root = "Assets/!AbyssalSurvivalAI/";
    private const string Hull = Root + "Prefabs/Vehicles/Bathyscaphe.prefab";
    private const string GameUI = Root + "Prefabs/UI/UIWindowGame.prefab";
    private const string Shark = Root + "Prefabs/UI/SharkBearing.prefab";
    private const string Suit = Root + "Models/Modules/SuitStand.fbx";

    [MenuItem("Abyssal/Обновить скафандр и метки акул")]
    public static void Refresh()
    {
        if (!Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Error: Ошибка выбора проекта или режима");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Error: Ошибка обновления, сначала сохраните сцены");
        var before = Overrides();
        UpdatePrefab(Hull, Mount);
        UpdatePrefab(GameUI, Markers);
        AssetDatabase.SaveAssets();
        if (!before.SequenceEqual(Overrides()))
            throw new InvalidOperationException("Error: Ошибка привязки экземпляров Game");
    }

    private static string[] Overrides()
    {
        string path = Root + "Scenes/Game.unity";
        var files = AssetDatabase.GetDependencies(path);
        if (!files.Contains(Hull) || !files.Contains(GameUI))
            throw new InvalidOperationException("Error: Ошибка поиска префабов в Game");
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                .SelectMany(t => PrefabUtility.GetPropertyModifications(t.gameObject)
                    .Select(m => t.name + "/" + m.propertyPath + "/" + m.value + "/" + m.objectReference?.name))
                .OrderBy(x => x).ToArray();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static void UpdatePrefab(string path, Action<GameObject> apply)
    {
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

    private static T Ensure<T>(GameObject obj) where T : Component =>
        obj.TryGetComponent<T>(out var item) ? item : obj.AddComponent<T>();

    private static void Mount(GameObject root)
    {
        var bank = root.transform.Find("InstrumentBank");
        var stand = bank.Find("SuitStand");
        if (!stand)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Suit);
            stand = ((GameObject)PrefabUtility.InstantiatePrefab(model, bank)).transform;
            stand.name = "SuitStand";
        }
        stand.SetLocalPositionAndRotation(new Vector3(1.321f,.015f,-.962f), Quaternion.Euler(0,113,0));
        stand.localScale = new Vector3(.89f,.965f,.94f);
        var steel = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Steel.mat");
        foreach (var filter in stand.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.GetComponent<TMP_Text>())
                continue;
            filter.GetComponent<Renderer>().sharedMaterial = steel;
            Debug.Log("[Скафандр] " + filter.name + " " + filter.sharedMesh.bounds);
        }
        var suit = stand.Find("Suit").gameObject;
        var trigger = Ensure<BoxCollider>(suit);
        trigger.center = new Vector3(0, .018f, -.041f);
        trigger.size = new Vector3(.56f, 1.91f, .34f);
        trigger.isTrigger = true;
        var control = new SerializedObject(Ensure<CockpitControl>(suit));
        control.FindProperty("controlType").enumValueIndex = (int)CockpitControlType.DiveSuit;
        control.FindProperty("targetRenderer").objectReferenceValue = suit.GetComponent<MeshRenderer>();
        control.ApplyModifiedPropertiesWithoutUndo();
        var caption = stand.Find("ExitSign");
        if (!caption)
        {
            caption = Object.Instantiate(bank.Find("AirDock/Air"), stand, false);
            caption.name = "ExitSign";
        }
        var text = caption.GetComponent<TMP_Text>();
        text.text = "В Ы Х О Д";
        text.fontSize = 5.2f;
        text.rectTransform.sizeDelta = new Vector2(3.43f,.87f);
        text.transform.SetLocalPositionAndRotation(new Vector3(0,1.09f,.012f),Quaternion.identity);
        text.raycastTarget = false;
        var cockpit = new SerializedObject(root.GetComponentInChildren<CockpitController>(true));
        cockpit.FindProperty("suit").objectReferenceValue = suit;
        cockpit.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Markers(GameObject root)
    {
        var hud = new SerializedObject(root.GetComponentInChildren<SwimmerHUD>(true));
        var template = (RectTransform)hud.FindProperty("marker").objectReferenceValue;
        var panel = (RectTransform)Object.Instantiate(template, template.parent, false);
        panel.name = "SharkBearing";
        panel.sizeDelta = new Vector2(219, 49);
        panel.GetComponent<Image>().color = new Color32(38, 21, 33, 229);
        var label = panel.Find("Bearing").GetComponent<TMP_Text>();
        label.fontSize = 24;
        label.rectTransform.sizeDelta = new Vector2(171,43);
        label.rectTransform.anchoredPosition = new Vector2(17,0);
        label.color = new Color32(255, 121, 105, 255);
        label.text = "АКУЛА   30 м";
        var arrow = (RectTransform)panel.Find("Arrow");
        arrow.anchoredPosition = new Vector2(23,0);
        arrow.localScale = Vector3.one * .86f;
        foreach (var stroke in arrow.GetComponentsInChildren<Image>(true))
            stroke.color = new Color32(255, 107, 89, 255);
        var accent = new GameObject("Alert", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accent.layer = panel.gameObject.layer;
        accent.transform.SetParent(panel, false);
        var line = accent.GetComponent<Image>();
        line.color = new Color32(255, 105, 89, 255);
        line.raycastTarget = false;
        line.rectTransform.anchorMin = Vector2.zero;
        line.rectTransform.anchorMax = Vector2.up;
        line.rectTransform.pivot = new Vector2(0, .5f);
        line.rectTransform.anchoredPosition = Vector2.zero;
        line.rectTransform.sizeDelta = new Vector2(4,0);
        panel.gameObject.SetActive(false);
        var prefab = PrefabUtility.SaveAsPrefabAsset(panel.gameObject, Shark);
        Object.DestroyImmediate(panel.gameObject);
        var tags = hud.FindProperty("sharkTags");
        tags.arraySize = 10;
        hud.FindProperty("sharkRange").floatValue = 30f;
        for (int i = 0; i < tags.arraySize; i++)
        {
            string name = "Shark" + i;
            var instance = template.parent.Find(name);
            if (!instance)
            {
                instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, template.parent)).transform;
                instance.name = name;
            }
            var tag = tags.GetArrayElementAtIndex(i);
            tag.FindPropertyRelative("panel").objectReferenceValue = instance;
            tag.FindPropertyRelative("arrow").objectReferenceValue = instance.Find("Arrow");
            tag.FindPropertyRelative("label").objectReferenceValue = instance.Find("Bearing").GetComponent<TMP_Text>();
        }
        hud.ApplyModifiedPropertiesWithoutUndo();
    }
}

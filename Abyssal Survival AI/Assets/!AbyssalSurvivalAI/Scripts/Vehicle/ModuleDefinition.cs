using UnityEngine;

[System.Flags]
public enum Blueprint
{
    None = 0, Field = 1, Boost = 2, Air = 4
}

[CreateAssetMenu(fileName = "ModuleDefinition", menuName = "Abyssal Survival AI/Module Definition")]
public sealed class ModuleDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private string description;
    [SerializeField] private int cost = 25;
    [SerializeField] private GameObject prefab;

    [SerializeField] private Blueprint plan;
    [SerializeField] private int wood;
    [SerializeField] private int metal;
    [SerializeField] private int crystals;

    public Blueprint Plan => plan;
    public int Wood => wood;
    public int Metal => metal;
    public int Crystals => crystals;
    public string Source => plan switch
    {
        Blueprint.Field => "танк",
        Blueprint.Boost => "вертолёт",
        Blueprint.Air => "военный батискаф",
        _ => ""
    };

    public string Id => id;
    public bool Interior => id == "helm";
    public string DisplayName => displayName;
    public string Description => description;
    public int Cost => cost;
    public GameObject Prefab => prefab;
}

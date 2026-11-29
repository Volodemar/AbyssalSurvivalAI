using UnityEngine;

[CreateAssetMenu(fileName = "ModuleDefinition", menuName = "Abyssal Survival AI/Module Definition")]
public sealed class ModuleDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private string description;
    [SerializeField] private int cost = 25;
    [SerializeField] private GameObject prefab;

    public string Id => id;
    public string DisplayName => displayName;
    public string Description => description;
    public int Cost => cost;
    public GameObject Prefab => prefab;
}

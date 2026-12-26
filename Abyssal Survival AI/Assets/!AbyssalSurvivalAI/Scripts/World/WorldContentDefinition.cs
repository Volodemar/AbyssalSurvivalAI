using UnityEngine;

[CreateAssetMenu(fileName = "WorldContentDefinition", menuName = "Abyssal Survival AI/World Content Definition")]
public sealed class WorldContentDefinition : ScriptableObject
{
    [SerializeField] private GameObject[] plantPrefabs;
    [SerializeField] private GameObject[] reefPrefabs;
    [SerializeField] private GameObject[] gardens;
    [SerializeField] private SurveySite[] sites;
    public SurveySite[] Sites => sites;
    public GameObject[] Gardens => gardens;
    [SerializeField] private GameObject chestPrefab;
    [SerializeField] private FishDefinition[] fishDefinitions;
    [SerializeField] private float chestCellSize = 150f;
    [SerializeField] private float chestChance = 0.65f;
    [SerializeField] private float plantCellSize = 32f;
    [SerializeField] private float plantChance = 0.58f;
    [SerializeField] private float fishCellSize = 125f;
    [SerializeField] private float fishChance = 0.72f;

    public GameObject[] PlantPrefabs => plantPrefabs;
    public GameObject[] ReefPrefabs => reefPrefabs;
    public GameObject ChestPrefab => chestPrefab;
    public FishDefinition[] FishDefinitions => fishDefinitions;
    public float ChestCellSize => chestCellSize;
    public float ChestChance => chestChance;
    public float PlantCellSize => plantCellSize;
    public float PlantChance => plantChance;
    public float FishCellSize => fishCellSize;
    public float FishChance => fishChance;
}

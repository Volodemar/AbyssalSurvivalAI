using UnityEngine;

[CreateAssetMenu(fileName = "FishDefinition", menuName = "Abyssal Survival AI/Fish Definition")]
public sealed class FishDefinition : ScriptableObject
{
    [SerializeField] private string speciesName;
    [SerializeField] private GameObject prefab;
    [SerializeField] private float scale = 1f;
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float swimRadius = 9f;
    [SerializeField] private float minimumHeightAboveSeabed = 9f;
    [SerializeField] private float maximumHeightAboveSeabed = 24f;
    [SerializeField] private bool isPredator;
    [SerializeField] private float contactOxygenLoss;
    [SerializeField] private int biomassValue = 2;

    public string SpeciesName => speciesName;
    public GameObject Prefab => prefab;
    public float Scale => scale;
    public float MoveSpeed => moveSpeed;
    public float SwimRadius => swimRadius;
    public float MinimumHeightAboveSeabed => minimumHeightAboveSeabed;
    public float MaximumHeightAboveSeabed => maximumHeightAboveSeabed;
    public bool IsPredator => isPredator;
    public float ContactOxygenLoss => contactOxygenLoss;
    public int BiomassValue => biomassValue;
}

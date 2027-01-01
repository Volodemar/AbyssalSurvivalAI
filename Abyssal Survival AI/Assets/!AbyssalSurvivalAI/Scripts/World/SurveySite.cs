using UnityEngine;

public sealed class SurveySite : MonoBehaviour
{
    [SerializeField] private Transform[] thorns;
    public ResourceCollectible[] Loot { get; private set; }
    public SurveyPoint Point { get; private set; }

    public void Initialize(SurveyPoint point, PlayerController player, WorldController world)
    {
        Point = point;
        Loot = GetComponentsInChildren<ResourceCollectible>(true);
        foreach (var item in Loot)
        {
            ResourceType type = item.name switch
            {
                "Cache" => ResourceType.Chest,
                "Cipher" when point.Kind == SiteKind.Tank => ResourceType.FieldPlan,
                "Cipher" when point.Kind == SiteKind.Helicopter => ResourceType.BoostPlan,
                "Cipher" => ResourceType.AirPlan,
                _ when item.name.StartsWith("Venom") => ResourceType.Thorns,
                _ when point.Ruins => ResourceType.Plant,
                _ when item.name.StartsWith("Wood") => ResourceType.Wood,
                _ when item.name.StartsWith("Metal") => ResourceType.Metal,
                _ => ResourceType.Crystal
            };
            string id = $"Site:{point.Cell.x}:{point.Cell.y}:{item.name}";
            int amount = type switch
            {
                ResourceType.Chest => 25,
                ResourceType.Wood or ResourceType.Metal => 3,
                ResourceType.Plant or ResourceType.Crystal => 2,
                _ => 1
            };
            item.Configure(id, type, amount, GameManager.Instance && GameManager.Instance.GameData.IsResourceCollected(id));
        }
        foreach (var school in GetComponentsInChildren<ReefSchool>())
            school.Initialize(player, world, false, true, school.transform.localPosition.x);
    }

    public bool InsideHold(Vector3 eye)
    {
        if (!Point.Ship)
            return false;
        Vector3 p = transform.InverseTransformPoint(eye);
        return Mathf.Abs(p.x) < 4.65f && Mathf.Abs(p.z) < 11.6f && p.y < 5.85f && p.y > 0;
    }

    public bool Poisonous(Vector3 position)
    {
        foreach (var plant in thorns)
        {
            Vector3 delta = position - (plant.position + Vector3.up);
            if (delta.sqrMagnitude < 2.15f * 2.15f &&
                !Physics.Raycast(position, -delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return true;
        }
        return false;
    }
}

using UnityEngine;

public enum ResourceType
{
    Plant,
    Fish,
    Chest,
    Wood,
    Metal,
    Crystal,
    FieldPlan,
    BoostPlan,
    AirPlan
}

[RequireComponent(typeof(Collider))]
public sealed class ResourceCollectible : MonoBehaviour
{
    [SerializeField] private Collider targetCollider;
    [SerializeField] private ChestController chest;

    private Vector3 initialScale;
    private bool collected;
    private bool hovered;

    public string ResourceId { get; private set; }
    public ResourceType ResourceType { get; private set; }
    public string RewardLabel => ResourceType switch
    {
        ResourceType.Wood => $"Древесина   +{Amount}",
        ResourceType.Metal => $"Металл   +{Amount}",
        ResourceType.Crystal => $"Кристаллы   +{Amount}",
        ResourceType.FieldPlan => "Схема   /   Усилитель поля",
        ResourceType.BoostPlan => "Схема   /   Разгонный блок",
        ResourceType.AirPlan => "Схема   /   Регенератор",
        ResourceType.Chest => $"Монеты   +{Amount}",
        _ => $"Биомасса   +{Amount}"
    };
    public int Amount { get; private set; }
    public bool IsCollected => collected;

    public void Configure(string id, ResourceType type, int amount, bool wasCollected)
    {
        ResourceId = id;
        ResourceType = type;
        Amount = amount;
        initialScale = transform.localScale;
        collected = false;
        gameObject.SetActive(true);
        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();
        targetCollider.enabled = true;
        if (wasCollected)
            MarkCollected(true);
    }

    public bool Collect()
    {
        if (collected)
            return false;

        MarkCollected(false);
        return true;
    }

    public void SetHovered(bool value)
    {
        if (collected)
            return;

        hovered = value;
        transform.localScale = initialScale * (hovered ? 1.08f : 1f);
    }

    private void MarkCollected(bool restoring)
    {
        collected = true;
        hovered = false;
        transform.localScale = initialScale;
        if (targetCollider != null)
            targetCollider.enabled = false;
        if (chest != null)
            chest.Open(restoring);
        else
            gameObject.SetActive(false);
    }

    private void Awake()
    {
        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();
        initialScale = transform.localScale;
    }
}

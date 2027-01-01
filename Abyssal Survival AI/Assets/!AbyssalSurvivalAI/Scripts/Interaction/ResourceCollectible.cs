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
    AirPlan,
    Thorns
}

[RequireComponent(typeof(Collider))]
public sealed class ResourceCollectible : MonoBehaviour
{
    [SerializeField] private Collider targetCollider;
    [SerializeField] private ChestController chest;

    private static readonly int Focus = Shader.PropertyToID("_Focus");
    private Renderer[] surfaces;
    private MaterialPropertyBlock block;
    public bool Dangerous { get; private set; }
    public bool Opened => chest && chest.IsOpen;
    public bool CanTake => !collected && !Dangerous && (!chest || chest.HasGold);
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
        Dangerous = type == ResourceType.Thorns || type == ResourceType.Fish && TryGetComponent<FishController>(out var fish) && fish.IsPredator;
        collected = false;
        gameObject.SetActive(true);
        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();
        targetCollider.enabled = true;
        if (wasCollected)
            MarkCollected();
        else if (chest && GameManager.Instance && GameManager.Instance.GameData.IsChestOpen(id))
            chest.Open(true);
    }

    public bool OpenChest()
    {
        if (!chest || collected || Opened)
            return false;
        chest.Open(false);
        if (GameManager.Instance)
            GameManager.Instance.GameData.OpenChest(ResourceId);
        return true;
    }

    public bool Collect()
    {
        if (!CanTake)
            return false;
        MarkCollected();
        return true;
    }

    public void SetHovered(bool value)
    {
        if (collected || hovered == value)
            return;
        hovered = value;
        surfaces ??= GetComponentsInChildren<Renderer>(true);
        block ??= new MaterialPropertyBlock();
        foreach (var surface in surfaces)
        {
            if (!surface || surface is ParticleSystemRenderer)
                continue;
            surface.GetPropertyBlock(block);
            block.SetFloat(Focus, !value ? 0f : Dangerous ? -1f : chest ? 2f : 1f);
            surface.SetPropertyBlock(block);
        }
    }

    private void MarkCollected()
    {
        SetHovered(false);
        collected = true;
        if (targetCollider != null)
            targetCollider.enabled = false;
        if (chest != null)
            chest.Empty();
        else
            gameObject.SetActive(false);
    }

    private void Awake()
    {
        if (targetCollider == null)
            targetCollider = GetComponent<Collider>();
    }
}

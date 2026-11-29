using UnityEngine;

public sealed class ModuleSlot : MonoBehaviour
{
    [SerializeField] private ModuleDefinition definition;
    [SerializeField] private GameObject visual;
    [SerializeField] private Collider targetCollider;
    [SerializeField] private LineRenderer outline;

    public ModuleDefinition Definition => definition;
    public bool IsPurchased { get; private set; }

    public void SetPurchased(bool purchased)
    {
        IsPurchased = purchased;
        visual.SetActive(purchased);
        targetCollider.enabled = !purchased;
        outline.enabled = false;
    }

    public void SetHovered(bool hovered)
    {
        outline.enabled = hovered && !IsPurchased;
    }
}

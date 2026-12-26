using UnityEngine;

public sealed class ModuleSlot : MonoBehaviour
{
    [SerializeField] private ModuleDefinition definition;
    [SerializeField] private GameObject visual;
    [SerializeField] private Collider targetCollider;
    [SerializeField] private LineRenderer outline;

    public ModuleDefinition Definition => definition;
    public bool IsPurchased { get; private set; }

    public Vector3 AimPoint(Vector3 eye)
    {
        Vector3 center = targetCollider.bounds.center;
        Vector3 side = targetCollider.ClosestPoint(eye);
        return Vector3.Lerp(side, center, 0.12f);
    }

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

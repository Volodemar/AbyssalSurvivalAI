using UnityEngine;

public sealed class ModuleSlot : MonoBehaviour
{
    [SerializeField] private ModuleDefinition definition;
    [SerializeField] private GameObject visual;
    [SerializeField] private Collider targetCollider;
    [SerializeField] private Material previewMaterial;
    private MeshRenderer equipment;
    private Material installedMaterial;
    public bool Previewing => !IsPurchased && visual.activeSelf;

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
        if (!equipment)
        {
            equipment = visual.GetComponent<MeshRenderer>();
            installedMaterial = equipment.sharedMaterial;
        }
        IsPurchased = purchased;
        targetCollider.enabled = !purchased;
        SetHovered(false);
    }

    public void SetHovered(bool hovered)
    {
        bool preview = hovered && !IsPurchased;
        equipment.sharedMaterial = preview ? previewMaterial : installedMaterial;
        visual.SetActive(IsPurchased || preview);
    }
}

using UnityEngine;

public enum CockpitControlType
{
    LeftMotor,
    RightMotor,
    Stop
}

[RequireComponent(typeof(Collider))]
public sealed class CockpitControl : MonoBehaviour
{
    [SerializeField] private CockpitControlType controlType;
    [SerializeField] private Renderer targetRenderer;

    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private Color baseColor = Color.white;
    private MaterialPropertyBlock propertyBlock;
    private float stopPressedUntil;

    public CockpitControlType ControlType => controlType;

    private void Awake()
    {
        initialRotation = transform.localRotation;
        initialPosition = transform.localPosition;
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();
        propertyBlock = new MaterialPropertyBlock();
        if (targetRenderer != null && targetRenderer.sharedMaterial != null && targetRenderer.sharedMaterial.HasProperty("_BaseColor"))
            baseColor = targetRenderer.sharedMaterial.GetColor("_BaseColor");
    }

    public void SetHovered(bool hovered)
    {
        if (targetRenderer == null)
            return;

        targetRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_BaseColor", hovered ? baseColor * 1.35f : baseColor);
        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    public void SetLevel(int level)
    {
        if (controlType == CockpitControlType.Stop)
            return;

        transform.localRotation = initialRotation * Quaternion.Euler(level * 22f, 0f, 0f);
    }

    public void PressStop()
    {
        if (controlType != CockpitControlType.Stop)
            return;

        stopPressedUntil = Time.time + 0.2f;
        transform.localPosition = initialPosition + Vector3.down * 0.05f;
    }

    private void Update()
    {
        if (controlType == CockpitControlType.Stop && stopPressedUntil > 0f && Time.time >= stopPressedUntil)
        {
            stopPressedUntil = 0f;
            transform.localPosition = initialPosition;
        }
    }
}
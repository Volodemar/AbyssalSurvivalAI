using UnityEngine;

public sealed class ChestController : MonoBehaviour
{
    [SerializeField] private Transform lid;
    [SerializeField] private GameObject gold;
    [SerializeField] private GameObject beacon;
    [SerializeField] private float openAngle = 105f;
    [SerializeField] private float openingTime = 0.72f;

    private Quaternion closedRotation;
    private float elapsed;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        closedRotation = lid.localRotation;
        gold.SetActive(false);
        enabled = false;
    }

    public bool HasGold => IsOpen && gold.activeSelf;

    public void Empty()
    {
        if (!IsOpen)
            Open(true);
        gold.SetActive(false);
    }

    public void Open(bool immediate)
    {
        IsOpen = true;
        beacon.SetActive(false);
        gold.SetActive(true);
        elapsed = immediate ? openingTime : 0f;
        ApplyPose();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        ApplyPose();
    }

    private void ApplyPose()
    {
        float angle = Mathf.SmoothStep(0f, openAngle, elapsed / openingTime);
        lid.localRotation = closedRotation * Quaternion.AngleAxis(angle, Vector3.right);
        enabled = elapsed < openingTime;
    }
}

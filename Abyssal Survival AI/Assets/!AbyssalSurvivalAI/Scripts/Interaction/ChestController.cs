using UnityEngine;

public sealed class ChestController : MonoBehaviour
{
    [SerializeField] private Transform lid;
    [SerializeField] private GameObject gold;
    [SerializeField] private float openAngle = 105f;

    private Quaternion closedRotation;

    public bool IsOpen { get; private set; }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        lid.localRotation = closedRotation * Quaternion.Euler(open ? openAngle : 0f, 0f, 0f);
        gold.SetActive(open);
    }

    private void Awake()
    {
        closedRotation = lid.localRotation;
        gold.SetActive(false);
    }
}

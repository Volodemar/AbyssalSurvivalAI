using UnityEngine;

public enum CockpitControlType
{
    LeftMotor, RightMotor, Stop, Cook, Eat, Ascend, Descend, Scan, Sonar, Cruise, Higher, Lower, DiveSuit, Keypad
}

[RequireComponent(typeof(Collider))]
public sealed class CockpitControl : MonoBehaviour
{
    [SerializeField] private CockpitControlType controlType;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Transform keycap;

    private ModuleSlot socket;
    private Quaternion initialRotation;
    private Vector3 initialPosition;
    private MaterialPropertyBlock block;
    private float pressedUntil;
    private int lastTint = -1;
    private bool initialized;

    public CockpitControlType ControlType => controlType;
    public Collider HitArea { get; private set; }

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (initialized)
            return;
        block = new MaterialPropertyBlock();
        if (controlType == CockpitControlType.Keypad)
            socket = GetComponent<ModuleSlot>();
        HitArea = GetComponent<Collider>();
        initialRotation = transform.localRotation;
        initialPosition = keycap ? keycap.localPosition : transform.localPosition;
        initialized = true;
    }

    public void Indicate(bool hover, bool ready)
    {
        int tint = hover ? 2 : ready ? 1 : 0;
        if (tint == lastTint)
            return;
        lastTint = tint;
        if (socket)
        {
            socket.SetHovered(hover);
            return;
        }
        targetRenderer.GetPropertyBlock(block);
        if (controlType is CockpitControlType.Cruise or CockpitControlType.DiveSuit)
            block.SetFloat("_Highlight", hover ? (controlType == CockpitControlType.DiveSuit ? .17f : 1f) : 0f);
        else if (keycap)
            block.SetColor("_BaseColor", hover ? new Color(1f, 0.71f, 0.31f) :
                ready ? controlType switch
                {
                    CockpitControlType.Cook => new Color(1f, .52f, .11f),
                    CockpitControlType.Eat => new Color(.21f, 1f, .63f),
                    CockpitControlType.Scan => new Color(.35f, .77f, 1f),
                    CockpitControlType.Sonar => new Color(.99f, .59f, .1f),
                    _ => new Color(.76f, .93f, .98f)
                } : new Color(.53f, .58f, .58f));
        else
            block.SetColor("_EmissionColor", hover ? new Color(0.16f, 0.29f, 0.28f) : Color.black);
        targetRenderer.SetPropertyBlock(block);
    }

    public void SetKeys(int throttle, int steer)
    {
        targetRenderer.GetPropertyBlock(block);
        block.SetVector("_Keys", new Vector4(throttle > 0 ? 1 : 0, steer < 0 ? 1 : 0,
            throttle < 0 ? 1 : 0, steer > 0 ? 1 : 0));
        targetRenderer.SetPropertyBlock(block);
    }

    public void SetLevel(float power)
    {
        Initialize();
        if (controlType == CockpitControlType.Cruise)
            transform.localPosition = initialPosition + Vector3.up * (.115f * power);
        else
            transform.localRotation = initialRotation * Quaternion.Euler(-power * 42f, 0f, 0f);
    }

    public void Press()
    {
        pressedUntil = Time.time + 0.16f;
        if (keycap)
            keycap.localPosition = initialPosition + Vector3.forward * 0.03f;
        else if (controlType == CockpitControlType.Stop)
            transform.localPosition = initialPosition + Vector3.down * 0.042f;
    }

    private void Update()
    {
        if (pressedUntil <= 0f || Time.time < pressedUntil)
            return;
        pressedUntil = 0f;
        if (keycap)
            keycap.localPosition = initialPosition;
        else if (controlType == CockpitControlType.Stop)
            transform.localPosition = initialPosition;
    }
}

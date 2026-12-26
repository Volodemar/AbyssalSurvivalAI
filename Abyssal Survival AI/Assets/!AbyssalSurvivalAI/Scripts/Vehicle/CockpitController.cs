using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static CockpitControlType;

public sealed class CockpitController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private BathyscapheController bathyscaphe;
    [SerializeField] private ModuleController modules;
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Transform speedNeedle;
    [SerializeField] private Transform depthNeedle;
    [SerializeField] private TMP_Text compass;
    private int heading = -1;
    [SerializeField] private float lookThreshold = 0.40f;
    [SerializeField] private float cameraTurnSpeed = 64f;
    [SerializeField] private float centerPitch = 9f;

    private CockpitControl[] controls;
    private CockpitControl captured;
    private float cameraYaw;
    private float cameraPitch;
    private bool hasMousePosition;

    public string Hint { get; private set; }

    private void Awake()
    {
        controls = GetComponentsInChildren<CockpitControl>(true);
    }

    private void Update()
    {
        if (!player.IsInitialized || player.InputBlocked || !modules.IsInitialized || Mouse.current == null)
            return;
        float speed = Mathf.Clamp01(bathyscaphe.Velocity.magnitude / 6f);
        speedNeedle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(132f, -132f, speed));
        int course = Mathf.RoundToInt(bathyscaphe.Yaw) % 360;
        if (heading != course)
        {
            heading = course;
            compass.text = $"{heading:000}°";
        }
        float depth = Mathf.Clamp01(-bathyscaphe.transform.position.y / 120f);
        depthNeedle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(132f, -132f, depth));
        var mouse = Mouse.current;
        Vector2 cursor = mouse.position.ReadValue();
        bool outside = DivePointer.OutsideCockpit(ref cursor);
        hasMousePosition |= outside || mouse.delta.ReadValue().sqrMagnitude > 0f || mouse.leftButton.wasPressedThisFrame;

        foreach (var control in controls)
        {
            bool visible = control.ControlType switch
            {
                Ascend or Descend => modules.HasVerticalModule,
                Scan => modules.HasScannerModule,
                Sonar => modules.HasSonarModule,
                _ => true
            };
            if (control.gameObject.activeSelf != visible)
                control.gameObject.SetActive(visible);
        }

        CockpitControl target = hasMousePosition && !outside ? FindControl(cursor) : null;
        if (mouse.leftButton.wasPressedThisFrame && target && Available(target.ControlType))
        {
            captured = target;
            Activate(target);
        }
        if (!mouse.leftButton.isPressed)
            Release();
        else if (captured && captured.ControlType is Ascend or Descend)
            captured.Press();
        foreach (var c in controls)
            if (c.gameObject.activeSelf)
                c.Indicate(c == target || c == captured, Available(c.ControlType));

        Hint = target != null ? Describe(target.ControlType) : "";
        if (mouse.rightButton.wasPressedThisFrame)
            ResetView();
        else if (!target && !captured && hasMousePosition && Application.isFocused)
            UpdateCamera(cursor);
    }

    private bool Available(CockpitControlType type)
    {
        return type switch
        {
            Cook => player.Survival.CanCook,
            Eat => player.Survival.CanEat,
            Sonar => modules.SonarReady,
            Scan => !modules.ScanActive,
            _ => true
        };
    }

    private string Describe(CockpitControlType type)
    {
        var life = player.Survival;
        return type switch
        {
            LeftMotor => "Левый двигатель    /    0 • 1 • 2",
            RightMotor => "Правый двигатель    /    0 • 1 • 2",
            Stop => "Стоп    /    Сбросить тягу",
            Cook => life.CanCook ? $"Приготовить еду    /    -{life.RecipeCost} биомассы" : $"Для готовки нужна биомасса    {life.Biomass}/{life.RecipeCost}",
            Eat => life.CanEat ? $"Поесть    /    +{life.Serving:0.#} сытости" : life.Food == 0 ? "Сначала приготовьте еду" : "Вы сыты",
            Ascend => "Удерживайте для подъёма",
            Descend => "Удерживайте для спуска",
            Scan => "Сканирование    /    Радиус 100 м",
            Sonar => modules.SonarReady ? "Отпугнуть акул    /    Радиус 60 м" : $"Зарядка сонара    {Mathf.CeilToInt(modules.Cooldown)} с",
            _ => ""
        };
    }

    private CockpitControl FindControl(Vector2 position)
    {
        if (position.x < 0f || position.y < 0f || position.x > Screen.width || position.y > Screen.height)
            return null;
        Ray ray = playerCamera.ScreenPointToRay(position);
        CockpitControl closest = null;
        float distance = 8f;
        foreach (var control in controls)
        {
            if (!control.isActiveAndEnabled || !control.HitArea.Raycast(ray, out RaycastHit hit, distance))
                continue;
            closest = control;
            distance = hit.distance;
        }
        return closest;
    }

    private void Activate(CockpitControl control)
    {
        if (control.ControlType != Cook && control.ControlType != Eat)
            player.Feedback.Click();
        switch (control.ControlType)
        {
            case LeftMotor:
                bathyscaphe.SetLeftMotorLevel((bathyscaphe.LeftMotorLevel + 1) % 3);
                break;
            case RightMotor:
                bathyscaphe.SetRightMotorLevel((bathyscaphe.RightMotorLevel + 1) % 3);
                break;
            case Stop:
                bathyscaphe.Stop();
                break;
            case Cook:
            case Eat:
                player.UseGalley(control.ControlType == Cook);
                break;
            case Ascend:
            case Descend:
                modules.SetVerticalInput(control.ControlType == Ascend ? 1f : -1f);
                break;
            case Scan:
                modules.TriggerScan();
                break;
            case Sonar:
                modules.TriggerSonar();
                break;
        }
        control.Press();
        SyncMotors();
    }

    private void SyncMotors()
    {
        foreach (var control in controls)
        {
            if (control.ControlType == LeftMotor)
                control.SetLevel(bathyscaphe.LeftMotorLevel);
            if (control.ControlType == RightMotor)
                control.SetLevel(bathyscaphe.RightMotorLevel);
        }
        if (statusText)
            statusText.text = $"Л  {bathyscaphe.LeftMotorLevel}   /   {bathyscaphe.RightMotorLevel}  П";
    }

    public float TurnAmount(float axis)
    {
        float t = Mathf.InverseLerp(lookThreshold, 1f, Mathf.Abs(axis));
        return Mathf.Sign(axis) * t * (1.45f - .45f * t);
    }

    private void UpdateCamera(Vector2 cursor)
    {
        var normalized = new Vector2(2f * cursor.x / Screen.width - 1f, 2f * cursor.y / Screen.height - 1f);
        float step = cameraTurnSpeed * Time.deltaTime;
        cameraYaw += TurnAmount(normalized.x) * step;
        cameraPitch -= TurnAmount(normalized.y) * step;
        cameraYaw = Mathf.Clamp(cameraYaw, -70f, 70f);
        cameraPitch = Mathf.Clamp(cameraPitch, -40f, 40f);
        playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    public void ResetView()
    {
        hasMousePosition = false;
        cameraYaw = 0f;
        cameraPitch = centerPitch;
        playerCamera.transform.localRotation = Quaternion.Euler(centerPitch, 0f, 0f);
        SyncMotors();
    }

    private void Release()
    {
        if (captured && captured.ControlType is Ascend or Descend)
            modules.SetVerticalInput(0f);
        captured = null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            hasMousePosition = false;
            Release();
        }
    }

    private void OnDisable()
    {
        hasMousePosition = false;
        Release();
        Hint = "";
    }
}

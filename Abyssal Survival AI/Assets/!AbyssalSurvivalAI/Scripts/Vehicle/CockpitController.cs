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
    [SerializeField] private GameObject pilot;
    [SerializeField] private GameObject helmet;
    [SerializeField] private GameObject cylinder;
    [SerializeField] private TMP_Text oxygenGauge;
    [SerializeField] private TMP_Text oxygenState;
    [SerializeField] private Transform oxygenNeedle;
    [SerializeField] private TMP_Text health;
    [SerializeField] private TMP_Text satiety;
    [SerializeField] private TMP_Text provisions;
    [SerializeField] private TMP_Text galleyHunger;
    [SerializeField] private GameObject burger;
    [SerializeField] private MeshRenderer goldLoad;
    private MaterialPropertyBlock balance;
    private int shownCoins = -1;
    [SerializeField] private TMP_Text coins;
    [SerializeField] private TMP_Text biomass;
    [SerializeField] private TMP_Text altimeter;
    [SerializeField] private TMP_Text altitudeMode;
    [SerializeField] private TMP_Text power;
    [SerializeField] private TMP_Text motors;
    [SerializeField] private Transform speedNeedle;
    [SerializeField] private Transform depthNeedle;
    [SerializeField] private TMP_Text compass;
    private int heading = -1;
    [SerializeField] private float lookThreshold = 0.35f;
    [SerializeField] private float cameraTurnSpeed = 64f;
    [SerializeField] private float centerPitch = 9f;

    private CockpitControl[] controls;
    private CockpitControl captured;
    private float cameraYaw;
    private float cameraPitch;
    private Vector2 aim;
    private Vector2 edgeSpeed;
    private float dragPower;
    private float nextReading;

    public Vector2 Pointer => Vector2.Scale(aim + Vector2.one, new Vector2(Screen.width, Screen.height)) * .5f;
    public bool ReadingChart => cameraYaw > 40f && cameraPitch > 8f;
    public bool Engaged => captured != null;

    public string Hint { get; private set; }

    public void SetOccupant(bool seated)
    {
        pilot.SetActive(seated);
        helmet.SetActive(seated);
        cylinder.SetActive(seated);
        if (!seated)
        {
            oxygenState.text = "ОТСОЕДИНЁН";
            oxygenGauge.text = "O2   —";
            oxygenNeedle.localRotation = Quaternion.Euler(0, 0, 132f);
        }
        nextReading = 0;
    }

    private void Awake()
    {
        balance = new MaterialPropertyBlock();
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
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        Vector2 before = new Vector2(cameraYaw, cameraPitch);
        int pressed = 0;
#endif
        Vector2 movement = DivePointer.Turn(1f);
        Vector2 cursor = mouse.position.ReadValue();
        bool outside = !DivePointer.Locked && DivePointer.OutsideCockpit(ref cursor);
        if (!Application.isFocused)
            return;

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

        if (mouse.rightButton.wasPressedThisFrame && !captured)
        {
            ResetView();
            movement = Vector2.zero;
        }
        else if (!captured)
        {
            if (DivePointer.Locked)
                aim += new Vector2(movement.x * 2f / Screen.width, movement.y * 2f / Screen.height);
            else if (outside || movement.sqrMagnitude > 0f || mouse.leftButton.wasPressedThisFrame)
                aim = new Vector2(2f * cursor.x / Screen.width - 1f, 2f * cursor.y / Screen.height - 1f);
            aim = LimitAim(aim);
        }

        CockpitControl target = outside ? null : FindControl(Pointer);
        if (captured)
        {
            if (IsLever(captured.ControlType))
                Drag(movement.y / Mathf.Max(1f, Screen.height * .25f));
            if (!mouse.leftButton.isPressed)
                Release();
            else if (captured.ControlType is Ascend or Descend)
                captured.Press();
        }
        else if (mouse.leftButton.wasPressedThisFrame && target && Available(target.ControlType))
        {
            captured = target;
            edgeSpeed = Vector2.zero;
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
            pressed = 1 + (int)target.ControlType;
#endif
            Activate(target);
            if (!mouse.leftButton.isPressed)
                Release();
        }

        foreach (var c in controls)
            if (c.gameObject.activeSelf)
                c.Indicate(c == (captured ? captured : target), Available(c.ControlType));

        var focus = captured ? captured : target;
        Hint = focus ? Describe(focus.ControlType) : "";
        if (!captured)
            UpdateCamera(aim);
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        Vector3 actual = playerCamera.transform.localEulerAngles;
        DivePointer.Record(captured ? Vector2.zero : edgeSpeed * (cameraTurnSpeed * Time.deltaTime), before,
            new Vector2(Mathf.DeltaAngle(0, actual.y), Mathf.DeltaAngle(0, actual.x)), aim,
            target ? 1 + (int)target.ControlType : 0, captured ? 1 + (int)captured.ControlType : 0, pressed,
            (mouse.leftButton.wasPressedThisFrame ? 1 : 0) | (mouse.leftButton.isPressed ? 2 : 0) |
            (outside ? 4 : 0) | (target && !Available(target.ControlType) ? 8 : 0) |
            (mouse.rightButton.wasPressedThisFrame ? 16 : 0));
#endif
        RefreshInstruments();
    }

    private static bool IsLever(CockpitControlType type) => type is LeftMotor or RightMotor or Cruise;

    private void Drag(float delta)
    {
        if (delta == 0f)
            return;
        dragPower = Mathf.Clamp01(dragPower + delta);
        if (captured.ControlType == Cruise)
            bathyscaphe.SetCruise(dragPower);
        else
            bathyscaphe.SetSteering(captured.ControlType == LeftMotor, dragPower);
        SyncMotors();
    }

    private void RefreshInstruments()
    {
        if (Time.time < nextReading)
            return;
        nextReading = Time.time + .1f;
        var life = player.Survival;
        float air = life.Oxygen / life.MaximumOxygen;
        oxygenNeedle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(132f, -132f, air));
        oxygenGauge.SetText("O2   {0}%", Mathf.Floor(air * 100f));
        oxygenState.text = air >= 1f ? "ГОТОВ" : "ЗАПРАВКА";
        health.SetText(life.FullSeconds > 0 && life.Health < 3 ? "+{0}   {1}с" : "+{0} / 3",
                       life.Health, Mathf.Ceil(10 - life.Healing));
        health.color = life.Health == 1 ? new Color(1f, .4f, .3f) : new Color(.46f, 1f, .86f);
        satiety.SetText("{0}%", Mathf.Ceil(life.Hunger));
        galleyHunger.SetText("{0}%", Mathf.Ceil(life.Hunger));
        provisions.SetText("x{0}", life.Food);
        biomass.SetText("{0}", life.Biomass);
        burger.SetActive(life.Food > 0);
        if (shownCoins != life.Coins)
        {
            shownCoins = life.Coins;
            coins.text = shownCoins.ToString();
            goldLoad.gameObject.SetActive(shownCoins > 0);
            balance.SetFloat("_Coins", shownCoins);
            goldLoad.SetPropertyBlock(balance);
        }
        Color normal = new Color(.46f, 1f, .86f);
        Color critical = Color.Lerp(new Color(1f, .23f, .12f), new Color(1f, .8f, .37f),
                                    .5f + .5f * Mathf.Cos(Time.time * 6f));
        oxygenGauge.color = oxygenState.color = air <= .22f ? critical : normal;
        satiety.color = galleyHunger.color = life.Hunger <= 20f ? critical : normal;
        provisions.color = life.Food == 0 && life.Hunger <= 20f ? critical : Color.white;
        biomass.color = life.Biomass < life.RecipeCost && life.Food == 0 && life.Hunger <= 20f ? critical : normal;
        altimeter.SetText(bathyscaphe.Following ? "ДНО   {0:1} / {1} м" : "ДНО  {0:1} м",
                           bathyscaphe.Altitude, bathyscaphe.TargetAltitude);
        altitudeMode.text = bathyscaphe.Following ? "АВТО" : "РУЧ";
        altimeter.color = bathyscaphe.Altitude < 3f ? critical : normal;
        power.SetText("ХОД   {0}%", Mathf.Round(100 * bathyscaphe.Cruise));
        motors.SetText("Л {0}    П {1}", Mathf.Round(100 * bathyscaphe.LeftPower),
                       Mathf.Round(100 * bathyscaphe.RightPower));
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
            LeftMotor => "Левый двигатель    /    Тяните вверх или вниз",
            RightMotor => "Правый двигатель    /    Тяните вверх или вниз",
            Cruise => "Общий ход    /    Вверх газ, вниз тормоз",
            Higher => "Эхолот    /    Поднять высоту над дном",
            Lower => "Эхолот    /    Уменьшить высоту над дном",
            Stop => "Стоп    /    Сбросить тягу",
            Cook => life.CanCook ? $"Приготовить еду    /    -{life.RecipeCost} биомассы" : $"Для готовки нужна биомасса    {life.Biomass}/{life.RecipeCost}",
            Eat => life.CanEat ? $"Поесть    /    +{life.Serving:0.#} сытости" : life.Food == 0 ? "Сначала приготовьте еду" : "Вы сыты",
            Ascend => "Удерживайте для подъёма",
            Descend => "Удерживайте для спуска",
            Scan => "Карта 1 км    /    Добыча 100 м",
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
            case RightMotor:
            case Cruise:
                dragPower = bathyscaphe.Cruise;
                return;
            case Higher:
            case Lower:
                bathyscaphe.AdjustAltitude(control.ControlType == Higher ? 1 : -1);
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
                control.SetLevel(bathyscaphe.LeftPower);
            if (control.ControlType == RightMotor)
                control.SetLevel(bathyscaphe.RightPower);
            if (control.ControlType == Cruise)
                control.SetLevel(bathyscaphe.Cruise);
        }
        nextReading = 0;
    }

    private Vector2 LimitAim(Vector2 value) => new Vector2(
        Mathf.Clamp(value.x, -lookThreshold, lookThreshold), Mathf.Clamp(value.y, -lookThreshold, lookThreshold));

    private void UpdateCamera(Vector2 normalized)
    {
        float x = Mathf.Abs(normalized.x) >= lookThreshold ? Mathf.Sign(normalized.x) : 0f;
        float y = Mathf.Abs(normalized.y) >= lookThreshold ? Mathf.Sign(normalized.y) : 0f;
        edgeSpeed.x = x == 0 ? 0 : Mathf.MoveTowards(edgeSpeed.x, x, Time.deltaTime * 4f);
        edgeSpeed.y = y == 0 ? 0 : Mathf.MoveTowards(edgeSpeed.y, y, Time.deltaTime * 4f);
        float step = cameraTurnSpeed * Time.deltaTime;
        cameraYaw += edgeSpeed.x * step;
        cameraPitch -= edgeSpeed.y * step;
        cameraYaw = Mathf.Clamp(cameraYaw, -116f, 116f);
        cameraPitch = Mathf.Clamp(cameraPitch, -46f, 80f);
        playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    public void ResetView()
    {
        aim = edgeSpeed = Vector2.zero;
        cameraYaw = 0f;
        cameraPitch = centerPitch;
        playerCamera.transform.localRotation = Quaternion.Euler(centerPitch, 0f, 0f);
        SyncMotors();
    }

    private void Release()
    {
        if (captured && captured.ControlType is Ascend or Descend)
            modules.SetVerticalInput(0f);
        if (captured && IsLever(captured.ControlType))
        {
            bathyscaphe.ReleaseSteering();
            SyncMotors();
            bathyscaphe.SaveState();
        }
        captured = null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            aim = edgeSpeed = Vector2.zero;
            Release();
        }
    }

    private void OnDisable()
    {
        if (player && player.IsInitialized && !player.IsSwimming && player.GameOver)
        {
            nextReading = 0;
            RefreshInstruments();
        }
        aim = edgeSpeed = Vector2.zero;
        Release();
        Hint = "";
    }
}

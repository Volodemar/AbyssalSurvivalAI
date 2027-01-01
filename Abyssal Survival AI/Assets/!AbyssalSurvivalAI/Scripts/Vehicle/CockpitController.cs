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
    [SerializeField] private GameObject suit;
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
        suit.SetActive(seated);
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
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        Vector2 before = new Vector2(cameraYaw, cameraPitch);
        int pressed = 0;
#endif
        bool locked = DivePointer.Locked;
        bool free = DivePointer.Free;
        bool resetEdge = DivePointer.TakeEdgeReset();
        if (resetEdge)
            edgeSpeed = Vector2.zero;
        bool pressing = !captured && DivePointer.Pressed;
        bool held = DivePointer.Held;
        Vector2 afterPress = pressing ? DivePointer.AfterPress : Vector2.zero;
        Vector2 afterRelease = !held && (pressing || captured) ? DivePointer.AfterRelease : Vector2.zero;
        Vector2 movement = DivePointer.Turn(1f);
        bool outside = free && DivePointer.Outside;
        bool entered = DivePointer.TakeEntry();
        bool reset = DivePointer.TakeRecenter();
        Vector2 turn = Vector2.zero;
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

        if (!captured)
        {
            if (reset)
                ResetView();
            else if (!outside)
            {
                if (entered)
                    aim = Vector2.zero;
                turn = MoveAim(movement - afterPress, !free);
            }
        }

        CockpitControl target = outside ? null : FindControl(Pointer);
        if (pressing && target && Available(target.ControlType))
        {
            captured = target;
            edgeSpeed = Vector2.zero;
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
            pressed = 1 + (int)target.ControlType;
#endif
            Activate(target);
            if (!enabled)
                return;
            movement = afterPress;
        }

        if (captured)
        {
            if (IsLever(captured.ControlType))
                Drag((movement.y - afterRelease.y) / Mathf.Max(1f, DivePointer.ViewSize.y * .25f));
            if (!held)
            {
                Release();
                afterPress = afterRelease;
            }
            else if (!pressing && captured.ControlType is (Ascend or Descend))
                captured.Press();
        }
        if (!captured && afterPress != Vector2.zero && !outside && !reset)
        {
            turn += MoveAim(afterPress, !free);
            target = FindControl(Pointer);
        }

        foreach (var c in controls)
            if (c.gameObject.activeSelf)
                c.Indicate(c == (captured ? captured : target), Available(c.ControlType));

        var focus = captured ? captured : target;
        Hint = focus ? Describe(focus.ControlType) : "";
        if (!captured)
        {
            if (locked && !resetEdge)
                turn = UpdateCamera(aim);
            else
            {
                edgeSpeed = Vector2.zero;
                RotateView(turn);
            }
        }
#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        Vector3 actual = playerCamera.transform.localEulerAngles;
        DivePointer.Record(turn, before,
            new Vector2(Mathf.DeltaAngle(0, actual.y), Mathf.DeltaAngle(0, actual.x)), aim,
            target ? 1 + (int)target.ControlType : 0, captured ? 1 + (int)captured.ControlType : 0, pressed,
            (pressing ? 1 : 0) | (held ? 2 : 0) |
            (outside ? 4 : 0) | (target && !Available(target.ControlType) ? 8 : 0) |
            (reset ? 16 : 0) | (entered ? 64 : 0));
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
            DiveSuit => "ЛКМ    Надеть скафандр и выйти в воду",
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
            case DiveSuit:
                control.Indicate(false, true);
                player.ExitBathyscaphe();
                return;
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

    private Vector2 MoveAim(Vector2 movement, bool locked)
    {
        Vector2 size = DivePointer.ViewSize;
        Vector2 spill = MovePointer(new Vector2(2f * movement.x / size.x, 2f * movement.y / size.y));
        return locked ? Vector2.zero : Vector2.Scale(spill, new Vector2(220f, 140f));
    }

    private Vector2 MovePointer(Vector2 offset)
    {
        Vector2 next = aim + offset;
        aim = LimitAim(next);
        return next - aim;
    }

    private Vector2 UpdateCamera(Vector2 normalized)
    {
        float x = Mathf.Abs(normalized.x) >= lookThreshold ? Mathf.Sign(normalized.x) : 0f;
        float y = Mathf.Abs(normalized.y) >= lookThreshold ? Mathf.Sign(normalized.y) : 0f;
        edgeSpeed.x = x == 0 ? 0 : Mathf.MoveTowards(edgeSpeed.x, x, Time.deltaTime * 4f);
        edgeSpeed.y = y == 0 ? 0 : Mathf.MoveTowards(edgeSpeed.y, y, Time.deltaTime * 4f);
        Vector2 turn = edgeSpeed * (cameraTurnSpeed * Time.deltaTime);
        RotateView(turn);
        return turn;
    }

    private void RotateView(Vector2 turn)
    {
        cameraYaw += turn.x;
        cameraPitch -= turn.y;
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

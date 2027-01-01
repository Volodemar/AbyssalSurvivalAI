using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private WorldController world;
    [SerializeField] private BathyscapheController bathyscaphe;
    [SerializeField] private CockpitController cockpit;
    [SerializeField] private Camera cockpitCamera;
    [SerializeField] private SwimmerController swimmer;
    [SerializeField] private SurvivalController survival;
    [SerializeField] private WorldContentGenerator content;
    [SerializeField] private ModuleController modules;
    [SerializeField] private DiveFeedback feedback;
    [SerializeField] private float returnDistance = 5f;
    [SerializeField] private float autosaveInterval = 2f;

    [SerializeField] private UIWindowPause pauseWindow;
    [SerializeField] private Transform safeField;
    [SerializeField] private float safeRadius = 14f;

    private int resumeFrame = -1;
    public bool GameOver => survival.Ended;
    public bool Paused { get; private set; }
    public bool InputBlocked => Paused || Time.frameCount == resumeFrame;
    public WorldController World => world;
    public bool Amplified { get; private set; }
    public float Radius => safeRadius + (Amplified ? 6f : 0f);
    public float SafeMargin => Radius - Vector3.Distance(Hull.position, swimmer.transform.position);
    public bool Protected => SafeMargin >= 0f;
    public BathyscapheController Vehicle => bathyscaphe;
    private float nextSaveTime;
    private float protectedUntil;
    private float warningUntil;

    public DiveFeedback Feedback => feedback;
    public bool Shopping { get; private set; }
    public bool InDanger => IsSwimming && !Shopping && !Paused && !Protected;
    public bool SharkNearby => InDanger && Time.time < warningUntil;
    public Transform Hull => bathyscaphe.transform;
    public Camera ActiveCamera => IsSwimming ? swimmer.View : cockpitCamera;
    public WorldContentGenerator Content => content;

    public void SetAmplifier(bool value)
    {
        Amplified = value;
        safeField.localScale = Vector3.one * (Radius * 2f);
    }

    public void WarnShark()
    {
        warningUntil = Time.time + 0.4f;
    }

    public bool TryHit(float loss, bool predator, Vector3 source = default, bool poison = false)
    {
        if (!InDanger || Time.time < protectedUntil)
            return false;
        protectedUntil = Time.time + 3f;
        if (predator || poison)
        {
            if (predator)
                swimmer.LookAtThreat(source);
            survival.Wound(poison);
            feedback.Alert((poison ? "Ядовитые шипы" : "Укус акулы") + $"   /   Здоровье {survival.Health}/3");
        }
        else
        {
            feedback.Alert("Шипы крылатки   -" + loss + " O2");
            survival.ConsumeOxygen(loss);
        }
        SaveState();
        return true;
    }

    public void SetShopping(bool value)
    {
        Shopping = value;
        swimmer.enabled = !value;
        if (!IsSwimming)
            cockpit.enabled = !value && !Paused && !GameOver;
        DivePointer.SetMode(IsSwimming, value || Paused || GameOver);
    }

    public bool UseGalley(bool cook)
    {
        if (!IsInitialized || Paused || IsSwimming || !(cook ? survival.TryCookFood() : survival.TryEatFood()))
            return false;
        SaveState();
        feedback.Reward(cook ? "Приготовлено   +1 еда" : "Сытость восстановлена");
        return true;
    }

    public bool IsInitialized { get; private set; }
    public bool IsSwimming { get; private set; }
    public SurvivalController Survival => survival;
    public SwimmerController Swimmer => swimmer;
    public float DistanceToBathyscaphe => bathyscaphe.DistanceToHull(swimmer.transform.position);
    public bool WithinReach => IsSwimming && DistanceToBathyscaphe <= returnDistance;
    public bool CanReturn => WithinReach && !Shopping && !Paused && bathyscaphe.InSight(swimmer.View.transform);

    public void Initialize()
    {
        if (world == null || bathyscaphe == null || cockpit == null || cockpitCamera == null || swimmer == null || survival == null)
        {
            Debug.LogError("Error: В PlayerController не назначены ссылки режимов игрока");
            return;
        }

        swimmer.Initialize(survival);
        survival.Initialize();
        survival.Died += OnDeath;
        world.Recentered += OnWorldRecentered;
        bool restoreSwimming = GameManager.Instance != null && GameManager.Instance.GameData.HasPlayerState && GameManager.Instance.GameData.IsSwimming;
        if (restoreSwimming)
        {
            swimmer.gameObject.SetActive(true);
            swimmer.RestoreState(GameManager.Instance.GameData.SwimmerPosition, GameManager.Instance.GameData.SwimmerYaw, GameManager.Instance.GameData.SwimmerPitch);
        }

        ApplyMode(restoreSwimming);
        IsInitialized = true;
        nextSaveTime = Time.time + autosaveInterval;
        SaveState();
    }

    public void ExitBathyscaphe()
    {
        if (!IsInitialized || Paused || IsSwimming)
            return;

        Vector3 exitPosition = Hull.position;
        foreach (var side in new[] { Hull.right * 3.4f, -Hull.right * 3.4f, -Hull.forward * 6f, Hull.forward * 6f, Vector3.up * 3.5f })
        {
            exitPosition = Hull.position + side + Vector3.up * 0.5f;
            exitPosition.y = Mathf.Max(exitPosition.y, world.SampleSurfaceHeight(exitPosition) + 1.8f);
            var extent = Vector3.up * .5f;
            if (!Physics.CheckCapsule(exitPosition - extent, exitPosition + extent, .4f, ~0, QueryTriggerInteraction.Ignore))
                break;
        }
        swimmer.gameObject.SetActive(true);
        float yaw = bathyscaphe.Yaw;
        float pitch = 12f;
        var chest = content.StarterChest;
        if (chest != null && !chest.IsCollected)
        {
            Vector3 delta = chest.transform.position + Vector3.up * 0.52f - exitPosition - Vector3.up * swimmer.View.transform.localPosition.y;
            if (delta.sqrMagnitude < 225f)
            {
                yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Asin(delta.normalized.y) * Mathf.Rad2Deg;
            }
        }
        swimmer.RestoreState(exitPosition, yaw, pitch);
        ApplyMode(true);
        SaveState();
    }

    public bool TryReturnToCockpit()
    {
        if (!CanReturn)
            return false;

        ReturnToCockpit();
        return true;
    }

    public void SaveState()
    {
        if (!IsInitialized || GameOver || GameManager.Instance == null)
            return;

        GameManager.Instance.GameData.SetPlayerState(IsSwimming, swimmer.transform.position, swimmer.Yaw, swimmer.Pitch, survival.Oxygen);
        GameManager.Instance.GameData.SetExpedition(survival);
        GameManager.Instance.GameData.SetResources(survival.Coins, survival.Biomass, survival.Food, survival.Hunger);
        GameManager.Instance.SaveService.Save();
        nextSaveTime = Time.time + autosaveInterval;
    }

    private void ApplyMode(bool swimming)
    {
        IsSwimming = swimming;
        bathyscaphe.Piloted = !swimming;
        if (swimming)
            bathyscaphe.Stop();

        cockpit.SetOccupant(!swimming);
        cockpit.enabled = !swimming;
        warningUntil = 0f;
        cockpitCamera.gameObject.SetActive(!swimming);
        swimmer.gameObject.SetActive(swimming);
        survival.SetSwimming(swimming);
        world.SetObserver(swimming ? swimmer.transform : bathyscaphe.transform);
        safeField.localScale = Vector3.one * (Radius * 2f);
        safeField.gameObject.SetActive(swimming);
        DivePointer.SetMode(swimming, Paused);
        if (!swimming)
            cockpit.ResetView();
    }

    private void ReturnToCockpit()
    {
        ApplyMode(false);
        SaveState();
    }

    private void OnDeath(string reason)
    {
        if (Shopping)
            modules.ClosePurchase();
        bathyscaphe.EndExpedition();
        if (GameManager.Instance)
            GameManager.Instance.SaveService.EndExpedition();
        Pause();
        pauseWindow.ShowLoss(reason);
    }

    public void Restart()
    {
        if (GameOver && GameManager.Instance)
            GameManager.Instance.StartNewGame();
    }

    private void OnWorldRecentered(Vector3 localShift)
    {
        SaveState();
    }

    private void Update()
    {
        if (!IsInitialized)
            return;

        if (InputBlocked)
            return;
        if (DivePointer.PauseRequested || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Pause();
            return;
        }

        if (IsSwimming && !Shopping && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame &&
            !TryReturnToCockpit())
            feedback.Alert(WithinReach ? "Наведите прицел на батискаф" : "Подплывите к корпусу на 5 м");

        if (Time.time >= nextSaveTime)
            SaveState();
    }

    public void Pause()
    {
        if (Paused || !IsInitialized)
            return;
        Paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        cockpit.enabled = false;
        DivePointer.SetMode(false, true);
        pauseWindow.Open();
    }

    public void Resume()
    {
        if (!Paused || GameOver)
            return;
        resumeFrame = Time.frameCount;
        pauseWindow.Close();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Paused = false;
        cockpit.enabled = !IsSwimming && !Shopping;
        DivePointer.SetMode(IsSwimming, Shopping);
    }

    public void ReturnToMenu()
    {
        if (!Paused || !GameManager.Instance)
            return;
        if (!GameOver)
        {
            bathyscaphe.SaveState();
            SaveState();
        }
        DivePointer.Windowed();
        GameManager.Instance.ReturnToMenu();
    }

    private void OnDisable()
    {
        if (Paused)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
        else
            DivePointer.SetMode(false, true);
        if (survival != null)
            survival.Died -= OnDeath;
        if (world != null)
            world.Recentered -= OnWorldRecentered;
        SaveState();
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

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

    private float nextSaveTime;
    private float protectedUntil;
    private float warningUntil;

    public DiveFeedback Feedback => feedback;
    public bool Shopping { get; private set; }
    public bool InDanger => IsSwimming && !Shopping && !CanReturn;
    public bool SharkNearby => InDanger && Time.time < warningUntil;
    public Transform Hull => bathyscaphe.transform;
    public Camera ActiveCamera => IsSwimming ? swimmer.View : cockpitCamera;
    public WorldContentGenerator Content => content;

    public void WarnShark()
    {
        warningUntil = Time.time + 0.4f;
    }

    public bool TryHit(float loss, bool predator)
    {
        if (!InDanger || Time.time < protectedUntil)
            return false;
        protectedUntil = Time.time + 3f;
        feedback.Alert((predator ? "Укус акулы" : "Шипы крылатки") + "   -" + loss + " O2");
        survival.ConsumeOxygen(loss);
        SaveState();
        return true;
    }

    public void SetShopping(bool value)
    {
        Shopping = value;
        swimmer.enabled = !value;
        Cursor.lockState = IsSwimming && !value ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !IsSwimming || value;
    }

    public bool UseGalley(bool cook)
    {
        if (!IsInitialized || IsSwimming || !(cook ? survival.TryCookFood() : survival.TryEatFood()))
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
    public bool CanReturn => IsSwimming && DistanceToBathyscaphe <= returnDistance;

    public void Initialize()
    {
        if (world == null || bathyscaphe == null || cockpit == null || cockpitCamera == null || swimmer == null || survival == null)
        {
            Debug.LogError("Error: В PlayerController не назначены ссылки режимов игрока");
            return;
        }

        swimmer.Initialize(survival);
        survival.Initialize();
        survival.OxygenDepleted += OnOxygenDepleted;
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
        if (!IsInitialized || IsSwimming)
            return;

        Vector3 exitPosition = bathyscaphe.transform.position + bathyscaphe.transform.right * 3.4f + Vector3.up * 0.5f;
        float seabed = world.SampleSurfaceHeight(exitPosition);
        exitPosition.y = Mathf.Max(exitPosition.y, seabed + 1.8f);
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
        if (!CanReturn || Shopping)
            return false;

        ReturnToCockpit();
        return true;
    }

    public void SaveState()
    {
        if (!IsInitialized || GameManager.Instance == null)
            return;

        GameManager.Instance.GameData.SetPlayerState(IsSwimming, swimmer.transform.position, swimmer.Yaw, swimmer.Pitch, survival.Oxygen);
        GameManager.Instance.GameData.SetResources(survival.Coins, survival.Biomass, survival.Food, survival.Hunger);
        GameManager.Instance.SaveService.Save();
        nextSaveTime = Time.time + autosaveInterval;
    }

    private void ApplyMode(bool swimming)
    {
        IsSwimming = swimming;
        if (swimming)
            bathyscaphe.Stop();

        cockpit.enabled = !swimming;
        warningUntil = 0f;
        cockpitCamera.gameObject.SetActive(!swimming);
        swimmer.gameObject.SetActive(swimming);
        survival.SetSwimming(swimming);
        world.SetObserver(swimming ? swimmer.transform : bathyscaphe.transform);
        Cursor.lockState = swimming ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !swimming;
        if (!swimming)
            cockpit.ResetView();
    }

    private void ReturnToCockpit()
    {
        ApplyMode(false);
        SaveState();
    }

    private void OnOxygenDepleted()
    {
        if (!IsSwimming)
            return;
        if (Shopping)
            modules.ClosePurchase();
        ReturnToCockpit();
        feedback.Alert("Кислород исчерпан   /   Аварийный возврат");
    }

    private void OnWorldRecentered(Vector3 localShift)
    {
        SaveState();
    }

    private void Update()
    {
        if (!IsInitialized)
            return;

        if (IsSwimming && !Shopping && Cursor.lockState != CursorLockMode.Locked &&
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.Locked;

        if (!Shopping && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (IsSwimming)
                TryReturnToCockpit();
            else
                ExitBathyscaphe();
        }

        if (Time.time >= nextSaveTime)
            SaveState();
    }

    private void OnDisable()
    {
        if (survival != null)
            survival.OxygenDepleted -= OnOxygenDepleted;
        if (world != null)
            world.Recentered -= OnWorldRecentered;
        SaveState();
    }
}

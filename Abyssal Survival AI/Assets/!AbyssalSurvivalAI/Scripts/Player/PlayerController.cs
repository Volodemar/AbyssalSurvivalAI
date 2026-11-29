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
    [SerializeField] private float returnDistance = 5f;
    [SerializeField] private float autosaveInterval = 2f;

    private float nextSaveTime;

    public bool IsInitialized { get; private set; }
    public bool IsSwimming { get; private set; }
    public SurvivalController Survival => survival;
    public SwimmerController Swimmer => swimmer;
    public float DistanceToBathyscaphe => Vector3.Distance(swimmer.transform.position, bathyscaphe.transform.position);
    public bool CanReturn => IsSwimming && DistanceToBathyscaphe <= returnDistance;

    public void Initialize()
    {
        if (world == null || bathyscaphe == null || cockpit == null || cockpitCamera == null || swimmer == null || survival == null)
        {
            Debug.LogError("Error: В PlayerController не назначены ссылки режимов игрока");
            return;
        }

        swimmer.Initialize();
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
        float seabed = world.SampleHeight(exitPosition);
        exitPosition.y = Mathf.Max(exitPosition.y, seabed + 1.8f);
        swimmer.gameObject.SetActive(true);
        swimmer.RestoreState(exitPosition, bathyscaphe.Yaw, 0f);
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
        if (IsSwimming)
            ReturnToCockpit();
    }

    private void OnWorldRecentered(Vector3 localShift)
    {
        SaveState();
    }

    private void Update()
    {
        if (!IsInitialized)
            return;

        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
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

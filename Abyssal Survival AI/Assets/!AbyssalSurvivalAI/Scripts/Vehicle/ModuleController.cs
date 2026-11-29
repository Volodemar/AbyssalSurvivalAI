using UnityEngine;

public sealed class ModuleController : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private BathyscapheController bathyscaphe;
    [SerializeField] private InteractionController interaction;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private UIWindow gameWindow;
    [SerializeField] private UIWindowModule moduleWindow;
    [SerializeField] private ModuleSlot[] slots;
    [SerializeField] private LineRenderer sonarPulse;

    private ModuleSlot current;
    private float scanUntil;
    private float sonarUntil;
    private float sonarReadyTime;
    private float pulseStartedAt;
    private string scanStatus;
    private string sonarStatus;

    public bool IsInitialized { get; private set; }
    public bool HasVerticalModule => IsPurchased("vertical");
    public bool HasScannerModule => IsPurchased("scanner");
    public bool HasSonarModule => IsPurchased("sonar");
    public bool ScanActive => Time.time < scanUntil;
    public bool SonarActive => Time.time < sonarUntil;
    public bool SonarReady => Time.time >= sonarReadyTime;
    public string ScanStatus => scanStatus;
    public string SonarStatus => sonarStatus;

    public void SetVerticalInput(float value)
    {
        bathyscaphe.SetVerticalInput(value);
    }

    public void Initialize()
    {
        foreach (ModuleSlot slot in slots)
        {
            bool purchased = GameManager.Instance != null && GameManager.Instance.GameData.IsModulePurchased(slot.Definition.Id);
            slot.SetPurchased(purchased);
        }
        ApplyEffects();
        scanUntil = 0f;
        sonarUntil = 0f;
        sonarReadyTime = 0f;
        if (sonarPulse != null)
            sonarPulse.enabled = false;
        IsInitialized = true;
    }

    public void OpenPurchase(ModuleSlot slot)
    {
        if (!IsInitialized || slot == null || slot.IsPurchased)
            return;

        current = slot;
        current.SetHovered(false);
        player.enabled = false;
        player.Swimmer.enabled = false;
        interaction.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        uiManager.Open(moduleWindow);
        moduleWindow.Show(current.Definition, player.Survival.Coins >= current.Definition.Cost, false);
    }

    public bool PurchaseCurrent()
    {
        if (current == null || current.IsPurchased || !player.Survival.TrySpendCoins(current.Definition.Cost))
            return false;

        if (GameManager.Instance != null)
            GameManager.Instance.GameData.MarkModulePurchased(current.Definition.Id);
        current.SetPurchased(true);
        ApplyEffects();
        player.SaveState();
        moduleWindow.Show(current.Definition, false, true);
        return true;
    }

    public void ClosePurchase()
    {
        current = null;
        uiManager.Open(gameWindow);
        player.enabled = true;
        player.Swimmer.enabled = player.IsSwimming;
        interaction.enabled = true;
        Cursor.lockState = player.IsSwimming ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !player.IsSwimming;
    }

    public bool TriggerScan()
    {
        if (!IsInitialized || !HasScannerModule || player.IsSwimming)
            return false;

        int plants = 0;
        int fishes = 0;
        int chests = 0;
        float nearestChest = float.MaxValue;
        foreach (ResourceCollectible resource in Object.FindObjectsByType<ResourceCollectible>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (resource.IsCollected)
                continue;

            float distance = Vector3.Distance(resource.transform.position, bathyscaphe.transform.position);
            if (distance > 100f)
                continue;

            if (resource.ResourceType == ResourceType.Plant)
                plants++;
            else if (resource.ResourceType == ResourceType.Fish)
                fishes++;
            else
            {
                chests++;
                nearestChest = Mathf.Min(nearestChest, distance);
            }
        }

        scanStatus = "СКАН: РАСТЕНИЯ " + plants + "  РЫБЫ " + fishes + "  СУНДУКИ " + chests;
        if (chests > 0)
            scanStatus += "\nБЛИЖАЙШИЙ СУНДУК: " + Mathf.CeilToInt(nearestChest) + " м";
        scanUntil = Time.time + 8f;
        return true;
    }

    public bool TriggerSonar()
    {
        if (!IsInitialized || !HasSonarModule || player.IsSwimming || !SonarReady)
            return false;

        int affected = 0;
        foreach (Collider collider in Physics.OverlapSphere(bathyscaphe.transform.position, 60f, ~0, QueryTriggerInteraction.Collide))
        {
            FishController fish = collider.GetComponentInParent<FishController>();
            if (fish != null && fish.ApplyScare(bathyscaphe.transform.position, 60f, 8f))
                affected++;
        }

        sonarStatus = "УЛЬТРАЗВУК: ХИЩНИКИ ОТПУГНУТЫ " + affected;
        sonarUntil = Time.time + 8f;
        sonarReadyTime = Time.time + 15f;
        pulseStartedAt = Time.time;
        if (sonarPulse != null)
            sonarPulse.enabled = true;
        return true;
    }

    private void ApplyEffects()
    {
        bathyscaphe.SetModuleState(IsPurchased("speed"), IsPurchased("turn"));
        bathyscaphe.SetVerticalModule(IsPurchased("vertical"));
        player.Survival.SetNutritionMultiplier(IsPurchased("nutrition") ? 1.5f : 1f);
    }

    private bool IsPurchased(string id)
    {
        foreach (ModuleSlot slot in slots)
            if (slot.Definition.Id == id)
                return slot.IsPurchased;
        return false;
    }

    private void Update()
    {
        if (sonarPulse == null || !sonarPulse.enabled)
            return;

        float progress = (Time.time - pulseStartedAt) / 2f;
        if (progress >= 1f)
        {
            sonarPulse.enabled = false;
            return;
        }

        float radius = Mathf.Lerp(1f, 60f, progress);
        for (int i = 0; i < sonarPulse.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / (sonarPulse.positionCount - 1);
            sonarPulse.SetPosition(i, bathyscaphe.transform.position + new Vector3(Mathf.Cos(angle) * radius, -1f, Mathf.Sin(angle) * radius));
        }
    }
}

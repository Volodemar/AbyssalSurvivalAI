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

    [SerializeField] private DepthChart chart;
    private ModuleSlot current;
    private float scanUntil;
    private float sonarUntil;
    private float sonarReadyTime;
    private float pulseStartedAt;
    private string scanStatus;
    private string sonarStatus;

    public bool IsInitialized { get; private set; }
    public bool HasKeyboard => IsPurchased("helm");
    public bool HasVerticalModule => IsPurchased("vertical");
    public bool HasScannerModule => IsPurchased("scanner");
    public bool HasSonarModule => IsPurchased("sonar");
    public bool ScanActive => Time.time < scanUntil;
    public bool SonarActive => Time.time < sonarUntil;
    public float Cooldown => Mathf.Max(0f, sonarReadyTime - Time.time);
    public ResourceCollectible ScanTarget { get; private set; }

    public ModuleSlot NearestSlot(Vector3 eye)
    {
        ModuleSlot nearest = null;
        float score = float.MaxValue;
        foreach (var slot in slots)
        {
            if (slot.IsPurchased || slot.Definition.Interior)
                continue;
            float distance = (slot.AimPoint(eye) - eye).sqrMagnitude;
            if (!player.Survival.CanInstall(slot.Definition) || distance >= score)
                continue;
            nearest = slot;
            score = distance;
        }
        return nearest;
    }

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
        chart.Initialize(player, this);
        scanUntil = 0f;
        sonarUntil = 0f;
        sonarReadyTime = 0f;
        if (sonarPulse != null)
            sonarPulse.enabled = false;
        IsInitialized = true;
    }

    public void OpenPurchase(ModuleSlot slot)
    {
        if (!IsInitialized || player.InputBlocked || player.GameOver || player.Shopping || slot == null || slot.IsPurchased ||
            slot.Definition.Interior == player.IsSwimming)
            return;

        current = slot;
        player.SetShopping(true);
        interaction.enabled = false;
        current.SetHovered(true);
        uiManager.Open(moduleWindow);
        moduleWindow.Show(current.Definition, player.Survival, false);
    }

    public bool PurchaseCurrent()
    {
        if (player.InputBlocked || current == null || current.IsPurchased || !player.Survival.TryInstall(current.Definition))
            return false;

        if (GameManager.Instance != null)
            GameManager.Instance.GameData.MarkModulePurchased(current.Definition.Id);
        current.SetPurchased(true);
        ApplyEffects();
        player.SaveState();
        moduleWindow.Show(current.Definition, player.Survival, true);
        player.Feedback.Reward("Установлено   /   " + current.Definition.DisplayName);
        return true;
    }

    public void ClosePurchase()
    {
        if (player.Paused)
            return;
        if (current)
            current.SetHovered(false);
        current = null;
        uiManager.Open(gameWindow);
        player.SetShopping(false);
        interaction.enabled = true;
    }

    public bool TriggerScan()
    {
        if (!IsInitialized || !HasScannerModule || player.IsSwimming || ScanActive)
            return false;

        int plants = 0;
        int fishes = 0;
        int chests = 0;
        float nearestChest = float.MaxValue;
        ScanTarget = null;
        foreach (ResourceCollectible resource in player.Content.Resources())
        {
            if (resource.IsCollected || resource.Dangerous)
                continue;

            float distance = Vector3.Distance(resource.transform.position, bathyscaphe.transform.position);
            if (distance > 100f)
                continue;

            if (resource.ResourceType == ResourceType.Plant)
                plants++;
            else if (resource.ResourceType == ResourceType.Fish)
                fishes++;
            else if (resource.ResourceType == ResourceType.Chest)
            {
                chests++;
                if (distance < nearestChest)
                {
                    nearestChest = distance;
                    ScanTarget = resource;
                }
            }
        }

        int count = chart.Scan();
        player.SaveState();
        scanStatus = "КАРТА   " + count + " целей     /     РАСТЕНИЯ " + plants + "  РЫБЫ " + fishes + "  СУНДУКИ " + chests;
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
        bathyscaphe.SetModuleState(IsPurchased("speed"), IsPurchased("turn"), IsPurchased("boost"));
        player.SetAmplifier(IsPurchased("field"));
        player.Survival.Rebreather = IsPurchased("air");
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

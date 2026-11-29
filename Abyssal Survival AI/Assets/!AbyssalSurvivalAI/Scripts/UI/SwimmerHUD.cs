using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SwimmerHUD : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private TMP_Text oxygenText;
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private GameObject helmHint;
    [SerializeField] private TMP_Text survivalText;
    [SerializeField] private Button cookButton;
    [SerializeField] private Button eatButton;
    [SerializeField] private GameObject verticalControls;
    [SerializeField] private ModuleController modules;
    [SerializeField] private Button scanButton;
    [SerializeField] private Button sonarButton;
    [SerializeField] private TMP_Text scanText;
    [SerializeField] private TMP_Text sonarText;

    public void Cook()
    {
        if (player.IsSwimming)
            return;
        if (player.Survival.TryCookFood())
            player.SaveState();
    }

    public void Eat()
    {
        if (player.IsSwimming)
            return;
        if (player.Survival.TryEatFood())
            player.SaveState();
    }

    public void Scan()
    {
        if (!player.IsSwimming)
            modules.TriggerScan();
    }

    public void Sonar()
    {
        if (!player.IsSwimming)
            modules.TriggerSonar();
    }

    private void OnEnable()
    {
        if (cookButton != null)
            cookButton.onClick.AddListener(Cook);
        if (eatButton != null)
            eatButton.onClick.AddListener(Eat);
        if (scanButton != null)
            scanButton.onClick.AddListener(Scan);
        if (sonarButton != null)
            sonarButton.onClick.AddListener(Sonar);
    }

    private void Update()
    {
        if (player == null || !player.IsInitialized)
            return;

        bool swimming = player.IsSwimming;
        if (survivalText != null)
        {
            survivalText.gameObject.SetActive(true);
            survivalText.text = "МОНЕТЫ " + player.Survival.Coins + "   БИОМАССА " + player.Survival.Biomass + "   ЕДА " + player.Survival.Food + "   СЫТОСТЬ " + Mathf.CeilToInt(player.Survival.Hunger);
        }
        if (cookButton != null)
        {
            cookButton.gameObject.SetActive(!swimming);
            cookButton.interactable = !swimming && player.Survival.Biomass >= 3;
        }
        if (eatButton != null)
        {
            eatButton.gameObject.SetActive(!swimming);
            eatButton.interactable = !swimming && player.Survival.Food > 0 && player.Survival.Hunger < player.Survival.MaximumHunger;
        }
        if (scanButton != null)
        {
            scanButton.gameObject.SetActive(!swimming && modules != null && modules.HasScannerModule);
            scanButton.interactable = !swimming && modules != null && modules.HasScannerModule;
        }
        if (scanText != null)
        {
            scanText.gameObject.SetActive(!swimming && modules != null && modules.ScanActive);
            scanText.text = modules != null ? modules.ScanStatus : "";
        }
        if (sonarButton != null)
        {
            sonarButton.gameObject.SetActive(!swimming && modules != null && modules.HasSonarModule);
            sonarButton.interactable = !swimming && modules != null && modules.SonarReady;
        }
        if (sonarText != null)
        {
            sonarText.gameObject.SetActive(!swimming && modules != null && modules.SonarActive);
            sonarText.text = modules != null ? modules.SonarStatus : "";
        }
        if (verticalControls != null)
            verticalControls.SetActive(!swimming && modules != null && modules.HasVerticalModule);
        if (helmHint != null)
            helmHint.SetActive(!swimming);
        if (oxygenText != null)
        {
            oxygenText.gameObject.SetActive(swimming);
            oxygenText.text = "O2 " + Mathf.CeilToInt(player.Survival.Oxygen) + " / " + Mathf.CeilToInt(player.Survival.MaximumOxygen);
        }
        if (modeText != null)
        {
            modeText.gameObject.SetActive(true);
            if (!swimming)
                modeText.text = "TAB — ВЫЙТИ ИЗ БАТИСКАФА";
            else if (player.CanReturn)
                modeText.text = "TAB — ВЕРНУТЬСЯ В БАТИСКАФ";
            else
                modeText.text = "БАТИСКАФ: " + Mathf.CeilToInt(player.DistanceToBathyscaphe) + " м";
        }
    }

    private void OnDisable()
    {
        if (cookButton != null)
            cookButton.onClick.RemoveListener(Cook);
        if (eatButton != null)
            eatButton.onClick.RemoveListener(Eat);
        if (scanButton != null)
            scanButton.onClick.RemoveListener(Scan);
        if (sonarButton != null)
            sonarButton.onClick.RemoveListener(Sonar);
    }
}

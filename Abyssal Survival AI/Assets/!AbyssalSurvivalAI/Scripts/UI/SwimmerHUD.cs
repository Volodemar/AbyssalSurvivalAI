using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SwimmerHUD : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private BathyscapheController hull;
    [SerializeField] private CockpitController cockpit;
    [SerializeField] private InteractionController interaction;
    [SerializeField] private ModuleController modules;
    [SerializeField] private TMP_Text depth;
    [SerializeField] private TMP_Text telemetry;
    [SerializeField] private TMP_Text cargo;
    [SerializeField] private TMP_Text materials;
    [SerializeField] private Image[] hearts;
    [SerializeField] private TMP_Text oxygenText;
    [SerializeField] private Image oxygen;
    [SerializeField] private Image hunger;
    [SerializeField] private TMP_Text hungerText;
    [SerializeField] private TMP_Text protection;
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private TMP_Text hint;
    [SerializeField] private RectTransform helmPointer;
    [SerializeField] private GameObject reticle;
    [SerializeField] private RectTransform marker;
    [SerializeField] private RectTransform pointer;
    [SerializeField] private TMP_Text bearing;
    [SerializeField] private TMP_Text message;
    [SerializeField] private Color safe;
    [SerializeField] private Color danger;
    [SerializeField] private Color gold;

    private float nextReading;

    private void LateUpdate()
    {
        if (!player.IsInitialized || !modules.IsInitialized)
            return;
        if (player.Paused)
        {
            helmPointer.gameObject.SetActive(false);
            if (player.GameOver)
            {
                gameObject.SetActive(false);
            }
            return;
        }
        var life = player.Survival;
        bool swimming = player.IsSwimming;
        bool critical = swimming && (life.Oxygen <= 22f || life.Hunger <= 20f);
        bool hovering = interaction.CurrentTarget || interaction.CurrentModule;
        cargo.transform.parent.gameObject.SetActive(swimming);
        oxygenText.transform.parent.gameObject.SetActive(swimming);
        bool free = !DivePointer.Locked;
        bool outside = free && DivePointer.Outside;
        bool placing = free && DivePointer.Placing;
        helmPointer.gameObject.SetActive(!swimming && !outside && !placing);
        if (!swimming)
        {
            helmPointer.position = cockpit.Pointer;
            helmPointer.localScale = Vector3.one * (cockpit.Engaged ? .7f : 1f);
        }
        reticle.SetActive(swimming);
        oxygen.fillAmount = life.Oxygen / life.MaximumOxygen;
        oxygen.color = oxygenText.color = critical ? danger : safe;
        hunger.fillAmount = life.Hunger / life.MaximumHunger;
        hunger.color = life.Hunger < 15f ? danger : gold;

        if (Time.time >= nextReading)
        {
            nextReading = Time.time + 0.125f;
            depth.SetText("{0} м", Mathf.Round(-player.ActiveCamera.transform.position.y));
            oxygenText.SetText("O2   {0}%", Mathf.Ceil(life.Oxygen));
            hungerText.SetText("СЫТОСТЬ   {0}%", Mathf.Ceil(life.Hunger));
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i < life.Health ? life.Health == 1 ? danger : safe : new Color(.19f,.32f,.38f);
            materials.SetText("Дерево {0}    Металл {1}    Кристаллы {2}", life.Wood, life.Metal, life.Crystals);
            cargo.SetText("<color=#FFBF67>{0}</color> монет     <color=#75F5D9>{1}</color> биомассы     {2} еды", life.Coins, life.Biomass, life.Food);
            if (swimming)
                telemetry.SetText("До корпуса   {0} м", Mathf.Ceil(player.DistanceToBathyscaphe));
            else
                telemetry.SetText("{0:1} м/с     Курс {1}°", hull.Velocity.magnitude, Mathf.Round(hull.Yaw) % 360f);
        }

        protection.transform.parent.gameObject.SetActive(swimming);
        if (swimming)
        {
            protection.color = player.Protected ? safe : danger;
            protection.SetText(player.Protected ? "В ЗАЩИТЕ    •    До границы {0} м" : "ВНЕ ЗАЩИТЫ    •    До поля {0} м",
                               Mathf.Ceil(Mathf.Abs(player.SafeMargin)));
        }
        modeText.text = !swimming ? "[TAB]   Выйти в воду" :
            player.CanReturn ? "[TAB]   В кабину" : life.Boosting ? "Ускорение   /   O2 ×2" :
            "[SHIFT]   Ускориться";

        string tip = swimming ? "WASD   Плыть      Пробел / Ctrl   Глубина" : "Кухня слева    Карта справа    ПКМ   Центр";
        if (swimming && player.Content.LightOn)
            tip = "Фонарь включён    /    E   Поднять добычу";
        if (swimming && player.Content.StarterChest && !player.Content.StarterChest.IsCollected &&
            Vector3.Distance(player.Content.StarterChest.transform.position, player.Swimmer.transform.position) < 16f)
            tip = "[W]   К сундуку      [E]   Открыть вблизи";
        if (!swimming && !string.IsNullOrEmpty(cockpit.Hint))
            tip = cockpit.Hint;
        if (swimming && free)
            tip = "ЛКМ   Захват      ПКМ   Переставить мышь";
        if (!swimming && free && string.IsNullOrEmpty(cockpit.Hint))
            tip = "ПКМ   Центр     Удерживайте для переноса мыши";
        if (placing)
            tip = "Переставьте мышь и отпустите ПКМ";
        if (outside)
            tip = "Верните мышь в игровое поле";
        hint.text = tip;
        hint.gameObject.SetActive(!swimming || !hovering);

        string notice = player.Feedback.Message;
        bool alarm = notice.Length > 0 && player.Feedback.IsWarning;
        if (notice.Length == 0)
        {
            alarm = critical || player.SharkNearby;
            if (critical)
                notice = life.Oxygen <= 22f ? "Мало кислорода   /   К батискафу" : "Голод   /   Вернитесь к пищевому блоку";
            else if (player.SharkNearby)
                notice = "Акула!   /   Срочно в поле защиты";
            else if (!swimming && !cockpit.ReadingChart && modules.ScanActive)
                notice = modules.ScanStatus;
            else if (!swimming && modules.SonarActive)
                notice = modules.SonarStatus;
        }
        message.transform.parent.gameObject.SetActive(notice.Length > 0);
        message.text = notice;
        message.color = alarm ? danger : safe;
        Guide(swimming, hovering, critical || player.SharkNearby);
    }

    private void Guide(bool swimming, bool hovering, bool urgent)
    {
        if (hovering || !swimming && (!modules.ScanActive || cockpit.ReadingChart))
        {
            marker.gameObject.SetActive(false);
            return;
        }
        Camera view = player.ActiveCamera;
        Vector3 eye = view.transform.position;
        Vector3 point = player.Hull.position;
        string title = "БАТИСКАФ";
        Color color = safe;
        var target = modules.ScanActive ? modules.ScanTarget : player.Content.StarterChest;
        if (!urgent && target && !target.IsCollected && (target.transform.position - eye).sqrMagnitude < (modules.ScanActive ? 12100f : 625f))
        {
            point = target.transform.position + Vector3.up * 0.54f;
            title = "СУНДУК";
            color = gold;
        }
        else if (!urgent && swimming && player.DistanceToBathyscaphe < 12f)
        {
            var slot = modules.NearestSlot(eye);
            if (slot != null)
            {
                point = slot.AimPoint(eye);
                title = slot.Definition.DisplayName;
                color = gold;
            }
            else if (player.CanReturn)
            {
                marker.gameObject.SetActive(false);
                return;
            }
        }
        else if (!swimming || player.CanReturn)
        {
            marker.gameObject.SetActive(false);
            return;
        }

        marker.gameObject.SetActive(true);
        var bounds = ((RectTransform)marker.parent).rect;
        Vector3 projected = view.WorldToViewportPoint(point);
        Vector2 offset = Vector2.Scale((Vector2)projected - Vector2.one * 0.5f, bounds.size);
        if (projected.z < 0f)
        {
            offset = -offset;
            if (offset.sqrMagnitude < 0.1f)
                offset = Vector2.right;
            offset = offset.normalized * bounds.width;
        }
        Vector2 limit = bounds.size * 0.5f - new Vector2(192, 222);
        float ratio = Mathf.Max(Mathf.Abs(offset.x) / limit.x, Mathf.Abs(offset.y) / limit.y);
        bool edge = ratio > 1f;
        if (edge)
            offset /= ratio;
        else
            offset.y = Mathf.Clamp(offset.y + 115f, -limit.y, limit.y);
        if (message.transform.parent.gameObject.activeSelf && Mathf.Abs(offset.x) < 550f)
            offset.y = Mathf.Min(offset.y, bounds.height * 0.5f - 332f);
        if (swimming && offset.x > bounds.width * .5f - 705f)
            offset.y = Mathf.Min(offset.y, bounds.height * .5f - 318f);
        marker.anchoredPosition = offset;
        pointer.localRotation = Quaternion.Euler(0, 0, edge ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg - 90f : 180f);
        bearing.color = color;
        float distance = point == player.Hull.position ? player.DistanceToBathyscaphe : Vector3.Distance(eye, point);
        bearing.text = title + "   " + Mathf.CeilToInt(distance) + " м";
    }

    private void OnEnable()
    {
        nextReading = 0f;
    }
}

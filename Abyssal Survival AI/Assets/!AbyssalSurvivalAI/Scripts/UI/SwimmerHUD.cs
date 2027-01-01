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
    [SerializeField] private RectTransform focusCard;
    [SerializeField] private TMP_Text focusKey;
    [SerializeField] private TMP_Text focusTitle;
    [SerializeField] private TMP_Text focusDetail;
    [SerializeField] private Image focusAccent;
    [SerializeField] private Image focusCap;
    private Transform lastTarget;
    private bool opened;
    [SerializeField] private RectTransform helmPointer;
    [SerializeField] private GameObject reticle;
    [SerializeField] private RectTransform marker;
    [SerializeField] private RectTransform pointer;
    [SerializeField] private TMP_Text bearing;
    [SerializeField] private TMP_Text message;
    [SerializeField] private Color safe;
    [SerializeField] private Color danger;
    [SerializeField] private Color gold;

    [System.Serializable]
    private struct SharkTag
    {
        public RectTransform panel;
        public RectTransform arrow;
        public TMP_Text label;
    }

    [SerializeField] private SharkTag[] sharkTags;
    [SerializeField] private float sharkRange = 30f;
    private FishController[] sharks;
    private float nextReading;

    private void Awake()
    {
        sharks = new FishController[sharkTags.Length];
    }

    private void LateUpdate()
    {
        if (!player.IsInitialized || !modules.IsInitialized)
            return;
        if (player.Paused)
        {
            hull.HighlightEntry(false);
            focusCard.gameObject.SetActive(false);
            helmPointer.gameObject.SetActive(false);
            ShowSharks(false);
            if (player.GameOver)
            {
                gameObject.SetActive(false);
            }
            return;
        }
        var life = player.Survival;
        bool swimming = player.IsSwimming;
        bool critical = swimming && (life.Oxygen <= 22f || life.Hunger <= 20f);
        bool hovering = swimming && !player.Shopping && (interaction.CurrentTarget || interaction.CurrentModule);
        bool boarding = swimming && !hovering && player.CanReturn;
        hull.HighlightEntry(boarding);
        ShowFocus(hovering || boarding);
        cargo.transform.parent.gameObject.SetActive(swimming);
        oxygenText.transform.parent.gameObject.SetActive(swimming);
        bool free = DivePointer.Free;
        bool outside = free && DivePointer.Outside;
        helmPointer.gameObject.SetActive(!swimming && !outside);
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
        modeText.text = !swimming ? "Скафандр справа" :
            player.CanReturn ? "[TAB]   В кабину" : player.WithinReach ? "Прицел на корпус" :
            life.Boosting ? "Ускорение   /   O2 ×2" :
            "[SHIFT]   Ускориться";

        string tip = "WASD   Плыть      Пробел / Ctrl   Глубина";
        if (swimming && player.Content.LightOn)
            tip = "Фонарь включён    /    E   Поднять добычу";
        if (swimming && player.Content.StarterChest && !player.Content.StarterChest.IsCollected &&
            Vector3.Distance(player.Content.StarterChest.transform.position, player.Swimmer.transform.position) < 16f)
            tip = player.Content.StarterChest.Opened ? "[E]   Забрать монеты вблизи" : "[W]   К сундуку      [E]   Открыть вблизи";
        if (!swimming)
            tip = modules.HasKeyboard ? "W / S   Ход     A / D   Курс     ПКМ   Центр" : "Пульт WASD слева от рычагов    /    ПКМ   Центр";
        if (!swimming && !string.IsNullOrEmpty(cockpit.Hint))
            tip = cockpit.Hint;
        if (free && (swimming || string.IsNullOrEmpty(cockpit.Hint)))
            tip = "ЛКМ   Захват мыши";
        if (outside)
            tip = "Верните мышь в игровое поле";
        hint.text = tip;
        hint.transform.parent.gameObject.SetActive(!hovering && !boarding);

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
        Guide(swimming, hovering || boarding, critical || player.SharkNearby);
        ShowSharks(swimming && !player.Shopping);
    }

    private void OnDisable()
    {
        if (hull)
            hull.HighlightEntry(false);
    }

    private void ShowFocus(bool visible)
    {
        if (!visible)
        {
            focusCard.gameObject.SetActive(false);
            lastTarget = null;
            return;
        }

        var item = interaction.CurrentTarget;
        var slot = interaction.CurrentModule;
        bool boarding = !item && !slot;
        var target = item ? item.transform : slot ? slot.transform : hull.transform;
        bool open = item && item.Opened;
        if (lastTarget != target || opened != open || !focusCard.gameObject.activeSelf)
        {
            lastTarget = target;
            opened = open;
            bool warning = item && item.Dangerous;
            Color tint = warning ? danger : item && item.ResourceType == ResourceType.Chest ? gold : safe;
            focusAccent.color = focusCap.color = tint;
            focusKey.fontSize = boarding ? 21 : 33;
            focusKey.text = boarding ? "TAB" : warning ? "!" : "E";
            focusTitle.text = boarding ? "Войти в кабину" : slot ? "Установить модуль" : item.ResourceType switch
            {
                ResourceType.Chest => open ? $"Забрать {item.Amount} монет" : "Открыть сундук",
                ResourceType.Fish => warning ? "Акула" : "Поймать рыбу",
                ResourceType.Thorns => "Ядовитые шипы",
                ResourceType.Plant => "Собрать растение",
                ResourceType.Metal => "Взять металл",
                ResourceType.Wood => "Взять древесину",
                ResourceType.Crystal => "Добыть кристаллы",
                _ => "Изучить схему"
            };
            focusDetail.text = boarding ? "Батискаф" : slot ? slot.Definition.DisplayName : warning ?
                (item.ResourceType == ResourceType.Thorns ? "Опасно при касании" : "Опасно   /   Держите дистанцию") :
                item.ResourceType == ResourceType.Chest ? (open ? "Сундук открыт" : "Монеты внутри") : item.RewardLabel;
            focusDetail.color = tint;
            focusCard.localScale = Vector3.one * .91f;
            focusCard.gameObject.SetActive(true);
        }
        focusCard.localScale = Vector3.MoveTowards(focusCard.localScale, Vector3.one, Time.deltaTime * 1.65f);
    }

    private void Guide(bool swimming, bool hovering, bool urgent)
    {
        if (hovering && !urgent || !swimming && (!modules.ScanActive || cockpit.ReadingChart))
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
            title = target.Opened ? "МОНЕТЫ" : "СУНДУК";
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
        marker.anchoredPosition = Project(view, point, ((RectTransform)marker.parent).rect.size, swimming, out var heading);
        pointer.localRotation = heading;
        bearing.color = color;
        float distance = point == player.Hull.position ? player.DistanceToBathyscaphe : Vector3.Distance(eye, point);
        bearing.text = title + "   " + Mathf.CeilToInt(distance) + " м";
    }

    private Vector2 Project(Camera view, Vector3 point, Vector2 size, bool swimming, out Quaternion heading)
    {
        var projected = view.WorldToViewportPoint(point);
        Vector2 offset = Vector2.Scale((Vector2)projected - Vector2.one * .5f, size);
        if (projected.z <= 0f)
        {
            offset = -offset;
            if (offset.sqrMagnitude < .1f)
                offset = Vector2.right;
            offset = offset.normalized * size.x;
        }
        Vector2 limit = size * .5f - new Vector2(192, 222);
        float ratio = Mathf.Max(Mathf.Abs(offset.x) / limit.x, Mathf.Abs(offset.y) / limit.y);
        bool edge = ratio > 1f;
        heading = Quaternion.Euler(0, 0, edge ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg - 90f : 180f);
        if (edge)
            offset /= ratio;
        else
            offset.y = Mathf.Clamp(offset.y + 115f, -limit.y, limit.y);
        if (message.transform.parent.gameObject.activeSelf && Mathf.Abs(offset.x) < 550f)
            offset.y = Mathf.Min(offset.y, size.y * .5f - 332f);
        if (swimming && offset.x > size.x * .5f - 705f)
            offset.y = Mathf.Min(offset.y, size.y * .5f - 318f);
        return offset;
    }

    private void ShowSharks(bool swimming)
    {
        int count = swimming ? player.Content.NearbySharks(player.Swimmer.transform.position, sharkRange, sharks) : 0;
        var size = ((RectTransform)marker.parent).rect.size;
        for (int i = 0; i < sharkTags.Length; i++)
        {
            var tag = sharkTags[i];
            tag.panel.gameObject.SetActive(i < count);
            if (i >= count)
                continue;
            var point = sharks[i].transform.position;
            var position = Project(player.ActiveCamera, point, size, true, out var heading);
            tag.panel.anchoredPosition = FreePosition(position, size, i);
            tag.arrow.localRotation = heading;
            tag.label.SetText("АКУЛА   {0} м", Mathf.Ceil(Vector3.Distance(player.Swimmer.transform.position, point)));
            tag.label.color = sharks[i].Hunting ? Color.white : danger;
        }
    }

    private Vector2 FreePosition(Vector2 point, Vector2 size, int index)
    {
        float bottom = -size.y * .5f + 150f;
        for (int column = 0; column < 3; column++)
        {
            float x = point.x + column * (point.x > 0 ? -240f : 240f);
            float top = size.y * .5f - 240f;
            if (message.transform.parent.gameObject.activeSelf && Mathf.Abs(x) < 550f)
                top = size.y * .5f - 332f;
            if (x > size.x * .5f - 705f)
                top = Mathf.Min(top, size.y * .5f - 318f);
            for (int row = 0; row <= 2 * (index + 4); row++)
            {
                float y = Mathf.Min(point.y, top) + (row % 2 == 0 ? -1 : 1) * ((row + 1) / 2) * 62f;
                if (y < bottom || y > top || Mathf.Abs(x) < 160f && Mathf.Abs(y) < 61f)
                    continue;
                if (marker.gameObject.activeSelf && Mathf.Abs(marker.anchoredPosition.x - x) < 277f &&
                    Mathf.Abs(marker.anchoredPosition.y - y) < 61f)
                    continue;
                bool clear = true;
                for (int i = 0; i < index; i++)
                {
                    Vector2 other = sharkTags[i].panel.anchoredPosition;
                    if (Mathf.Abs(other.x - x) < 232f && Mathf.Abs(other.y - y) < 58f)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear)
                    return new Vector2(x, y);
            }
        }
        return point;
    }

    private void OnEnable()
    {
        nextReading = 0f;
    }
}

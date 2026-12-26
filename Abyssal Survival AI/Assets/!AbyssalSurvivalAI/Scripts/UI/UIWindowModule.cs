using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowModule : UIWindow
{
    [SerializeField] private ModuleController controller;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text reserves;
    private SurvivalController survival;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text buyText;

    private void Update()
    {
        if (!survival)
            return;
        reserves.SetText("МОНТАЖ     /     O2  {0}%      СЫТОСТЬ  {1}%", Mathf.Ceil(survival.Oxygen),
                         Mathf.Ceil(survival.Hunger));
        reserves.color = survival.Oxygen <= 22f || survival.Hunger <= 20f ?
            new Color(1f, .43f, .31f) : new Color(.46f, .96f, .84f);
    }

    public void Show(ModuleDefinition definition, SurvivalController life, bool purchased)
    {
        survival = life;
        bool canAfford = life.CanInstall(definition);
        closeButton.interactable = true;
        titleText.text = definition.DisplayName;
        descriptionText.text = definition.Description;
        costText.text = purchased ? "УСТАНОВЛЕНО" : definition.Cost + " монет" + (canAfford ? "" : "   /   Недостаточно монет");
        if (!purchased && definition.Plan != Blueprint.None)
        {
            string plan = (life.Plans & definition.Plan) != 0 ? "Схема получена" : "Нужна схема • " + definition.Source;
            descriptionText.text = definition.Description + "\n" + plan;
            costText.text = $"Дерево {life.Wood}/{definition.Wood}   Металл {life.Metal}/{definition.Metal}   Крист. {life.Crystals}/{definition.Crystals}";
        }
        buyButton.interactable = canAfford && !purchased;
        buyText.text = purchased ? "Установлено" : "Установить";
    }

    private void OnEnable()
    {
        buyButton.onClick.AddListener(Buy);
        closeButton.onClick.AddListener(CloseWindow);
    }

    private void OnDisable()
    {
        buyButton.onClick.RemoveListener(Buy);
        closeButton.onClick.RemoveListener(CloseWindow);
    }

    private void Buy()
    {
        controller.PurchaseCurrent();
    }

    private void CloseWindow()
    {
        controller.ClosePurchase();
    }
}

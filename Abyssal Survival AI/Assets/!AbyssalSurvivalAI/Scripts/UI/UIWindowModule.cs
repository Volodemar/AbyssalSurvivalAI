using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowModule : UIWindow
{
    [SerializeField] private ModuleController controller;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text buyText;

    public void Show(ModuleDefinition definition, bool canAfford, bool purchased)
    {
        closeButton.interactable = true;
        titleText.text = definition.DisplayName;
        descriptionText.text = definition.Description;
        costText.text = purchased ? "УСТАНОВЛЕНО" : definition.Cost + " монет" + (canAfford ? "" : "   /   Недостаточно монет");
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

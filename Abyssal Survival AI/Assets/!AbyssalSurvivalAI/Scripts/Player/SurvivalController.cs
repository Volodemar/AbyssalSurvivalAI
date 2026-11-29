using System;
using UnityEngine;

public sealed class SurvivalController : MonoBehaviour
{
    [SerializeField] private float maximumOxygen = 100f;
    [SerializeField] private float oxygenDrainPerSecond = 1f;
    [SerializeField] private float oxygenRefillPerSecond = 20f;
    [SerializeField] private int biomassPerFood = 3;
    [SerializeField] private float hungerPerFood = 35f;
    [SerializeField] private float maximumHunger = 100f;
    [SerializeField] private float hungerDrainPerSecond = 0.2f;

    private bool isSwimming;
    private bool depleted;
    private float nutritionMultiplier = 1f;

    public event Action OxygenDepleted;
    public float Oxygen { get; private set; } = 100f;
    public float MaximumOxygen => maximumOxygen;
    public int Coins { get; private set; }
    public int Biomass { get; private set; }
    public int Food { get; private set; }
    public float Hunger { get; private set; } = 100f;
    public float MaximumHunger => maximumHunger;
    public float NutritionMultiplier => nutritionMultiplier;
    public bool IsInitialized { get; private set; }

    public void Initialize()
    {
        Oxygen = GameManager.Instance != null && GameManager.Instance.GameData.HasPlayerState
            ? Mathf.Clamp(GameManager.Instance.GameData.Oxygen, 0f, maximumOxygen)
            : maximumOxygen;
        Coins = GameManager.Instance != null ? GameManager.Instance.GameData.Coins : 0;
        Biomass = GameManager.Instance != null ? GameManager.Instance.GameData.Biomass : 0;
        Food = GameManager.Instance != null ? GameManager.Instance.GameData.Food : 0;
        Hunger = GameManager.Instance != null && GameManager.Instance.GameData.HasPlayerState
            ? Mathf.Clamp(GameManager.Instance.GameData.Hunger, 0f, maximumHunger)
            : maximumHunger;
        depleted = false;
        IsInitialized = true;
    }

    public void SetSwimming(bool value)
    {
        isSwimming = value;
        if (!value)
            depleted = false;
    }

    public bool TryAddResource(ResourceType type, int amount, string resourceId)
    {
        if (GameManager.Instance != null && GameManager.Instance.GameData.IsResourceCollected(resourceId))
            return false;

        if (type == ResourceType.Chest)
            Coins += amount;
        else
            Biomass += amount;
        if (GameManager.Instance != null)
            GameManager.Instance.GameData.MarkResourceCollected(resourceId);
        return true;
    }

    public void SetNutritionMultiplier(float value)
    {
        nutritionMultiplier = Mathf.Max(1f, value);
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount < 0 || Coins < amount)
            return false;

        Coins -= amount;
        return true;
    }

    public bool TryCookFood()
    {
        if (Biomass < biomassPerFood)
            return false;

        Biomass -= biomassPerFood;
        Food++;
        return true;
    }

    public bool TryEatFood()
    {
        if (Food <= 0 || Hunger >= maximumHunger)
            return false;

        Food--;
        Hunger = Mathf.Min(maximumHunger, Hunger + hungerPerFood * nutritionMultiplier);
        return true;
    }

    private void Update()
    {
        if (!IsInitialized)
            return;

        Hunger = Mathf.Max(0f, Hunger - hungerDrainPerSecond * Time.deltaTime);
        float change = isSwimming ? -oxygenDrainPerSecond : oxygenRefillPerSecond;
        Oxygen = Mathf.Clamp(Oxygen + change * Time.deltaTime, 0f, maximumOxygen);
        if (isSwimming && Oxygen <= 0f && !depleted)
        {
            depleted = true;
            OxygenDepleted?.Invoke();
        }
        if (Oxygen > 0f)
            depleted = false;
    }
}

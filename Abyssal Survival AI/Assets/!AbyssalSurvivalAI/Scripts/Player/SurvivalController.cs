using System;
using UnityEngine;

public sealed class SurvivalController : MonoBehaviour
{
    [SerializeField] private float maximumOxygen = 100f;
    [SerializeField] private float oxygenDrainPerSecond = 1f;
    [SerializeField] private float refillSeconds = 30f;
    [SerializeField] private int biomassPerFood = 3;
    [SerializeField] private float hungerPerFood = 35f;
    [SerializeField] private float maximumHunger = 100f;
    [SerializeField] private float hungerDrainPerSecond = 0.2f;

    private bool isSwimming;
    public int Health { get; private set; }
    public float Healing { get; private set; }
    public float FullSeconds { get; private set; }
    public int Wood { get; private set; }
    public int Metal { get; private set; }
    public int Crystals { get; private set; }
    public Blueprint Plans { get; private set; }
    public bool Rebreather { get; set; }
    public bool Ended { get; private set; }
    private float nutritionMultiplier = 1f;

    public event Action<string> Died;
    public bool Boosting { get; set; }
    public bool CanCook => !Ended && !isSwimming && Biomass >= biomassPerFood;
    public bool CanEat => !Ended && !isSwimming && Food > 0 && Hunger < maximumHunger;
    public int RecipeCost => biomassPerFood;
    public float Serving => hungerPerFood * nutritionMultiplier;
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
        var data = GameManager.Instance?.GameData;
        Health = data?.Health ?? 3;
        FullSeconds = data?.Current.fullSeconds ?? 0;
        Healing = data?.Current.healing ?? 0;
        Wood = data?.Current.wood ?? 0;
        Metal = data?.Current.metal ?? 0;
        Crystals = data?.Current.crystals ?? 0;
        Plans = (Blueprint)(data?.Current.plans ?? 0);
        Ended = false;
        IsInitialized = true;
    }

    public void SetSwimming(bool value)
    {
        isSwimming = value;
        Boosting = false;
    }

    public bool TryAddResource(ResourceType type, int amount, string resourceId)
    {
        if (Ended || GameManager.Instance != null && GameManager.Instance.GameData.IsResourceCollected(resourceId))
            return false;

        switch (type)
        {
            case ResourceType.Chest: Coins += amount; break;
            case ResourceType.Wood: Wood += amount; break;
            case ResourceType.Metal: Metal += amount; break;
            case ResourceType.Crystal: Crystals += amount; break;
            case ResourceType.FieldPlan: Plans |= Blueprint.Field; break;
            case ResourceType.BoostPlan: Plans |= Blueprint.Boost; break;
            case ResourceType.AirPlan: Plans |= Blueprint.Air; break;
            case ResourceType.Plant:
            case ResourceType.Fish: Biomass += amount; break;
            default: return false;
        }
        if (GameManager.Instance != null)
            GameManager.Instance.GameData.MarkResourceCollected(resourceId);
        return true;
    }

    public void SetNutritionMultiplier(float value)
    {
        nutritionMultiplier = Mathf.Max(1f, value);
    }

    public bool CanInstall(ModuleDefinition item) =>
        !Ended && (Plans & item.Plan) == item.Plan && Coins >= item.Cost &&
        Wood >= item.Wood && Metal >= item.Metal && Crystals >= item.Crystals;

    public bool TryInstall(ModuleDefinition item)
    {
        if (!CanInstall(item) || !TrySpendCoins(item.Cost))
            return false;
        Wood -= item.Wood;
        Metal -= item.Metal;
        Crystals -= item.Crystals;
        return true;
    }

    public bool TrySpendCoins(int amount)
    {
        if (Ended || amount < 0 || Coins < amount)
            return false;

        Coins -= amount;
        return true;
    }

    public bool TryCookFood()
    {
        if (!CanCook)
            return false;

        Biomass -= biomassPerFood;
        Food++;
        return true;
    }

    public bool TryEatFood()
    {
        if (!CanEat)
            return false;

        Food--;
        Hunger = Mathf.Min(maximumHunger, Hunger + Serving);
        if (Hunger >= maximumHunger)
            FullSeconds = 30f;
        return true;
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    private void Tick(float seconds)
    {
        if (!IsInitialized || Ended || seconds <= 0f)
            return;
        float full = Mathf.Min(FullSeconds, seconds);
        FullSeconds -= full;
        if (Health < 3)
        {
            Healing += full;
            while (Healing >= 10f && Health < 3)
            {
                Health++;
                Healing -= 10f;
            }
        }
        if (Health == 3 || FullSeconds <= 0f)
            Healing = 0f;
        Hunger = Mathf.Max(0f, Hunger - hungerDrainPerSecond * (seconds - full));
        if (Hunger <= 0f)
            Die("Истощение");
        else if (isSwimming)
            ConsumeOxygen(oxygenDrainPerSecond * (Rebreather ? .65f : 1f) * (Boosting ? 2f : 1f) * seconds);
        else
            Oxygen = Mathf.Min(maximumOxygen, Oxygen + maximumOxygen * seconds / refillSeconds);
    }

    public void ConsumeOxygen(float amount)
    {
        if (Ended || !isSwimming || amount <= 0f)
            return;
        Oxygen = Mathf.Max(0f, Oxygen - amount);
        if (Oxygen <= 0f)
            Die("Закончился кислород");
    }

    public void Wound(bool poison)
    {
        if (!isSwimming || Ended)
            return;
        Health--;
        if (Health <= 0)
            Die(poison ? "Ядовитые шипы" : "Нападение акулы");
    }

    private void Die(string reason)
    {
        if (Ended)
            return;
        Ended = true;
        Boosting = false;
        Died?.Invoke(reason);
    }
}

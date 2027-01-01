using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GameData
{
    public SaveGameData Current { get; private set; } = new SaveGameData();
    public int Seed => Current.seed;
    public Vector2 WorldOffset => new Vector2(Current.worldOffsetX, Current.worldOffsetZ);
    public bool HasBathyscapheState => Current.hasBathyscapheState;
    public Vector3 BathyscaphePosition => new Vector3(Current.bathyscapheX, Current.bathyscapheY, Current.bathyscapheZ);
    public float BathyscapheYaw => Current.bathyscapheYaw;
    public float Cruise => Mathf.Clamp01(Current.hasHelmSettings ? Current.cruise :
        (Current.leftMotorLevel + Current.rightMotorLevel) * .25f);
    public float Altitude => Current.hasHelmSettings ? Mathf.Clamp(Current.altitude, 4, 16) : 6f;
    public bool ManualDepth => Current.hasHelmSettings && Current.manualDepth;
    public bool HasPlayerState => Current.hasPlayerState;
    public bool IsSwimming => Current.isSwimming;
    public Vector3 SwimmerPosition => new Vector3(Current.swimmerX, Current.swimmerY, Current.swimmerZ);
    public float SwimmerYaw => Current.swimmerYaw;
    public float SwimmerPitch => Current.swimmerPitch;
    public float Oxygen => Current.oxygen;
    public int Health => Current.health > 0 ? Mathf.Min(Current.health, 3) : 3;

    public void SetExpedition(SurvivalController life)
    {
        Current.health = life.Health;
        Current.fullSeconds = life.FullSeconds;
        Current.healing = life.Healing;
        Current.wood = life.Wood;
        Current.metal = life.Metal;
        Current.crystals = life.Crystals;
        Current.plans = (int)life.Plans;
    }

    public int Coins => Current.coins;
    public int Biomass => Current.biomass;
    public int Food => Current.food;
    public float Hunger => Current.hunger;

    public void NewGame(int seed)
    {
        Current = new SaveGameData
        {
            version = 1,
            seed = seed
        };
    }

    public void SetWorldOffset(Vector2 offset)
    {
        Current.worldOffsetX = offset.x;
        Current.worldOffsetZ = offset.y;
    }

    public void SetBathyscapheState(Vector3 position, float yaw)
    {
        Current.hasBathyscapheState = true;
        Current.bathyscapheX = position.x;
        Current.bathyscapheY = position.y;
        Current.bathyscapheZ = position.z;
        Current.bathyscapheYaw = yaw;
    }

    public void SetHelm(float cruise, float altitude, bool manualDepth)
    {
        Current.hasHelmSettings = true;
        Current.cruise = cruise;
        Current.altitude = altitude;
        Current.manualDepth = manualDepth;
    }

    public void SetPlayerState(bool swimming, Vector3 position, float yaw, float pitch, float oxygen)
    {
        Current.hasPlayerState = true;
        Current.isSwimming = swimming;
        Current.swimmerX = position.x;
        Current.swimmerY = position.y;
        Current.swimmerZ = position.z;
        Current.swimmerYaw = yaw;
        Current.swimmerPitch = pitch;
        Current.oxygen = oxygen;
    }

    public void SetResources(int coins, int biomass, int food, float hunger)
    {
        Current.coins = coins;
        Current.biomass = biomass;
        Current.food = food;
        Current.hunger = hunger;
    }

    public bool IsChestOpen(string id) => IsResourceCollected(id) || Current.openedChests.Contains(id);

    public void OpenChest(string id)
    {
        if (!IsChestOpen(id))
            Current.openedChests.Add(id);
    }

    public bool IsResourceCollected(string resourceId)
    {
        return Current.collectedResources.Contains(resourceId);
    }

    public void MarkResourceCollected(string resourceId)
    {
        Current.openedChests.Remove(resourceId);
        if (!Current.collectedResources.Contains(resourceId))
            Current.collectedResources.Add(resourceId);
    }

    public bool IsModulePurchased(string moduleId)
    {
        return Current.purchasedModules.Contains(moduleId);
    }

    public void MarkModulePurchased(string moduleId)
    {
        if (!Current.purchasedModules.Contains(moduleId))
            Current.purchasedModules.Add(moduleId);
    }

    public bool TryLoad(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return false;

        try
        {
            SaveGameData loaded = JsonUtility.FromJson<SaveGameData>(json);
            if (loaded == null || loaded.version != 1 || loaded.ended)
                return false;

            if (loaded.collectedResources == null)
                loaded.collectedResources = new List<string>();
            if (loaded.purchasedModules == null)
                loaded.purchasedModules = new List<string>();
            loaded.openedChests ??= new List<string>();
            loaded.discoveries ??= new List<Vector2Int>();
            Current = loaded;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public string ToJson()
    {
        return JsonUtility.ToJson(Current);
    }
}

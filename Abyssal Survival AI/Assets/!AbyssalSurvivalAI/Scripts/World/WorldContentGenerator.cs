using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class WorldContentGenerator : MonoBehaviour
{
    private readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Z;

        public Cell(int x, int z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(Cell other)
        {
            return X == other.X && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is Cell other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return X * 397 ^ Z;
            }
        }
    }

    [SerializeField] private WorldController world;
    [SerializeField] private WorldContentDefinition definition;

    private readonly Dictionary<Cell, GameObject> plants = new Dictionary<Cell, GameObject>();
    private readonly Dictionary<Cell, GameObject> fishes = new Dictionary<Cell, GameObject>();
    private readonly Dictionary<Cell, GameObject> chests = new Dictionary<Cell, GameObject>();
    private readonly HashSet<Cell> desiredCells = new HashSet<Cell>();
    private readonly List<Cell> removedCells = new List<Cell>();
    private int seed;

    public bool IsInitialized { get; private set; }
    public int PlantCount => plants.Count;
    public int FishCount => fishes.Count;
    public int ChestCount => chests.Count;

    public void Initialize()
    {
        if (world == null || definition == null || definition.PlantPrefabs.Length == 0 || definition.FishDefinitions.Length == 0 || definition.ChestPrefab == null)
        {
            Debug.LogError("Error: В WorldContentGenerator не назначены world, definition или префабы");
            return;
        }

        seed = GameManager.Instance != null ? GameManager.Instance.GameData.Seed : 0;
        world.Recentered += OnWorldRecentered;
        Rebuild();
        IsInitialized = true;
    }

    public int PlantSignature(int cellX, int cellZ)
    {
        return Hash(cellX, cellZ, 41);
    }

    private void OnWorldRecentered(Vector3 localShift)
    {
        foreach (GameObject plant in plants.Values)
            plant.transform.position += localShift;
        foreach (GameObject fish in fishes.Values)
            fish.GetComponent<FishController>().Shift(localShift);
        foreach (GameObject chest in chests.Values)
            chest.transform.position += localShift;
        Rebuild();
    }

    private void Rebuild()
    {
        RebuildPlants();
        RebuildFishes();
        RebuildChests();
    }

    private void RebuildPlants()
    {
        desiredCells.Clear();
        float cellSize = definition.PlantCellSize;
        GetCellBounds(cellSize, out int minX, out int maxX, out int minZ, out int maxZ);
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Cell cell = new Cell(x, z);
                bool isStarterCell = Mathf.Abs(x) <= 1 && Mathf.Abs(z) <= 1;
                if (!isStarterCell && Value(x, z, 1) >= definition.PlantChance)
                    continue;

                desiredCells.Add(cell);
                if (plants.ContainsKey(cell))
                    continue;

                float absoluteX = (x + Value(x, z, 2)) * cellSize;
                float absoluteZ = (z + Value(x, z, 3)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                local.y = world.SampleSurfaceHeight(local) + 0.02f;
                int prefabIndex = Hash(x, z, 4) % definition.PlantPrefabs.Length;
                GameObject instance = Instantiate(definition.PlantPrefabs[prefabIndex], transform);
                instance.name = "Plant_" + x + "_" + z;
                instance.transform.position = local;
                instance.transform.rotation = Quaternion.Euler(0f, Value(x, z, 5) * 360f, 0f);
                float scale = Mathf.Lerp(0.65f, 1.55f, Value(x, z, 6));
                instance.transform.localScale = Vector3.one * scale;
                ConfigureResource(instance, "Plant:" + x + ":" + z, ResourceType.Plant, 1);
                plants.Add(cell, instance);
            }
        }
        AddStarterPlants();
        RemoveMissing(plants);
    }

    private void RebuildFishes()
    {
        desiredCells.Clear();
        float cellSize = definition.FishCellSize;
        GetCellBounds(cellSize, out int minX, out int maxX, out int minZ, out int maxZ);
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Cell cell = new Cell(x, z);
                bool isStarterCell = Mathf.Abs(x) <= 1 && Mathf.Abs(z) <= 1;
                if (!isStarterCell && Value(x, z, 11) >= definition.FishChance)
                    continue;

                desiredCells.Add(cell);
                if (fishes.ContainsKey(cell))
                    continue;

                float absoluteX = (x + Value(x, z, 12)) * cellSize;
                float absoluteZ = (z + Value(x, z, 13)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                float seabed = world.SampleSurfaceHeight(local);
                int speciesRoll = Hash(x, z, 15) % 100;
                int prefabIndex = speciesRoll < 68 ? Hash(x, z, 16) % 8 : speciesRoll < 85 ? 8 : 9;
                FishDefinition fishDefinition = definition.FishDefinitions[prefabIndex];
                local.y = Mathf.Min(seabed + Mathf.Lerp(fishDefinition.MinimumHeightAboveSeabed, fishDefinition.MaximumHeightAboveSeabed, Value(x, z, 14)), -12f);
                GameObject instance = Instantiate(fishDefinition.Prefab, transform);
                instance.name = "Fish_" + x + "_" + z;
                instance.transform.position = local;
                float scale = fishDefinition.Scale * Mathf.Lerp(0.85f, 1.15f, Value(x, z, 17));
                instance.transform.localScale = Vector3.one * scale;
                float speed = fishDefinition.MoveSpeed * Mathf.Lerp(0.85f, 1.15f, Value(x, z, 18));
                FishController controller = instance.GetComponent<FishController>();
                controller.Initialize(speed, fishDefinition.SwimRadius, Value(x, z, 19) * Mathf.PI * 2f);
                ConfigureResource(instance, "Fish:" + x + ":" + z, ResourceType.Fish, fishDefinition.BiomassValue);
                fishes.Add(cell, instance);
            }
        }
        AddStarterFishes();
        RemoveMissing(fishes);
    }

    private void AddStarterPlants()
    {
        for (int i = 0; i < 12; i++)
        {
            Cell cell = new Cell(int.MinValue + i, int.MinValue);
            float absoluteX = (i % 4 - 1.5f) * 7f;
            float absoluteZ = 18f + (i / 4) * 14f + (i % 2) * 3f;
            Vector3 local = ToLocal(absoluteX, absoluteZ);
            if (Mathf.Abs(local.x) > 480f || Mathf.Abs(local.z) > 480f)
                continue;

            desiredCells.Add(cell);
            if (plants.ContainsKey(cell))
                continue;

            local.y = world.SampleSurfaceHeight(local) + 0.02f;
            GameObject instance = Instantiate(definition.PlantPrefabs[i % definition.PlantPrefabs.Length], transform);
            instance.name = "StarterPlant_" + i;
            instance.transform.position = local;
            instance.transform.rotation = Quaternion.Euler(0f, Value(cell.X, cell.Z, 51) * 360f, 0f);
            instance.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.45f, Value(cell.X, cell.Z, 52));
            ConfigureResource(instance, "Plant:starter:" + i, ResourceType.Plant, 1);
            plants.Add(cell, instance);
        }
    }

    private void AddStarterFishes()
    {
        for (int i = 0; i < 7; i++)
        {
            Cell cell = new Cell(int.MinValue + 100 + i, int.MinValue);
            float absoluteX = (i - 2) * 7f;
            float absoluteZ = 28f + (i % 2) * 9f;
            if (i == 5)
            {
                absoluteX = 25f;
                absoluteZ = 70f;
            }
            else if (i == 6)
            {
                absoluteX = -25f;
                absoluteZ = 55f;
            }

            Vector3 local = ToLocal(absoluteX, absoluteZ);
            if (Mathf.Abs(local.x) > 480f || Mathf.Abs(local.z) > 480f)
                continue;

            desiredCells.Add(cell);
            if (fishes.ContainsKey(cell))
                continue;

            int prefabIndex = i < 5 ? i : i + 3;
            FishDefinition fishDefinition = definition.FishDefinitions[prefabIndex];
            float seabed = world.SampleSurfaceHeight(local);
            local.y = Mathf.Min(seabed + (i < 5 ? 10f : 14f), -12f);
            GameObject instance = Instantiate(fishDefinition.Prefab, transform);
            instance.name = "StarterFish_" + i;
            instance.transform.position = local;
            instance.transform.localScale = Vector3.one * fishDefinition.Scale * (i < 5 ? 1.25f : 1f);
            float speed = fishDefinition.MoveSpeed * Mathf.Lerp(0.9f, 1.1f, Value(cell.X, cell.Z, 53));
            float radius = i < 5 ? 4f : fishDefinition.SwimRadius;
            instance.GetComponent<FishController>().Initialize(speed, radius, Value(cell.X, cell.Z, 54) * Mathf.PI * 2f);
            ConfigureResource(instance, "Fish:starter:" + i, ResourceType.Fish, fishDefinition.BiomassValue);
            fishes.Add(cell, instance);
        }
    }

    private void RebuildChests()
    {
        desiredCells.Clear();
        float cellSize = definition.ChestCellSize;
        GetCellBounds(cellSize, out int minX, out int maxX, out int minZ, out int maxZ);
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Cell cell = new Cell(x, z);
                if (Value(x, z, 21) >= definition.ChestChance)
                    continue;

                desiredCells.Add(cell);
                if (chests.ContainsKey(cell))
                    continue;

                float absoluteX = (x + Value(x, z, 22)) * cellSize;
                float absoluteZ = (z + Value(x, z, 23)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                local.y = world.SampleSurfaceHeight(local) + 0.04f;
                GameObject instance = Instantiate(definition.ChestPrefab, transform);
                instance.name = "Chest_" + x + "_" + z;
                instance.transform.position = local;
                instance.transform.rotation = Quaternion.Euler(0f, Value(x, z, 24) * 360f, 0f);
                instance.transform.localScale = Vector3.one;
                ConfigureResource(instance, "Chest:" + x + ":" + z, ResourceType.Chest, 25);
                chests.Add(cell, instance);
            }
        }
        AddStarterChest();
        RemoveMissing(chests);
    }

    private void AddStarterChest()
    {
        Cell cell = new Cell(int.MinValue + 200, int.MinValue);
        Vector3 local = ToLocal(4.5f, 4f);
        if (Mathf.Abs(local.x) > 480f || Mathf.Abs(local.z) > 480f)
            return;

        desiredCells.Add(cell);
        if (chests.ContainsKey(cell))
            return;

        local.y = world.SampleSurfaceHeight(local) + 0.04f;
        GameObject instance = Instantiate(definition.ChestPrefab, transform);
        instance.name = "StarterChest_0";
        instance.transform.position = local;
        instance.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
        instance.transform.localScale = Vector3.one;
        ConfigureResource(instance, "Chest:starter:0", ResourceType.Chest, 25);
        chests.Add(cell, instance);
    }

    private void ConfigureResource(GameObject instance, string id, ResourceType type, int amount)
    {
        ResourceCollectible resource = instance.GetComponent<ResourceCollectible>();
        if (resource == null)
        {
            Debug.LogError("Error: У ресурса " + id + " отсутствует ResourceCollectible");
            return;
        }

        bool wasCollected = GameManager.Instance != null && GameManager.Instance.GameData.IsResourceCollected(id);
        resource.Configure(id, type, amount, wasCollected);
    }

    private void GetCellBounds(float cellSize, out int minX, out int maxX, out int minZ, out int maxZ)
    {
        float halfSize = world.ContentRadius;
        minX = Mathf.FloorToInt((world.WorldOffset.x - halfSize) / cellSize);
        maxX = Mathf.FloorToInt((world.WorldOffset.x + halfSize) / cellSize);
        minZ = Mathf.FloorToInt((world.WorldOffset.y - halfSize) / cellSize);
        maxZ = Mathf.FloorToInt((world.WorldOffset.y + halfSize) / cellSize);
    }

    private Vector3 ToLocal(float absoluteX, float absoluteZ)
    {
        return new Vector3(absoluteX - world.WorldOffset.x, 0f, absoluteZ - world.WorldOffset.y);
    }

    private void RemoveMissing(Dictionary<Cell, GameObject> instances)
    {
        removedCells.Clear();
        foreach (Cell cell in instances.Keys)
        {
            if (!desiredCells.Contains(cell))
                removedCells.Add(cell);
        }
        foreach (Cell cell in removedCells)
        {
            GameObject instance = instances[cell];
            instances.Remove(cell);
            if (instance != null)
                Destroy(instance);
        }
    }

    private float Value(int x, int z, int salt)
    {
        return (Hash(x, z, salt) & 0xFFFFFF) / 16777215f;
    }

    private int Hash(int x, int z, int salt)
    {
        unchecked
        {
            uint value = (uint)seed * 1664525u + (uint)salt * 374761393u;
            value = (value ^ (uint)x * 2246822519u) * 3266489917u;
            value = (value ^ (uint)z * 668265263u) * 2654435761u;
            value ^= value >> 15;
            value *= 2246822519u;
            value ^= value >> 13;
            return (int)(value & 0x7FFFFFFF);
        }
    }

    private void OnDisable()
    {
        if (world != null)
            world.Recentered -= OnWorldRecentered;
    }
}

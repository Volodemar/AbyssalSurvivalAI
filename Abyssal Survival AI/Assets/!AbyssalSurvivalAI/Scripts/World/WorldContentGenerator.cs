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

    [SerializeField] private PlayerController player;
    private readonly Dictionary<Cell, GameObject> reefs = new Dictionary<Cell, GameObject>();
    private readonly Dictionary<Cell, GameObject> plants = new Dictionary<Cell, GameObject>();
    private readonly Dictionary<Cell, GameObject> fishes = new Dictionary<Cell, GameObject>();
    private readonly Dictionary<Cell, GameObject> chests = new Dictionary<Cell, GameObject>();
    private readonly Collider[] obstacles = new Collider[32];
    private readonly HashSet<Cell> desiredCells = new HashSet<Cell>();
    private readonly List<Cell> removedCells = new List<Cell>();
    private readonly Dictionary<Cell, GameObject> patrols = new();
    private readonly Dictionary<Vector2Int, SurveySite> sites = new();
    private readonly List<Vector2Int> retired = new();
    private static readonly int Lamp = Shader.PropertyToID("_DiveLamp");
    public bool LightOn { get; private set; }
    private readonly Dictionary<Cell, GameObject> gardens = new();
    private Vector2 lastCenter = Vector2.positiveInfinity;
    private float nextSelection;
    private int seed;

    public FishController Hunter { get; private set; }

    public bool IsInitialized { get; private set; }
    public ResourceCollectible StarterChest { get; private set; }

    public IEnumerable<ResourceCollectible> Resources()
    {
        foreach (var site in sites.Values)
            foreach (var loot in site.Loot)
                yield return loot;
        foreach (var item in plants.Values)
            yield return item.GetComponent<ResourceCollectible>();
        foreach (var item in fishes.Values)
            yield return item.GetComponent<ResourceCollectible>();
        foreach (var item in patrols.Values)
            yield return item.GetComponent<ResourceCollectible>();
        foreach (var item in chests.Values)
            yield return item.GetComponent<ResourceCollectible>();
    }

    public int PlantCount => plants.Count;
    public int FishCount => fishes.Count;
    public int ChestCount => chests.Count;

    public void Initialize()
    {
        if (world == null || definition == null || definition.PlantPrefabs.Length == 0 || definition.FishDefinitions.Length < 10 || definition.ReefPrefabs.Length == 0 || definition.Sites.Length != System.Enum.GetValues(typeof(SiteKind)).Length || definition.Gardens.Length == 0 || player == null || definition.ChestPrefab == null)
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
        foreach (var site in sites.Values)
            site.transform.position += localShift;
        foreach (var reef in reefs.Values)
            reef.transform.position += localShift;
        foreach (GameObject plant in plants.Values)
            plant.transform.position += localShift;
        foreach (GameObject fish in fishes.Values)
            fish.GetComponent<FishController>().Shift(localShift);
        foreach (var patrol in patrols.Values)
            patrol.GetComponent<FishController>().Shift(localShift);
        foreach (var garden in gardens.Values)
            garden.transform.position += localShift;
        foreach (GameObject chest in chests.Values)
            chest.transform.position += localShift;
        Rebuild();
    }

    private void Rebuild()
    {
        RebuildReefs();
        Physics.SyncTransforms();
        RebuildChests();
        Physics.SyncTransforms();
        RebuildPlants();
        RebuildFishes();
        lastCenter = Vector2.positiveInfinity;
    }

    private void Update()
    {
        if (!IsInitialized || !player.IsInitialized || player.Paused)
            return;
        var observer = world.Observer.position;
        var center = new Vector2(observer.x, observer.z) + world.WorldOffset;
        if ((center - lastCenter).sqrMagnitude > 25f)
        {
            lastCenter = center;
            PopulateNearby(center);
        }
        if (!player.InDanger || world.Survey.Sanctuary(center, out _))
        {
            Hunter = null;
            return;
        }
        if (Hunter && Hunter.CanHunt && (Hunter.transform.position - observer).sqrMagnitude < FishController.Detection * FishController.Detection)
            return;
        Hunter = null;
        if (Time.time < nextSelection)
            return;
        nextSelection = Time.time + .33f;
        float nearest = FishController.Detection * FishController.Detection;
        SelectHunter(fishes.Values, observer, ref nearest);
        SelectHunter(patrols.Values, observer, ref nearest);
    }

    public int NearbySharks(Vector3 origin, float range, FishController[] nearest)
    {
        int count = 0;
        AddSharks(fishes.Values, origin, range * range, nearest, ref count);
        AddSharks(patrols.Values, origin, range * range, nearest, ref count);
        return count;
    }

    private static void AddSharks(Dictionary<Cell, GameObject>.ValueCollection group, Vector3 origin,
                                  float rangeSquared, FishController[] nearest, ref int count)
    {
        foreach (var item in group)
        {
            float distance = (item.transform.position - origin).sqrMagnitude;
            if (distance > rangeSquared || !item.TryGetComponent<FishController>(out var fish) ||
                !fish.isActiveAndEnabled || !fish.IsPredator)
                continue;
            int index = count;
            while (index > 0 && (nearest[index - 1].transform.position - origin).sqrMagnitude > distance)
            {
                if (index < nearest.Length)
                    nearest[index] = nearest[index - 1];
                index--;
            }
            if (index < nearest.Length)
            {
                nearest[index] = fish;
                count = Mathf.Min(count + 1, nearest.Length);
            }
        }
    }

    private void SelectHunter(Dictionary<Cell, GameObject>.ValueCollection group, Vector3 observer, ref float nearest)
    {
        foreach (var item in group)
        {
            float distance = (item.transform.position - observer).sqrMagnitude;
            if (distance >= nearest || !item.TryGetComponent<FishController>(out var fish) || !fish.CanHunt)
                continue;
            nearest = distance;
            Hunter = fish;
        }
    }

    private void LateUpdate()
    {
        if (!IsInitialized || !player.IsInitialized || player.Paused)
            return;
        bool inside = false;
        if (player.IsSwimming)
        {
            Vector3 position = player.Swimmer.transform.position;
            foreach (var site in sites.Values)
            {
                if ((site.transform.position - position).sqrMagnitude > 21 * 21)
                    continue;
                inside |= site.InsideHold(player.ActiveCamera.transform.position);
                if (player.InDanger && site.Poisonous(position))
                    player.TryHit(0, false, default, true);
            }
        }
        if (inside != LightOn)
        {
            LightOn = inside;
            Shader.SetGlobalFloat(Lamp, inside ? 1f : 0f);
        }
    }

    private void PopulateSites(Vector2 center)
    {
        retired.Clear();
        foreach (var pair in sites)
        {
            var gap = pair.Value.Point.Position - center;
            if (Mathf.Max(Mathf.Abs(gap.x), Mathf.Abs(gap.y)) > 220f)
                retired.Add(pair.Key);
        }
        foreach (var key in retired)
        {
            Destroy(sites[key].gameObject);
            sites.Remove(key);
        }
        foreach (var point in world.Survey.Around(center, 205f))
        {
            if (sites.ContainsKey(point.Cell))
                continue;
            var p = ToLocal(point.Position.x, point.Position.y);
            p.y = world.SampleSurfaceHeight(p);
            var site = Instantiate(definition.Sites[(int)point.Kind], p, Quaternion.Euler(0, point.Heading, 0), transform);
            site.Initialize(point, player, world);
            sites.Add(point.Cell, site);
        }
    }

    private void PopulateNearby(Vector2 center)
    {
        PopulateSites(center);
        desiredCells.Clear();
        const int stride = 74;
        int px = Mathf.RoundToInt(center.x / stride);
        int pz = Mathf.RoundToInt(center.y / stride);
        for (int x = px - 3; x <= px + 3; x++)
        for (int z = pz - 3; z <= pz + 3; z++)
        {
            Cell cell = new(x,z);
            desiredCells.Add(cell);
            if (patrols.ContainsKey(cell))
                continue;
            var species = definition.FishDefinitions[8];
            Vector3 p = ToLocal(x * stride - 32, z * stride + 28);
            p.y = world.SampleSurfaceHeight(p) + 10f;
            var patrol = Instantiate(species.Prefab, p, Quaternion.identity, transform);
            patrol.name = $"Patrol_{x}_{z}";
            patrol.transform.localScale = Vector3.one * species.Scale;
            patrol.GetComponent<FishController>().Initialize(species, world, player, species.MoveSpeed * 1.24f,
                                                            9f, Value(x,z,88) * Mathf.PI * 2f);
            ConfigureResource(patrol, $"Patrol:{x}:{z}", ResourceType.Fish, species.BiomassValue);
            patrols.Add(cell, patrol);
        }
        if (Hunter && Hunter.Hunting)
            foreach (var item in patrols)
                if (item.Value == Hunter.gameObject)
                    desiredCells.Add(item.Key);
        RemoveMissing(patrols);

        desiredCells.Clear();
        const float spacing = 10f;
        int cx = Mathf.FloorToInt(center.x / spacing);
        int cz = Mathf.FloorToInt(center.y / spacing);
        for (int x = cx - 8; x <= cx + 8; x++)
        for (int z = cz - 8; z <= cz + 8; z++)
        {
            float ax = spacing * (x + .1f + .8f * Value(x,z,90));
            float az = spacing * (z + .1f + .8f * Value(x,z,91));
            if (Mathf.Abs(ax) < 10 && az > -10 && az < 18)
                continue;
            if ((new Vector2(ax,az) - center).sqrMagnitude <= 75 * 75 && !world.Survey.Reserved(new Vector2(ax,az), 17))
                PlaceGarden(new Cell(x,z), ax, az, Value(x,z,92) < .14f, Value(x,z,93) < .08f);
        }
        if (center.sqrMagnitude < 90 * 90)
        {
            PlaceGarden(new Cell(int.MinValue,0), 8.6f, 6.8f, true, true);
            PlaceGarden(new Cell(int.MinValue,1), -5.7f, 8.5f, true, true);
            PlaceGarden(new Cell(int.MinValue,2), -8.5f, .8f, false, false);
            PlaceGarden(new Cell(int.MinValue,3), 4.5f, 16f, false, true);
        }
        RemoveMissing(gardens);
    }

    private void PlaceGarden(Cell cell, float ax, float az, bool horses, bool shoal)
    {
        desiredCells.Add(cell);
        if (gardens.ContainsKey(cell))
            return;
        var p = ToLocal(ax,az);
        p.y = world.SampleSurfaceHeight(p) - .07f;
        float phase = Value(cell.X, cell.Z, 94) * 6.28f;
        var prefab = horses ? definition.Gardens[0] : definition.Gardens[Hash(cell.X, cell.Z, 95) % definition.Gardens.Length];
        var garden = Instantiate(prefab, p, Quaternion.Euler(0, phase * 57.296f, 0), transform);
        garden.transform.localScale = Vector3.one * Mathf.Lerp(.84f,1.44f,Value(cell.X,cell.Z,96));
        if (horses || shoal)
            garden.GetComponent<ReefSchool>().Initialize(player, world, horses, shoal, phase);
        gardens.Add(cell, garden);
    }

    private void RebuildReefs()
    {
        desiredCells.Clear();
        const float spacing = 37f;
        GetCellBounds(spacing, out int minX, out int maxX, out int minZ, out int maxZ);
        for (int z = minZ; z <= maxZ; z++)
        for (int x = minX; x <= maxX; x++)
        {
            if (Value(x, z, 63) > 0.62f)
                continue;
            float ax = spacing * (x + Value(x, z, 64));
            float az = spacing * (z + Value(x, z, 65));
            if ((Mathf.Abs(ax) < 27f && az > -12f && az < 48f) || world.Survey.Reserved(new Vector2(ax,az), 25))
                continue;
            PlaceReef(new Cell(x,z), ax, az, Hash(x,z,66) % definition.ReefPrefabs.Length,
                Mathf.Lerp(0.7f, 1.65f, Value(x,z,67)));
        }
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            PlaceReef(new Cell(int.MinValue+i,int.MinValue), side * (11f + i * 2f),
                14f + i * 5.7f, i % definition.ReefPrefabs.Length, i == 1 ? 1.1f : 1.38f);
        }
        RemoveMissing(reefs);
    }

    private void PlaceReef(Cell cell, float ax, float az, int index, float scale)
    {
        Vector3 p = ToLocal(ax, az);
        if (Outside(p))
            return;
        desiredCells.Add(cell);
        if (reefs.ContainsKey(cell))
            return;
        p.y = world.SampleSurfaceHeight(p);
        var reef = Instantiate(definition.ReefPrefabs[index], p, Quaternion.Euler(0, Value(cell.X,cell.Z,68)*360f, 0), transform);
        reef.transform.localScale = Vector3.one * scale;
        reefs.Add(cell, reef);
    }

    private bool Outside(Vector3 p)
    {
        return Mathf.Abs(p.x) > world.ContentRadius || Mathf.Abs(p.z) > world.ContentRadius;
    }

    private void PlaceLoot(GameObject item, bool plant)
    {
        float lift = plant ? .02f : .04f;
        var box = item.GetComponent<BoxCollider>();
        Vector3 offset = item.transform.TransformVector(box.center);
        Vector3 half = Vector3.Scale(box.size, item.transform.lossyScale) * .5f;
        Vector3 clearance = plant ? new Vector3(.65f,.2f,.65f) : Vector3.one * .18f;
        Vector3 origin = item.transform.position;
        Vector3 point = origin;
        for (int step = 0; step <= 64; step++)
        {
            if (step > 0)
            {
                float angle = step * 2.399963f;
                point = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (2.1f * Mathf.Sqrt(step));
                if (Outside(point) || world.Survey.Reserved(new Vector2(point.x, point.z) + world.WorldOffset, 17))
                    continue;
                point.y = world.SampleSurfaceHeight(point) + lift;
            }
            int count = Physics.OverlapBoxNonAlloc(point + offset, half + clearance, obstacles,
                item.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = count == obstacles.Length;
            for (int i = 0; i < count && !blocked; i++)
                blocked = obstacles[i].name == "RockVolumes" ||
                          (plant && obstacles[i].GetComponentInParent<ChestController>());
            if (!blocked)
            {
                item.transform.position = point;
                return;
            }
        }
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

                float absoluteX = (x + Value(x, z, 2)) * cellSize;
                float absoluteZ = (z + Value(x, z, 3)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                if (Outside(local) || world.Survey.Reserved(new Vector2(absoluteX, absoluteZ), 17))
                    continue;
                desiredCells.Add(cell);
                if (plants.ContainsKey(cell))
                    continue;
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

                float absoluteX = (x + Value(x, z, 12)) * cellSize;
                float absoluteZ = (z + Value(x, z, 13)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                if (Outside(local))
                    continue;
                desiredCells.Add(cell);
                if (fishes.ContainsKey(cell))
                    continue;
                float seabed = world.SampleSurfaceHeight(local);
                int speciesRoll = Hash(x, z, 15) % 100;
                int reefCount = definition.FishDefinitions.Length - 2;
                int reefIndex = Hash(x, z, 16) % reefCount;
                int prefabIndex = speciesRoll < 68 ? (reefIndex < 8 ? reefIndex : reefIndex + 2) : speciesRoll < 85 ? 8 : 9;
                FishDefinition fishDefinition = definition.FishDefinitions[prefabIndex];
                local.y = Mathf.Min(seabed + Mathf.Lerp(fishDefinition.MinimumHeightAboveSeabed, fishDefinition.MaximumHeightAboveSeabed, Value(x, z, 14)), -12f);
                GameObject instance = Instantiate(fishDefinition.Prefab, transform);
                instance.name = "Fish_" + x + "_" + z;
                instance.transform.position = local;
                float scale = fishDefinition.Scale * Mathf.Lerp(0.85f, 1.15f, Value(x, z, 17));
                instance.transform.localScale = Vector3.one * scale;
                float speed = fishDefinition.MoveSpeed * Mathf.Lerp(0.85f, 1.15f, Value(x, z, 18));
                FishController controller = instance.GetComponent<FishController>();
                controller.Initialize(fishDefinition, world, player, speed, fishDefinition.SwimRadius, Value(x, z, 19) * Mathf.PI * 2f);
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
            float absoluteX = (i % 4 - 1.5f) * 5.5f + Value(i, 0, 76) * 2f;
            float absoluteZ = 11f + (i / 4) * 9f + Value(i, 0, 77) * 4f;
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
            float absoluteX = (i - 2) * 3.8f;
            float absoluteZ = 15f + (i % 2) * 6f;
            if (i == 5)
            {
                absoluteX = 22f;
                absoluteZ = 39f;
            }
            else if (i == 6)
            {
                absoluteX = -15f;
                absoluteZ = 32f;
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
            local.y = Mathf.Min(seabed + (i < 5 ? 6.5f : 10f), -12f);
            GameObject instance = Instantiate(fishDefinition.Prefab, transform);
            instance.name = "StarterFish_" + i;
            instance.transform.position = local;
            instance.transform.localScale = Vector3.one * fishDefinition.Scale * (i < 5 ? 1.25f : 1f);
            float speed = fishDefinition.MoveSpeed * Mathf.Lerp(0.9f, 1.1f, Value(cell.X, cell.Z, 53));
            float radius = i < 5 ? 4f : fishDefinition.SwimRadius;
            instance.GetComponent<FishController>().Initialize(fishDefinition, world, player, speed, radius, Value(cell.X, cell.Z, 54) * Mathf.PI * 2f);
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

                float absoluteX = (x + Value(x, z, 22)) * cellSize;
                float absoluteZ = (z + Value(x, z, 23)) * cellSize;
                Vector3 local = ToLocal(absoluteX, absoluteZ);
                if (Outside(local) || world.Survey.Reserved(new Vector2(absoluteX, absoluteZ), 33))
                    continue;
                desiredCells.Add(cell);
                if (chests.ContainsKey(cell))
                    continue;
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
        AddStarterChest(0, 4.5f, 5f);
        AddStarterChest(1, 10.5f, 33f);
        RemoveMissing(chests);
    }

    private void AddStarterChest(int index, float x, float z)
    {
        Cell cell = new Cell(int.MinValue + 200 + index, int.MinValue);
        Vector3 local = ToLocal(x, z);
        if (Mathf.Abs(local.x) > 480f || Mathf.Abs(local.z) > 480f)
            return;

        desiredCells.Add(cell);
        if (chests.ContainsKey(cell))
            return;

        local.y = world.SampleSurfaceHeight(local) + 0.04f;
        GameObject instance = Instantiate(definition.ChestPrefab, transform);
        instance.name = "StarterChest_" + index;
        instance.transform.position = local;
        instance.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
        instance.transform.localScale = Vector3.one;
        ConfigureResource(instance, "Chest:starter:" + index, ResourceType.Chest, 25);
        if (index == 0)
            StarterChest = instance.GetComponent<ResourceCollectible>();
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
        if (type is ResourceType.Chest or ResourceType.Plant)
            PlaceLoot(instance, type == ResourceType.Plant);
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
        Shader.SetGlobalFloat(Lamp, 0);
        if (world != null)
            world.Recentered -= OnWorldRecentered;
    }
}

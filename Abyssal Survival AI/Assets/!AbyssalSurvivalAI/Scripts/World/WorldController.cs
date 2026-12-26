using System;
using UnityEngine;

public sealed class WorldController : MonoBehaviour
{
    [SerializeField] private WorldDefinition definition;
    [SerializeField] private Terrain terrain;
    [SerializeField] private Transform observer;

    private TerrainData runtimeTerrain;
    public SurveyGrid Survey { get; private set; }
    private float[,] cachedHeights;
    private Vector2 cachedOffset;
    private bool hasCachedHeights;

    public event Action<Vector3> Recentered;
    public Vector2 WorldOffset { get; private set; }
    public bool IsInitialized { get; private set; }
    public float LastGenerationMilliseconds { get; private set; }
    public float ContentRadius => definition.WorldSize * 0.5f + definition.TerrainPadding;
    public Transform Observer => observer;

    public void SetObserver(Transform target)
    {
        if (target != null)
            observer = target;
    }

    public void Initialize()
    {
        if (definition == null || terrain == null)
        {
            Debug.LogError("Error: В WorldController не назначены definition или terrain");
            return;
        }

        int seed = GameManager.Instance != null ? GameManager.Instance.GameData.Seed : 0;
        Survey = new SurveyGrid(definition, seed);
        WorldOffset = GameManager.Instance != null ? GameManager.Instance.GameData.WorldOffset : Vector2.zero;
        runtimeTerrain = Instantiate(terrain.terrainData);
        terrain.terrainData = runtimeTerrain;
        terrain.GetComponent<TerrainCollider>().terrainData = runtimeTerrain;
        hasCachedHeights = false;
        GenerateTerrain();
        IsInitialized = true;
    }

    public float SampleHeight(Vector3 localPosition)
    {
        return Survey.Height(new Vector2(localPosition.x, localPosition.z) + WorldOffset);
    }

    public float SampleSurfaceHeight(Vector3 localPosition)
    {
        return terrain.SampleHeight(localPosition) + terrain.transform.position.y;
    }

    public void GenerateTerrain()
    {
        float startedAt = Time.realtimeSinceStartup;
        Survey.Prepare(WorldOffset);
        int resolution = definition.HeightmapResolution;
        TerrainData data = terrain.terrainData;
        data.heightmapResolution = resolution;
        data.size = new Vector3(definition.TerrainSize, definition.HeightRange, definition.TerrainSize);
        terrain.transform.position = new Vector3(-definition.TerrainSize * 0.5f, definition.BaseHeight, -definition.TerrainSize * 0.5f);

        float[,] heights = new float[resolution, resolution];
        float cellSize = definition.TerrainSize / (float)(resolution - 1);
        int shiftX = 0;
        int shiftZ = 0;
        bool canReuse = hasCachedHeights && cachedHeights.GetLength(0) == resolution;
        if (canReuse)
        {
            shiftX = Mathf.RoundToInt((WorldOffset.x - cachedOffset.x) / cellSize);
            shiftZ = Mathf.RoundToInt((WorldOffset.y - cachedOffset.y) / cellSize);
        }

        for (int y = 0; y < resolution; y++)
        {
            int oldY = y + shiftZ;
            for (int x = 0; x < resolution; x++)
            {
                int oldX = x + shiftX;
                if (canReuse && oldX >= 0 && oldX < resolution && oldY >= 0 && oldY < resolution)
                {
                    heights[y, x] = cachedHeights[oldY, oldX];
                    continue;
                }

                float localX = x * cellSize - definition.TerrainSize * 0.5f;
                float localZ = y * cellSize - definition.TerrainSize * 0.5f;
                heights[y, x] = (SampleHeight(new Vector3(localX, 0f, localZ)) - definition.BaseHeight) / definition.HeightRange;
            }
        }

        data.SetHeights(0, 0, heights);
        cachedHeights = heights;
        cachedOffset = WorldOffset;
        hasCachedHeights = true;
        LastGenerationMilliseconds = (Time.realtimeSinceStartup - startedAt) * 1000f;
    }

    public void RecenterObserver()
    {
        if (!IsInitialized || observer == null)
            return;

        Vector3 position = observer.position;
        float shiftX = 0f;
        float shiftZ = 0f;
        if (Mathf.Abs(position.x) >= definition.WrapBoundary)
            shiftX = Mathf.Sign(position.x) * definition.WrapBoundary;
        if (Mathf.Abs(position.z) >= definition.WrapBoundary)
            shiftZ = Mathf.Sign(position.z) * definition.WrapBoundary;
        if (shiftX == 0f && shiftZ == 0f)
            return;

        Vector3 localShift = new Vector3(-shiftX, 0f, -shiftZ);
        Rigidbody observerBody = observer.GetComponent<Rigidbody>();
        if (observerBody != null)
        {
            Vector3 targetPosition = observerBody.position + localShift;
            observerBody.position = targetPosition;
            observer.position = targetPosition;
        }
        else
            observer.position += localShift;
        WorldOffset += new Vector2(shiftX, shiftZ);
        GenerateTerrain();
        Recentered?.Invoke(localShift);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameData.SetWorldOffset(WorldOffset);
            GameManager.Instance.SaveService.Save();
        }
    }

    private void OnDestroy()
    {
        if (runtimeTerrain != null)
            Destroy(runtimeTerrain);
    }

    private void LateUpdate()
    {
        RecenterObserver();
    }
}

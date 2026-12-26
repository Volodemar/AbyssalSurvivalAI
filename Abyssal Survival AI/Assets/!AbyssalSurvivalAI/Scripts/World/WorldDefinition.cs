using UnityEngine;

[CreateAssetMenu(fileName = "WorldDefinition", menuName = "Abyssal Survival AI/World Definition")]
public sealed class WorldDefinition : ScriptableObject
{
    [SerializeField] private int worldSize = 1000;
    [SerializeField] private float baseHeight = -100f;
    [SerializeField] private float heightRange = 45f;
    [SerializeField] private float noiseScale = 0.018f;
    [SerializeField] private int heightmapResolution = 513;
    [SerializeField] private int terrainPadding = 300;
    [SerializeField] private float wrapBoundary = 500f;

    public int WorldSize => worldSize;
    public float BaseHeight => baseHeight;
    public float HeightRange => heightRange;
    public float NoiseScale => noiseScale;
    public int HeightmapResolution => heightmapResolution;
    public int TerrainPadding => terrainPadding;
    public int TerrainSize => worldSize + terrainPadding * 2;
    public float WrapBoundary => wrapBoundary;

    private static readonly Vector2[] Approach =
    {
        new(-3, -5), new(3, -5), new(-3, 5), new(3, 5), new(4.5f, 5),
        new(-8, 15), new(0, 15), new(8, 15), new(-11, 14), new(13, 19), new(0, 25)
    };

    public Vector2 SeedOffset(int seed)
    {
        var random = new System.Random(seed);
        return new Vector2((float)random.NextDouble() * 10000f, (float)random.NextDouble() * 10000f);
    }

    public float Height(Vector2 point)
    {
        return baseHeight + Mathf.PerlinNoise(point.x * noiseScale, point.y * noiseScale) * heightRange;
    }

    public int ChooseSeed()
    {
        float best = float.MaxValue;
        int selected = 0;
        for (int attempt = 0; attempt < 160; attempt++)
        {
            int seed = Random.Range(0, int.MaxValue);
            Vector2 origin = SeedOffset(seed);
            float center = Height(origin);
            float score = 0f;
            for (int i = 0; i < Approach.Length; i++)
            {
                float offset = Height(origin + Approach[i]) - center;
                float error = i < 5 ? Mathf.Abs(offset) * 1.65f : Mathf.Abs(offset - 0.8f);
                score = Mathf.Max(score, error);
                if (score >= best)
                    break;
            }
            if (score >= best)
                continue;
            best = score;
            selected = seed;
            if (best < 2.8f)
                break;
        }
        return selected;
    }
}

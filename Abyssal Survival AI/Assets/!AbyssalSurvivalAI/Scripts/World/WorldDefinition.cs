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
}
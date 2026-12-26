using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AbyssalTextures
{
    const string R = "Assets/!AbyssalSurvivalAI/";
    static Texture2D Texture(string name, int size, Func<float, float, Color> pixel, bool tile)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel((x + .5f) / size, (y + .5f) / size));
        string path = R + "Textures/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        TextureSettings(path, tile);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void TextureSettings(string path, bool tile)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.mipmapEnabled = tile;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.sRGBTexture = true;
        imp.filterMode = tile ? FilterMode.Trilinear : FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    [MenuItem("Abyssal/Обновить песок и маски")]
    public static void Generate()
    {
        var rng = new System.Random(481);
        var texture = Texture("Ripples", 512,
                              (x, y) =>
                              {
                                  float u = x * 2 * Mathf.PI, v = y * 2 * Mathf.PI;
                                  float w = 18 * v + 1.6f * Mathf.Sin(2 * u + Mathf.Cos(v)) +
                                            1.2f * Mathf.Cos(5 * v - u) + .7f * Mathf.Sin(u * 4 + v * 3);
                                  float shade = .86f + .044f * Mathf.Sin(w) + .026f * Mathf.Cos(w * 2 + .6f) +
                                                .037f * Mathf.Cos(3 * u + v) + .068f * ((float)rng.NextDouble() - .5f);
                                  return new Color(shade, shade * .92f, shade * .775f, 1);
                              },
                              true);
        TerrainLayer layer =
            AssetDatabase.LoadAssetAtPath<TerrainLayer>(R + "Settings/SeabedTerrainLayer.terrainlayer");
        layer.diffuseTexture = texture;
        layer.tileSize = Vector2.one * 12.5f;
        EditorUtility.SetDirty(layer);
        Texture("Gauge", 8, (x, y) => Color.white, false);
        var path = R + "Textures/Gauge.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.SaveAndReimport();
        Texture("Mote", 32,
                (x, y) => new Color(1, 1, 1,
                                    Mathf.SmoothStep(1, 0, Vector2.Distance(new Vector2(x, y), Vector2.one * .5f) * 2)),
                false);
        AssetDatabase.SaveAssets();
    }
}

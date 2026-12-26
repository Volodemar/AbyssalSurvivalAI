using System.Collections.Generic;
using UnityEngine;

public enum SiteKind
{
    Brig, Steamer, Impact, Rift, Saucer, Temple, Arcade, Rotunda, Tank, Helicopter, Submarine
}

public readonly struct SurveyPoint
{
    public readonly Vector2Int Cell;
    public readonly Vector2 Position;
    public readonly SiteKind Kind;
    public readonly float Heading;
    public readonly float Height;
    public bool Ruins => Kind is SiteKind.Temple or SiteKind.Arcade or SiteKind.Rotunda;
    public bool Ship => Kind is SiteKind.Brig or SiteKind.Steamer;
    public string Name => Kind switch
    {
        SiteKind.Brig => "Бриг",
        SiteKind.Steamer => "Пароход",
        SiteKind.Temple => "Храм",
        SiteKind.Arcade => "Акведук",
        SiteKind.Rotunda => "Ротонда",
        SiteKind.Tank => "Танк",
        SiteKind.Helicopter => "Вертолёт",
        SiteKind.Submarine => "Батискаф",
        _ => "НЛО"
    };

    public SurveyPoint(Vector2Int cell, Vector2 position, SiteKind kind, float heading, float height)
    {
        Cell = cell;
        Position = position;
        Kind = kind;
        Heading = heading;
        Height = height;
    }
}

public sealed class SurveyGrid
{
    private const int Step = 200;
    private readonly Dictionary<Vector2Int, SurveyPoint> points = new();
    private readonly WorldDefinition definition;
    private readonly Vector2 origin;
    private readonly int seed;
    private readonly SiteKind[] pattern = {
        SiteKind.Brig, SiteKind.Steamer, SiteKind.Impact, SiteKind.Rift, SiteKind.Saucer,
        SiteKind.Temple, SiteKind.Arcade, SiteKind.Rotunda, SiteKind.Tank, SiteKind.Helicopter,
        SiteKind.Submarine, SiteKind.Brig, SiteKind.Steamer, SiteKind.Temple, SiteKind.Arcade, SiteKind.Rotunda
    };

    public SurveyGrid(WorldDefinition terrain, int worldSeed)
    {
        definition = terrain;
        seed = worldSeed;
        origin = terrain.SeedOffset(seed);
        var random = new System.Random(seed);
        for (int i = pattern.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (pattern[i], pattern[j]) = (pattern[j], pattern[i]);
        }
    }

    private static Vector2Int Index(Vector2 p) => Vector2Int.FloorToInt(p / Step);

    public void Prepare(Vector2 offset)
    {
        points.Clear();
        foreach (var point in Around(offset, 1300))
            points[point.Cell] = point;
    }

    private SurveyPoint Get(Vector2Int cell)
    {
        if (points.TryGetValue(cell, out var point))
            return point;
        int key = unchecked(seed + cell.x * 73856093 + cell.y * 19349663 + 179);
        var random = new System.Random(key);
        var p = (Vector2)cell * Step + new Vector2(random.Next(50,151), random.Next(50,151));
        var kind = pattern[(cell.x & 3) + 4 * (cell.y & 3)];
        return new SurveyPoint(cell, p, kind, random.Next(360), definition.Height(origin + p));
    }

    public IEnumerable<SurveyPoint> Around(Vector2 center, float extent)
    {
        var min = Index(center - Vector2.one * extent);
        var max = Index(center + Vector2.one * extent);
        for (int z = min.y; z <= max.y; z++)
            for (int x = min.x; x <= max.x; x++)
            {
                var point = Get(new Vector2Int(x, z));
                Vector2 delta = point.Position - center;
                if (Mathf.Abs(delta.x) <= extent && Mathf.Abs(delta.y) <= extent)
                    yield return point;
            }
    }

    public float Height(Vector2 p)
    {
        var point = Get(Index(p));
        float distance = (point.Position - p).sqrMagnitude;
        float natural = definition.Height(origin + p);
        if (distance >= 39 * 39)
            return natural;
        return Mathf.SmoothStep(point.Height, natural, (Mathf.Sqrt(distance) - 19f) / 20f);
    }

    public bool Reserved(Vector2 position, float radius)
    {
        return (Get(Index(position)).Position - position).sqrMagnitude < radius * radius;
    }

    public bool Sanctuary(Vector2 position, out Vector2 away)
    {
        var point = Get(Index(position));
        away = position - point.Position;
        return point.Ruins && away.sqrMagnitude < 32 * 32;
    }
}

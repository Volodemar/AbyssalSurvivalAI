using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class DepthChart : MonoBehaviour
{
    [SerializeField] private MeshRenderer display;
    [SerializeField] private CockpitController cockpit;
    [SerializeField] private TMP_Text depth;
    [SerializeField] private TMP_Text reading;
    [SerializeField] private TMP_Text inventory;
    private const int Size = 320;
    private const int Mid = Size / 2;
    private const float Extent = 500f;
    private const float Step = 2 * Extent / Size;
    private readonly Color32[] pixels = new Color32[Size * Size];
    private readonly Color32[] contours = new Color32[Size * Size];
    private readonly List<SurveyPoint> visible = new();
    private List<Vector2Int> discovered;
    private PlayerController player;
    private ModuleController modules;
    private Texture2D texture;
    private Vector2Int tile;
    private float nextReading;
    private int heading = -1;
    private Vector2Int highlighted;
    private bool redraw;
    private static readonly Color32 Ink = new(0, 15, 30, 255);
    private static readonly Color32 White = new(245, 255, 247, 255);

    public int MarkCount => visible.Count;
    private Vector2 Center => new Vector2(player.Hull.position.x, player.Hull.position.z) + player.World.WorldOffset;

    public void Initialize(PlayerController owner, ModuleController equipment)
    {
        player = owner;
        modules = equipment;
        discovered = GameManager.Instance?.GameData.Current.discoveries ?? new List<Vector2Int>();
        texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var block = new MaterialPropertyBlock();
        block.SetTexture("_BaseMap", texture);
        display.SetPropertyBlock(block);
        Render(true);
    }

    private void OnDestroy()
    {
        if (texture)
            Destroy(texture);
    }

    public int Scan()
    {
        foreach (var point in player.World.Survey.Around(Center, Extent))
            if (!discovered.Contains(point.Cell))
                discovered.Add(point.Cell);
        redraw = true;
        Render(false);
        return visible.Count;
    }

    private void LateUpdate()
    {
        if (!player || player.Paused || player.IsSwimming || Time.time < nextReading)
            return;
        nextReading = Time.time + .12f;
        Render(false);
    }

    private void Render(bool first)
    {
        Vector2 center = Center;
        Vector2Int at = Vector2Int.RoundToInt(center / Step);
        int course = Mathf.RoundToInt(player.Vehicle.Yaw) % 360;
        if (first || at != tile)
        {
            Relief(at, first);
            tile = at;
            redraw = true;
        }
        if (redraw)
        {
            visible.Clear();
            foreach (var point in player.World.Survey.Around(center, Extent))
                if (discovered.Contains(point.Cell))
                    visible.Add(point);
        }
        var life = player.Survival;
        inventory.SetText("Дерево  {0}     Металл  {1}     Кристаллы  {2}", life.Wood, life.Metal, life.Crystals);
        var ray = player.ActiveCamera.ScreenPointToRay(cockpit.Pointer);
        var screen = display.transform;
        var plane = new Plane(screen.forward, screen.position);
        Vector2 cursor = center;
        if (plane.Raycast(ray, out float distance))
        {
            Vector2 uv = screen.InverseTransformPoint(ray.GetPoint(distance));
            if (Mathf.Abs(uv.x) <= .51f && Mathf.Abs(uv.y) <= .51f)
                cursor += uv * 1000;
        }
        depth.SetText("Дно  {0} м", Mathf.Round(-player.World.Survey.Height(cursor)));
        SurveyPoint selected = default;
        float nearest = float.PositiveInfinity;
        foreach (var point in visible)
        {
            float distanceToCursor = (point.Position - cursor).sqrMagnitude;
            if (distanceToCursor < nearest)
            {
                selected = point;
                nearest = distanceToCursor;
            }
        }
        if (redraw || heading != course || highlighted != selected.Cell)
        {
            highlighted = selected.Cell;
            heading = course;
            redraw = false;
            System.Array.Copy(contours, pixels, pixels.Length);
            for (int i = 0; i < Size; i += 32)
                for (int j = 0; j < Size; j += 2)
                {
                    Pixel(i, j, new Color32(70, 165, 178, 255));
                    Pixel(j, i, new Color32(70, 165, 178, 255));
                }
            foreach (var point in visible)
                Mark(point, center);
            Compass(course);
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
        if (visible.Count == 0)
        {
            reading.text = modules.HasScannerModule ? "Нажмите СКАНЕР" : "Установите сканер";
            return;
        }
        Vector2 delta = selected.Position - center;
        int bearing = Mathf.RoundToInt(Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg + 360) % 360;
        reading.text = $"{selected.Name}    {bearing:000}°    {delta.magnitude:0} м";
    }

    private void Relief(Vector2Int at, bool first)
    {
        var shift = at - tile;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int u = x + shift.x;
            int v = y + shift.y;
            if (!first && u >= 0 && u < Size && v >= 0 && v < Size)
                pixels[y * Size + x] = contours[v * Size + u];
            else
            {
                var cell = new Vector2(at.x + x - Mid, at.y + y - Mid);
                float depth = -player.World.Survey.Height(cell * Step);
                float level = Mathf.Clamp01((95f - depth) / 35f);
                float edge = Mathf.Abs(depth - Mathf.Round(depth / 5f) * 5f) < .44f ? 1f : 0f;
                pixels[y * Size + x] = new Color32((byte)(4 + 22 * level + 7 * edge),
                    (byte)(29 + level * 100 + 26 * edge), (byte)(62 + level * 77 + 25 * edge), 255);
            }
        }
        System.Array.Copy(pixels, contours, pixels.Length);
    }

    private void Pixel(int x, int y, Color32 color)
    {
        if (x >= 0 && x < Size && y >= 0 && y < Size)
            pixels[y * Size + x] = color;
    }

    private void Mark(SurveyPoint point, Vector2 center)
    {
        Vector2Int p = Vector2Int.RoundToInt((point.Position - center) / Step);
        int kind = point.Ship ? 0 : point.Ruins ? 1 : point.Kind >= SiteKind.Tank ? 2 : 3;
        Color32 color = kind switch
        {
            0 => new Color32(255, 180, 62, 255),
            1 => new Color32(85, 255, 187, 255),
            2 => new Color32(255, 114, 94, 255),
            _ => new Color32(232, 161, 255, 255)
        };
        if (point.Cell == highlighted)
        {
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            for (int k = 6; k <= 12; k++)
            {
                Pixel(Mid + p.x + 12 * i, Mid + p.y + j * k, White);
                Pixel(Mid + p.x + i * k, Mid + p.y + 12 * j, White);
            }
        }
        for (int y = -9; y <= 9; y++)
        for (int x = -9; x <= 9; x++)
        {
            int r = x * x + y * y;
            if (r > 82)
                continue;
            bool glyph = kind switch
            {
                0 => y >= -5 && y <= 6 && Mathf.Abs(x) <= (7 - y) * .59f,
                1 => Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) <= 5 && Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) >= 3,
                2 => Mathf.Min(Mathf.Abs(x), Mathf.Abs(y)) <= 2 && r <= 40,
                _ => r >= 11 && r <= 42
            };
            Pixel(Mid + p.x + x, Mid + p.y + y, glyph ? color : Ink);
        }
    }

    private void Compass(float course)
    {
        float a = Mathf.Deg2Rad * course;
        var ahead = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
        for (int i = 13; i < Mid; i += 5)
        {
            var p = Vector2Int.RoundToInt(ahead * i);
            Pixel(Mid + p.x, Mid + p.y, White);
            Pixel(Mid + p.x + 1, Mid + p.y, White);
        }
        for (int y = -12; y <= 12; y++)
        for (int x = -12; x <= 12; x++)
        {
            var p = new Vector2(x, y);
            float f = Vector2.Dot(p, ahead);
            float side = Mathf.Abs(x * ahead.y - y * ahead.x);
            if (p.sqrMagnitude < 123)
                Pixel(Mid + x, Mid + y, f >= -4 - .42f * side && side < (11 - f) * .43f ? White : Ink);
        }
    }
}

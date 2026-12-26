using UnityEngine;
using UnityEngine.Rendering;

public sealed class ReefSchool : MonoBehaviour
{
    [SerializeField] private Mesh minnow;
    [SerializeField] private Mesh seahorse;
    [SerializeField] private Material scales;

    private PlayerController player;
    private WorldController world;
    private Matrix4x4[] fish;
    private Matrix4x4[] horses;
    private float phase;
    private float shelter;
    private RenderParams draw;

    public float Shelter => shelter;

    public void Initialize(PlayerController owner, WorldController seabed, bool hide, bool swim, float angle)
    {
        player = owner;
        world = seabed;
        phase = angle;
        fish = swim ? new Matrix4x4[26] : null;
        horses = hide ? new Matrix4x4[5] : null;
        draw = new RenderParams(scales) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        enabled = true;
    }

    private void LateUpdate()
    {
        Vector3 p = transform.position;
        float range = (world.Observer.position - p).sqrMagnitude;
        if (range > 64 * 64)
            return;
        float t = Time.time;
        if (fish != null)
        {
            float a = phase + t * .49f;
            Vector3 center = p + new Vector3(Mathf.Cos(a) * 4f, 4.8f + Mathf.Sin(.68f * t + phase) * .85f, Mathf.Sin(a) * 3f);
            center.y = Mathf.Max(center.y, world.SampleSurfaceHeight(center) + 2.4f);
            Quaternion turn = Quaternion.LookRotation(new Vector3(-4f * Mathf.Sin(a), .58f * Mathf.Cos(.68f * t + phase), 3f * Mathf.Cos(a)));
            for (int i = 0; i < fish.Length; i++)
            {
                float f = i * 2.4f + phase;
                float z = 2.1f - .168f * i;
                Vector3 offset = new Vector3(Mathf.Sin(f) * (.55f - z * .15f), Mathf.Cos(2.4f * f) * .65f,
                                             z + .18f * Mathf.Cos(t * 2f + f));
                Vector3 point = player.Vehicle.AvoidHull(center + turn * offset, .8f, out var away);
                var rotation = away != Vector3.zero ? Quaternion.LookRotation(away) : turn;
                float size = (.91f + .2f * Mathf.Sin(f)) * Mathf.Clamp01((64f - Mathf.Sqrt(range)) * .1f);
                fish[i] = Matrix4x4.TRS(point, rotation * Quaternion.Euler(0, 7f * Mathf.Sin(t * 11 + f), 0), Vector3.one * size);
            }
            Render(minnow, fish);
        }
        if (horses != null && range < 24 * 24)
        {
            var den = transform.TransformPoint(Vector3.up * 1.65f);
            bool close = player.IsSwimming && (den - world.Observer.position).sqrMagnitude < 4.2f * 4.2f;
            shelter = Mathf.MoveTowards(shelter, close ? 1f : 0f, Time.deltaTime * (close ? 1.52f : .45f));
            for (int i = 0; i < horses.Length; i++)
            {
                float a = phase + i * 2.4f;
                Vector3 point = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (1.14f - .81f * shelter);
                point.y = 1.97f + Mathf.Cos(a * 2f) * .24f + .105f * Mathf.Sin(2.3f * t + a) - shelter * .71f;
                float size = (.88f + .17f * Mathf.Cos(a)) * Mathf.Clamp01((24f - Mathf.Sqrt(range)) * .25f);
                horses[i] = Matrix4x4.TRS(transform.TransformPoint(point), transform.rotation *
                    Quaternion.Euler(9 * Mathf.Sin(t + a), a * 57.296f + 36 * Mathf.Sin(.64f * t + a) + 160 * shelter, 0), Vector3.one * size);
            }
            Render(seahorse, horses);
        }
    }

    private void Render(Mesh mesh, Matrix4x4[] poses)
    {
        if (SystemInfo.supportsInstancing)
            Graphics.RenderMeshInstanced(draw, mesh, 0, poses);
        else
            foreach (var pose in poses)
                Graphics.RenderMesh(draw, mesh, 0, pose);
    }
}

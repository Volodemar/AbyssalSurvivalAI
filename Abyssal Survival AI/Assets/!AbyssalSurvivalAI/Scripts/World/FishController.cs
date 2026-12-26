using UnityEngine;

public sealed class FishController : MonoBehaviour
{
    [SerializeField] private Animator animator;

    public const float Detection = 20f;
    private FishDefinition species;
    private WorldController world;
    private PlayerController player;
    private Vector3 anchor;
    private Vector3 scareCenter;
    private float speed;
    private float radius;
    private float phase;
    private float angle;
    private float scaredUntil;
    private float retreatUntil;
    public bool Hunting { get; private set; }
    public bool CanHunt => IsPredator && isActiveAndEnabled && !IsScared && Time.time >= retreatUntil;

    public bool IsPredator => species != null && species.IsPredator;
    public bool IsScared => Time.time < scaredUntil;

    public void Initialize(FishDefinition definition, WorldController terrain, PlayerController target,
        float movementSpeed, float swimRadius, float startPhase)
    {
        species = definition;
        world = terrain;
        player = target;
        anchor = transform.position;
        speed = movementSpeed;
        radius = swimRadius;
        phase = angle = startPhase;
        ApplyMotion(0f);
    }

    public bool ApplyScare(Vector3 center, float scareRadius, float duration)
    {
        if (!IsPredator || Vector3.Distance(transform.position, center) > scareRadius)
            return false;

        scareCenter = center;
        scaredUntil = Time.time + duration;
        return true;
    }

    public void Shift(Vector3 localShift)
    {
        anchor += localShift;
        scareCenter += localShift;
        transform.position += localShift;
    }

    private void Update()
    {
        if (species != null && !player.Paused)
            ApplyMotion(Time.deltaTime);
    }

    private void ApplyMotion(float dt)
    {
        Vector3 position = transform.position;
        bool retreat = Time.time < retreatUntil;
        Vector3 target = player.Swimmer.transform.position;
        Vector3 delta = target - position;
        float distance = delta.magnitude;
        bool nearby = (IsPredator || species.ContactOxygenLoss > 0f) && !IsScared && !retreat &&
                      player.InDanger && (IsPredator ? player.Content.Hunter == this && distance < Detection &&
                      !world.Survey.Sanctuary(new Vector2(target.x, target.z) + world.WorldOffset, out _) : distance < 1.15f);
        bool clear = nearby && (!Physics.Raycast(position, delta.normalized, out var hit, distance, ~0,
                                                 QueryTriggerInteraction.Ignore) || hit.transform == player.Swimmer.transform);
        bool hunting = nearby && IsPredator;
        if (hunting)
            player.WarnShark();
        if (clear && distance < (IsPredator ? 2.45f : 1.15f) && player.TryHit(species.ContactOxygenLoss, IsPredator, position))
        {
            retreatUntil = Time.time + (IsPredator ? 2.4f : 4f);
            retreat = true;
            hunting = false;
            scareCenter = target;
        }

        Hunting = hunting;
        bool idle = !hunting && !retreat && !IsScared && Mathf.Sin(angle * 0.55f + phase) > 0.85f;
        angle += dt * speed / Mathf.Max(radius, 0.1f) * (idle ? 0.15f : 1f);
        float vertical = angle * 0.73f + phase;
        Vector3 orbit = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(vertical) * 1.4f, Mathf.Sin(angle) * radius);
        Vector3 direction;
        if (hunting || retreat || IsScared)
        {
            direction = hunting ? delta : position - scareCenter;
            if (hunting && !clear)
                direction.y = Mathf.Max(direction.y, direction.magnitude * .63f);
            if (!hunting)
                direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;
            position += direction.normalized * speed * (IsScared ? 2.5f : 1.85f) * dt;
            anchor = position - orbit;
        }
        else
        {
            position = anchor + orbit;
            direction = new Vector3(-Mathf.Sin(angle) * radius, Mathf.Cos(vertical) * 1.022f, Mathf.Cos(angle) * radius);
        }

        if (IsPredator && world.Survey.Sanctuary(new Vector2(position.x, position.z) + world.WorldOffset, out var fromCenter))
        {
            Vector2 push = (fromCenter.sqrMagnitude > 0 ? fromCenter.normalized : Vector2.up) * 32.2f - fromCenter;
            direction = new Vector3(push.x, 0, push.y);
            position += direction;
            anchor = position - orbit;
        }
        float floor = world.SampleSurfaceHeight(position) + (IsPredator ? 2f : 1f);
        position.y = Mathf.Clamp(position.y, floor, -2f);
        if (player.Vehicle.IsInitialized)
        {
            position = player.Vehicle.AvoidHull(position, IsPredator ? 2.8f : 1.5f, out var away);
            if (away != Vector3.zero)
            {
                direction = away + Vector3.up * .32f;
                position += direction * (speed * dt);
                anchor = position - orbit;
            }
        }
        transform.position = position;
        Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = dt <= 0f ? desired : Quaternion.RotateTowards(transform.rotation, desired, 190f * dt);
        if (animator != null)
        {
            animator.SetBool("Walking", !idle);
            animator.speed = IsScared ? 2.5f : hunting || retreat ? 1.85f : 1f;
        }
    }
}

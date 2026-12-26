using UnityEngine;

public sealed class FishController : MonoBehaviour
{
    [SerializeField] private Animator animator;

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
        if (species != null)
            ApplyMotion(Time.deltaTime);
    }

    private void ApplyMotion(float dt)
    {
        Vector3 position = transform.position;
        bool retreat = Time.time < retreatUntil;
        Vector3 target = player.Swimmer.transform.position;
        Vector3 delta = target - position;
        float distance = delta.magnitude;
        bool nearby = species.ContactOxygenLoss > 0f && !IsScared && !retreat &&
                      distance < (IsPredator ? 18f : 1.15f) && player.InDanger;
        if (nearby && Physics.Raycast(position, delta.normalized, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
            nearby = hit.transform == player.Swimmer.transform;

        bool hunting = nearby && IsPredator;
        if (hunting)
            player.WarnShark();
        if (nearby && distance < (IsPredator ? 2.45f : 1.15f) && player.TryHit(species.ContactOxygenLoss, IsPredator))
        {
            retreatUntil = Time.time + 4f;
            retreat = true;
            hunting = false;
            scareCenter = target;
        }

        bool idle = !hunting && !retreat && !IsScared && Mathf.Sin(angle * 0.55f + phase) > 0.85f;
        angle += dt * speed / Mathf.Max(radius, 0.1f) * (idle ? 0.15f : 1f);
        float vertical = angle * 0.73f + phase;
        Vector3 orbit = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(vertical) * 1.4f, Mathf.Sin(angle) * radius);
        Vector3 direction;
        if (hunting || retreat || IsScared)
        {
            direction = hunting ? delta : position - scareCenter;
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

        float floor = world.SampleSurfaceHeight(position) + (IsPredator ? 2f : 1f);
        position.y = Mathf.Clamp(position.y, floor, -2f);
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

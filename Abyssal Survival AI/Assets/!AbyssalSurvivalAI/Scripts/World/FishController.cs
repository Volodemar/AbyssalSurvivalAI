using UnityEngine;

public sealed class FishController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private bool isPredator;

    private Vector3 anchor;
    private float speed;
    private float radius;
    private float phase;
    private float angle;
    private bool isInitialized;
    private Vector3 scareCenter;
    private float scaredUntil;

    public bool IsPredator => isPredator;
    public bool IsScared => Time.time < scaredUntil;

    public void Initialize(float movementSpeed, float swimRadius, float startPhase)
    {
        anchor = transform.position;
        speed = movementSpeed;
        radius = swimRadius;
        phase = startPhase;
        angle = startPhase;
        scaredUntil = 0f;
        if (animator != null)
            animator.SetBool("Walking", true);
        isInitialized = true;
        ApplyMotion(0f);
    }

    public bool ApplyScare(Vector3 center, float scareRadius, float duration)
    {
        if (!isPredator || Vector3.Distance(transform.position, center) > scareRadius)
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
        if (!isInitialized || radius <= 0f)
            return;

        ApplyMotion(Time.deltaTime);
    }

    private void ApplyMotion(float deltaTime)
    {
        bool idle = !IsScared && Mathf.Sin(angle * 0.55f + phase) > 0.85f;
        angle += deltaTime * speed / radius * (idle ? 0.15f : 1f);
        float verticalPhase = angle * 0.73f + phase;
        Vector3 orbitOffset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(verticalPhase) * 1.4f, Mathf.Sin(angle) * radius);
        Vector3 direction;
        if (IsScared)
        {
            direction = transform.position - scareCenter;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;
            direction.Normalize();
            transform.position += direction * speed * 2.5f * deltaTime;
            anchor = transform.position - orbitOffset;
        }
        else
        {
            transform.position = anchor + orbitOffset;
            direction = new Vector3(-Mathf.Sin(angle) * radius, Mathf.Cos(verticalPhase) * 0.73f * 1.4f, Mathf.Cos(angle) * radius);
        }

        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        if (animator != null)
        {
            animator.SetBool("Walking", !idle);
            animator.speed = IsScared ? 2.5f : 1f;
        }
    }
}

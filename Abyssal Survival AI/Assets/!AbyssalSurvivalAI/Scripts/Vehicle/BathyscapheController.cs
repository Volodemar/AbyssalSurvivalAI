using UnityEngine;

public sealed class BathyscapheController : MonoBehaviour
{
    [SerializeField] private Rigidbody body;
    [SerializeField] private WorldController world;
    [SerializeField] private float acceleration = 3.2f;
    [SerializeField] private float maximumSpeed = 4f;
    [SerializeField] private float turnAcceleration = 2.2f;
    [SerializeField] private float maximumTurnSpeed = 30f;
    [SerializeField] private float brakeAcceleration = 5.5f;
    [SerializeField] private float surfaceCenterY = -8f;
    [SerializeField] private float verticalAcceleration = 4f;
    [SerializeField] private float maximumVerticalSpeed = 3f;
    [SerializeField] private float autosaveInterval = 5f;

    [SerializeField] private Renderer outerHull;
    private BoxCollider hull;
    private bool highlighted;
    private MaterialPropertyBlock boarding;
    private static readonly int HullSpace = Shader.PropertyToID("_HullSpace");
    private static readonly int HullExtent = Shader.PropertyToID("_HullExtent");
    private float nextSaveTime;
    private float baseAcceleration;
    private float baseMaximumSpeed;
    private float baseTurnAcceleration;
    private float baseMaximumTurnSpeed;
    private float leftPower;
    private float rightPower;
    private bool manualDepth;

    public bool Piloted { get; set; }
    public float Cruise { get; private set; }
    public float TargetAltitude { get; private set; } = 6f;
    public float Altitude { get; private set; }
    public bool Following => !manualDepth;
    private bool isBraking;
    private bool hasVerticalModule;
    private float verticalInput;

    public bool IsInitialized { get; private set; }
    public Vector3 Velocity => body.linearVelocity;
    public float Yaw => body.rotation.eulerAngles.y;
    public float LeftPower => leftPower;
    public float RightPower => rightPower;
    public bool IsBraking => isBraking;
    public float Acceleration => acceleration;
    public float MaximumSpeed => maximumSpeed;
    public float TurnAcceleration => turnAcceleration;
    public float MaximumTurnSpeed => maximumTurnSpeed;
    public bool HasVerticalModule => hasVerticalModule;
    public float VerticalInput => verticalInput;

    public void Initialize()
    {
        hull = GetComponent<BoxCollider>();
        baseAcceleration = acceleration;
        baseMaximumSpeed = maximumSpeed;
        baseTurnAcceleration = turnAcceleration;
        baseMaximumTurnSpeed = maximumTurnSpeed;
        body.useGravity = false;
        body.linearDamping = 0f;
        body.angularDamping = 0f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (GameManager.Instance != null && GameManager.Instance.GameData.HasBathyscapheState)
        {
            body.position = GameManager.Instance.GameData.BathyscaphePosition;
            body.rotation = Quaternion.Euler(0f, GameManager.Instance.GameData.BathyscapheYaw, 0f);
            float safeY = FindSafeSpawnY(body.position, body.rotation.eulerAngles.y);
            if (body.position.y < safeY - 3f)
                body.position = new Vector3(body.position.x, safeY, body.position.z);
            var data = GameManager.Instance.GameData;
            SetCruise(data.Cruise);
            TargetAltitude = data.Altitude;
            manualDepth = data.ManualDepth;
        }
        else
        {
            float spawnY = FindSafeSpawnY(Vector3.zero, 0f);
            body.position = new Vector3(0f, spawnY, 0f);
            body.rotation = Quaternion.identity;
        }

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        isBraking = false;
        Altitude = body.position.y - BedHeight(body.position, body.rotation.eulerAngles.y);
        IsInitialized = true;
        nextSaveTime = Time.time + autosaveInterval;
    }

    public Vector3 AvoidHull(Vector3 point, float clearance, out Vector3 away)
    {
        away = Vector3.zero;
        if ((point - transform.position).sqrMagnitude > 144f)
            return point;
        Vector3 p = transform.InverseTransformPoint(point);
        Vector3 limits = hull.size * .5f + Vector3.one * clearance;
        Vector3 room = limits - new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z));
        if (room.x <= 0f || room.y <= 0f || room.z <= 0f)
            return point;
        int axis = room.y <= room.x && room.y <= room.z ? 1 : room.x <= room.z ? 0 : 2;
        float sign = Mathf.Sign(p[axis]);
        p[axis] = sign * limits[axis];
        away[axis] = sign;
        away = transform.TransformDirection(away);
        return transform.TransformPoint(p);
    }

    public void HighlightEntry(bool value)
    {
        if (highlighted == value || !outerHull)
            return;
        highlighted = value;
        if (value)
        {
            boarding ??= new MaterialPropertyBlock();
            boarding.SetColor("_EmissionColor", new Color(.035f, .18f, .16f));
        }
        outerHull.SetPropertyBlock(value ? boarding : null);
        Shader.SetGlobalFloat("_BoardFocus", value ? 1f : 0f);
    }

    public bool InSight(Transform eye)
    {
        return Physics.Raycast(eye.position, eye.forward, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore) &&
               hit.rigidbody == body;
    }

    public float DistanceToHull(Vector3 point)
    {
        return Vector3.Distance(point, hull.ClosestPoint(point));
    }

    private float FindSafeSpawnY(Vector3 center, float yaw) => BedHeight(center, yaw) + 6f;

    private float BedHeight(Vector3 center, float yaw)
    {
        if (world == null)
            return center.y;

        float highest = world.SampleSurfaceHeight(center);
        Vector3 half = hull.size * .5f;
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 offset = rotation * new Vector3(x * half.x, 0f, z * half.z);
                highest = Mathf.Max(highest, world.SampleSurfaceHeight(center + offset));
            }
        }
        return highest;
    }

    public void SetCruise(float power)
    {
        Cruise = Mathf.Clamp01(power);
        leftPower = rightPower = Cruise;
        isBraking = Cruise <= 0f;
    }

    public void SetSteering(bool left, float power)
    {
        leftPower = left ? Mathf.Clamp01(power) : Cruise;
        rightPower = left ? Cruise : Mathf.Clamp01(power);
        isBraking = false;
    }

    public void SteerByKeys(int direction)
    {
        leftPower = Mathf.Clamp01(Cruise + direction * .55f);
        rightPower = Mathf.Clamp01(Cruise - direction * .55f);
        isBraking = false;
    }

    public void ReleaseSteering()
    {
        SetCruise(Cruise);
        if (body)
            body.angularVelocity = Vector3.zero;
    }

    public void AdjustAltitude(int steps)
    {
        manualDepth = false;
        TargetAltitude = Mathf.Clamp(TargetAltitude + steps, 4f, 16f);
        SaveState();
    }

    public void Stop()
    {
        SetCruise(0f);
        ReleaseSteering();
        verticalInput = 0f;
        SaveState();
    }

    public void EndExpedition()
    {
        IsInitialized = false;
        Piloted = false;
        Stop();
    }

    public void SetModuleState(bool hasSpeedModule, bool hasTurnModule, bool boost)
    {
        acceleration = baseAcceleration * (hasSpeedModule ? 1.5f : 1f) * (boost ? 1.25f : 1f);
        maximumSpeed = baseMaximumSpeed * (hasSpeedModule ? 1.5f : 1f);
        turnAcceleration = baseTurnAcceleration * (hasTurnModule ? 1.5f : 1f);
        maximumTurnSpeed = baseMaximumTurnSpeed * (hasTurnModule ? 1.5f : 1f);
    }

    public void SetVerticalModule(bool enabled)
    {
        hasVerticalModule = enabled;
        if (!enabled)
        {
            manualDepth = false;
            verticalInput = 0f;
        }
    }

    public void SetVerticalInput(float value)
    {
        verticalInput = hasVerticalModule ? Mathf.Clamp(value, -1f, 1f) : 0f;
        if (verticalInput != 0f)
            manualDepth = true;
    }

    public void SaveState()
    {
        if (!IsInitialized || GameManager.Instance == null)
            return;

        GameManager.Instance.GameData.SetBathyscapheState(body.position, body.rotation.eulerAngles.y);
        GameManager.Instance.GameData.SetHelm(Cruise, TargetAltitude, manualDepth);
        GameManager.Instance.SaveService.Save();
        nextSaveTime = Time.time + autosaveInterval;
    }

    private void Update()
    {
        if (IsInitialized && Time.time >= nextSaveTime)
            SaveState();
    }

    private void LateUpdate()
    {
        if (!IsInitialized)
            return;
        Shader.SetGlobalMatrix(HullSpace, Matrix4x4.Translate(-hull.center) * transform.worldToLocalMatrix);
        Shader.SetGlobalVector(HullExtent, hull.size * .5f + new Vector3(.15f,.34f,.16f));
    }

    private void FixedUpdate()
    {
        if (!IsInitialized)
            return;

        float uprightYaw = body.rotation.eulerAngles.y;
        body.rotation = Quaternion.Euler(0f, uprightYaw, 0f);
        float dt = Time.fixedDeltaTime;
        float turn = leftPower - rightPower;
        float spin = Mathf.MoveTowards(body.angularVelocity.y, turn * maximumTurnSpeed * Mathf.Deg2Rad,
                                       turnAcceleration * dt);
        body.angularVelocity = Vector3.up * spin;

        Vector3 velocity = body.linearVelocity;
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        float speed = (leftPower + rightPower) * .5f * maximumSpeed;
        horizontal = Vector3.MoveTowards(horizontal, transform.forward * speed,
            (isBraking || speed < horizontal.magnitude ? brakeAcceleration : acceleration) * dt);
        velocity.x = horizontal.x;
        velocity.z = horizontal.z;
        if (horizontal.sqrMagnitude < .0001f)
            isBraking = false;

        Altitude = body.position.y - BedHeight(body.position, uprightYaw);
        float climb = Piloted ? VerticalSpeed(Altitude) : 0f;
        velocity.y = Mathf.MoveTowards(velocity.y, climb, verticalAcceleration * dt);
        if (body.position.y > surfaceCenterY)
        {
            body.position = new Vector3(body.position.x, surfaceCenterY, body.position.z);
            velocity.y = Mathf.Min(velocity.y, 0f);
        }

        body.linearVelocity = velocity;
    }

    private float VerticalSpeed(float clearance)
    {
        if (manualDepth)
            return verticalInput * maximumVerticalSpeed;
        return Mathf.Clamp((TargetAltitude - clearance) * .95f, -maximumVerticalSpeed, maximumVerticalSpeed);
    }

    private void OnEnable()
    {
        if (world != null)
            world.Recentered += OnWorldRecentered;
    }

    private void OnWorldRecentered(Vector3 localShift)
    {
        if (!IsInitialized)
            return;

        if (world.Observer != transform)
        {
            Vector3 targetPosition = body.position + localShift;
            body.position = targetPosition;
            transform.position = targetPosition;
        }
        SaveState();
    }

    private void OnDisable()
    {
        HighlightEntry(false);
        Shader.SetGlobalVector(HullExtent, Vector4.zero);
        if (world != null)
            world.Recentered -= OnWorldRecentered;
        SaveState();
    }
}

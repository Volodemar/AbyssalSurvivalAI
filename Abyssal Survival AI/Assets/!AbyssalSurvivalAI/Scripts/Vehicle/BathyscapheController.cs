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

    private Collider hull;
    private float nextSaveTime;
    private float baseAcceleration;
    private float baseMaximumSpeed;
    private float baseTurnAcceleration;
    private float baseMaximumTurnSpeed;
    private int leftMotorLevel;
    private int rightMotorLevel;
    private bool isBraking;
    private bool hasVerticalModule;
    private float verticalInput;

    public bool IsInitialized { get; private set; }
    public Vector3 Velocity => body.linearVelocity;
    public float Yaw => body.rotation.eulerAngles.y;
    public int LeftMotorLevel => leftMotorLevel;
    public int RightMotorLevel => rightMotorLevel;
    public bool IsBraking => isBraking;
    public float Acceleration => acceleration;
    public float MaximumSpeed => maximumSpeed;
    public float TurnAcceleration => turnAcceleration;
    public float MaximumTurnSpeed => maximumTurnSpeed;
    public bool HasVerticalModule => hasVerticalModule;
    public float VerticalInput => verticalInput;

    public void Initialize()
    {
        hull = GetComponent<Collider>();
        baseAcceleration = acceleration;
        baseMaximumSpeed = maximumSpeed;
        baseTurnAcceleration = turnAcceleration;
        baseMaximumTurnSpeed = maximumTurnSpeed;
        body.useGravity = false;
        body.linearDamping = 1.2f;
        body.angularDamping = 2.5f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (GameManager.Instance != null && GameManager.Instance.GameData.HasBathyscapheState)
        {
            body.position = GameManager.Instance.GameData.BathyscaphePosition;
            body.rotation = Quaternion.Euler(0f, GameManager.Instance.GameData.BathyscapheYaw, 0f);
            float safeY = FindSafeSpawnY(body.position, body.rotation.eulerAngles.y);
            if (body.position.y < safeY - 3f)
                body.position = new Vector3(body.position.x, safeY, body.position.z);
            leftMotorLevel = GameManager.Instance.GameData.LeftMotorLevel;
            rightMotorLevel = GameManager.Instance.GameData.RightMotorLevel;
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
        IsInitialized = true;
        nextSaveTime = Time.time + autosaveInterval;
    }

    public Vector3 AvoidHull(Vector3 point, float clearance, out Vector3 away)
    {
        away = Vector3.zero;
        if ((point - transform.position).sqrMagnitude > 144f)
            return point;
        Vector3 p = transform.InverseTransformPoint(point);
        Vector3 limits = ((BoxCollider)hull).size * .5f + Vector3.one * clearance;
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

    public float DistanceToHull(Vector3 point)
    {
        return Vector3.Distance(point, hull.ClosestPoint(point));
    }

    private float FindSafeSpawnY(Vector3 center, float yaw)
    {
        if (world == null)
            return center.y;

        float highest = world.SampleSurfaceHeight(center);
        float extentX = hull.bounds.size.x * 0.5f;
        float extentZ = hull.bounds.size.z * 0.5f;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 offset = Quaternion.Euler(0f, yaw, 0f) * new Vector3(x * extentX, 0f, z * extentZ);
                highest = Mathf.Max(highest, world.SampleSurfaceHeight(center + offset));
            }
        }
        return highest + 6f;
    }

    public void SetLeftMotorLevel(int level)
    {
        leftMotorLevel = Mathf.Clamp(level, 0, 2);
        isBraking = false;
        SaveState();
    }

    public void SetRightMotorLevel(int level)
    {
        rightMotorLevel = Mathf.Clamp(level, 0, 2);
        isBraking = false;
        SaveState();
    }

    public void Stop()
    {
        leftMotorLevel = 0;
        rightMotorLevel = 0;
        verticalInput = 0f;
        isBraking = true;
        SaveState();
    }

    public void SetModuleState(bool hasSpeedModule, bool hasTurnModule)
    {
        acceleration = baseAcceleration * (hasSpeedModule ? 1.5f : 1f);
        maximumSpeed = baseMaximumSpeed * (hasSpeedModule ? 1.5f : 1f);
        turnAcceleration = baseTurnAcceleration * (hasTurnModule ? 1.5f : 1f);
        maximumTurnSpeed = baseMaximumTurnSpeed * (hasTurnModule ? 1.5f : 1f);
    }

    public void SetVerticalModule(bool enabled)
    {
        hasVerticalModule = enabled;
        if (!enabled)
            verticalInput = 0f;
    }

    public void SetVerticalInput(float value)
    {
        verticalInput = hasVerticalModule ? Mathf.Clamp(value, -1f, 1f) : 0f;
    }

    public void SaveState()
    {
        if (!IsInitialized || GameManager.Instance == null)
            return;

        GameManager.Instance.GameData.SetBathyscapheState(body.position, body.rotation.eulerAngles.y);
        GameManager.Instance.GameData.SetMotorLevels(leftMotorLevel, rightMotorLevel);
        GameManager.Instance.SaveService.Save();
        nextSaveTime = Time.time + autosaveInterval;
    }

    private void Update()
    {
        if (IsInitialized && Time.time >= nextSaveTime)
            SaveState();
    }

    private void FixedUpdate()
    {
        if (!IsInitialized)
            return;

        float uprightYaw = body.rotation.eulerAngles.y;
        body.rotation = Quaternion.Euler(0f, uprightYaw, 0f);
        Vector3 stabilizedAngular = body.angularVelocity;
        stabilizedAngular.x = 0f;
        stabilizedAngular.z = 0f;
        body.angularVelocity = stabilizedAngular;

        float left = leftMotorLevel * 0.5f;
        float right = rightMotorLevel * 0.5f;
        float throttle = (left + right) * 0.5f;
        float turn = throttle > 0f ? (right - left) * 0.5f : 0f;

        body.AddForce(transform.forward * throttle * acceleration, ForceMode.Acceleration);
        body.AddTorque(Vector3.up * turn * turnAcceleration, ForceMode.Acceleration);
        body.AddForce(Vector3.up * verticalInput * verticalAcceleration, ForceMode.Acceleration);

        Vector3 velocity = body.linearVelocity;
        Vector3 angularVelocity = body.angularVelocity;
        if (isBraking)
        {
            float step = brakeAcceleration * Time.fixedDeltaTime;
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, step);
            angularVelocity = Vector3.MoveTowards(angularVelocity, Vector3.zero, step);
            isBraking = velocity != Vector3.zero || angularVelocity != Vector3.zero;
        }

        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
        if (horizontal.magnitude > maximumSpeed)
        {
            horizontal = horizontal.normalized * maximumSpeed;
            velocity.x = horizontal.x;
            velocity.z = horizontal.z;
        }

        velocity.y = Mathf.Clamp(velocity.y, -maximumVerticalSpeed, maximumVerticalSpeed);
        angularVelocity.y = Mathf.Clamp(angularVelocity.y, -maximumTurnSpeed * Mathf.Deg2Rad, maximumTurnSpeed * Mathf.Deg2Rad);
        body.angularVelocity = angularVelocity;

        if (body.position.y > surfaceCenterY)
        {
            body.position = new Vector3(body.position.x, surfaceCenterY, body.position.z);
            velocity.y = Mathf.Min(velocity.y, 0f);
        }

        body.linearVelocity = velocity;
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
        if (world != null)
            world.Recentered -= OnWorldRecentered;
        SaveState();
    }
}

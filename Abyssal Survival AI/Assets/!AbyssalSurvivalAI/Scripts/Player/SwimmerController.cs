using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class SwimmerController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float movementSpeed = 4f;
    [SerializeField] private float acceleration = 8f;
    [SerializeField] private float lookSensitivity = 0.08f;
    [SerializeField] private float surfaceY = -2f;

    [SerializeField] private float boostMultiplier = 1.6f;
    private SurvivalController survival;
    private CharacterController character;
    private Vector3 velocity;
    private float pitch;

    public bool IsInitialized { get; private set; }
    public float Yaw => transform.eulerAngles.y;
    public float Pitch => pitch;
    public Camera View => playerCamera;

    public void Initialize(SurvivalController owner)
    {
        survival = owner;
        character = GetComponent<CharacterController>();
        character.height = 1.7f;
        character.radius = 0.35f;
        character.center = Vector3.zero;
        character.slopeLimit = 45f;
        character.stepOffset = 0.3f;
        IsInitialized = true;
    }

    public void RestoreState(Vector3 position, float yaw, float cameraPitch)
    {
        character.enabled = false;
        transform.position = position;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        pitch = Mathf.Clamp(cameraPitch, -85f, 85f);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        velocity = Vector3.zero;
        character.enabled = true;
    }

    public void LookAtThreat(Vector3 position)
    {
        Vector3 direction = (position - playerCamera.transform.position).normalized;
        float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(-Mathf.Asin(direction.y) * Mathf.Rad2Deg, -85f, 85f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    private void Awake()
    {
        character = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (!IsInitialized || Time.timeScale == 0 || Keyboard.current == null || Mouse.current == null)
            return;

#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        Vector2 before = new Vector2(Yaw, pitch);
#endif
        Vector2 turn = DivePointer.SwimTurn(lookSensitivity);
        var keys = Keyboard.current;
        turn.x += ((keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0)) * 105f * Time.deltaTime;
        turn.y += ((keys.upArrowKey.isPressed ? 1 : 0) - (keys.downArrowKey.isPressed ? 1 : 0)) * 85f * Time.deltaTime;
        float yaw = transform.eulerAngles.y + turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -85f, 85f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

#if ABYSS_INPUT_TRACE && UNITY_WEBGL && !UNITY_EDITOR
        DivePointer.Record(turn, before, new Vector2(Yaw,
            Mathf.DeltaAngle(0f, playerCamera.transform.localEulerAngles.x)), Vector2.zero,
            flags: keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed ||
                   keys.upArrowKey.isPressed || keys.downArrowKey.isPressed ? 32 : 0);
#endif
        float horizontal = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
        float forward = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
        float vertical = (Keyboard.current.spaceKey.isPressed ? 1f : 0f) - ((Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed) ? 1f : 0f);
        Vector3 direction = playerCamera.transform.right * horizontal + playerCamera.transform.forward * forward + Vector3.up * vertical;
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        survival.Boosting = direction.sqrMagnitude > 0.01f && survival.Hunger > 0f &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        float speed = movementSpeed * (survival.Boosting ? boostMultiplier : 1f);
        velocity = Vector3.MoveTowards(velocity, direction * speed, acceleration * Time.deltaTime);
        character.Move(velocity * Time.deltaTime);
        if (transform.position.y > surfaceY)
        {
            Vector3 position = transform.position;
            position.y = surfaceY;
            transform.position = position;
            velocity.y = Mathf.Min(velocity.y, 0f);
        }
    }

    private void OnDisable()
    {
        if (survival != null)
            survival.Boosting = false;
        velocity = Vector3.zero;
    }
}

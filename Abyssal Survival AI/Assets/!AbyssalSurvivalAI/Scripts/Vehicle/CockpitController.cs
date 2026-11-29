using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CockpitController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private BathyscapheController bathyscaphe;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private float edgeSize = 0.04f;
    [SerializeField] private float cameraTurnSpeed = 20f;

    private CockpitControl[] controls;
    private CockpitControl hovered;
    private CockpitControl captured;
    private float cameraYaw;
    private float cameraPitch;
    private bool hasMousePosition;

    private void Awake()
    {
        controls = GetComponentsInChildren<CockpitControl>(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        UpdateStatus();
    }

    private void Update()
    {
        if (Mouse.current == null || playerCamera == null || bathyscaphe == null)
            return;

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        if (Mouse.current.delta.ReadValue().sqrMagnitude > 0f || (mousePosition.x > 0f && mousePosition.y > 0f))
            hasMousePosition = true;

        CockpitControl target = hasMousePosition ? FindControl(mousePosition) : null;
        SetHovered(target);
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            captured = target;
            if (captured != null)
                Activate(captured);
        }
        if (Mouse.current.leftButton.wasReleasedThisFrame)
            captured = null;
        if (Mouse.current.rightButton.wasPressedThisFrame)
            ResetView();

        UpdateCamera(mousePosition);
    }

    private CockpitControl FindControl(Vector2 mousePosition)
    {
        if (mousePosition.x < 0f || mousePosition.y < 0f || mousePosition.x > Screen.width || mousePosition.y > Screen.height)
            return null;

        Ray ray = playerCamera.ScreenPointToRay(mousePosition);
        CockpitControl closest = null;
        float closestDistance = float.MaxValue;
        foreach (CockpitControl control in controls)
        {
            RaycastHit hit;
            if (!control.GetComponent<Collider>().Raycast(ray, out hit, 8f))
                continue;

            Vector3 screen = playerCamera.WorldToScreenPoint(control.GetComponent<Collider>().bounds.center);
            float distance = (new Vector2(screen.x, screen.y) - mousePosition).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = control;
            }
        }
        return closest;
    }

    private void SetHovered(CockpitControl target)
    {
        if (hovered == target)
            return;

        if (hovered != null)
            hovered.SetHovered(false);
        hovered = target;
        if (hovered != null)
            hovered.SetHovered(true);
    }

    private void Activate(CockpitControl control)
    {
        if (control.ControlType == CockpitControlType.Stop)
        {
            bathyscaphe.Stop();
            control.PressStop();
            foreach (CockpitControl item in controls)
                item.SetLevel(0);
        }
        else
        {
            bool isLeft = control.ControlType == CockpitControlType.LeftMotor;
            int next = ((isLeft ? bathyscaphe.LeftMotorLevel : bathyscaphe.RightMotorLevel) + 1) % 3;
            if (isLeft)
                bathyscaphe.SetLeftMotorLevel(next);
            else
                bathyscaphe.SetRightMotorLevel(next);
            control.SetLevel(next);
        }

        UpdateStatus();
    }

    private void UpdateCamera(Vector2 mousePosition)
    {
        if (!hasMousePosition)
        {
            if (Keyboard.current == null)
                return;

            float horizontal = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
            float vertical = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
            cameraYaw += horizontal * cameraTurnSpeed * Time.deltaTime;
            cameraPitch -= vertical * cameraTurnSpeed * Time.deltaTime;
        }
        else
        {
            Vector2 normalized = new Vector2(mousePosition.x / Screen.width, mousePosition.y / Screen.height);
            if (normalized.x <= edgeSize)
                cameraYaw -= cameraTurnSpeed * Time.deltaTime;
            else if (normalized.x >= 1f - edgeSize)
                cameraYaw += cameraTurnSpeed * Time.deltaTime;

            if (normalized.y <= edgeSize)
                cameraPitch += cameraTurnSpeed * Time.deltaTime;
            else if (normalized.y >= 1f - edgeSize)
                cameraPitch -= cameraTurnSpeed * Time.deltaTime;
        }

        cameraYaw = Mathf.Clamp(cameraYaw, -70f, 70f);
        cameraPitch = Mathf.Clamp(cameraPitch, -40f, 40f);
        playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
    }

    private void UpdateStatus()
    {
        if (statusText != null)
            statusText.text = $"LEFT {bathyscaphe.LeftMotorLevel}   RIGHT {bathyscaphe.RightMotorLevel}\nКЛИК — ПОЗИЦИЯ 0 / 1 / 2   STOP — ТОРМОЖЕНИЕ   ПКМ — ВЗГЛЯД ВПЕРЕД";
    }

    public void ResetView()
    {
        cameraYaw = 0f;
        cameraPitch = 0f;
    }

    private void OnDisable()
    {
        SetHovered(null);
        captured = null;
    }
}
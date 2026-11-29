using UnityEngine;
using UnityEngine.EventSystems;

public sealed class VerticalControlButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private ModuleController controller;
    [SerializeField] private float direction;

    public void OnPointerDown(PointerEventData eventData)
    {
        controller.SetVerticalInput(direction);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        controller.SetVerticalInput(0f);
    }

    private void OnDisable()
    {
        if (controller != null)
            controller.SetVerticalInput(0f);
    }
}

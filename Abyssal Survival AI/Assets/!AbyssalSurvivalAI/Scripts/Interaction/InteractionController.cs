using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class InteractionController : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Camera swimmerCamera;
    [SerializeField] private TMP_Text interactionText;
    [SerializeField] private ModuleController modules;
    [SerializeField] private float interactionDistance = 6f;

    public ResourceCollectible CurrentTarget { get; private set; }
    public ModuleSlot CurrentModule { get; private set; }

    public bool CollectCurrent()
    {
        if (CurrentTarget == null || CurrentTarget.IsCollected)
            return false;

        ResourceCollectible target = CurrentTarget;
        if (!player.Survival.TryAddResource(target.ResourceType, target.Amount, target.ResourceId))
            return false;
        if (!target.Collect())
            return false;

        player.SaveState();
        player.Feedback.Reward(target.ResourceType == ResourceType.Chest
            ? "Монеты   +" + target.Amount : "Биомасса   +" + target.Amount);
        SetTarget(null, null);
        return true;
    }

    private void Update()
    {
        if (player == null || !player.IsInitialized || player.InputBlocked || !player.IsSwimming)
        {
            SetTarget(null, null);
            return;
        }

        Ray ray = swimmerCamera.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));
        ResourceCollectible target = null;
        ModuleSlot module = null;
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, ~0, QueryTriggerInteraction.Collide))
        {
            target = hit.collider.GetComponentInParent<ResourceCollectible>();
            if (target && target.IsCollected)
                target = null;
            if (target == null)
                module = hit.collider.GetComponentInParent<ModuleSlot>();
        }
        SetTarget(target, module);

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (CurrentTarget != null)
                CollectCurrent();
            else if (CurrentModule != null)
                modules.OpenPurchase(CurrentModule);
        }
    }

    private void SetTarget(ResourceCollectible target, ModuleSlot module)
    {
        if (CurrentTarget == target && CurrentModule == module)
            return;

        if (CurrentTarget != null)
            CurrentTarget.SetHovered(false);
        if (CurrentModule != null)
            CurrentModule.SetHovered(false);
        CurrentTarget = target;
        CurrentModule = module;
        if (CurrentTarget != null)
            CurrentTarget.SetHovered(true);
        if (CurrentModule != null)
            CurrentModule.SetHovered(true);

        if (interactionText == null)
            return;

        interactionText.gameObject.SetActive(CurrentTarget != null || CurrentModule != null);
        if (CurrentTarget != null)
        {
            string label = CurrentTarget.ResourceType == ResourceType.Chest ? "Открыть сундук" : CurrentTarget.ResourceType == ResourceType.Fish ? "Поймать рыбу" : "Собрать растение";
            string resource = CurrentTarget.ResourceType == ResourceType.Chest ? " монет" : " биомассы";
            interactionText.text = "[E]  " + label + " +" + CurrentTarget.Amount + resource;
        }
        else if (CurrentModule != null)
            interactionText.text = "[E]  " + CurrentModule.Definition.DisplayName;
    }

    private void OnDisable()
    {
        SetTarget(null, null);
    }
}

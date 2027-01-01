using UnityEngine;
using UnityEngine.InputSystem;

public sealed class InteractionController : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Camera swimmerCamera;
    [SerializeField] private ModuleController modules;
    [SerializeField] private float interactionDistance = 6f;

    private readonly RaycastHit[] hits = new RaycastHit[32];
    private readonly Collider[] containing = new Collider[16];
    public ResourceCollectible CurrentTarget { get; private set; }
    public ModuleSlot CurrentModule { get; private set; }

    public bool CollectCurrent()
    {
        if (CurrentTarget == null || CurrentTarget.IsCollected)
            return false;

        ResourceCollectible target = CurrentTarget;
        if (player.InputBlocked || !player.IsSwimming || player.Shopping || player.GameOver)
            return false;
        if (target.OpenChest())
        {
            player.Feedback.Click();
            player.SaveState();
            return true;
        }
        if (!target.CanTake || !player.Survival.TryAddResource(target.ResourceType, target.Amount, target.ResourceId))
            return false;
        if (!target.Collect())
            return false;

        player.SaveState();
        player.Feedback.Reward(target.RewardLabel);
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
        Aim(ray);

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (CurrentTarget != null)
                CollectCurrent();
            else if (CurrentModule != null)
                modules.OpenPurchase(CurrentModule);
        }
    }

    private void Aim(Ray ray)
    {
        ResourceCollectible target = null;
        ModuleSlot module = null;
        ResourceCollectible plant = null;
        float plantDistance = float.PositiveInfinity;
        float limit = interactionDistance;
        int count = Physics.RaycastNonAlloc(ray, hits, limit, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.distance > limit)
                continue;
            var resource = hit.collider.GetComponentInParent<ResourceCollectible>();
            if (resource && resource.IsCollected)
                resource = null;
            if (resource && resource.ResourceType == ResourceType.Plant && hit.collider.isTrigger)
            {
                if (hit.distance < plantDistance)
                {
                    plant = resource;
                    plantDistance = hit.distance;
                }
                continue;
            }
            var slot = hit.collider.GetComponent<ModuleSlot>();
            if (slot && (slot.IsPurchased || slot.Definition.Interior))
                slot = null;
            if (!resource && !slot && hit.collider.isTrigger)
                continue;
            module = slot;
            target = resource;
            limit = hit.distance;
        }

        if (plant && plantDistance <= limit && !module && (!target || target.ResourceType == ResourceType.Fish))
            target = plant;

        if (!target && !module)
        {
            int inside = Physics.OverlapSphereNonAlloc(ray.origin, .04f, containing, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < inside; i++)
            {
                if (!containing[i].TryGetComponent<ResourceCollectible>(out var item) || item.IsCollected)
                    continue;
                Vector3 toCenter = containing[i].bounds.center - ray.origin;
                if (toCenter.sqrMagnitude > .04f && Vector3.Dot(ray.direction, toCenter.normalized) < .45f)
                    continue;
                if (Physics.Linecast(ray.origin, containing[i].bounds.center, out var obstruction, ~0,
                        QueryTriggerInteraction.Ignore) && obstruction.collider.GetComponentInParent<ResourceCollectible>() != item)
                    continue;
                target = item;
                break;
            }
        }
        if (!target && !module)
        {
            count = Physics.SphereCastNonAlloc(ray, .13f, hits, limit, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= limit || !hit.collider.TryGetComponent<ResourceCollectible>(out var item) ||
                    item.IsCollected || (hit.point - ray.origin).sqrMagnitude > interactionDistance * interactionDistance)
                    continue;
                if (Physics.Linecast(ray.origin, hit.point, out var block, ~0, QueryTriggerInteraction.Ignore) &&
                    block.collider.GetComponentInParent<ResourceCollectible>() != item)
                    continue;
                target = item;
                limit = hit.distance;
            }
        }
        SetTarget(target, module);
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
    }

    private void OnDisable()
    {
        SetTarget(null, null);
    }
}

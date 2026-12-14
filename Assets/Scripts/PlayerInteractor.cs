using UnityEngine;
using UnityEngine.InputSystem;

// Looks at what the camera points at, shows the HUD prompt,
// and calls Interact() on the IInteractable when E is pressed.
[RequireComponent(typeof(PlayerMovement))]
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField, Min(0.5f)] private float reach = 3f;

    private PlayerMovement movement;
    private Transform view;
    private InteractionHud hud;
    private readonly Collider[] overlaps = new Collider[16];
    private readonly RaycastHit[] hits = new RaycastHit[32];

    public PlayerMovement Movement => movement;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        view = GetComponentInChildren<Camera>().transform;
        hud = new InteractionHud();
    }

    private void OnDestroy() => hud?.Destroy();

    private void Update()
    {
        bool active = Cursor.lockState == CursorLockMode.Locked;
        hud.SetVisible(active);
        if (!active) return;

        IInteractable target = movement.IsSitting ? null : FindTarget();
        hud.Show(movement.IsSitting ? "Stand up" : target?.Prompt);

        var keys = Keyboard.current;
        if (keys == null || !keys.eKey.wasPressedThisFrame) return;

        if (movement.IsSitting)
            movement.StandUp();
        else
            target?.Interact(this);
    }

    // Nearest interactable along the ray, unless a visible surface is in front of it.
    // Colliders without a Renderer (the invisible walls around the room) do not block the ray,
    // so objects mounted on the walls (e.g. the projector screen switch) can still be used.
    private IInteractable FindTarget()
    {
        int count = Physics.RaycastNonAlloc(view.position, view.forward, hits, reach, ~0, QueryTriggerInteraction.Collide);

        IInteractable nearest = null;
        float nearestDistance = float.MaxValue;
        float blockDistance = float.MaxValue;
        Vector3 blockPoint = Vector3.zero;
        for (int i = 0; i < count; i++)
        {
            Collider col = hits[i].collider;
            float distance = hits[i].distance;
            var interactable = col.GetComponentInParent<IInteractable>();
            if (interactable != null)
            {
                if (distance < nearestDistance) { nearest = interactable; nearestDistance = distance; }
            }
            else if (!col.isTrigger && col.GetComponent<Renderer>() != null && distance < blockDistance)
            {
                blockDistance = distance;
                blockPoint = hits[i].point;
            }
        }

        if (nearest != null && nearestDistance <= blockDistance) return nearest;
        if (blockDistance == float.MaxValue) return null;

        // The ray stopped on a solid mesh (e.g. a chair's MeshCollider) without passing an interaction
        // trigger first: accept any trigger that contains the hit point.
        int found = Physics.OverlapSphereNonAlloc(blockPoint, 0.05f, overlaps, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < found; i++)
        {
            var nearby = overlaps[i].GetComponentInParent<IInteractable>();
            if (nearby != null) return nearby;
        }
        return null;
    }
}

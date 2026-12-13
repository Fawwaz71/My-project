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

    private IInteractable FindTarget()
    {
        if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Collide))
            return null;

        var direct = hit.collider.GetComponentInParent<IInteractable>();
        if (direct != null) return direct;

        // The ray stopped on a solid mesh (e.g. a chair's MeshCollider) without passing an interaction
        // trigger first: accept any trigger that contains the hit point.
        int count = Physics.OverlapSphereNonAlloc(hit.point, 0.05f, overlaps, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            var nearby = overlaps[i].GetComponentInParent<IInteractable>();
            if (nearby != null) return nearby;
        }
        return null;
    }
}

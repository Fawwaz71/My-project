using UnityEngine;

// Put this on an empty GameObject placed on a chair's seat surface.
// To add a seat by hand: duplicate an existing Seat and move it onto another chair.
[RequireComponent(typeof(BoxCollider))]
public class SeatInteractable : MonoBehaviour, IInteractable
{
    public string Prompt => "Sit down";

    public void Interact(PlayerInteractor interactor) => interactor.Movement.SitAt(transform);

    public void ConfigureCollider()
    {
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.15f, 0f);
        box.size = new Vector3(0.45f, 0.3f, 0.45f);
    }

    private void Reset() => ConfigureCollider();

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, transform.forward * 0.4f); // the way the player faces when seated
        var box = GetComponent<BoxCollider>();
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }
}

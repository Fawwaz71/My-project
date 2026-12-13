// Implement this on any object the player can use with the E key.
// The object needs a Collider so PlayerInteractor's raycast can hit it.
public interface IInteractable
{
    string Prompt { get; }
    void Interact(PlayerInteractor interactor);
}

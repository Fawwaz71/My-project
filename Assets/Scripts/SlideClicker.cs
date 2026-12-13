using UnityEngine;

// "Next slide" interaction for the projector, e.g. on the lecturer's keyboard.
// Shows no prompt (and does nothing) while the projector is off. Needs a trigger Collider.
public class SlideClicker : MonoBehaviour, IInteractable
{
    [SerializeField] private ProjectorController projector;

    private bool Usable => projector != null && projector.IsOn && projector.SlideCount > 1;

    public string Prompt => Usable ? $"Next slide ({projector.CurrentSlide + 1}/{projector.SlideCount})" : null;

    public void Interact(PlayerInteractor interactor)
    {
        if (Usable) projector.NextSlide();
    }
}

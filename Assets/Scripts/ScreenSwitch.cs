using UnityEngine;

// Wall switch for the projector screen, used with E through PlayerInteractor. Needs a trigger Collider.
public class ScreenSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private ProjectorScreen screen;

    public string Prompt => screen == null ? null : screen.IsLowered ? "Raise screen" : "Lower screen";

    public void Interact(PlayerInteractor interactor)
    {
        if (screen != null) screen.Toggle();
    }
}

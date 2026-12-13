using UnityEngine;

// Toggled with E through PlayerInteractor. Needs a Collider (the switch Cube has a BoxCollider).
public class RoomLightSwitch : MonoBehaviour, IInteractable
{
    [SerializeField] private Light[] roomLights;

    public string Prompt => LightsOn ? "Turn off lights" : "Turn on lights";

    private bool LightsOn => roomLights.Length > 0 && roomLights[0] != null && roomLights[0].enabled;

    public void Interact(PlayerInteractor interactor)
    {
        foreach (Light light in roomLights)
        {
            if (light != null)
                light.enabled = !light.enabled;
        }
    }
}

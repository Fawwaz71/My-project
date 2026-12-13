using UnityEngine;

// Lecturer PC monitor, toggled with E through PlayerInteractor (needs a trigger Collider on this object).
// Swaps one material slot of the screen renderer between an off material (black, no emission)
// and an on material (desktop wallpaper with emission). An optional dim light makes the screen
// light up the desk while it is on.
// Built by Tools > Classroom > Setup Projector & Monitor.
public class MonitorController : MonoBehaviour, IInteractable
{
    [SerializeField] private Renderer screen;
    [Tooltip("Which material slot of the screen renderer is the display.")]
    [SerializeField, Min(0)] private int materialIndex;
    [SerializeField] private Material offMaterial;
    [SerializeField] private Material onMaterial;
    [SerializeField] private Light screenGlow;
    [SerializeField] private bool startOn;

    private bool isOn;

    public bool IsOn => isOn;

    public string Prompt => isOn ? "Turn off monitor" : "Turn on monitor";

    public void Interact(PlayerInteractor interactor) => SetOn(!isOn);

    private void Awake()
    {
        isOn = startOn;
        Apply();
    }

    public void SetOn(bool on)
    {
        isOn = on;
        Apply();
    }

    // Pushes the current state to the screen. Also used by the setup menu in edit mode.
    public void Apply()
    {
        if (screen != null)
        {
            Material[] materials = screen.sharedMaterials;
            if (materialIndex < materials.Length)
            {
                materials[materialIndex] = isOn ? onMaterial : offMaterial;
                screen.sharedMaterials = materials;
            }
        }

        if (screenGlow != null)
            screenGlow.enabled = isOn;
    }
}

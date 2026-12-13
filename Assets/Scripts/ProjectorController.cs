using UnityEngine;
using UnityEngine.InputSystem;

// Ceiling projector, toggled with E through PlayerInteractor (needs a trigger Collider on this object).
// On: a Spot Light uses the current slide as its cookie so the slide appears on the board,
// the lens and indicator glow and the beam cone shows. Off: all of it is disabled.
// While it is on, Right Arrow / Page Down shows the next slide and Left Arrow / Page Up the previous one;
// a SlideClicker (on the lecturer keyboard) also shows the next slide.
// Built by Tools > Classroom > Setup Projector & Monitor.
public class ProjectorController : MonoBehaviour, IInteractable
{
    [SerializeField] private Light projectorLight;
    [SerializeField] private Renderer beam;
    [Tooltip("Lens glow and indicator LED: active only while the projector is on.")]
    [SerializeField] private GameObject[] glowParts = new GameObject[0];
    [Tooltip("Spot light cookies, one per slide (made from Assets/Textures/Slides by the setup menu).")]
    [SerializeField] private Texture[] slideCookies = new Texture[0];
    [Tooltip("Beam colour per slide, same order as Slide Cookies. Optional.")]
    [SerializeField] private Color[] slideTints = new Color[0];
    [SerializeField] private bool startOn;

    private static readonly int TintId = Shader.PropertyToID("_Tint");

    private bool isOn;
    private int slide;
    private MaterialPropertyBlock beamProperties;

    public bool IsOn => isOn;
    public int SlideCount => slideCookies != null ? slideCookies.Length : 0;
    public int CurrentSlide => slide;

    public string Prompt => isOn ? "Turn off projector" : "Turn on projector";

    public void Interact(PlayerInteractor interactor) => SetOn(!isOn);

    private void Awake()
    {
        isOn = startOn;
        Apply();
    }

    private void Update()
    {
        if (!isOn || SlideCount < 2 || Cursor.lockState != CursorLockMode.Locked) return;

        var keys = Keyboard.current;
        if (keys == null) return;

        if (keys.rightArrowKey.wasPressedThisFrame || keys.pageDownKey.wasPressedThisFrame)
            NextSlide();
        else if (keys.leftArrowKey.wasPressedThisFrame || keys.pageUpKey.wasPressedThisFrame)
            PreviousSlide();
    }

    public void SetOn(bool on)
    {
        isOn = on;
        Apply();
    }

    public void NextSlide() => ShowSlide(slide + 1);

    public void PreviousSlide() => ShowSlide(slide - 1);

    public void ShowSlide(int index)
    {
        if (SlideCount == 0) return;
        slide = (int)Mathf.Repeat(index, SlideCount);
        Apply();
    }

    // Pushes the current state to the light, beam and glow objects. Also used by the setup menu in edit mode.
    public void Apply()
    {
        if (projectorLight != null)
        {
            projectorLight.enabled = isOn;
            if (SlideCount > 0) projectorLight.cookie = slideCookies[slide];
        }

        if (beam != null)
        {
            beam.enabled = isOn;
            if (slideTints != null && slide < slideTints.Length)
            {
                beamProperties ??= new MaterialPropertyBlock();
                beam.GetPropertyBlock(beamProperties);
                beamProperties.SetColor(TintId, slideTints[slide]);
                beam.SetPropertyBlock(beamProperties);
            }
        }

        foreach (GameObject part in glowParts)
        {
            if (part != null && part.activeSelf != isOn)
                part.SetActive(isOn);
        }
    }
}

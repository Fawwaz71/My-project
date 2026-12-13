using UnityEngine;
using UnityEngine.InputSystem;

public class FlyPlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float sprintMultiplier = 2f;
    [SerializeField] private float lookSensitivity = 0.12f;
    [SerializeField] private float interactionDistance = 3f;

    private Transform playerCamera;
    private float cameraPitch;
    private RoomLightSwitch lookedAtSwitch;
    private DayNightCycle dayNightCycle;
    private bool controlsPanelVisible;
    private GUIStyle panelStyle;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle toggleStyle;
    private GUIStyle buttonStyle;

    private void Awake()
    {
        Camera cameraComponent = GetComponentInChildren<Camera>();
        if (cameraComponent == null)
        {
            Debug.LogError("FlyPlayerController requires a Camera on this object or a child.", this);
            enabled = false;
            return;
        }

        playerCamera = cameraComponent.transform;
        dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        if (dayNightCycle == null)
        {
            Debug.LogError("FlyPlayerController requires a DayNightCycle for lighting controls.", this);
        }

        cameraPitch = playerCamera.localEulerAngles.x;
        if (cameraPitch > 180f)
        {
            cameraPitch -= 360f;
        }
    }

    private void OnEnable()
    {
        controlsPanelVisible = false;
        LockCursor();
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (playerCamera == null || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.tabKey.wasPressedThisFrame)
        {
            SetControlsPanelVisible(!controlsPanelVisible);
        }

        if (controlsPanelVisible)
        {
            lookedAtSwitch = null;
            return;
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            LookAround();
            Move();
            CheckInteraction();
        }
        else
        {
            lookedAtSwitch = null;
        }
    }

    private void LookAround()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * lookSensitivity;
        transform.Rotate(Vector3.up, mouseDelta.x, Space.World);

        cameraPitch = Mathf.Clamp(cameraPitch - mouseDelta.y, -89f, 89f);
        playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void Move()
    {
        Keyboard keyboard = Keyboard.current;
        Vector3 input = Vector3.zero;

        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.z += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.z -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
        if (keyboard.spaceKey.isPressed) input.y += 1f;
        if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) input.y -= 1f;

        if (input.sqrMagnitude > 1f)
        {
            input.Normalize();
        }

        float speed = moveSpeed;
        if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
        {
            speed *= sprintMultiplier;
        }

        Vector3 direction = transform.forward * input.z +
                            transform.right * input.x +
                            Vector3.up * input.y;
        transform.position += direction * (speed * Time.deltaTime);
    }

    private void CheckInteraction()
    {
        lookedAtSwitch = null;
        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
        {
            lookedAtSwitch = hit.collider.GetComponentInParent<RoomLightSwitch>();
        }

        if (lookedAtSwitch != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            lookedAtSwitch.Toggle();
        }
    }

    private void OnGUI()
    {
        EnsureGuiStyles();

        if (controlsPanelVisible)
        {
            DrawLightingControls();
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            GUI.Label(new Rect(Screen.width * 0.5f - 3f, Screen.height * 0.5f - 10f, 20f, 20f), "+");
        }

        if (Cursor.lockState == CursorLockMode.Locked && lookedAtSwitch != null)
        {
            GUI.Label(new Rect(Screen.width * 0.5f - 85f, Screen.height - 70f, 220f, 30f),
                lookedAtSwitch.IsOn ? "E - Turn room light OFF" : "E - Turn room light ON");
        }
    }

    private void DrawLightingControls()
    {
        Rect panel = new Rect((Screen.width - 560f) * 0.5f, (Screen.height - 440f) * 0.5f, 560f, 440f);
        GUI.Box(panel, string.Empty, panelStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 16f, panel.width - 48f, 40f),
            "Day / Night Controls", titleStyle);
        if (dayNightCycle == null)
        {
            GUI.Label(new Rect(panel.x + 24f, panel.y + 68f, panel.width - 48f, 32f),
                "DayNightCycle is not available.", labelStyle);
            return;
        }

        GUI.Label(new Rect(panel.x + 24f, panel.y + 68f, panel.width - 48f, 32f),
            "Press Tab or Esc to close this panel.", labelStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 110f, panel.width - 48f, 32f),
            $"Simulation time: {FormatTime(dayNightCycle.TimeOfDay)}", labelStyle);

        GUI.enabled = !dayNightCycle.IsSynchronizedToLocalTime;
        float selectedTime = GUI.HorizontalSlider(
            new Rect(panel.x + 24f, panel.y + 148f, panel.width - 48f, 28f),
            dayNightCycle.TimeOfDay,
            0f,
            1f);
        if (Mathf.Abs(selectedTime - dayNightCycle.TimeOfDay) > 0.0001f)
        {
            dayNightCycle.SetPaused(true);
            dayNightCycle.SetTimeOfDay(selectedTime);
        }

        bool paused = GUI.Toggle(
            new Rect(panel.x + 24f, panel.y + 196f, panel.width - 48f, 32f),
            dayNightCycle.IsPaused,
            "Pause simulation",
            toggleStyle);
        if (paused != dayNightCycle.IsPaused)
        {
            dayNightCycle.SetPaused(paused);
        }
        GUI.enabled = true;

        bool syncToLocalTime = GUI.Toggle(
            new Rect(panel.x + 24f, panel.y + 240f, panel.width - 48f, 32f),
            dayNightCycle.IsSynchronizedToLocalTime,
            "Sync sun to local time",
            toggleStyle);
        if (syncToLocalTime != dayNightCycle.IsSynchronizedToLocalTime)
        {
            dayNightCycle.SetSynchronizedToLocalTime(syncToLocalTime);
        }

        bool shadowsEnabled = GUI.Toggle(
            new Rect(panel.x + 24f, panel.y + 284f, panel.width - 48f, 32f),
            dayNightCycle.SunShadowsEnabled,
            "Sun shadows (room lamps stay shadowless)",
            toggleStyle);
        if (shadowsEnabled != dayNightCycle.SunShadowsEnabled)
        {
            dayNightCycle.SetSunShadowsEnabled(shadowsEnabled);
        }

        if (GUI.Button(new Rect(panel.x + 24f, panel.y + 360f, panel.width - 48f, 48f),
            "Close controls",
            buttonStyle))
        {
            SetControlsPanelVisible(false);
        }
    }

    private void EnsureGuiStyles()
    {
        if (panelStyle != null)
        {
            return;
        }

        panelStyle = new GUIStyle(GUI.skin.box);
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 24,
            fontStyle = FontStyle.Bold
        };
        labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 20
        };
        toggleStyle = new GUIStyle(GUI.skin.toggle)
        {
            fontSize = 20
        };
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 20
        };
    }

    private static string FormatTime(float normalizedTime)
    {
        int totalMinutes = Mathf.FloorToInt(Mathf.Repeat(normalizedTime, 1f) * 1440f);
        return $"{totalMinutes / 60:00}:{totalMinutes % 60:00}";
    }

    private void SetControlsPanelVisible(bool visible)
    {
        controlsPanelVisible = visible;
        if (visible)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            LockCursor();
        }
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}

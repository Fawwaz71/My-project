using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float flySpeed = 6f;
    [SerializeField] private float mouseSensitivity = 0.12f;

    private CharacterController controller;
    private bool flying;
    private float pitch;
    private float fallSpeed;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys == null || mouse == null || view == null) return;

        if (keys.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;

        if (mouse.leftButton.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.Locked;

        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(0f, look.x, 0f);
        pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        if (keys.fKey.wasPressedThisFrame)
        {
            flying = !flying;
            fallSpeed = 0f;
        }

        float x = keys.dKey.ReadValue() - keys.aKey.ReadValue();
        float z = keys.wKey.ReadValue() - keys.sKey.ReadValue();
        Vector3 direction = transform.right * x + transform.forward * z;

        if (flying)
        {
            float up = keys.spaceKey.ReadValue() - keys.leftCtrlKey.ReadValue();
            direction += Vector3.up * up;
            controller.Move(Vector3.ClampMagnitude(direction, 1f) * flySpeed * Time.deltaTime);
            return;
        }

        fallSpeed = controller.isGrounded ? -2f : fallSpeed + Physics.gravity.y * Time.deltaTime;
        Vector3 velocity = Vector3.ClampMagnitude(direction, 1f) * walkSpeed;
        velocity.y = fallSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}
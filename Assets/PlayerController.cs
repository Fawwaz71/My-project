using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    public float walkSpeed = 6f;
    public float flySpeed = 10f;
    public float jumpSpeed = 6.5f;
    public float groundCheckDistance = 1.1f;
    public LayerMask groundMask = ~0;
    public Transform cameraTransform;
    public float mouseSensitivity = 0.1f;
    public Key toggleFlyKey = Key.F;

    private Rigidbody rb;
    private float yaw, pitch;
    private bool isFlying;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        // No friction, so you don't stick to walls
        PhysicsMaterial slippery = new PhysicsMaterial();
        slippery.dynamicFriction = 0f;
        slippery.staticFriction = 0f;
        slippery.frictionCombine = PhysicsMaterialCombine.Minimum;
        GetComponent<CapsuleCollider>().material = slippery;

        if (cameraTransform == null) cameraTransform = Camera.main.transform;
        yaw = cameraTransform.eulerAngles.y;
        pitch = Mathf.DeltaAngle(0f, cameraTransform.eulerAngles.x);
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Look
        Vector2 mouse = Mouse.current.delta.ReadValue() * mouseSensitivity;
        yaw += mouse.x;
        pitch = Mathf.Clamp(pitch - mouse.y, -85f, 85f);
        cameraTransform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // Toggle fly
        if (Keyboard.current[toggleFlyKey].wasPressedThisFrame) ToggleFly();

        // Jump
        bool grounded = Physics.Raycast(transform.position, Vector3.down,
            groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);

        if (!isFlying && grounded && InputSystem.actions["Jump"].WasPressedThisFrame())
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpSpeed, rb.linearVelocity.z);
    }

    void FixedUpdate()
    {
        Vector2 input = InputSystem.actions["Move"].ReadValue<Vector2>();
        Vector3 move = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

        if (isFlying)
        {
            // Q = up, E = down
            if (Keyboard.current.qKey.isPressed) move.y += 1f;
            if (Keyboard.current.eKey.isPressed) move.y -= 1f;
            rb.linearVelocity = Vector3.ClampMagnitude(move, 1f) * flySpeed;
        }
        else
        {
            Vector3 velocity = Vector3.ClampMagnitude(move, 1f) * walkSpeed;
            velocity.y = rb.linearVelocity.y;
            rb.linearVelocity = velocity;
        }
    }

    void ToggleFly()
    {
        isFlying = !isFlying;
        rb.useGravity = !isFlying;
        rb.linearVelocity = Vector3.zero;

        // Pass through walls while flying
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = !isFlying;
    }
}
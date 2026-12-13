using UnityEngine;
using UnityEngine.InputSystem;

public class RoomLightSwitch : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Light roomLight;
    [SerializeField, Min(0.1f)] private float interactionDistance = 2f;

    private void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || !keys.eKey.wasPressedThisFrame) return;
        if (player == null || roomLight == null) return;

        Vector3 offset = player.position - transform.position;
        if (offset.sqrMagnitude <= interactionDistance * interactionDistance)
            roomLight.enabled = !roomLight.enabled;
    }
}
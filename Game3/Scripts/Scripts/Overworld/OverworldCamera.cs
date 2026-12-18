using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person orbit camera for the overworld. Moving the mouse orbits around the
/// player, and the camera pulls in closer when a wall or hill is in the way.
/// Press Escape to unlock the mouse cursor.
/// </summary>
public class OverworldCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;                                   // what to follow (the player)
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);   // look at roughly head height, not the feet

    [Header("Orbit Settings")]
    public float distance = 6f;            // how far behind the player the camera sits
    public float mouseSensitivity = 0.15f;
    public float minPitch = 5f;            // lowest the camera can look (degrees)
    public float maxPitch = 65f;           // highest the camera can look (degrees)

    [Header("Collision")]
    public LayerMask collisionMask = ~0;   // which layers block the camera
    public float collisionBuffer = 0.4f;   // radius of the sphere used to test for walls

    private float yaw;          // left/right orbit angle
    private float pitch = 20f;  // up/down orbit angle

    void Start()
    {
        // Hide and lock the mouse so it can be used to look around
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // LateUpdate runs after the player has moved this frame, so the camera never lags a frame behind
    void LateUpdate()
    {
        if (target == null) return;

        // Escape frees the mouse (useful for clicking UI or leaving the game)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Only rotate with the mouse while it is locked to the game window
        if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        // Work out where the camera wants to be: "distance" units behind the focus point
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focusPoint = target.position + targetOffset;
        Vector3 desiredPosition = focusPoint - (rotation * Vector3.forward * distance);

        Vector3 direction = (desiredPosition - focusPoint).normalized;
        float targetDistance = Vector3.Distance(focusPoint, desiredPosition);

        // If something solid is between the player and the camera, move the camera in front of it
        if (Physics.SphereCast(focusPoint, collisionBuffer, direction, out RaycastHit hit, targetDistance, collisionMask))
        {
            desiredPosition = focusPoint + direction * Mathf.Max(0.5f, hit.distance - 0.1f);
        }

        transform.position = desiredPosition;
        transform.LookAt(focusPoint);
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

public class OverworldCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f);

    [Header("Orbit Settings")]
    public float distance = 6f;
    public float mouseSensitivity = 0.15f;
    public float minPitch = 5f;
    public float maxPitch = 65f;

    [Header("Collision")]
    public LayerMask collisionMask = ~0;
    public float collisionBuffer = 0.4f;

    private float yaw;
    private float pitch = 20f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * mouseSensitivity;
            pitch -= mouseDelta.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focusPoint = target.position + targetOffset;
        Vector3 desiredPosition = focusPoint - (rotation * Vector3.forward * distance);

        Vector3 direction = (desiredPosition - focusPoint).normalized;
        float targetDistance = Vector3.Distance(focusPoint, desiredPosition);

        if (Physics.SphereCast(focusPoint, collisionBuffer, direction, out RaycastHit hit, targetDistance, collisionMask))
        {
            desiredPosition = focusPoint + direction * Mathf.Max(0.5f, hit.distance - 0.1f);
        }

        transform.position = desiredPosition;
        transform.LookAt(focusPoint);
    }
}
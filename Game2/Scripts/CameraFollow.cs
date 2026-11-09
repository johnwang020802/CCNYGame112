using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    [Header("Target Setup")]
    public Transform target;

    [Header("Deadlock Camera Settings")]
    public float mouseSensitivity = 0.5f; // Adjusted for raw mouse pixel delta
    public float distance = 4f; 
    public Vector2 shoulderOffset = new Vector2(1.2f, 1.5f); 
    public float minPitch = -50f; 
    public float maxPitch = 60f;  

    private float yaw;
    private float pitch;

    private void Start()
    {
        // Lock and hide the mouse cursor for a shooter feel
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Start the camera facing the same direction as the player
        if (target != null)
        {
            yaw = target.eulerAngles.y;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // 1. Read raw mouse input (Time.deltaTime is removed here for accurate pixel tracking)
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        yaw += mouseDelta.x * mouseSensitivity;
        pitch -= mouseDelta.y * mouseSensitivity; 

        // 2. Clamp the vertical viewing angle so the camera doesn't flip upside down
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        // 3. Calculate rotation based purely on mouse movement
        Quaternion currentRotation = Quaternion.Euler(pitch, yaw, 0f);
        
        // 4. Calculate the over-the-shoulder offset
        Vector3 localOffset = new Vector3(shoulderOffset.x, shoulderOffset.y, -distance);
        
        // 5. Apply the rotation to the offset, anchored around the player
        transform.position = target.position + (currentRotation * localOffset);
        transform.rotation = currentRotation;
    }
}
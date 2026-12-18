using UnityEngine;

/// <summary>
/// A floating, spinning weapon in the overworld. When the player walks into it,
/// it's added to the PlayerWeaponInventory (unlocking that weapon's special move)
/// and the pickup disappears.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponType weaponType;   // Sword, Axe or Staff
    [SerializeField] private float rotateSpeed = 60f; // degrees per second
    [SerializeField] private float bobHeight = 0.25f; // how far it floats up and down
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        // Make the collider a trigger so the player walks through it instead of bumping into it
        GetComponent<Collider>().isTrigger = true;
    }

    void Update()
    {
        // Visual spin and hover so weapons stand out on the terrain
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float newY = startPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = new Vector3(startPos.x, newY, startPos.z);
    }

    void OnTriggerEnter(Collider other)
    {
        // Only the player can pick weapons up
        if (other.GetComponent<OverworldPlayerController>() != null)
        {
            if (PlayerWeaponInventory.Instance != null)
            {
                PlayerWeaponInventory.Instance.AddWeapon(weaponType);
            }

            Destroy(gameObject);
        }
    }
}

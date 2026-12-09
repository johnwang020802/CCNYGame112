using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponType weaponType;
    [SerializeField] private float rotateSpeed = 60f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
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
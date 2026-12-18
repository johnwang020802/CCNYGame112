using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scatters weapon pickups across the map, keeping every weapon at least
/// <see cref="minDistanceBetweenWeapons"/> apart, and puts a cluster of them
/// close to where the player starts.
/// </summary>
public class WeaponSpawner : MonoBehaviour
{
    [Header("What to Spawn")]
    [SerializeField] private WeaponPickup[] weaponPrefabs;

    [Header("Across the Map")]
    [Tooltip("Weapons spawn anywhere inside this radius around the spawner.")]
    [SerializeField] private float mapRadius = 220f;
    [SerializeField] private int weaponsAcrossMap = 60;

    [Header("Near the Player")]
    [SerializeField] private int weaponsNearPlayer = 8;
    [SerializeField] private float nearPlayerRadius = 18f;
    [SerializeField] private float minDistanceFromPlayer = 4f;

    [Header("Spacing")]
    [Tooltip("Minimum distance between any two weapons.")]
    [SerializeField] private float minDistanceBetweenWeapons = 6f;
    [SerializeField] private int maxAttemptsPerWeapon = 40;

    [Header("Placement")]
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private float hoverHeight = 1f;
    [Tooltip("Skip spots where buildings, trees or rocks are this close.")]
    [SerializeField] private float clearanceRadius = 1.5f;

    private readonly List<Vector3> placed = new List<Vector3>();

    /// <summary>
    /// If the scene has weapon pickups but no WeaponSpawner, create one automatically
    /// centred on the terrain, using the scene's own pickups as templates.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindFirstObjectByType<WeaponSpawner>() != null) return;
        if (FindFirstObjectByType<WeaponPickup>() == null) return;
        if (FindFirstObjectByType<OverworldPlayerController>() == null) return;

        var go = new GameObject("WeaponSpawner (auto)");
        var spawner = go.AddComponent<WeaponSpawner>();

        Terrain terrain = Terrain.activeTerrain;
        if (terrain != null)
        {
            Vector3 tp = terrain.transform.position, ts = terrain.terrainData.size;
            go.transform.position = new Vector3(tp.x + ts.x * 0.5f, tp.y, tp.z + ts.z * 0.5f);
            spawner.mapRadius = Mathf.Min(ts.x, ts.z) * 0.45f;
        }
    }

    void Start()
    {
        // No prefabs assigned? Use the weapon pickups already placed in the scene as templates.
        if (weaponPrefabs == null || weaponPrefabs.Length == 0)
        {
            weaponPrefabs = FindObjectsByType<WeaponPickup>(FindObjectsSortMode.None);
        }
        if (weaponPrefabs == null || weaponPrefabs.Length == 0)
        {
            Debug.LogWarning($"{name}: No weapon pickups to spawn.");
            return;
        }

        // Count weapons already in the scene so new ones keep their distance
        foreach (var existing in FindObjectsByType<WeaponPickup>(FindObjectsSortMode.None))
        {
            placed.Add(existing.transform.position);
        }

        var player = FindFirstObjectByType<OverworldPlayerController>();
        if (player != null)
        {
            for (int i = 0; i < weaponsNearPlayer; i++)
            {
                TrySpawn(player.transform.position, nearPlayerRadius, minDistanceFromPlayer, player.transform.position);
            }
        }

        for (int i = 0; i < weaponsAcrossMap; i++)
        {
            TrySpawn(transform.position, mapRadius, 0f, player != null ? player.transform.position : (Vector3?)null);
        }
    }

    private bool TrySpawn(Vector3 center, float radius, float minFromPlayer, Vector3? playerPos)
    {
        for (int attempt = 0; attempt < maxAttemptsPerWeapon; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * radius;
            Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);

            if (playerPos.HasValue && minFromPlayer > 0f && FlatDistance(candidate, playerPos.Value) < minFromPlayer) continue;
            if (!FarEnoughFromOthers(candidate)) continue;
            if (!TryGetGround(candidate, out Vector3 ground)) continue;
            if (IsBlocked(ground)) continue;

            WeaponPickup prefab = weaponPrefabs[Random.Range(0, weaponPrefabs.Length)];
            Vector3 pos = ground + Vector3.up * hoverHeight;
            WeaponPickup clone = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            clone.name = prefab.name.Replace("(Clone)", "").Trim();
            placed.Add(pos);
            return true;
        }
        return false;
    }

    private bool FarEnoughFromOthers(Vector3 candidate)
    {
        foreach (var p in placed)
        {
            if (FlatDistance(candidate, p) < minDistanceBetweenWeapons) return false;
        }
        return true;
    }

    private bool TryGetGround(Vector3 point, out Vector3 ground)
    {
        Vector3 origin = new Vector3(point.x, point.y + 300f, point.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 600f, groundLayer, QueryTriggerInteraction.Ignore)
            && hit.collider is TerrainCollider)
        {
            ground = hit.point;
            return true;
        }
        ground = point;
        return false; // landed on a roof/tree/rock or off the map
    }

    private bool IsBlocked(Vector3 ground)
    {
        foreach (var c in Physics.OverlapSphere(ground + Vector3.up * (clearanceRadius + 0.2f), clearanceRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (c.GetComponentInParent<OverworldPlayerController>() != null) continue;
            if (c.GetComponentInParent<OverworldMonster>() != null) continue;
            return true;
        }
        return false;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, mapRadius);
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns overworld monsters at random points inside a circular area,
/// making sure every monster is at least <see cref="minDistanceBetweenMonsters"/>
/// away from every other monster (and a safe distance from the player).
/// Optionally respawns monsters after they are defeated in battle.
/// </summary>
public class MonsterSpawner : MonoBehaviour
{
    [Header("What to Spawn")]
    [SerializeField] private OverworldMonster[] monsterPrefabs;

    [Header("Spawn Area")]
    [Tooltip("Monsters spawn somewhere inside this radius around the spawner.")]
    [SerializeField] private float spawnAreaRadius = 40f;
    [Tooltip("How many monsters to keep alive in the area.")]
    [SerializeField] private int maxMonsters = 6;

    [Header("Spacing")]
    [Tooltip("Minimum distance between any two monsters.")]
    [SerializeField] private float minDistanceBetweenMonsters = 10f;
    [Tooltip("Monsters will never spawn closer than this to the player.")]
    [SerializeField] private float minDistanceFromPlayer = 15f;
    [Tooltip("How many random points to try before giving up on one spawn.")]
    [SerializeField] private int maxAttemptsPerSpawn = 30;

    [Header("Ground Snapping")]
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private float raycastHeight = 50f;

    [Header("Respawning")]
    [SerializeField] private bool respawnDefeatedMonsters = true;
    [SerializeField] private float respawnDelay = 10f;

    private readonly List<OverworldMonster> spawnedMonsters = new List<OverworldMonster>();
    private Transform player;
    private float respawnTimer;

    void Start()
    {
        var playerController = FindFirstObjectByType<OverworldPlayerController>();
        if (playerController != null)
        {
            player = playerController.transform;
        }

        for (int i = 0; i < maxMonsters; i++)
        {
            TrySpawnMonster();
        }
    }

    void Update()
    {
        if (!respawnDefeatedMonsters) return;

        // Destroyed (defeated) monsters become null references.
        spawnedMonsters.RemoveAll(m => m == null);

        // Don't respawn while a battle is running (player is hidden during battle).
        if (player != null && !player.gameObject.activeInHierarchy) return;

        if (spawnedMonsters.Count >= maxMonsters)
        {
            respawnTimer = respawnDelay;
            return;
        }

        respawnTimer -= Time.deltaTime;
        if (respawnTimer <= 0f)
        {
            TrySpawnMonster();
            respawnTimer = respawnDelay;
        }
    }

    private bool TrySpawnMonster()
    {
        if (monsterPrefabs == null || monsterPrefabs.Length == 0)
        {
            Debug.LogWarning($"{name}: No monster prefabs assigned to MonsterSpawner.");
            return false;
        }

        for (int attempt = 0; attempt < maxAttemptsPerSpawn; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * spawnAreaRadius;
            Vector3 candidate = transform.position + new Vector3(offset.x, 0f, offset.y);

            if (!IsFarEnoughFromOthers(candidate)) continue;
            if (!TryGetGroundPoint(candidate, out Vector3 groundPoint)) continue;

            OverworldMonster prefab = monsterPrefabs[Random.Range(0, monsterPrefabs.Length)];
            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            OverworldMonster monster = Instantiate(prefab, groundPoint, rotation);
            spawnedMonsters.Add(monster);
            return true;
        }

        // Area is too crowded for the current spacing settings.
        return false;
    }

    private bool IsFarEnoughFromOthers(Vector3 candidate)
    {
        float minSqr = minDistanceBetweenMonsters * minDistanceBetweenMonsters;

        // Check against every monster in the world, including ones placed by hand.
        foreach (OverworldMonster other in FindObjectsByType<OverworldMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (FlatSqrDistance(candidate, other.transform.position) < minSqr) return false;
        }

        if (player != null &&
            FlatSqrDistance(candidate, player.position) < minDistanceFromPlayer * minDistanceFromPlayer)
        {
            return false;
        }

        return true;
    }

    private bool TryGetGroundPoint(Vector3 point, out Vector3 groundPoint)
    {
        Vector3 origin = point + Vector3.up * raycastHeight;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, raycastHeight * 2f, groundLayer, QueryTriggerInteraction.Ignore))
        {
            groundPoint = hit.point;
            return true;
        }

        groundPoint = point;
        return false;
    }

    private static float FlatSqrDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, spawnAreaRadius);

        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        foreach (OverworldMonster m in spawnedMonsters)
        {
            if (m != null) Gizmos.DrawWireSphere(m.transform.position, minDistanceBetweenMonsters * 0.5f);
        }
    }
}

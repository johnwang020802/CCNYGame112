using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Tools > Assignment 3 > Set Up Monster Area
/// - Makes the overworld monster bigger and saves it as a spawnable prefab
/// - Adds a MonsterSpawner around the monster's area
/// - Moves the player into the middle of that area
/// </summary>
public static class MonsterAreaSetup
{
    private const float MonsterScaleMultiplier = 2f;
    private const string SpawnablePrefabPath = "Assets/Prefabs/SpawnableMonster.prefab";

    [MenuItem("Tools/Assignment 3/Set Up Monster Area")]
    public static void Setup()
    {
        var monster = Object.FindFirstObjectByType<OverworldMonster>(FindObjectsInactive.Include);
        var player = Object.FindFirstObjectByType<OverworldPlayerController>(FindObjectsInactive.Include);
        if (monster == null || player == null)
        {
            Debug.LogError("MonsterAreaSetup: open OverworldScene first (need a monster and the player).");
            return;
        }

        Undo.SetCurrentGroupName("Set Up Monster Area");

        // 1. Make the existing monster larger (only once)
        Transform monsterRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(monster.gameObject) != null
            ? PrefabUtility.GetOutermostPrefabInstanceRoot(monster.gameObject).transform
            : monster.transform;

        Undo.RecordObject(monsterRoot, "Scale monster");
        if (monsterRoot.localScale.x < MonsterScaleMultiplier * 0.99f)
        {
            monsterRoot.localScale = Vector3.one * MonsterScaleMultiplier;
        }

        // Bigger body -> a bit more reach so encounters still trigger
        var monsterSO = new SerializedObject(monster);
        SetFloat(monsterSO, "encounterRange", 3f);
        monsterSO.ApplyModifiedProperties();

        // 2. Save the big monster as a prefab the spawner can use
        GameObject spawnablePrefab = PrefabUtility.SaveAsPrefabAsset(monsterRoot.gameObject, SpawnablePrefabPath);
        var spawnableMonster = spawnablePrefab != null ? spawnablePrefab.GetComponentInChildren<OverworldMonster>(true) : null;
        if (spawnableMonster == null)
        {
            Debug.LogError("MonsterAreaSetup: could not create the spawnable monster prefab.");
            return;
        }

        // 3. Spawner centered on the monster's area
        Vector3 center = FindFlatOpenSpot(monsterRoot.position);
        var spawner = Object.FindFirstObjectByType<MonsterSpawner>(FindObjectsInactive.Include);
        if (spawner == null)
        {
            var go = new GameObject("MonsterSpawner");
            Undo.RegisterCreatedObjectUndo(go, "Create MonsterSpawner");
            spawner = Undo.AddComponent<MonsterSpawner>(go);
        }
        Undo.RecordObject(spawner.transform, "Move spawner");
        spawner.transform.position = center;

        var spawnerSO = new SerializedObject(spawner);
        var prefabs = spawnerSO.FindProperty("monsterPrefabs");
        prefabs.arraySize = 1;
        prefabs.GetArrayElementAtIndex(0).objectReferenceValue = spawnableMonster;
        SetFloat(spawnerSO, "spawnAreaRadius", 35f);
        spawnerSO.FindProperty("maxMonsters").intValue = 10;
        SetFloat(spawnerSO, "minDistanceBetweenMonsters", 7f);
        SetFloat(spawnerSO, "minDistanceFromPlayer", 14f); // just outside detection range
        spawnerSO.ApplyModifiedProperties();

        // 4. Move the existing monster a little away and put the player in the middle
        Undo.RecordObject(monsterRoot, "Move monster");
        monsterRoot.position = SnapToGround(center + new Vector3(16f, 0f, 0f), monsterRoot.position.y);

        Undo.RecordObject(player.transform, "Move player");
        player.transform.position = SnapToGround(center, player.transform.position.y) + Vector3.up * 0.1f;

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);
        Selection.activeGameObject = spawner.gameObject;

        Debug.Log($"MonsterAreaSetup: done. Monsters x{MonsterScaleMultiplier}, spawner at {center}, player moved there. Scene saved.");
    }

    /// <summary>
    /// Searches the terrain for the flattest open spot (gentle slopes, nothing blocking the
    /// camera) so the player has room to see the monsters around them.
    /// </summary>
    private static Vector3 FindFlatOpenSpot(Vector3 near)
    {
        Terrain terrain = null;
        foreach (var t in Terrain.activeTerrains)
        {
            Vector3 tp = t.transform.position, ts = t.terrainData.size;
            if (near.x >= tp.x && near.x <= tp.x + ts.x && near.z >= tp.z && near.z <= tp.z + ts.z) { terrain = t; break; }
        }
        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null) return near;

        Vector3 origin = terrain.transform.position, size = terrain.terrainData.size;
        float H(Vector3 p) => terrain.SampleHeight(p) + origin.y;

        float bestScore = float.MaxValue;
        Vector3 best = near;
        const float areaRadius = 30f;
        for (float x = origin.x + areaRadius + 10f; x < origin.x + size.x - areaRadius - 10f; x += 10f)
        for (float z = origin.z + areaRadius + 10f; z < origin.z + size.z - areaRadius - 10f; z += 10f)
        {
            Vector3 c = new Vector3(x, 0f, z);
            float hc = H(c);
            float minH = hc, maxH = hc;
            for (int ring = 1; ring <= 3; ring++)
            for (int a = 0; a < 12; a++)
            {
                float ang = a * Mathf.PI / 6f, r = areaRadius * ring / 3f;
                float h = H(c + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r));
                minH = Mathf.Min(minH, h); maxH = Mathf.Max(maxH, h);
            }
            float range = maxH - minH;
            if (range > 4f) continue;

            Vector3 ground = new Vector3(x, hc, z);
            // keep the player's immediate surroundings clear so the camera isn't blocked
            if (CountNonTerrain(ground + Vector3.up * 3f, 7f) > 0) continue;
            int blockers = CountNonTerrain(ground + Vector3.up * 3f, areaRadius);

            float score = range * 10f + blockers * 2f + Vector3.Distance(new Vector3(near.x, 0, near.z), c) * 0.02f;
            if (score < bestScore) { bestScore = score; best = ground; }
        }
        Debug.Log($"MonsterAreaSetup: flat open spot at {best} (score {bestScore:F1})");
        return best;
    }

    private static int CountNonTerrain(Vector3 pos, float radius)
    {
        int n = 0;
        foreach (var c in Physics.OverlapSphere(pos, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (c.GetComponentInParent<OverworldPlayerController>() != null) continue;
            if (c.GetComponentInParent<OverworldMonster>() != null) continue;
            n++;
        }
        return n;
    }

    private static void SetFloat(SerializedObject so, string name, float value)
    {
        var p = so.FindProperty(name);
        if (p != null) p.floatValue = value;
    }

    private static Vector3 SnapToGround(Vector3 point, float fallbackY)
    {
        Vector3 origin = new Vector3(point.x, point.y + 200f, point.z);
        var hits = Physics.RaycastAll(origin, Vector3.down, 500f, ~0, QueryTriggerInteraction.Ignore);
        float bestY = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (h.collider.GetComponent<Terrain>() != null || h.collider is TerrainCollider)
            {
                return h.point;
            }
            if (h.point.y > bestY) bestY = h.point.y;
        }
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            float y = t.SampleHeight(point) + t.transform.position.y;
            return new Vector3(point.x, y, point.z);
        }
        return new Vector3(point.x, float.IsNegativeInfinity(bestY) ? fallbackY : bestY, point.z);
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Tools > Assignment 3 > Move Player To Beginner Area
/// Finds a flat, open spot surrounded by lots of foliage (terrain trees, grass/flowers,
/// tree/bush objects) that is far from the monster spawn area, and moves the player there.
/// </summary>
public static class StartAreaSetup
{
    const float FoliageRadius = 25f;
    const float MinDistanceFromMonsters = 50f;

    [MenuItem("Tools/Assignment 3/Move Player To Beginner Area")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("StartAreaSetup: exit Play mode first."); return; }
        var player = Object.FindFirstObjectByType<OverworldPlayerController>(FindObjectsInactive.Include);
        Terrain terrain = Terrain.activeTerrain;
        if (player == null || terrain == null) { Debug.LogError("StartAreaSetup: need the player and a terrain (open OverworldScene)."); return; }

        TerrainData td = terrain.terrainData;
        Vector3 tPos = terrain.transform.position, tSize = td.size;

        var danger = new List<Vector3>();
        foreach (var s in Object.FindObjectsByType<MonsterSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None)) danger.Add(s.transform.position);
        foreach (var m in Object.FindObjectsByType<OverworldMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None)) danger.Add(m.transform.position);

        var foliage = new List<Vector3>();
        foreach (var ti in td.treeInstances) foliage.Add(Vector3.Scale(ti.position, tSize) + tPos);
        string[] plantWords = { "tree", "bush", "bambo", "maple", "bonsai", "plant", "flower", "grass", "fern", "shrub", "sakura", "pine", "fir", "birch", "willow", "foliage" };
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            string n = r.gameObject.name.ToLowerInvariant();
            foreach (var w in plantWords) if (n.Contains(w)) { foliage.Add(r.bounds.center); break; }
        }

        int dw = td.detailWidth, dh = td.detailHeight;
        int layers = td.detailPrototypes.Length;
        int cw = Mathf.Max(1, dw / 8 + 1), ch = Mathf.Max(1, dh / 8 + 1);
        var detailSum = new float[cw, ch];
        for (int l = 0; l < layers; l++)
        {
            int[,] map = td.GetDetailLayer(0, 0, dw, dh, l);
            for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
                detailSum[x / 8, y / 8] += map[y, x];
        }

        float best = float.MinValue;
        Vector3 bestPos = player.transform.position;
        int bestTrees = 0;
        float margin = FoliageRadius + 10f;
        for (float x = tPos.x + margin; x < tPos.x + tSize.x - margin; x += 8f)
        for (float z = tPos.z + margin; z < tPos.z + tSize.z - margin; z += 8f)
        {
            Vector3 c = new Vector3(x, 0f, z);
            c.y = terrain.SampleHeight(c) + tPos.y;

            bool nearDanger = false;
            foreach (var d in danger) if (Flat(d, c) < MinDistanceFromMonsters) { nearDanger = true; break; }
            if (nearDanger) continue;

            float minH = c.y, maxH = c.y;
            for (int a = 0; a < 8; a++)
            {
                float ang = a * Mathf.PI / 4f;
                Vector3 p = c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 15f;
                float h = terrain.SampleHeight(p) + tPos.y;
                minH = Mathf.Min(minH, h); maxH = Mathf.Max(maxH, h);
            }
            bool blocked = Blocked(c + Vector3.up * 2.5f, 3.5f);

            int trees = 0;
            foreach (var f in foliage) { float d = Flat(f, c); if (d > 6f && d < FoliageRadius) trees++; }

            float grass = 0f;
            if (dw > 0)
            {
                int gx = Mathf.Clamp((int)((x - tPos.x) / tSize.x * dw) / 8, 0, cw - 1);
                int gz = Mathf.Clamp((int)((z - tPos.z) / tSize.z * dh) / 8, 0, ch - 1);
                for (int ox = -2; ox <= 2; ox++)
                for (int oz = -2; oz <= 2; oz++)
                {
                    int ix = gx + ox, iz = gz + oz;
                    if (ix >= 0 && iz >= 0 && ix < cw && iz < ch) grass += detailSum[ix, iz];
                }
            }

            float score = trees * 3f + Mathf.Sqrt(grass) - (maxH - minH) * 4f - (blocked ? 200f : 0f);
            if (score > best) { best = score; bestPos = c; bestTrees = trees; }
        }

        if (best == float.MinValue) { Debug.LogError("StartAreaSetup: no suitable spot found."); return; }

        // Snap onto the highest ground surface (handles overlapping terrains)
        float topY = float.MinValue;
        foreach (var h in Physics.RaycastAll(bestPos + Vector3.up * 500f, Vector3.down, 1000f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider is TerrainCollider && h.point.y > topY) topY = h.point.y;
        foreach (var t in Terrain.activeTerrains)
        {
            Vector3 tp = t.transform.position, ts = t.terrainData.size;
            if (bestPos.x >= tp.x && bestPos.x <= tp.x + ts.x && bestPos.z >= tp.z && bestPos.z <= tp.z + ts.z)
                topY = Mathf.Max(topY, t.SampleHeight(bestPos) + tp.y);
        }
        if (topY > float.MinValue) bestPos.y = topY;

        Undo.RecordObject(player.transform, "Move player to beginner area");
        player.transform.position = bestPos + Vector3.up * 0.1f;
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        EditorSceneManager.SaveScene(player.gameObject.scene);
        Selection.activeGameObject = player.gameObject;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.Frame(new Bounds(bestPos, Vector3.one * 40f), false);
        float nearestDanger = float.MaxValue;
        foreach (var d in danger) nearestDanger = Mathf.Min(nearestDanger, Flat(d, bestPos));
        Debug.Log($"StartAreaSetup: player moved to {bestPos} — {bestTrees} plants within {FoliageRadius}m, nearest monster area {nearestDanger:F0}m away. Scene saved.");
    }

    static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

    static bool Blocked(Vector3 pos, float radius)
    {
        foreach (var c in Physics.OverlapSphere(pos, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (c.GetComponentInParent<OverworldPlayerController>() != null) continue;
            return true;
        }
        return false;
    }
}

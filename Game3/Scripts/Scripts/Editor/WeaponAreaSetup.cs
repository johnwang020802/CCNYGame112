using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menu: Tools > Assignment 3 > Set Up Weapon Spawning
/// Turns the Sword/Axe/Staff in the scene into prefabs and adds a WeaponSpawner
/// centred on the terrain so weapons appear all over the map (plus a cluster near the player).
/// </summary>
public static class WeaponAreaSetup
{
    [MenuItem("Tools/Assignment 3/Set Up Weapon Spawning")]
    public static void Setup()
    {
        var pickups = Object.FindObjectsByType<WeaponPickup>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
        if (pickups.Length == 0)
        {
            Debug.LogError("WeaponAreaSetup: no WeaponPickup objects found in the open scene.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Weapons"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Weapons");

        var prefabs = new System.Collections.Generic.List<WeaponPickup>();
        var seenTypes = new System.Collections.Generic.HashSet<string>();
        foreach (var p in pickups)
        {
            string typeName = new SerializedObject(p).FindProperty("weaponType").enumNames[new SerializedObject(p).FindProperty("weaponType").enumValueIndex];
            if (!seenTypes.Add(typeName)) continue;
            string path = $"Assets/Prefabs/Weapons/{typeName}Pickup.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(p.gameObject, path);
            if (saved != null) prefabs.Add(saved.GetComponent<WeaponPickup>());
        }

        var spawner = Object.FindFirstObjectByType<WeaponSpawner>(FindObjectsInactive.Include);
        if (spawner == null)
        {
            var go = new GameObject("WeaponSpawner");
            Undo.RegisterCreatedObjectUndo(go, "Create WeaponSpawner");
            spawner = Undo.AddComponent<WeaponSpawner>(go);
        }

        // Centre on the main terrain so "across the map" covers it
        Terrain terrain = Terrain.activeTerrain;
        var player = Object.FindFirstObjectByType<OverworldPlayerController>(FindObjectsInactive.Include);
        Vector3 center = player != null ? player.transform.position : Vector3.zero;
        float radius = 220f;
        if (terrain != null)
        {
            Vector3 tp = terrain.transform.position, ts = terrain.terrainData.size;
            center = new Vector3(tp.x + ts.x * 0.5f, tp.y, tp.z + ts.z * 0.5f);
            radius = Mathf.Min(ts.x, ts.z) * 0.45f;
        }
        Undo.RecordObject(spawner.transform, "Move WeaponSpawner");
        spawner.transform.position = center;

        var so = new SerializedObject(spawner);
        var arr = so.FindProperty("weaponPrefabs");
        arr.arraySize = prefabs.Count;
        for (int i = 0; i < prefabs.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        so.FindProperty("mapRadius").floatValue = radius;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);
        EditorSceneManager.SaveScene(spawner.gameObject.scene);
        Selection.activeGameObject = spawner.gameObject;
        Debug.Log($"WeaponAreaSetup: {prefabs.Count} weapon prefabs, spawner at {center} radius {radius}. Scene saved.");
    }
}

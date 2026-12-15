using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Reorganizes the scene hierarchy across all gameplay scenes:
//  - trims stray whitespace from object names
//  - groups GAMEPLAY children into NPCs / Interactables / Doors / SpawnPoints
//  - groups ENVIRONMENT children into Parallax (DriftingLayer objects) / Terrain (Ground, walls)
//  - saves Player, NPC, door and spawn point objects as prefabs in Assets/Prefabs and
//    connects the scene objects to them so future edits propagate between scenes
// Run via Tools > Organize Scene Hierarchy.
public static class HierarchyOrganizerTools
{
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/ControlChamber.unity",
        "Assets/Scenes/Factory-Scene.unity",
        "Assets/Scenes/Level2_Elixarium.unity",
        "Assets/Scenes/Level2_Glintworks.unity",
    };

    private const string PrefabsFolder = "Assets/Prefabs";
    private const string GameplayGroup = "GAMEPLAY";
    private const string EnvironmentGroup = "ENVIRONMENT";

    [MenuItem("Tools/Organize Scene Hierarchy (All Scenes)")]
    private static void OrganizeAllScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var report = new List<string>();
        foreach (string path in ScenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            OrganizeScene(scene.name, report);
            EditorSceneManager.SaveScene(scene);
            report.Add($"-- saved {path}");
        }
        Debug.Log("Hierarchy organizer finished:\n" + string.Join("\n", report));
    }

    [MenuItem("Tools/Organize Scene Hierarchy (Current Scene)")]
    private static void OrganizeCurrentScene()
    {
        var report = new List<string>();
        OrganizeScene(EditorSceneManager.GetActiveScene().name, report);
        Debug.Log("Hierarchy organizer finished:\n" + string.Join("\n", report));
    }

    private static void OrganizeScene(string sceneName, List<string> report)
    {
        report.Add($"== {sceneName} ==");
        GameObject gameplay = GameObject.Find(GameplayGroup);
        GameObject environment = GameObject.Find(EnvironmentGroup);
        if (gameplay == null || environment == null)
        {
            report.Add("  skipped: GAMEPLAY / ENVIRONMENT roots not found");
            return;
        }

        TrimNames(report);
        MakePrefabsAndConnect(report);
        GroupChildren(gameplay.transform, "SpawnPoints", IsSpawnPoint, report);
        GroupChildren(gameplay.transform, "Doors", IsDoor, report);
        GroupChildren(gameplay.transform, "NPCs", IsNpc, report);
        GroupChildren(gameplay.transform, "Interactables", IsInteractable, report);
        GroupChildren(environment.transform, "Parallax", HasDriftingLayer, report);
        GroupChildren(environment.transform, "Terrain", IsTerrain, report);
    }

    // ---- name cleanup -------------------------------------------------

    private static void TrimNames(List<string> report)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string trimmed = t.name.Trim();
            if (trimmed.Length > 0 && trimmed != t.name)
            {
                report.Add($"  renamed '{t.name}' -> '{trimmed}'");
                t.name = trimmed;
            }
        }
    }

    // ---- grouping -----------------------------------------------------

    private static void GroupChildren(Transform parent, string groupName,
        System.Predicate<Transform> match, List<string> report)
    {
        var matches = new List<Transform>();
        foreach (Transform child in parent)
            if (child.name != groupName && match(child))
                matches.Add(child);

        if (matches.Count == 0)
            return;

        Transform group = parent.Find(groupName);
        if (group == null)
            group = NewGroup(parent, groupName);

        foreach (Transform t in matches)
        {
            Undo.SetTransformParent(t, group, "Organize Hierarchy");
            report.Add($"  moved '{t.name}' under {parent.name}/{groupName}");
        }
    }

    private static Transform NewGroup(Transform parent, string name)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Organize Hierarchy");
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static bool IsSpawnPoint(Transform t) { return t.name.StartsWith("SpawnPoint_"); }
    private static bool IsDoor(Transform t) { return t.name.StartsWith("ExitDoor_") || t.name.StartsWith("BackDoor_"); }
    private static bool IsNpc(Transform t) { return t.name.StartsWith("NPC_"); }
    private static bool IsInteractable(Transform t) { return t.name.StartsWith("Interact_"); }
    private static bool HasDriftingLayer(Transform t) { return t.GetComponent<DriftingLayer>() != null; }
    private static bool IsTerrain(Transform t) { return t.name == "Ground" || t.name == "LeftWall" || t.name == "RightWall"; }

    // ---- prefabs --------------------------------------------------------

    private static void MakePrefabsAndConnect(List<string> report)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            // Only top-level gameplay objects become prefabs; their children travel with them.
            if (t.parent == null || !IsPrefabCandidate(t))
                continue;
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
                continue;

            string prefabPath = $"{PrefabsFolder}/{t.name}.prefab";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (source == null)
            {
                PrefabUtility.SaveAsPrefabAssetAndConnect(t.gameObject, prefabPath,
                    InteractionMode.AutomatedAction);
                report.Add($"  created prefab {prefabPath}");
            }
            else
            {
                PrefabUtility.ConnectGameObjectToPrefab(t.gameObject, source);
                report.Add($"  connected '{t.name}' to existing prefab {prefabPath}");
            }

            int overrides = PrefabUtility.HasPrefabInstanceAnyOverrides(t.gameObject, false) ? 1 : 0;
            if (overrides == 1)
                report.Add($"    note: '{t.name}' keeps scene-specific overrides vs. the prefab asset");
        }
    }

    private static bool IsPrefabCandidate(Transform t)
    {
        return t.parent.name == GameplayGroup || IsSpawnPoint(t) || IsDoor(t)
            || IsNpc(t) || IsInteractable(t);
    }
}

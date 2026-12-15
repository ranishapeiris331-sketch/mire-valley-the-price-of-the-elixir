#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FactoryChainTools
{
    const string F = "Factory-Scene";
    const string E = "Level2_Elixarium";
    const string G = "Level2_Glintworks";

    [MenuItem("Tools/Factory/3 Set Order Factory-Elixarium-Glintworks")]
    public static void Run()
    {
        string fp = Path(F), ep = Path(E), gp = Path(G);
        if (fp == null || ep == null || gp == null) { Debug.LogError("A scene is missing. Found: " + fp + " | " + ep + " | " + gp); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---- Glintworks: back door goes to Elixarium
        EditorSceneManager.OpenScene(gp);
        foreach (var x in Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (x.gameObject.name == "BackDoor_ToFactory")
            {
                SetString(x, "sceneToLoad", E);
                x.gameObject.name = "BackDoor_ToElixarium";
            }
        Save();

        // ---- Elixarium
        EditorSceneManager.OpenScene(ep);
        var level = Object.FindFirstObjectByType<LevelLayout>();
        level.Apply();
        Bounds b = level.LevelBounds;
        var exits = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var spawns = Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var player = GameObject.FindGameObjectWithTag("Player");

        SceneExit forward = exits.FirstOrDefault(s => s.gameObject.name != "BackDoor_ToFactory");
        if (forward == null || player == null) { Debug.LogError("Elixarium: no SceneExit or Player found."); return; }
        SetString(forward, "sceneToLoad", G);
        forward.gameObject.name = "ExitDoor_ToGlintworks";
        SetX(forward.gameObject, b.max.x - 2.5f);

        foreach (var s in spawns)
        {
            string from = new SerializedObject(s).FindProperty("arrivingFromScene").stringValue;
            if (string.IsNullOrEmpty(from))
            {
                SetX(s.gameObject, b.min.x + 4f);
                player.transform.position = new Vector3(b.min.x + 4f, player.transform.position.y, 0f);
            }
            else
            {
                SetString(s, "arrivingFromScene", G);
                s.gameObject.name = "SpawnPoint_FromGlintworks";
                SetX(s.gameObject, b.max.x - 6.5f);
            }
        }

        if (!exits.Any(s => s.gameObject.name == "BackDoor_ToFactory"))
        {
            var back = Object.Instantiate(forward.gameObject, forward.transform.parent);
            back.name = "BackDoor_ToFactory";
            SetString(back.GetComponent<SceneExit>(), "sceneToLoad", F);
            SetX(back, b.min.x + 1.2f);
        }
        level.Apply();
        Save();

        // ---- Factory
        EditorSceneManager.OpenScene(fp);
        var fLevel = Object.FindFirstObjectByType<LevelLayout>();
        fLevel.Apply();
        Bounds fb = fLevel.LevelBounds;
        var fExit = GameObject.Find("ExitDoor");
        var oldBack = GameObject.Find("BackDoor_ToElixarium");
        if (fExit == null) { Debug.LogError("Factory: ExitDoor not found."); return; }
        SetString(fExit.GetComponent<SceneExit>(), "sceneToLoad", E);
        SetX(fExit, fb.max.x - 2.5f);
        if (oldBack != null) Object.DestroyImmediate(oldBack);

        var ret = GameObject.Find("SpawnPoint_FromGlintworks");
        if (ret != null)
        {
            SetString(ret.GetComponent<PlayerSpawnPoint>(), "arrivingFromScene", E);
            ret.name = "SpawnPoint_FromElixarium";
            SetX(ret, fb.max.x - 6.5f);
        }
        fLevel.Apply();
        Save();

        // ---- Build order
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(fp, true),
            new EditorBuildSettingsScene(ep, true),
            new EditorBuildSettingsScene(gp, true)
        };
        EditorSceneManager.OpenScene(fp);
        Debug.Log("[FactoryTools] Order set: Factory (0) > Elixarium (1) > Glintworks (2).");
    }

    static void Save()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }

    static string Path(string name)
    {
        return AssetDatabase.FindAssets(name + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith("/" + name + ".unity"));
    }

    static void SetX(GameObject g, float x)
    {
        var p = g.transform.position; p.x = x; g.transform.position = p;
    }

    static void SetString(Object o, string prop, string v)
    {
        var so = new SerializedObject(o);
        so.FindProperty(prop).stringValue = v;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
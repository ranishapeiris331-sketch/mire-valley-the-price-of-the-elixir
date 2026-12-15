#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FactoryLevelTools
{
    const float ViewHeight = 9f;
    const string NewScene = "Level2_Glintworks";

    [MenuItem("Tools/Factory/1 Fit Open Scene To Player Size")]
    public static void FitOpenScene()
    {
        if (!Fit()) return;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[FactoryTools] Fitted. Press Ctrl+S to save.");
    }

    [MenuItem("Tools/Factory/2 Create Glintworks Scene")]
    public static void CreateGlintworks()
    {
        string srcPath = FindAsset("Factory-Scene t:Scene", "Factory-Scene.unity");
        string artPath = FindAsset("Glintworks_Backdrop t:Texture2D", "Glintworks_Backdrop");
        if (srcPath == null) { Debug.LogError("Factory-Scene.unity not found."); return; }
        if (artPath == null) { Debug.LogError("Put Glintworks_Backdrop.png into Assets first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var imp = (TextureImporter)AssetImporter.GetAtPath(artPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;
        imp.maxTextureSize = 8192;
        imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);

        string dir = Path.GetDirectoryName(srcPath).Replace('\\', '/');
        string dstPath = dir + "/" + NewScene + ".unity";
        if (File.Exists(dstPath)) { Debug.LogError(dstPath + " already exists. Delete it to rebuild."); return; }

        // ---- 1. Rewire the Factory (fit, forward door, back door, return spawn)
        EditorSceneManager.OpenScene(srcPath);
        if (!Fit()) return;
        var fLevel = Object.FindFirstObjectByType<LevelLayout>();
        Bounds fb = fLevel.LevelBounds;
        var exit = GameObject.Find("ExitDoor");
        var start = GameObject.Find("SpawnPoint_Start");
        var player = GameObject.FindGameObjectWithTag("Player");
        if (exit == null || start == null || player == null) { Debug.LogError("Factory is missing ExitDoor, SpawnPoint_Start or Player."); return; }

        if (GameObject.Find("BackDoor_ToElixarium") == null)
        {
            var back = Object.Instantiate(exit, exit.transform.parent);
            back.name = "BackDoor_ToElixarium";
            SetString(back.GetComponent<SceneExit>(), "sceneToLoad", "Level2_Elixarium");
            SetX(back, fb.min.x + 1.2f);
        }
        SetString(exit.GetComponent<SceneExit>(), "sceneToLoad", NewScene);
        SetX(exit, fb.max.x - 2.5f);
        SetX(start, fb.min.x + 4f);
        player.transform.position = new Vector3(fb.min.x + 4f, player.transform.position.y, 0f);

        if (GameObject.Find("SpawnPoint_FromGlintworks") == null)
        {
            var sp = new GameObject("SpawnPoint_FromGlintworks");
            sp.transform.SetParent(start.transform.parent);
            sp.transform.position = new Vector3(fb.max.x - 5f, start.transform.position.y, 0f);
            var comp = sp.AddComponent<PlayerSpawnPoint>();
            SetString(comp, "arrivingFromScene", NewScene);
            var so = new SerializedObject(comp);
            so.FindProperty("scenePlayer").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        fLevel.Apply();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        // ---- 2. Duplicate the (now fitted) Factory into Glintworks
        AssetDatabase.CopyAsset(srcPath, dstPath);
        EditorSceneManager.OpenScene(dstPath);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        var lso = new SerializedObject(level);
        var sr = (SpriteRenderer)lso.FindProperty("backdrop").objectReferenceValue;
        sr.sprite = sprite;
        sr.color = Color.white;
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.FindProperty("floorHeight").floatValue = 0.15f;
        lso.ApplyModifiedPropertiesWithoutUndo();
        level.Apply();
        Bounds b = level.LevelBounds;
        float w = b.size.x;

        var gStart = GameObject.Find("SpawnPoint_Start");
        var gExit = GameObject.Find("ExitDoor");
        var gPlayer = GameObject.FindGameObjectWithTag("Player");
        var gBack = GameObject.Find("BackDoor_ToElixarium");
        if (gBack != null) Object.DestroyImmediate(gBack);
        if (GameObject.Find("SpawnPoint_FromGlintworks") != null) Object.DestroyImmediate(GameObject.Find("SpawnPoint_FromGlintworks"));

        SetX(gStart, b.min.x + 4f);
        gPlayer.transform.position = new Vector3(b.min.x + 4f, gPlayer.transform.position.y, 0f);

        var backDoor = Object.Instantiate(gExit, gExit.transform.parent);
        backDoor.name = "BackDoor_ToFactory";
        SetString(backDoor.GetComponent<SceneExit>(), "sceneToLoad", "Factory-Scene");
        SetX(backDoor, b.min.x + 1.2f);

        SetX(gExit, b.max.x - 2.5f);
        gExit.name = "ExitDoor_ToNextScene (enable when it exists)";
        gExit.SetActive(false);

        var npc = GameObject.Find("NPC_OldTinker");
        SetX(npc, b.center.x);
        SetString(npc.GetComponent<NPC>(), "displayName", "Pipefitter Odo");
        SetLines(npc.GetComponent<NPC>(), "lines",
            "You walked all the way down here? Brave. Or lost.",
            "Every drop of waste from upstairs ends up in these pipes.",
            "The wizard says it's 'perfectly safe'. He never comes down here.");
        SetLines(npc.GetComponent<NPC>(), "ambientLines",
            "Drip... drip... drip...", "That pipe was green yesterday.");
        npc.name = "NPC_Pipefitter";

        var pipe = GameObject.Find("Interact_Conveyor");
        SetX(pipe, b.center.x - w * 0.25f);
        SetString(pipe.GetComponent<Interactable>(), "displayName", "Waste Pipe");
        SetLines(pipe.GetComponent<Interactable>(), "lines",
            "Thick green sludge pours out into the dark.",
            "The sign says: DISPOSAL - SOMEONE ELSE'S PROBLEM.");
        pipe.name = "Interact_WastePipe";

        var tank = GameObject.Find("Interact_BottlingMachine");
        SetX(tank, b.center.x + w * 0.25f);
        SetString(tank.GetComponent<Interactable>(), "displayName", "Sludge Tank");
        SetLines(tank.GetComponent<Interactable>(), "lines",
            "It's full, and it's leaking toward the village.",
            "Nobody has patched it. Patching costs money.");
        tank.name = "Interact_SludgeTank";

        var cam = Object.FindFirstObjectByType<CameraFollow>();
        var cso = new SerializedObject(cam);
        cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
        cso.ApplyModifiedPropertiesWithoutUndo();
        cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;

        level.Apply();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        var list = EditorBuildSettings.scenes.ToList();
        if (list.All(s => s.path != dstPath)) list.Add(new EditorBuildSettingsScene(dstPath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[FactoryTools] Glintworks created and added to Build Profiles. Now run step 1 on Level2_Elixarium.");
    }

    static bool Fit()
    {
        var level = Object.FindFirstObjectByType<LevelLayout>();
        var cam = Object.FindFirstObjectByType<CameraFollow>();
        if (level == null || cam == null) { Debug.LogError("Need a LevelLayout and a CameraFollow in the open scene."); return false; }
        level.Apply();
        float factor = ViewHeight / level.LevelBounds.size.y;
        if (factor < 0.4f) Debug.LogWarning("[FactoryTools] Very large shrink factor " + factor + ". Check the result.");

        if (Mathf.Abs(factor - 1f) > 0.001f)
        {
            var gameplay = GameObject.Find("GAMEPLAY");
            if (gameplay != null)
                foreach (Transform t in gameplay.transform) ScaleX(t, factor);
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) ScaleX(p.transform, factor);
        }

        var lso = new SerializedObject(level);
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.ApplyModifiedPropertiesWithoutUndo();

        var cso = new SerializedObject(cam);
        cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
        cso.ApplyModifiedPropertiesWithoutUndo();
        cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;

        level.Apply();
        Debug.Log("[FactoryTools] Scale factor " + factor);
        return true;
    }

    static void ScaleX(Transform t, float f)
    {
        var p = t.position; p.x *= f; t.position = p;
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

    static void SetLines(Object o, string prop, params string[] lines)
    {
        var so = new SerializedObject(o);
        var arr = so.FindProperty(prop);
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static string FindAsset(string filter, string mustContain)
    {
        return AssetDatabase.FindAssets(filter).Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.Contains(mustContain));
    }
}
#endif
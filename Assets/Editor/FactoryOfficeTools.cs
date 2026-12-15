#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Factory/5 Create Front Office Scene (Glintworks Entrance)
// Creates "Level2_FrontOffice" from a copy of Level2_Glintworks, paints it with the
// "Elixirum Entrence" backdrop (the GlintWorks front gate) and wires it into the chain:
//   Elixarium --(exit)--> Front Office --(exit)--> Glintworks
//   Elixarium <-(back door)-- Front Office <-(back door)-- Glintworks
// Story content: Glint the mascot, the GlintWorks banner, the hiring desk, supply crates.
// Safe to re-run: the scene is copied once, then placement and wiring are rebuilt.
public static class FactoryOfficeTools
{
    const float ViewHeight = 9f;
    const string Office = "Level2_FrontOffice";
    const string Elixarium = "Level2_Elixarium";
    const string Glintworks = "Level2_Glintworks";
    const string ArtAsset = "Elixirum Entrence";

    // left-to-right placement as a fraction of the level width
    const float CratesX = 0.15f, GlintX = 0.56f, BannerX = 0.63f, DeskX = 0.78f;

    [MenuItem("Tools/Factory/5 Create Front Office Scene (Glintworks Entrance)")]
    public static void Run()
    {
        string gp = FindScene(Glintworks);
        string op = FindScene(Office);
        if (gp == null) { Debug.LogError("[FactoryOffice] " + Glintworks + ".unity not found."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // ---- 1. Create the scene from a copy of Glintworks (keeps Player, camera, layout) ----
        if (op == null)
        {
            string dstPath = Path.GetDirectoryName(gp).Replace('\\', '/') + "/" + Office + ".unity";
            if (!AssetDatabase.CopyAsset(gp, dstPath)) { Debug.LogError("[FactoryOffice] Copy failed."); return; }
            op = dstPath;
        }
        EditorSceneManager.OpenScene(op);

        // ---- 2. Paint the entrance backdrop ----
        var level = Object.FindFirstObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("[FactoryOffice] No LevelLayout in the scene."); return; }
        string artPath = AssetDatabase.FindAssets(ArtAsset + " t:Texture2D")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ArtAsset);
        if (artPath == null) { Debug.LogError("[FactoryOffice] '" + ArtAsset + ".png' not found in Assets."); return; }
        var imp = (TextureImporter)AssetImporter.GetAtPath(artPath);
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.maxTextureSize = 8192;
            imp.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);
        var lso = new SerializedObject(level);
        var sr = (SpriteRenderer)lso.FindProperty("backdrop").objectReferenceValue;
        sr.sprite = sprite;
        sr.color = Color.white;
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.FindProperty("floorHeight").floatValue = 0.15f;   // the dirt road in the painting
        lso.ApplyModifiedPropertiesWithoutUndo();
        level.Apply();
        Bounds b = level.LevelBounds;

        // ---- 3. Clear story objects copied from Glintworks, then add the office's own ----
        var npcs = FactoryStoryTools.FindOrCreateGroup("NPCs");
        var props = FactoryStoryTools.FindOrCreateGroup("Interactables");
        ClearChildren(npcs);
        ClearChildren(props);

        FactoryStoryTools.MakeNPC(npcs, "NPC_Glint", "NPC_Glint", "Glint", GlintX, 1.6f, level.FloorY, b,
            new[] { "Welcome, worker! A healthy worker is a happy worker! GlintWorks: health for everyone!" },
            new[] { "A healthy worker is a happy worker!", "GlintWorks: health for everyone!", "Welcome, applicant! Interviews begin at dawn. Bring your own boots." },
            "[E] Inspect", facePlayer: false);

        FactoryStoryTools.MakeProp(props, "Interact_GlintBanner", BannerX, level.FloorY, b,
            new[] {
                "GLINTWORKS - HEALTH FOR EVERYONE! Your health. Our priority. Terms & Conditions Apply*",
                "'Health for everyone'... they must have a different definition of 'everyone' than we do."
            });

        FactoryStoryTools.MakeProp(props, "Interact_HiringDesk", DeskX, level.FloorY, b,
            new[] {
                "A small desk beside the gate. A stack of forms reads: APPLICATION FOR LINE WORK. WAGE: TWELVE MARKS A SHIFT.",
                "Below the wage, in smaller print: THE COMPANY IS NOT RESPONSIBLE FOR... the rest is smudged.",
                "Someone has crossed the wage out and written a lower number. In different ink."
            });

        FactoryStoryTools.MakeProp(props, "Interact_SupplyCrates", CratesX, level.FloorY, b,
            new[] {
                "Wooden crates stacked by the lantern, stencilled: GLINTWORKS - HANDLE WITH CARE.",
                "One crate is cracked. Whatever is inside has stained the straw a familiar green-purple."
            });

        // ---- 4. Doors: back to Elixarium (left), forward to Glintworks (right) ----
        var exits = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var back = exits.FirstOrDefault(s => s.gameObject.name.StartsWith("BackDoor"));
        var forward = exits.FirstOrDefault(s => s != back);
        if (forward == null) { Debug.LogError("[FactoryOffice] No forward exit found in the copied scene."); return; }

        if (back == null)
        {
            var backGo = Object.Instantiate(forward.gameObject, forward.transform.parent);
            back = backGo.GetComponent<SceneExit>();
            back.gameObject.name = "BackDoor_ToElixarium";
        }
        SetString(back, "sceneToLoad", Elixarium);
        back.gameObject.name = "BackDoor_ToElixarium";
        SetX(back.gameObject, b.min.x + 1.2f);
        back.gameObject.SetActive(true);

        forward.gameObject.name = "ExitDoor_ToGlintworks";
        SetString(forward, "sceneToLoad", Glintworks);
        SetX(forward.gameObject, b.max.x - 2.5f);
        forward.gameObject.SetActive(true);

        // ---- 5. Spawn points: default at the gate (left), return spawn from Glintworks (right) ----
        var player = GameObject.FindGameObjectWithTag("Player");
        var start = GameObject.Find("SpawnPoint_Start");
        if (start != null) SetX(start, b.min.x + 4f);
        if (player != null && start != null)
            player.transform.position = new Vector3(b.min.x + 4f, player.transform.position.y, 0f);
        EnsureSpawn("SpawnPoint_FromGlintworks", Glintworks, b.max.x - 6.5f);

        // ---- 6. Camera ----
        var cam = Object.FindFirstObjectByType<CameraFollow>();
        if (cam != null)
        {
            var cso = new SerializedObject(cam);
            cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
            cso.ApplyModifiedPropertiesWithoutUndo();
            cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;
        }

        level.Apply();
        SaveScene();

        // ---- 7. Elixarium: forward exit now leads to the Front Office; add return spawn ----
        EditorSceneManager.OpenScene(FindScene(Elixarium));
        var eExit = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(s => s.gameObject.name.StartsWith("ExitDoor"));
        if (eExit == null) { Debug.LogError("[FactoryOffice] Elixarium has no exit door."); return; }
        SetString(eExit, "sceneToLoad", Office);
        eExit.gameObject.name = "ExitDoor_ToFrontOffice";
        var eLevel = Object.FindFirstObjectByType<LevelLayout>();
        eLevel.Apply();
        var ePlayer = GameObject.FindGameObjectWithTag("Player");
        EnsureSpawn("SpawnPoint_FromFrontOffice", Office, eLevel.LevelBounds.max.x - 6.5f, ePlayer);
        SaveScene();

        // ---- 8. Glintworks: back door now leads to the Front Office ----
        EditorSceneManager.OpenScene(FindScene(Glintworks));
        var gBack = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(s => s.gameObject.name.StartsWith("BackDoor"));
        if (gBack != null)
        {
            SetString(gBack, "sceneToLoad", Office);
            gBack.gameObject.name = "BackDoor_ToFrontOffice";
        }
        else Debug.LogWarning("[FactoryOffice] Glintworks has no back door; skipping its rewiring.");
        SaveScene();

        // ---- 9. Build list: insert the office before Glintworks, keep everything else ----
        var list = EditorBuildSettings.scenes.ToList();
        if (list.All(s => s.path != op))
        {
            int idx = list.FindIndex(s => s.path.EndsWith("/" + Glintworks + ".unity"));
            if (idx < 0) idx = list.Count;
            list.Insert(idx, new EditorBuildSettingsScene(op, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        EditorSceneManager.OpenScene(op);
        Debug.Log("[FactoryOffice] Front Office created and wired: Elixarium > Front Office > Glintworks. Press Play from the Factory to walk the full chain.");
    }

    // ---------------- helpers ----------------

    static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    static void EnsureSpawn(string name, string arrivingFromScene, float x, GameObject player = null)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            SetX(existing, x);
            SetString(existing.GetComponent<PlayerSpawnPoint>(), "arrivingFromScene", arrivingFromScene);
            return;
        }

        var group = GameObject.Find("SpawnPoints");
        var go = new GameObject(name);
        if (group != null) go.transform.SetParent(group.transform, false);
        var comp = go.AddComponent<PlayerSpawnPoint>();
        SetString(comp, "arrivingFromScene", arrivingFromScene);
        if (player != null)
        {
            var so = new SerializedObject(comp);
            so.FindProperty("scenePlayer").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        SetX(go, x);
    }

    static void SaveScene()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }

    static string FindScene(string name)
    {
        return AssetDatabase.FindAssets(name + " t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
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

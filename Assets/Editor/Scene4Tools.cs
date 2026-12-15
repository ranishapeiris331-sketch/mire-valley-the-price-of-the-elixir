#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builds the scene that comes after Glintworks.
// 1. Drop the new backdrop into Assets/ named "<Something>_Backdrop.png" (e.g. "Tower_Backdrop.png").
// 2. Run Tools/Factory/4 Create Next Scene From Glintworks.
// The scene name is taken from the backdrop name (e.g. "Level3_Tower"), Glintworks' forward
// door is wired to it, and everything is added to Build Profiles in chain order.
public static class Scene4Tools
{
    const float ViewHeight = 9f;
    const string Glintworks = "Level2_Glintworks";
    static readonly string[] KnownBackdrops = { "Factory_Backdrop", "Elixarium_Backdrop", "Glintworks_Backdrop" };

    [MenuItem("Tools/Factory/4 Create Next Scene From Glintworks")]
    public static void CreateNextScene()
    {
        string artPath = FindNewBackdrop();
        if (artPath == null) return;
        string sceneName = Path.GetFileNameWithoutExtension(artPath);
        if (sceneName.EndsWith("_Backdrop")) sceneName = sceneName.Substring(0, sceneName.Length - "_Backdrop".Length);

        string glintPath = FindScene(Glintworks);
        if (glintPath == null) { Debug.LogError(Glintworks + ".unity not found."); return; }
        string dir = Path.GetDirectoryName(glintPath).Replace('\\', '/');
        string dstPath = dir + "/" + sceneName + ".unity";
        if (File.Exists(dstPath)) { Debug.LogError(dstPath + " already exists. Delete it to rebuild."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Import the new backdrop as a sprite, same settings as the other backdrops.
        var imp = (TextureImporter)AssetImporter.GetAtPath(artPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;
        imp.maxTextureSize = 8192;
        imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);

        // ---- 1. Copy Glintworks and reskin it ----
        AssetDatabase.CopyAsset(glintPath, dstPath);
        EditorSceneManager.OpenScene(dstPath);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        var lso = new SerializedObject(level);
        var sr = (SpriteRenderer)lso.FindProperty("backdrop").objectReferenceValue;

        level.Apply();
        Bounds old = level.LevelBounds;      // Glintworks' layout, for proportional repositioning
        float oldW = old.size.x;

        sr.sprite = sprite;
        sr.color = Color.white;
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.FindProperty("floorHeight").floatValue = 0.15f;
        lso.ApplyModifiedPropertiesWithoutUndo();
        level.Apply();
        Bounds b = level.LevelBounds;

        // Shift the gameplay objects to match the new width, like BackdropSwapTools does.
        var gameplay = GameObject.Find("GAMEPLAY");
        if (gameplay != null)
            foreach (Transform t in gameplay.transform)
            {
                var p = t.position;
                p.x = b.center.x + (p.x - old.center.x) * (b.size.x / oldW);
                t.position = p;
            }

        // Back door: leads one step back to Glintworks.
        var back = GameObject.Find("BackDoor_ToElixarium");
        if (back == null) { Debug.LogError("Copied scene has no BackDoor_ToElixarium."); return; }
        back.name = "BackDoor_ToGlintworks";
        SetString(back.GetComponent<SceneExit>(), "sceneToLoad", Glintworks);
        SetX(back, b.min.x + 1.2f);

        // Forward door: stays disabled until the scene after this one is built.
        var forward = GameObject.Find("ExitDoor_ToNextScene (enable when it exists)");
        if (forward != null)
        {
            forward.name = "ExitDoor_ToNextScene (enable when it exists)";
            SetString(forward.GetComponent<SceneExit>(), "sceneToLoad", "");
            SetX(forward, b.max.x - 2.5f);
        }

        SetX(GameObject.Find("SpawnPoint_Start"), b.min.x + 4f);
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) SetX(player, b.min.x + 4f);

        var cam = Object.FindFirstObjectByType<CameraFollow>();
        if (cam != null)
        {
            var cso = new SerializedObject(cam);
            cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
            cso.ApplyModifiedPropertiesWithoutUndo();
            cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;
        }

        level.Apply();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();

        // ---- 2. Wire Glintworks' forward door to the new scene ----
        EditorSceneManager.OpenScene(glintPath);
        var gLevel = Object.FindFirstObjectByType<LevelLayout>();
        gLevel.Apply();
        Bounds gb = gLevel.LevelBounds;
        var gForward = GameObject.Find("ExitDoor_ToNextScene (enable when it exists)");
        if (gForward == null)
            gForward = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(x => x.gameObject.name.StartsWith("ExitDoor_ToNextScene"))?.gameObject;
        if (gForward != null)
        {
            gForward.SetActive(true);
            gForward.name = "ExitDoor_To" + sceneName;
            SetString(gForward.GetComponent<SceneExit>(), "sceneToLoad", sceneName);
            SetX(gForward, gb.max.x - 2.5f);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
        else Debug.LogWarning("[Scene4Tools] Glintworks' forward exit was not found; wire it by hand.");

        // ---- 3. Build order: Factory > Elixarium > Glintworks > new scene ----
        string factoryPath = FindScene("Factory-Scene");
        string elixPath = FindScene("Level2_Elixarium");
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (string p in new[] { factoryPath, elixPath, glintPath, dstPath })
            if (p != null && list.All(s => s.path != p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();

        EditorSceneManager.OpenScene(dstPath);
        Debug.Log("[Scene4Tools] '" + sceneName + "' created, Glintworks' exit wired, build order set (" + list.Count + " scenes). " +
                  "Edit the NPC and interactable dialogue in the new scene, and check the yellow floor line.");
    }

    static string FindNewBackdrop()
    {
        var candidates = AssetDatabase.FindAssets("t:Texture2D")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p).EndsWith("_Backdrop") && !KnownBackdrops.Contains(Path.GetFileNameWithoutExtension(p)))
            .ToList();
        if (candidates.Count == 0)
        {
            Debug.LogError("[Scene4Tools] No new backdrop found. Drop the art into Assets/ named '<Something>_Backdrop.png' (e.g. 'Tower_Backdrop.png').");
            return null;
        }
        if (candidates.Count > 1)
        {
            Debug.LogError("[Scene4Tools] Several new backdrops found: " + string.Join(", ", candidates) + ". Keep only one, or rename the others.");
            return null;
        }
        return candidates[0];
    }

    static string FindScene(string name)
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

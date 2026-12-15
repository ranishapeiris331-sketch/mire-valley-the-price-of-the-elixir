#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Factory/8 Build Factory Entrance (Art + Key Holder + Scene Chain)
//
// 1. Paints Level2_FrontOffice with Assets/Factory_Entrance_Backdrop.png - the
//    GlintWorks entrance lobby with the key board on the wall.
// 2. Rebuilds the entrance props (key holder, punch clock, night roster) so the hotspots
//    sit over the painted art. The key board is a plot plant: hook eleven is empty.
// 3. Wires every door and spawn point of the five scenes into one loop:
//       Factory-Scene <-> Level2_Elixarium <-> Level2_FrontOffice <-> Level2_Glintworks <-> ControlChamber
//    Door targets are written into each scene (no reliance on prefab defaults), each
//    arrival lands beside the door it came through, and the build list is set in this order.
// Safe to re-run: props and wiring are rebuilt from these rules.
public static class FactoryEntranceTools
{
    const float ViewHeight = 9f;
    const string ArtPath = "Assets/Factory_Entrance_Backdrop.png";

    const string Factory = "Factory-Scene";
    const string Elixarium = "Level2_Elixarium";
    const string Office = "Level2_FrontOffice";
    const string Glintworks = "Level2_Glintworks";
    const string Chamber = "ControlChamber";

    // left to right, the order the player walks them
    static readonly string[] Chain = { Factory, Elixarium, Office, Glintworks, Chamber };

    [MenuItem("Tools/Factory/8 Build Factory Entrance (Art + Key Holder + Scene Chain)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Entrance] Exit Play mode before running the entrance setup.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var paths = new Dictionary<string, string>();
        foreach (string name in Chain)
        {
            string p = FindScene(name);
            if (p == null) { Debug.LogError("[Entrance] " + name + ".unity not found in the project."); return; }
            paths[name] = p;
        }

        // ---- 1 + 2. Front Office: new art and the entrance props ----
        EditorSceneManager.OpenScene(paths[Office]);
        if (!PaintOffice()) return;
        BuildEntranceProps();

        // ---- 3. Every scene: forward / back door and the spawns for each arrival ----
        for (int i = 0; i < Chain.Length; i++)
        {
            string prev = i > 0 ? Chain[i - 1] : null;
            string next = i < Chain.Length - 1 ? Chain[i + 1] : null;
            EditorSceneManager.OpenScene(paths[Chain[i]]);
            WireScene(Chain[i], prev, next);
        }

        // ---- 4. Build list in walking order, everything else after ----
        var list = new List<EditorBuildSettingsScene>();
        foreach (string name in Chain) list.Add(new EditorBuildSettingsScene(paths[name], true));
        foreach (var s in EditorBuildSettings.scenes)
            if (list.All(x => x.path != s.path)) list.Add(s);
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene(paths[Office]);
        Debug.Log("[Entrance] Done. Art, key holder and props are in " + Office + "; doors and spawns wired " +
                  string.Join(" > ", Chain.Select(Pretty)) + "; build list set to " + list.Count + " scenes.");
    }

    // ---------------- Front Office art ----------------

    static bool PaintOffice()
    {
        if (!File.Exists(ArtPath))
        {
            Debug.LogError("[Entrance] " + ArtPath + " is missing. Regenerate the backdrop or fix the path.");
            return false;
        }
        AssetDatabase.ImportAsset(ArtPath, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ArtPath);
        if (imp == null) { Debug.LogError("[Entrance] Could not import " + ArtPath + "."); return false; }
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single ||
            !Mathf.Approximately(imp.spritePixelsPerUnit, 100f))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.maxTextureSize = 8192;
            imp.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
        if (sprite == null) { Debug.LogError("[Entrance] " + ArtPath + " did not import as a Sprite."); return false; }

        var level = Object.FindAnyObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("[Entrance] No LevelLayout in " + Office + "."); return false; }
        level.Apply();
        Bounds old = level.LevelBounds;

        var lso = new SerializedObject(level);
        var sr = (SpriteRenderer)lso.FindProperty("backdrop").objectReferenceValue;
        sr.sprite = sprite;
        sr.color = Color.white;
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.FindProperty("floorHeight").floatValue = 0.15f;   // the empty floor strip in the painting
        lso.ApplyModifiedPropertiesWithoutUndo();
        level.Apply();
        Bounds b = level.LevelBounds;

        // Keep the objects where they stand on the painted floor; only stretch them if the
        // new art is a different shape than the one it replaced.
        float ratio = old.size.x > 0.01f ? b.size.x / old.size.x : 1f;
        if (Mathf.Abs(ratio - 1f) > 0.01f)
        {
            var gameplay = GameObject.Find("GAMEPLAY");
            if (gameplay != null)
                foreach (Transform t in gameplay.transform)
                {
                    var p = t.position;
                    p.x = b.center.x + (p.x - old.center.x) * ratio;
                    t.position = p;
                }
            Debug.Log("[Entrance] Art width changed (" + old.size.x.ToString("F2") + " > " + b.size.x.ToString("F2") +
                      "), gameplay stretched by " + ratio.ToString("F3") + ". Check the yellow floor line.");
        }

        var cam = Object.FindAnyObjectByType<CameraFollow>();
        if (cam != null)
        {
            var cso = new SerializedObject(cam);
            cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
            cso.ApplyModifiedPropertiesWithoutUndo();
            cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;
        }

        MarkDirty();
        return true;
    }

    static void BuildEntranceProps()
    {
        var level = Object.FindAnyObjectByType<LevelLayout>();
        if (level == null) return;
        level.Apply();
        Bounds b = level.LevelBounds;
        float floorY = level.FloorY;
        Transform props = FactoryStoryTools.FindOrCreateGroup("Interactables");

        // The key board: the story says one key is missing from the board (the vault key
        // Glint mentions in ControlChamber). This is where the player first sees that gap.
        // The fractions follow the painting: punch clock left of the board, key board in the
        // middle, roster on the panel between the board and the doors.
        MakeProp(props, "Interact_KeyHolder", "Key Holder", 0.42f, floorY, b, new[]
        {
            "A board of numbered hooks behind the gate. Brass keys for the offices, iron keys for the machines, a thin silver one for the cellar.",
            "Every hook has its key and its paper tag. Every hook but one - number eleven, a polished outline where a key used to hang.",
            "Under eleven, in careful pencil: 'VAULT - G.' Someone has tried to rub it out. The pencil has won."
        });

        MakeProp(props, "Interact_PunchClock", "Punch Clock", 0.26f, floorY, b, new[]
        {
            "A punch clock on a bracket by the door. Each worker's card hangs on a nail beneath it, and every card reads the same: twelve hours, six days.",
            "At the back of the rack, a card that has not been punched in weeks. The name has worn away. The street is yours.",
            "The card tucked in front of it is new and blank, with tomorrow's date already inked in the corner. Your name is not on it yet."
        });

        MakeProp(props, "Interact_NightRoster", "Night Roster", 0.50f, floorY, b, new[]
        {
            "The night roster, pinned by the gate. Two columns: GATE and VAULT. The vault column is shorter, and the last three names are crossed out.",
            "At the bottom, in fresh ink: 'NO ENTRY WITHOUT GLINT. NO EXCEPTIONS.' The board behind it is older than the paint on the wall.",
            "Someone small has written in the margin: 'ask about mother.' The ink is the same as the new sign."
        });

        level.Apply();
        MarkDirty();
    }

    static void MakeProp(Transform parent, string objectName, string displayName, float xFrac,
        float floorY, Bounds level, string[] lines)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject(objectName);
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(level.min.x + level.size.x * xFrac, floorY + 1.3f, 0f);

        var col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2f, 2.6f);   // wall-height hotspot, wide enough to walk into

        var it = root.AddComponent<Interactable>();
        var so = new SerializedObject(it);
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("promptText").stringValue = "[E] Inspect";
        var arr = so.FindProperty("lines");
        arr.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) arr.GetArrayElementAtIndex(i).stringValue = lines[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------- doors + spawns ----------------

    static void WireScene(string sceneName, string prev, string next)
    {
        var level = Object.FindAnyObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("[Entrance] " + sceneName + " has no LevelLayout; skipped."); return; }
        level.Apply();
        Bounds b = level.LevelBounds;

        var exits = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include);
        SceneExit back = exits.FirstOrDefault(e => e.name.StartsWith("BackDoor"));
        SceneExit forward = exits.FirstOrDefault(e => e != back);

        if (prev != null)
        {
            if (back == null)
            {
                if (forward == null) { Debug.LogError("[Entrance] " + sceneName + ": no door to copy for a back door."); return; }
                back = Object.Instantiate(forward, forward.transform.parent);
            }
            back.gameObject.name = "BackDoor_To" + Pretty(prev);
            back.gameObject.SetActive(true);
            SetString(back, "sceneToLoad", prev);
            SetX(back.gameObject, b.min.x + 1.2f);
        }
        else if (back != null)
        {
            back.gameObject.SetActive(false);   // first scene: nothing behind it yet
        }

        if (next != null)
        {
            if (forward == null) { Debug.LogError("[Entrance] " + sceneName + ": no forward door."); return; }
            forward.gameObject.name = "ExitDoor_To" + Pretty(next);
            forward.gameObject.SetActive(true);
            SetString(forward, "sceneToLoad", next);
            SetX(forward.gameObject, b.max.x - 2.5f);
        }
        else if (forward != null)
        {
            forward.gameObject.SetActive(false);   // last scene: no door onward
        }

        WireSpawns(sceneName, level, b, prev, next);

        level.Apply();
        MarkDirty();
    }

    static void WireSpawns(string sceneName, LevelLayout level, Bounds b, string prev, string next)
    {
        var spawns = Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include).ToList();
        var player = GameObject.FindGameObjectWithTag("Player");

        // Default spawn: used only when Play starts in this scene. Keep it left of the action.
        var fallback = spawns.FirstOrDefault(s => string.IsNullOrEmpty(GetString(s, "arrivingFromScene")));
        if (fallback != null) Place(fallback, b.min.x + 4f, level.FloorY, player);

        var required = new List<KeyValuePair<string, bool>>();   // scene -> comes from the left?
        if (prev != null) required.Add(new KeyValuePair<string, bool>(prev, true));
        if (next != null) required.Add(new KeyValuePair<string, bool>(next, false));

        var named = spawns.Where(s => s != fallback && !string.IsNullOrEmpty(GetString(s, "arrivingFromScene"))).ToList();
        var used = new HashSet<PlayerSpawnPoint>();
        var keep = new HashSet<PlayerSpawnPoint>();

        foreach (var req in required)
        {
            PlayerSpawnPoint spawn = named.FirstOrDefault(s =>
            {
                if (used.Contains(s)) return false;
                string from = GetString(s, "arrivingFromScene");
                return from == req.Key || s.name == "SpawnPoint_From" + Pretty(req.Key);
            });

            if (spawn == null)
                spawn = named.FirstOrDefault(s => !used.Contains(s));   // repurpose a stale spawn

            if (spawn == null)
            {
                var go = new GameObject("SpawnPoint_From" + Pretty(req.Key));
                var group = GameObject.Find("SpawnPoints");
                if (group != null) go.transform.SetParent(group.transform, false);
                spawn = go.AddComponent<PlayerSpawnPoint>();
            }

            used.Add(spawn);
            keep.Add(spawn);
            spawn.gameObject.name = "SpawnPoint_From" + Pretty(req.Key);
            spawn.gameObject.SetActive(true);
            SetString(spawn, "arrivingFromScene", req.Key);
            Place(spawn, req.Value ? b.min.x + 3.6f : b.max.x - 6.5f, level.FloorY, player);
        }

        // A spawn no door can ever reach is dead weight; switch it off instead of deleting it.
        foreach (var stale in named.Where(s => !keep.Contains(s)))
        {
            stale.gameObject.SetActive(false);
            Debug.Log("[Entrance] " + sceneName + ": switched off unreachable spawn '" + stale.name + "'.", stale);
        }
    }

    static void Place(PlayerSpawnPoint spawn, float x, float floorY, GameObject player)
    {
        var p = spawn.transform.position;
        p.x = x;
        p.y = floorY + 0.02f;
        spawn.transform.position = p;

        var so = new SerializedObject(spawn);
        if (player != null) so.FindProperty("scenePlayer").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------- helpers ----------------

    static void MarkDirty()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
    }

    static string GetString(Object o, string prop) => new SerializedObject(o).FindProperty(prop).stringValue;

    static void SetString(Object o, string prop, string value)
    {
        var so = new SerializedObject(o);
        so.FindProperty(prop).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetX(GameObject g, float x)
    {
        var p = g.transform.position;
        p.x = x;
        g.transform.position = p;
    }

    static string Pretty(string sceneName) =>
        sceneName.Replace("Level2_", "").Replace("-Scene", "").Replace(" ", "");

    static string FindScene(string name)
    {
        return AssetDatabase.FindAssets(name + " t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith("/" + name + ".unity"));
    }
}
#endif

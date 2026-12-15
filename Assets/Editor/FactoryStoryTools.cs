#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools/Factory/4 Populate Story (NPCs & Props)
// Builds the Factory scene's story content from Factory_Scene-Story.docx:
//   1 Brask (gate)  2 Glint (entrance)  3 Ember (line)  4 Pipefitter  5 Old Tinker
//   6 Sludge leak + barrels (rear yard)  7 Mira (dispensary)   [exit door already wired]
// NPCs are added under the scene's "NPCs" group, props under "Interactables".
// Objects created by this tool are rebuilt every run, so fixed placement always wins.
// Hand-tune afterwards by moving the objects in the Scene view (the tool will
// overwrite those tweaks on the next run).
public static class FactoryStoryTools
{
    const string SceneName = "Factory-Scene";

    // left-to-right placement as a fraction of the level width
    const float BraskX = 0.08f, GlintX = 0.18f, EmberX = 0.32f,
                PipefitterX = 0.46f, TinkerX = 0.58f, LeakX = 0.72f,
                BarrelsX = 0.78f, MiraX = 0.88f;
    const float PersonHeight = 2.2f, MascotHeight = 1.6f;

    [MenuItem("Tools/Factory/4 Populate Story (NPCs & Props)")]
    public static void Run()
    {
        string scenePath = AssetDatabase.FindAssets(SceneName + " t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith("/" + SceneName + ".unity"));
        if (scenePath == null) { Debug.LogError("[FactoryStory] Factory-Scene.unity not found."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(scenePath);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("[FactoryStory] No LevelLayout in the scene."); return; }
        level.Apply();
        Bounds b = level.LevelBounds;
        float floorY = level.FloorY;

        Transform npcs = FindOrCreateGroup("NPCs");
        Transform props = FindOrCreateGroup("Interactables");

        // ---- NPCs (in implementation order, left to right) ----
        MakeNPC(npcs, "NPC_ForemanBrask", "NPC_ForemanBrask", "Foreman Brask", BraskX, PersonHeight, floorY, b,
            new[] {
                "Name? ... MC, then. Line work. Twelve marks a shift, six days a week. No questions, no complaints, no visitors past the gate.",
                "You need the work? Then you start now. Boots, gloves, goggles from the crate. The machines don't wait and neither does the quota.",
                "The fumes? The air's been like that for years. Nobody's dropped dead yet.",
                "The healing elixir? Dispensary, third floor. The company alchemist handles it. Employee discount - if you last long enough to use it. Move along."
            },
            new[] { "Next! Next!", "The quota doesn't fill itself.", "You there - the line is this way." });

        MakeNPC(npcs, "NPC_Glint", "NPC_Glint", "Glint", GlintX, MascotHeight, floorY, b,
            new[] { "Welcome, worker! A healthy worker is a happy worker! GlintWorks: health for everyone!" },
            new[] { "A healthy worker is a happy worker!", "GlintWorks: health for everyone!" },
            "[E] Inspect", facePlayer: false);

        MakeNPC(npcs, "NPC_Ember", "NPC_Ember", "Ember", EmberX, PersonHeight, floorY, b,
            new[] {
                "Careful with those bottles! One crack and Brask takes it out of our pay.",
                "Me? I've worked the line since I was ten. I know every machine on this floor better than the people who built them.",
                "I was going to study at the capital, once. Then Mother got sick, and the elixirs cost more than dreams do.",
                "Half the village is sick. And half the workers here spend their wages at the dispensary just to stay on their feet.",
                "So the only place that pays us is also the only place we can afford the cure. Funny, isn't it? Now don't repeat that - people who ask questions here stop getting shifts."
            },
            new[] { "Careful with those bottles!", "Another shift, another quota.", "Don't repeat what I said. Please." });

        MakeNPC(npcs, "NPC_Pipefitter", "NPC_Pipefitter", "Pipefitter", PipefitterX, PersonHeight, floorY, b,
            new[] {
                "You're not supposed to be down here. This section is maintenance only.",
                "These? The byproduct line. Don't ask where it goes.",
                "Kid, I fix pipes. I don't follow them. The last fitter who followed one to the end doesn't work here anymore. Doesn't live anywhere anymore, far as anyone knows.",
                "Smart. Now get back on the floor before Brask counts heads."
            },
            new[] { "Drip... drip... drip...", "That pipe was green yesterday.", "Maintenance only, kid." });

        MakeNPC(npcs, "NPC_OldTinker", "NPC_OldTinker", "Old Tinker", TinkerX, PersonHeight, floorY, b,
            new[] {
                "Hand me the spanner, would you? No, the other- yes. Thank you.",
                "Forty-two years on these machines. They were going to pension me off, until the new reactor started failing. Now suddenly I'm 'part of the family' again.",
                "The reactor? It's held together with hope and wire. But careful - that's not the sort of thing you say out loud anymore.",
                "When they no longer need you, they open the door, and that's all you get. Forty-two years, and the door. At least here I'm still useful.",
                "Listen, girl. If you ever hear the night bell, stay away from the rear yard. Whatever they're loading out there, it isn't crates of 'health for everyone'."
            },
            new[] { "Hope and wire, girl. Hope and wire.", "Forty-two years...", "Hand me the spanner." });

        MakeNPC(npcs, "NPC_AlchemistMira", "NPC_AlchemistMira", "Alchemist Mira", MiraX, PersonHeight, floorY, b,
            new[] {
                "You're the new hire. Hands, please. ... The fumes got you coughing already? They all do, the first month.",
                "The Elixir of Cleansing? Yes, we stock it. It's genuine - I prepare it myself. But it isn't cheap.",
                "With the employee discount? More than a month of your shifts. The full course, more than two. And that's if the price doesn't rise again.",
                "The price rises every season. There's never a shortage of buyers. Half my customers are our own workers - they spend their wages here just to stay well enough to earn them.",
                "It's company policy. I mix the elixirs. I don't set the prices, and I don't ask about the ledger. Now if you'll excuse me, I have a queue."
            },
            new[] { "Next, please.", "I mix the elixirs. I don't set the prices.", "Hands, please." });

        // ---- Props ----
        MakeProp(props, "Interact_GlintBanner", GlintX + 0.03f, floorY, b,
            new[] {
                "GLINTWORKS - HEALTH FOR EVERYONE! Your health. Our priority. Terms & Conditions Apply*",
                "'Health for everyone'... they must have a different definition of 'everyone' than we do."
            });

        MakeProp(props, "Interact_SludgeLeak", LeakX, floorY, b,
            new[] {
                "A joint in the byproduct line is leaking. The sludge has the same green-purple sheen as the village stream.",
                "The plants along the wall are dead, just like the plants by the stream back home.",
                "The same colour as the stream back home. That's a coincidence. It has to be a coincidence."
            });

        MakeProp(props, "Interact_Barrels", BarrelsX, floorY, b,
            new[] {
                "Barrels stacked at the loading dock. No labels - just the GlintWorks logo painted over something older.",
                "Whatever they're loading out here at night, it isn't crates of 'health for everyone'."
            });

        level.Apply();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[FactoryStory] Factory story rebuilt: 6 NPCs + 3 props on the floor line. If anything overlaps backdrop art, just drag it in the Scene view.");
    }

    // ---------------- helpers ----------------

    public static Transform FindOrCreateGroup(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) return go.transform;
        var created = new GameObject(name);
        created.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        return created.transform;
    }

    public static void MakeNPC(Transform parent, string objectName, string artAsset, string displayName,
        float xFrac, float height, float floorY, Bounds level, string[] lines, string[] ambient,
        string prompt = "[E] Talk", bool facePlayer = true)
    {
        // This tool owns these objects: rebuild them so fixed placement always wins.
        Transform existing = parent.Find(objectName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Sprite sprite = LoadSprite(artAsset);
        if (sprite == null) { Debug.LogError("[FactoryStory] Missing sprite asset '" + artAsset + "'. NPC skipped."); return; }

        var root = new GameObject(objectName);
        root.transform.SetParent(parent, false);

        float scale = height / sprite.bounds.size.y;
        root.transform.localScale = Vector3.one * scale;
        float x = level.min.x + level.size.x * xFrac;
        root.transform.position = new Vector3(x, floorY, 0f);

        // The sprite child sits at root-local (−cx, −minY): the root's own scale then
        // multiplies that offset, putting the artwork's feet exactly on the floor line
        // and centring it on the root, whatever the source image size or pivot.
        Bounds sb = sprite.bounds;
        var child = new GameObject("Sprite", typeof(SpriteRenderer));
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = new Vector3(-sb.center.x, -sb.min.y, 0f);
        child.GetComponent<SpriteRenderer>().sprite = sprite;

        var col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(sb.size.x, sb.size.y);
        col.offset = new Vector2(0f, sb.center.y - sb.min.y);

        var npc = root.AddComponent<NPC>();
        var so = new SerializedObject(npc);
        so.FindProperty("displayName").stringValue = displayName;
        so.FindProperty("promptText").stringValue = prompt;
        so.FindProperty("facePlayer").boolValue = facePlayer;
        SetLines(so, "lines", lines);
        SetLines(so, "ambientLines", ambient);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void MakeProp(Transform parent, string objectName, float xFrac, float floorY, Bounds level, string[] lines)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject(objectName);
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(level.min.x + level.size.x * xFrac, floorY + 0.9f, 0f);

        var col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.4f, 1.8f);

        var it = root.AddComponent<Interactable>();
        var so = new SerializedObject(it);
        so.FindProperty("displayName").stringValue = objectName.Substring("Interact_".Length);
        so.FindProperty("promptText").stringValue = "[E] Inspect";
        SetLines(so, "lines", lines);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Sprite LoadSprite(string assetName)
    {
        string path = AssetDatabase.FindAssets(artFilter(assetName))
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == assetName);
        if (path == null) return null;

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.maxTextureSize = 8192;
            imp.SaveAndReimport();
        }
        // Tiny pixel-art assets (64x96) look blurry when scaled up with bilinear
        // filtering; crisp them up with point filtering. Large paintings keep default.
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex != null && Mathf.Max(tex.width, tex.height) <= 128 && imp != null && imp.filterMode != FilterMode.Point)
        {
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static string artFilter(string assetName) => assetName + " t:Texture2D";

    static void SetLines(SerializedObject so, string prop, string[] values)
    {
        var arr = so.FindProperty(prop);
        arr.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            arr.GetArrayElementAtIndex(i).stringValue = values[i];
    }
}
#endif

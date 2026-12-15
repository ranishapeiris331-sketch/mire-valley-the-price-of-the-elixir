#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Turns ControlChamber into the boss scene from the SWP document:
// Glint (owner of the Elixarium, "GlintWorks / Glint & Co"), Ember the dragon
// (raised by Glint, guards the elixir vault), the "Health for Everyone" billboard,
// the control console and the elixir vault.
public static class BossTools
{
    const string SceneName = "ControlChamber";

    [MenuItem("Tools/Factory/7 Add Glint Boss Conversation (ControlChamber)")]
    public static void AddBossConversation()
    {
        string scenePath = AssetDatabase.FindAssets(SceneName + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith("/" + SceneName + ".unity"));
        if (scenePath == null) { Debug.LogError("ControlChamber.unity not found."); return; }
        if (GameObject.Find("NPC_Glint") != null) { Debug.Log("[BossTools] NPC_Glint already exists. Nothing to do."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(scenePath);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("No LevelLayout in ControlChamber."); return; }
        level.Apply();
        Bounds b = level.LevelBounds;
        float w = b.size.x;

        // ---- Glint: reuse the copied Pipefitter slot, moved to the far end of the chamber.
        var glint = GameObject.Find("NPC_Pipefitter");
        if (glint == null) { Debug.LogError("NPC_Pipefitter not found (expected a Glintworks copy)."); return; }
        glint.name = "NPC_Glint";
        SetX(glint, b.max.x - 7f);
        SetString(glint.GetComponent<NPC>(), "displayName", "Glint");
        SetString(glint.GetComponent<NPC>(), "promptText", "[E] Confront Glint");
        SetLines(glint.GetComponent<NPC>(), "lines",
            "An elf. On my floor. Do you know how much a broken worker costs me?",
            "I am Glint. Owner of the Elixarium. The pond, the pipes, and the pipes' contents - all me.",
            "Yes, the pond. Your mother's 'curse' is what we call run-off.",
            "You want the elixir. Everyone wants the elixir. That is rather the point of it.",
            "You have seen the billboard, I assume? 'Health for Everyone.' Terms and conditions apply.",
            "Reading them is your problem. One vial costs more than your village earns in a year.",
            "So. Final offer. Go home. Politely. Grieve quietly - it disturbs the other workers.",
            "You are still standing there. Ember! The vault. Our guest needs... convincing.",
            "(Something very large uncoils from the shadows above the vault.)");
        SetLines(glint.GetComponent<NPC>(), "ambientLines",
            "Efficiency is kindness, in aggregate.",
            "Do mind the carpet. It cost more than you.");

        // ---- Ember the dragon: a clone of Glint, one step left. Placeholder art until
        // NPC_Glint.png / NPC_Ember.png are added and Tools/Factory/4 is run.
        var ember = Object.Instantiate(glint, glint.transform.parent);
        ember.name = "NPC_Ember";
        SetX(ember, b.max.x - 10.5f);
        SetString(ember.GetComponent<NPC>(), "displayName", "Ember");
        SetString(ember.GetComponent<NPC>(), "promptText", "[E] Talk to the dragon");
        SetLines(ember.GetComponent<NPC>(), "lines",
            "Don't scream. It's tedious, and he makes me clean it up.",
            "I was hatched in that tank room. He fed me from the sludge pipes, so I would owe him every breath.",
            "A dragon who has never seen the sky will guard a door forever, if you tell him the door is the sky.",
            "Eleven years I have guarded that vault. No one ever told me what was inside.",
            "It's medicine. It was always just medicine.",
            "(Ember tears the vault door off its hinges and lays it at Glint's feet.)",
            "Take the vial, elf. Run. Before I remember I can simply refuse him.",
            "(To Glint:) And you and I are going to have a long talk about who owes whom.");
        SetLines(ember.GetComponent<NPC>(), "ambientLines",
            "...",
            "The chains on my wings are decorative. Mostly.");

        // ---- Billboard: 'Health for Everyone, T&C applied' (from the GDD).
        var billboard = GameObject.Find("Interact_SludgeTank");
        if (billboard != null)
        {
            billboard.name = "Interact_Billboard";
            SetX(billboard, b.min.x + w * 0.35f);
            SetString(billboard.GetComponent<Interactable>(), "displayName", "Billboard");
            SetString(billboard.GetComponent<Interactable>(), "promptText", "[E] Read");
            SetLines(billboard.GetComponent<Interactable>(), "lines",
                "'HEALTH FOR EVERYONE' - in letters ten feet tall.",
                "'*Terms and conditions apply.' - in letters one inch tall, bottom right.",
                "Someone has scratched underneath: 'APPLY TO WHOM?'");
        }
        else Debug.LogWarning("[BossTools] Interact_SludgeTank not found; billboard skipped.");

        // ---- Control console: every valve and wage slip in the Elixarium.
        var console = GameObject.Find("Interact_WastePipe");
        if (console != null)
        {
            console.name = "Interact_Console";
            SetX(console, b.min.x + w * 0.6f);
            SetString(console.GetComponent<Interactable>(), "displayName", "Control Console");
            SetLines(console.GetComponent<Interactable>(), "lines",
                "Every valve, wage slip and 'price adjustment' in the Elixarium runs from this desk.",
                "One key is missing from the board. The little brass one. Vault key.");
        }
        else Debug.LogWarning("[BossTools] Interact_WastePipe not found; console skipped.");

        // ---- Elixir vault: what all of this was for.
        var billboardObj = GameObject.Find("Interact_Billboard");
        if (billboardObj != null && GameObject.Find("Interact_Vault") == null)
        {
            var v = Object.Instantiate(billboardObj, billboardObj.transform.parent);
            v.name = "Interact_Vault";
            SetX(v, b.min.x + w * 0.8f);
            SetString(v.GetComponent<Interactable>(), "displayName", "Elixir Vault");
            SetLines(v.GetComponent<Interactable>(), "lines",
                "Behind reinforced glass: rows of little green vials.",
                "The label reads: ELIXIR - 1 VIAL. PRICE: A VILLAGE, MORE OR LESS.",
                "One slot is empty. Reserved.");
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[BossTools] Done. Glint, Ember, Billboard, Console and Vault are in ControlChamber. Drop NPC_Glint.png / NPC_Ember.png into Assets and run Tools/Factory/4 when you have the art.");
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
}
#endif

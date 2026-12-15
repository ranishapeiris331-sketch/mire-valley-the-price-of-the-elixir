#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class NpcSpriteTools
{
    static readonly string[] SceneNames = { "Factory-Scene", "Level2_Elixarium", "Level2_Glintworks", "ControlChamber" };

    [MenuItem("Tools/Factory/4 Apply NPC Sprites (all scenes)")]
    public static void ApplyAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string name in SceneNames)
        {
            string path = AssetDatabase.FindAssets(name + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => p.EndsWith("/" + name + ".unity"));
            if (path == null) { Debug.LogWarning("Scene not found: " + name); continue; }
            EditorSceneManager.OpenScene(path);
            ApplyOpenScene();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
        Debug.Log("[NpcSprites] Done.");
    }

    static void ApplyOpenScene()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        var pr = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
        if (pr == null) { Debug.LogError("No player sprite found."); return; }
        float targetHeight = pr.bounds.size.y;

        foreach (var npc in Object.FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string fileName = "NPC_" + npc.gameObject.name.Replace("NPC_", "").Replace("NPC", "");
            string alt = "NPC_" + npc.gameObject.name.Replace("NPC_", "");
            Sprite sprite = LoadSprite(fileName) ?? LoadSprite(alt) ?? LoadSprite(npc.gameObject.name);
            if (sprite == null)
            {
                Debug.LogWarning("[NpcSprites] No image for '" + npc.gameObject.name + "'. Looked for: " + fileName + ", " + alt);
                continue;
            }

            var sr = npc.GetComponent<SpriteRenderer>();
            if (sr == null) continue;
            sr.sprite = sprite;
            sr.color = Color.white;

            float oldScale = npc.transform.localScale.x;
            float h = sprite.bounds.size.y;
            float newScale = targetHeight / h;
            npc.transform.localScale = new Vector3(newScale, newScale, 1f);

            var col = npc.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                float k = oldScale / newScale;
                col.size *= k;
                col.offset *= k;
            }
            EditorUtility.SetDirty(npc);
        }

        var level = Object.FindFirstObjectByType<LevelLayout>();
        if (level != null) level.Apply();
    }

    static Sprite LoadSprite(string name)
    {
        string guid = AssetDatabase.FindAssets(name + " t:Texture2D").FirstOrDefault(g =>
            System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
        if (guid == null) return null;
        string path = AssetDatabase.GUIDToAssetPath(guid);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
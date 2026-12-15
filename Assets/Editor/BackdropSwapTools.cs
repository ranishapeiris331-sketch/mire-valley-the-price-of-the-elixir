#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BackdropSwapTools
{
    const float ViewHeight = 9f;

    [MenuItem("Tools/Factory/5 Swap Backdrop In Open Scene")]
    public static void Swap()
    {
        var scene = EditorSceneManager.GetActiveScene();
        string imageName =
            scene.name == "Factory-Scene" ? "Factory_Backdrop" :
            scene.name == "Level2_Elixarium" ? "Elixarium_Backdrop" : null;
        if (imageName == null) { Debug.LogError("Open Factory-Scene or Level2_Elixarium first."); return; }

        string path = AssetDatabase.FindAssets(imageName + " t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == imageName);
        if (path == null) { Debug.LogError("Image not found: " + imageName + ".png"); return; }

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;
        imp.maxTextureSize = 8192;
        imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        var cam = Object.FindFirstObjectByType<CameraFollow>();
        var player = GameObject.FindGameObjectWithTag("Player");
        if (level == null || cam == null || player == null) { Debug.LogError("Missing LevelLayout, CameraFollow or Player."); return; }

        level.Apply();
        Bounds old = level.LevelBounds;

        var lso = new SerializedObject(level);
        var sr = (SpriteRenderer)lso.FindProperty("backdrop").objectReferenceValue;
        sr.sprite = sprite;
        sr.color = Color.white;
        lso.FindProperty("backdropHeight").floatValue = ViewHeight;
        lso.ApplyModifiedPropertiesWithoutUndo();
        level.Apply();
        Bounds nb = level.LevelBounds;

        float r = nb.size.x / old.size.x;
        var gameplay = GameObject.Find("GAMEPLAY");
        if (gameplay != null)
            foreach (Transform t in gameplay.transform)
            {
                var p = t.position;
                p.x = nb.center.x + (p.x - old.center.x) * r;
                t.position = p;
            }

        foreach (var ex in Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool left = ex.transform.position.x < nb.center.x;
            SetX(ex.gameObject, left ? nb.min.x + 1.2f : nb.max.x - 2.5f);
        }

        foreach (var sp in Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool isDefault = string.IsNullOrEmpty(new SerializedObject(sp).FindProperty("arrivingFromScene").stringValue);
            float x = isDefault ? nb.min.x + 4f : nb.max.x - 6.5f;
            SetX(sp.gameObject, x);
            if (isDefault) SetX(player, x);
        }

        var cso = new SerializedObject(cam);
        cso.FindProperty("orthographicSize").floatValue = ViewHeight * 0.5f;
        cso.ApplyModifiedPropertiesWithoutUndo();
        cam.GetComponent<Camera>().orthographicSize = ViewHeight * 0.5f;

        level.Apply();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Backdrop] " + scene.name + " now " + nb.size.x.ToString("F1") + " wide. Check the yellow floor line.");
    }

    static void SetX(GameObject g, float x)
    {
        var p = g.transform.position; p.x = x; g.transform.position = p;
    }
}
#endif
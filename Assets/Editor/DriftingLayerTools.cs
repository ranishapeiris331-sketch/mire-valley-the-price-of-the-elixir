#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DriftingLayerTools
{
    [MenuItem("Tools/Factory/6 Add Drifting Layer From Selected Image")]
    public static void Add()
    {
        var tex = Selection.activeObject as Texture2D;
        if (tex == null) { Debug.LogError("Click your cloud or smoke PNG in the Project window first."); return; }

        string path = AssetDatabase.GetAssetPath(tex);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 100;
        imp.maxTextureSize = 8192;
        imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        var level = Object.FindFirstObjectByType<LevelLayout>();
        if (level == null) { Debug.LogError("No LevelLayout in this scene."); return; }
        level.Apply();
        Bounds b = level.LevelBounds;

        float layerHeight = b.size.y * 0.25f;
        float s = layerHeight / sprite.bounds.size.y;

        var go = new GameObject(tex.name);
        var env = GameObject.Find("ENVIRONMENT");
        if (env != null) go.transform.SetParent(env.transform, false);
        go.transform.position = new Vector3(b.center.x, b.max.y - layerHeight * 0.5f, 0f);
        go.transform.localScale = new Vector3(s, s, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -9;
        go.AddComponent<DriftingLayer>();

        Undo.RegisterCreatedObjectUndo(go, "Add Drifting Layer");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Layer] Added " + tex.name + ". Press Play to see it drift. Save with Ctrl+S.");
    }
}
#endif
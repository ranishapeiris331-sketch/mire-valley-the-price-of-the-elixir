#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools/Factory/9 Doors - Press E to Step Through
//
// Makes every door and entrance a real interaction: standing in it shows
// "[E] Enter the ..." and pressing E walks the character into the opening, fades
// the screen and loads the next scene.
// Also gives each scene a ScreenFader (the doors' Fader field was empty everywhere,
// so every scene change used to be a hard cut).
// Safe to re-run; it rewrites the same values.
public static class FactoryDoorTools
{
    static readonly string[] Chain =
    {
        "Factory-Scene", "Level2_Elixarium", "Level2_FrontOffice", "Level2_Glintworks", "ControlChamber"
    };

    static readonly Dictionary<string, string> PlaceNames = new Dictionary<string, string>
    {
        { "Factory-Scene", "factory yard" },
        { "Level2_Elixarium", "Elixarium" },
        { "Level2_FrontOffice", "front office" },
        { "Level2_Glintworks", "Glintworks" },
        { "ControlChamber", "control chamber" },
    };

    [MenuItem("Tools/Factory/9 Doors - Press E to Step Through")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Doors] Exit Play mode before running the door setup.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int wired = 0;
        foreach (string name in Chain)
        {
            string path = FindScene(name);
            if (path == null) { Debug.LogError("[Doors] " + name + ".unity not found in the project."); continue; }

            EditorSceneManager.OpenScene(path);
            wired += WireDoors(name);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Doors] Done. " + wired + " doors now open with E, with a fade on every scene change.");
    }

    static int WireDoors(string sceneName)
    {
        ScreenFader fader = EnsureFader(sceneName);
        SceneExit[] doors = Object.FindObjectsByType<SceneExit>(FindObjectsInactive.Include);
        int count = 0;

        foreach (SceneExit door in doors)
        {
            var so = new SerializedObject(door);
            string target = so.FindProperty("sceneToLoad").stringValue;

            so.FindProperty("fader").objectReferenceValue = fader;
            so.FindProperty("walkInTime").floatValue = 0.45f;
            so.FindProperty("stepInside").floatValue = 0.45f;
            so.FindProperty("promptText").stringValue = "[E] Enter the " + PlaceOf(target);
            so.FindProperty("bubbleOffset").vector3Value = new Vector3(0f, 0.45f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();

            var box = door.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
                if (box.size.y < 2.5f) box.size = new Vector2(2f, 3f);
            }
            count++;
        }
        return count;
    }

    // One full-screen black canvas per scene, so every door fades instead of cutting.
    static ScreenFader EnsureFader(string sceneName)
    {
        ScreenFader existing = Object.FindAnyObjectByType<ScreenFader>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        var go = new GameObject("ScreenFader", typeof(Canvas), typeof(CanvasGroup), typeof(ScreenFader));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;

        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)black.transform;
        rect.SetParent(go.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var image = black.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        var so = new SerializedObject(go.GetComponent<ScreenFader>());
        so.FindProperty("fadeTime").floatValue = 0.5f;
        so.ApplyModifiedPropertiesWithoutUndo();

        Debug.Log("[Doors] " + sceneName + ": added a ScreenFader for the scene changes.");
        return go.GetComponent<ScreenFader>();
    }

    static string PlaceOf(string scene)
    {
        string place;
        return PlaceNames.TryGetValue(scene, out place) ? place : scene;
    }

    static string FindScene(string name)
    {
        return AssetDatabase.FindAssets(name + " t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.EndsWith("/" + name + ".unity"));
    }
}
#endif

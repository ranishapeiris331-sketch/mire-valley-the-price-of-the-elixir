using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Converts the invisible BoxCollider2D environment (Ground / LeftWall / RightWall)
// into visible Tilemap layers that keep the exact same layers and approximate the
// same collision geometry. The old collider objects are disabled, not deleted, so
// you can restore them at any time via Tools > Tilemaps > Restore Old Colliders.
//
// Run from the Unity menu: Tools > Tilemaps > Convert All Scenes To Tilemaps
public static class TilemapConverter
{
    // ----- configuration -------------------------------------------------
    const string TileSpriteFolder = "Assets/ThirdParty/Tiles";
    const string TileAssetFolder = "Assets/ThirdParty/Tiles/TileAssets";

    static readonly (string spriteName, string assetName) GroundTopSpec = ("tile_0022", "Tile_GroundTop");
    static readonly (string spriteName, string assetName) GroundFillSpec = ("tile_0140", "Tile_GroundFill");
    static readonly (string spriteName, string assetName) WallSpec = ("tile_0142", "Tile_Wall");

    // 24 px sprites at 100 pixels-per-unit -> 0.24 world units per tile.
    const float CellSize = 0.24f;
    const int GroundSortingOrder = -5; // above backdrop (-10), below player (0)

    static readonly string[] ScenePaths =
    {
        "Assets/Scenes/ControlChamber.unity",
        "Assets/Scenes/Factory-Scene.unity",
        "Assets/Scenes/Level2_Elixarium.unity",
        "Assets/Scenes/Level2_FrontOffice.unity",
        "Assets/Scenes/Level2_Glintworks.unity",
    };

    static readonly string[] SourceObjectNames = { "Ground", "LeftWall", "RightWall" };
    // ---------------------------------------------------------------------

    [MenuItem("Tools/Tilemaps/Convert All Scenes To Tilemaps")]
    public static void ConvertAllScenes()
    {
        int converted = 0;
        foreach (var path in ScenePaths)
        {
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[TilemapConverter] Scene not found, skipped: {path}");
                continue;
            }
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (ConvertScene(scene, out string message))
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[TilemapConverter] Converted and saved {scene.name}: {message}");
                converted++;
            }
            else
            {
                Debug.LogWarning($"[TilemapConverter] Skipped {scene.name}: {message}");
            }
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Tilemap Converter",
            $"Converted {converted} of {ScenePaths.Length} scenes.\n\n" +
            "Old Ground/Wall objects were disabled (kept as fallback).\n" +
            "Use Tools > Tilemaps > Restore Old Colliders to bring them back.", "OK");
    }

    [MenuItem("Tools/Tilemaps/Convert Current Scene To Tilemap")]
    public static void ConvertCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (ConvertScene(scene, out string message))
        {
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[TilemapConverter] Converted {scene.name}: {message}");
        }
        else
        {
            Debug.LogWarning($"[TilemapConverter] Skipped {scene.name}: {message}");
        }
    }

    [MenuItem("Tools/Tilemaps/Restore Old Colliders (Current Scene)")]
    public static void RestoreCurrentScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var environment = FindEnvironment(scene);
        if (environment == null)
        {
            Debug.LogWarning($"[TilemapConverter] No ENVIRONMENT object in {scene.name}.");
            return;
        }

        int restored = 0;
        foreach (var name in SourceObjectNames)
        {
            var go = FindInHierarchy(environment.transform, name);
            if (go != null && !go.activeSelf)
            {
                Undo.RecordObject(go, "Restore Old Colliders");
                go.SetActive(true);
                restored++;
            }
        }

        var grid = FindInHierarchy(environment.transform, "TileGrid");
        if (grid != null)
        {
            Undo.DestroyObjectImmediate(grid);
            Debug.Log($"[TilemapConverter] Removed TileGrid and re-enabled {restored} collider objects in {scene.name}.");
        }
        else
        {
            Debug.Log($"[TilemapConverter] Re-enabled {restored} collider objects in {scene.name} (no tilemap found).");
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static bool ConvertScene(UnityEngine.SceneManagement.Scene scene, out string message)
    {
        var environment = FindEnvironment(scene);
        if (environment == null)
        {
            message = "no ENVIRONMENT object found";
            return false;
        }

        // Collect source colliders (Ground / LeftWall / RightWall) under ENVIRONMENT.
        var sources = new List<(BoxCollider2D col, bool isGround)>();
        foreach (var name in SourceObjectNames)
        {
            var go = FindInHierarchy(environment.transform, name);
            if (go == null) continue;
            var col = go.GetComponent<BoxCollider2D>();
            if (col == null) continue;
            sources.Add((col, name == "Ground"));
        }
        if (sources.Count == 0)
        {
            message = "no Ground/LeftWall/RightWall colliders found under ENVIRONMENT";
            return false;
        }

        // Load (or create) the tile assets.
        Tile groundTop = GetOrCreateTile(GroundTopSpec);
        Tile groundFill = GetOrCreateTile(GroundFillSpec);
        Tile wall = GetOrCreateTile(WallSpec);
        if (groundTop == null || groundFill == null || wall == null)
        {
            message = "could not load tile sprites from " + TileSpriteFolder;
            return false;
        }

        // Find or create the Grid under ENVIRONMENT, then the two tilemaps.
        var gridGo = FindInHierarchy(environment.transform, "TileGrid");
        bool created = gridGo == null;
        if (gridGo != null && gridGo.GetComponent<Grid>() == null)
        {
            // Stale TileGrid without a Grid component (e.g. from an aborted run): rebuild it.
            Object.DestroyImmediate(gridGo);
            gridGo = null;
        }
        if (gridGo == null)
        {
            gridGo = new GameObject("TileGrid", typeof(Grid));
            gridGo.transform.SetParent(environment.transform, false);
        }
        var grid = gridGo.GetComponent<Grid>();
        if (grid == null)
        {
            message = "failed to create a Grid component on TileGrid";
            Debug.LogError("[TilemapConverter] " + message);
            return false;
        }
        grid.cellSize = new Vector3(CellSize, CellSize, 0f);

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer < 0) groundLayer = 3; // Ground per project TagManager

        var groundTm = GetOrCreateTilemap(gridGo, "GroundTilemap", groundLayer);
        var wallTm = GetOrCreateTilemap(gridGo, "WallTilemap", 0);

        // Fill: cells whose center lies inside each source collider's world rect.
        int groundCells = 0, wallCells = 0;
        foreach (var (col, isGround) in sources)
        {
            var map = isGround ? groundTm : wallTm;
            var bounds = col.bounds;
            bounds.Expand(0.001f);
            var min = grid.WorldToCell(bounds.min) - new Vector3Int(1, 1, 0);
            var max = grid.WorldToCell(bounds.max) + new Vector3Int(1, 1, 0);
            int topRow = int.MinValue;
            // first pass: find the highest row that gets filled (for the grass top)
            if (isGround)
            {
                for (int y = min.y; y <= max.y; y++)
                    for (int x = min.x; x <= max.x; x++)
                        if (CellCenterIn(grid, x, y, bounds)) topRow = Mathf.Max(topRow, y);
            }
            for (int y = min.y; y <= max.y; y++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!CellCenterIn(grid, x, y, bounds)) continue;
                    TileBase tile = isGround ? (y == topRow ? groundTop : groundFill) : wall;
                    map.SetTile(new Vector3Int(x, y, 0), tile);
                    if (isGround) groundCells++; else wallCells++;
                }
            }
        }
        EditorUtility.SetDirty(groundTm);
        EditorUtility.SetDirty(wallTm);

        // Disable the old collider objects (kept for fallback).
        foreach (var (col, _) in sources)
        {
            var go = col.gameObject;
            if (go.activeSelf)
            {
                Undo.RecordObject(go, "Disable Old Environment Colliders");
                go.SetActive(false);
            }
        }

        message = created
            ? $"created TileGrid with {groundCells} ground + {wallCells} wall tiles"
            : $"refreshed TileGrid with {groundCells} ground + {wallCells} wall tiles";
        return true;
    }

    static bool CellCenterIn(Grid grid, int x, int y, Bounds b)
    {
        var c = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
        return b.Contains(new Vector3(c.x, c.y, b.center.z));
    }

    static Tilemap GetOrCreateTilemap(GameObject gridGo, string name, int layer)
    {
        var t = FindInHierarchy(gridGo.transform, name);
        GameObject go;
        if (t == null)
        {
            go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
            go.transform.SetParent(gridGo.transform, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = GroundSortingOrder;
        }
        else
        {
            go = t;
            if (go.GetComponent<Tilemap>() == null) ObjectFactory.AddComponent<Tilemap>(go);
            if (go.GetComponent<TilemapRenderer>() == null) ObjectFactory.AddComponent<TilemapRenderer>(go);
            if (go.GetComponent<TilemapCollider2D>() == null) ObjectFactory.AddComponent<TilemapCollider2D>(go);
            go.GetComponent<TilemapRenderer>().sortingOrder = GroundSortingOrder;
            go.GetComponent<Tilemap>().ClearAllTiles();
        }
        go.layer = layer;
        return go.GetComponent<Tilemap>();
    }

    static Tile GetOrCreateTile((string spriteName, string assetName) spec)
    {
        string assetPath = $"{TileAssetFolder}/{spec.assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
        if (existing != null) return existing;

        string spritePath = $"{TileSpriteFolder}/{spec.spriteName}.png";
        var sprite = AssetDatabase.LoadAllAssetsAtPath(spritePath)
            .OfType<Sprite>()
            .FirstOrDefault();
        if (sprite == null)
        {
            Debug.LogError($"[TilemapConverter] Sprite not found: {spritePath}");
            return null;
        }

        if (!AssetDatabase.IsValidFolder(TileAssetFolder))
            AssetDatabase.CreateFolder(TileSpriteFolder, "TileAssets");

        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        AssetDatabase.CreateAsset(tile, assetPath);
        return tile;
    }

    static GameObject FindEnvironment(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "ENVIRONMENT") return root;
        return null;
    }

    static GameObject FindInHierarchy(Transform parent, string name)
    {
        if (parent.name == name) return parent.gameObject;
        for (int i = 0; i < parent.childCount; i++)
        {
            var found = FindInHierarchy(parent.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}

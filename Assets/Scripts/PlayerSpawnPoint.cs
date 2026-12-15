using UnityEngine;

// Where the player starts in this scene.
// If a player already came over from another scene (Persistent Object), the scene's own
// Player copy is removed so there are never two players, and the arriving one is moved here.
public class PlayerSpawnPoint : MonoBehaviour
{
    private static string lastSceneName = "";

    [Tooltip("Leave empty for the default spawn. Type a scene name to use this spawn when arriving from that scene.")]
    [SerializeField] private string arrivingFromScene = "";
    [Tooltip("The Player that is saved inside this scene (used when you press Play in this scene).")]
    [SerializeField] private GameObject scenePlayer;
    [SerializeField] private float dropHeight = 1f;

    private void Start()
    {
        if (!IsTheRightSpawn()) return;

        GameObject arriving = null;
        foreach (GameObject p in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (p != scenePlayer && p.transform.parent == null) { arriving = p; break; }
        }

        GameObject keep = scenePlayer;
        if (arriving != null)
        {
            if (scenePlayer != null) Destroy(scenePlayer);
            keep = arriving;
        }
        if (keep == null) return;

        keep.transform.position = transform.position + Vector3.up * dropHeight;
        var rb = keep.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;

        var follow = FindFirstObjectByType<CameraFollow>();
        if (follow != null) follow.SetTarget(keep.transform, true);
    }

    private bool IsTheRightSpawn()
    {
        PlayerSpawnPoint[] all = FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None);
        bool someoneMatches = false;
        foreach (PlayerSpawnPoint s in all)
            if (!string.IsNullOrEmpty(s.arrivingFromScene) && s.arrivingFromScene == lastSceneName)
                someoneMatches = true;

        if (someoneMatches) return arrivingFromScene == lastSceneName;
        if (!string.IsNullOrEmpty(arrivingFromScene)) return false;

        // Only the first default spawn acts.
        foreach (PlayerSpawnPoint s in all)
            if (string.IsNullOrEmpty(s.arrivingFromScene))
                return s == this;
        return false;
    }

    private void OnDestroy()
    {
        // Runs when this scene is unloaded, so the next scene knows where we came from.
        if (gameObject.scene.IsValid()) lastSceneName = gameObject.scene.name;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1.5f);
    }
}

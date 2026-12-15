using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneExit : MonoBehaviour
{
    [SerializeField] private string sceneToLoad = "Level2_Glintworks";
    [SerializeField] private ScreenFader fader;   // optional: leave empty for a hard cut

    private bool used;

    private void Start()
    {
        var col = GetComponent<Collider2D>();
        if (col == null)
            Debug.LogError("[SceneExit] No Collider2D on this object. Add a Box Collider 2D.", this);
        else if (!col.isTrigger)
            Debug.LogError("[SceneExit] The Collider2D is not a trigger. Tick 'Is Trigger'.", this);

        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
            Debug.LogError($"[SceneExit] Scene '{sceneToLoad}' can't be loaded. Check the spelling in 'Scene To Load' and add the scene under File > Build Profiles > Scene List (older Unity: Build Settings).", this);

        if (GameObject.FindGameObjectWithTag("Player") == null)
            Debug.LogWarning("[SceneExit] No object tagged 'Player' in this scene. Select your character and set its Tag to Player.", this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        bool isPlayer = IsPlayer(other);
        Debug.Log($"[SceneExit] Trigger touched by '{other.name}' (tag: {other.tag}). Counts as player: {isPlayer}", this);

        if (used || !isPlayer) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneToLoad)) return;   // the error was shown at Start
        used = true;

        if (fader != null)
            fader.LoadScene(sceneToLoad);          // fade out, then load
        else
            SceneManager.LoadScene(sceneToLoad);   // load straight away
    }

    // Accepts the Player tag on the collider's object, on its Rigidbody2D's object, or on the top parent.
    private static bool IsPlayer(Collider2D other)
    {
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        return other.transform.root.CompareTag("Player");
    }
}
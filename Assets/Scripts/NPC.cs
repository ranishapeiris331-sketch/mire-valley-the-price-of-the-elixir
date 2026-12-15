using UnityEngine;

// A character the player can talk to. Shows random ambient lines when the player is nearby,
// and a full conversation when the player walks up and presses E.
public class NPC : Interactable
{
    [Header("NPC")]
    [Tooltip("Lines the NPC says on its own when the player is within Ambient Distance.")]
    [TextArea(1, 3)]
    [SerializeField] private string[] ambientLines;
    [SerializeField, Min(0f)] private float ambientDistance = 7f;
    [SerializeField, Min(1f)] private float ambientInterval = 6f;
    [SerializeField, Min(0.5f)] private float ambientDuration = 3f;

    [Header("Facing")]
    [SerializeField] private bool facePlayer = true;
    [Tooltip("Tick if the sprite artwork faces right when Flip X is off.")]
    [SerializeField] private bool spriteFacesRight = true;

    private SpriteRenderer sprite;
    private Transform playerNearby;
    private float nextAmbientTime;
    private float ambientHideTime;
    private bool showingAmbient;

    protected override void Reset()
    {
        base.Reset();
        promptText = "[E] Talk";
    }

    protected override void Awake()
    {
        base.Awake();
        sprite = GetComponentInChildren<SpriteRenderer>();
        nextAmbientTime = Time.time + Random.Range(1f, ambientInterval);
    }

    protected override void Update()
    {
        base.Update();

        if (playerNearby == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerNearby = p.transform;
        }

        if (facePlayer && sprite != null && playerNearby != null)
        {
            bool playerIsRight = playerNearby.position.x > transform.position.x;
            sprite.flipX = spriteFacesRight ? !playerIsRight : playerIsRight;
        }

        UpdateAmbient();
    }

    private void UpdateAmbient()
    {
        if (talking || ambientLines == null || ambientLines.Length == 0 || playerNearby == null)
        {
            showingAmbient = false;
            return;
        }

        // While the player is in talk range, the prompt takes over the bubble.
        if (player != null && IsPlayerInTalkRange())
        {
            showingAmbient = false;
            return;
        }

        if (showingAmbient && Time.time >= ambientHideTime)
        {
            showingAmbient = false;
            Bubble.Hide();
        }

        float dist = Vector2.Distance(playerNearby.position, transform.position);
        if (!showingAmbient && dist <= ambientDistance && Time.time >= nextAmbientTime)
        {
            string line = ambientLines[Random.Range(0, ambientLines.Length)];
            Bubble.Show(line);
            showingAmbient = true;
            ambientHideTime = Time.time + ambientDuration;
            nextAmbientTime = Time.time + ambientInterval;
        }
        else if (showingAmbient && dist > ambientDistance)
        {
            showingAmbient = false;
            Bubble.Hide();
        }
    }

    private bool IsPlayerInTalkRange()
    {
        var col = GetComponent<Collider2D>();
        return col != null && player != null && col.bounds.Contains(new Vector3(player.position.x, col.bounds.center.y, col.bounds.center.z));
    }

    protected override bool IsShowingOwnBubble() => showingAmbient;

    protected override void OnConversationStarted()
    {
        showingAmbient = false;
    }

    protected override void OnPlayerLeft()
    {
        showingAmbient = false;
        nextAmbientTime = Time.time + 1.5f;
    }
}

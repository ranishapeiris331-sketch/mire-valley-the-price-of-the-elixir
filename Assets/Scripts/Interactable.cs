using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Something the player can walk up to and press E (or the gamepad's left face button) to inspect.
// Put it on an object with a Collider2D. The collider is turned into a trigger automatically.
// For things painted into the backdrop, use an empty object with just a Box Collider 2D over the art.
[RequireComponent(typeof(Collider2D))]
public class Interactable : MonoBehaviour
{
    [Header("Text")]
    [SerializeField] protected string displayName = "";
    [SerializeField] protected string promptText = "[E] Inspect";
    [TextArea(2, 4)]
    [SerializeField] protected string[] lines = { "Nothing special here." };

    [Header("Bubble")]
    [Tooltip("Extra offset above the top of this object.")]
    [SerializeField] protected Vector3 bubbleOffset = new Vector3(0f, 0.3f, 0f);

    [Header("Behaviour")]
    [SerializeField] private bool oneShot = false;
    [Tooltip("Optional object to switch on while the player is close (glow, outline, arrow...).")]
    [SerializeField] private GameObject highlight;

    [Header("Events")]
    [SerializeField] private UnityEvent onInteract;
    [SerializeField] private UnityEvent onFinished;

    private static readonly List<Interactable> InRange = new List<Interactable>();
    private static Interactable focused;
    private static int focusFrame = -1;

    protected Transform player;
    protected SpeechBubble bubble;
    protected bool talking;
    private int lineIndex = -1;
    private bool used;

    protected virtual void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    protected virtual void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (highlight != null) highlight.SetActive(false);
    }

    protected virtual void OnDisable()
    {
        InRange.Remove(this);
        if (bubble != null) bubble.Hide();
        talking = false;
    }

    protected virtual void OnDestroy()
    {
        if (bubble != null) Destroy(bubble.gameObject);
    }

    protected SpeechBubble Bubble
    {
        get
        {
            if (bubble == null) bubble = SpeechBubble.Create(transform, BubbleAnchorOffset());
            return bubble;
        }
    }

    // Puts the bubble just above the top of the sprite (or collider if there is no sprite).
    protected Vector3 BubbleAnchorOffset()
    {
        float top = transform.position.y;
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null) top = sr.bounds.max.y;
        else top = GetComponent<Collider2D>().bounds.max.y;
        return new Vector3(0f, top - transform.position.y, 0f) + bubbleOffset;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        player = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform.root;
        if (!InRange.Contains(this)) InRange.Add(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        InRange.Remove(this);
        EndConversation(false);
        if (highlight != null) highlight.SetActive(false);
        OnPlayerLeft();
    }

    protected virtual void Update()
    {
        bool isFocused = GetFocused() == this && !(oneShot && used);

        if (highlight != null) highlight.SetActive(isFocused);

        if (!isFocused)
        {
            if (talking) EndConversation(false);
            else if (bubble != null && bubble.IsVisible && !IsShowingOwnBubble()) bubble.Hide();
            return;
        }

        if (!talking) Bubble.ShowPrompt(promptText);

        if (InteractPressed()) Advance();
    }

    // NPCs override this so their ambient lines are not hidden.
    protected virtual bool IsShowingOwnBubble() => false;

    protected virtual void OnPlayerLeft() { }

    private void Advance()
    {
        if (talking && Bubble.IsTyping)
        {
            Bubble.FinishTyping();
            return;
        }

        if (!talking)
        {
            talking = true;
            lineIndex = -1;
            onInteract?.Invoke();
            OnConversationStarted();
        }

        lineIndex++;
        if (lines == null || lineIndex >= lines.Length)
        {
            EndConversation(true);
            return;
        }

        Bubble.Show(FormatLine(lines[lineIndex]));
    }

    protected virtual void OnConversationStarted() { }

    protected virtual string FormatLine(string line)
    {
        return string.IsNullOrEmpty(displayName) ? line : "<b>" + displayName + "</b>\n" + line;
    }

    protected void EndConversation(bool finished)
    {
        if (!talking) return;
        talking = false;
        lineIndex = -1;
        if (bubble != null) bubble.Hide();
        if (finished)
        {
            used = true;
            onFinished?.Invoke();
        }
    }

    // Only the closest interactable reacts, so two overlapping ones never fire together.
    private static Interactable GetFocused()
    {
        if (focusFrame == Time.frameCount) return focused;
        focusFrame = Time.frameCount;
        focused = null;
        float best = float.MaxValue;
        for (int i = InRange.Count - 1; i >= 0; i--)
        {
            Interactable it = InRange[i];
            if (it == null || it.player == null) { InRange.RemoveAt(i); continue; }
            float d = Mathf.Abs(it.transform.position.x - it.player.position.x);
            if (d < best) { best = d; focused = it; }
        }
        return focused;
    }

    public static bool InteractPressed()
    {
        bool key = Keyboard.current != null &&
                   (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);
        bool pad = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
        return key || pad;
    }

    protected static bool IsPlayer(Collider2D other)
    {
        if (other.CompareTag("Player")) return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) return true;
        return other.transform.root.CompareTag("Player");
    }

    protected virtual void OnDrawGizmos()
    {
        var col = GetComponent<Collider2D>();
        if (col == null) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.35f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
    }
}

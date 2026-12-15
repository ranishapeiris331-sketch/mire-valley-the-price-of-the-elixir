using UnityEngine;

// Lines the invisible ground and side walls up with the painted backdrop.
// Put it on ENVIRONMENT. In the Scene view, drag "Floor Height" until the yellow
// line sits on the painted floor. Everything in "Snap To Floor" follows that line.
[ExecuteAlways]
[DisallowMultipleComponent]
public class LevelLayout : MonoBehaviour
{
    public static LevelLayout Current { get; private set; }

    [Header("Backdrop")]
    [SerializeField] private SpriteRenderer backdrop;
    [Tooltip("Height of the backdrop in world units. 0 keeps the scale set on the Backdrop object.")]
    [SerializeField, Min(0f)] private float backdropHeight = 0f;

    [Header("Floor")]
    [Tooltip("Where the painted floor is, from the bottom of the backdrop (0) to the top (1).")]
    [SerializeField, Range(0f, 1f)] private float floorHeight = 0.18f;
    [SerializeField] private BoxCollider2D ground;
    [SerializeField, Min(0.1f)] private float groundThickness = 2f;

    [Header("Side Walls (stop the player walking off the art)")]
    [SerializeField] private BoxCollider2D leftWall;
    [SerializeField] private BoxCollider2D rightWall;
    [SerializeField, Min(0.1f)] private float wallThickness = 1f;

    [Header("Objects that stand on the floor")]
    [SerializeField] private Transform[] snapToFloor;
    [SerializeField] private float snapGap = 0.02f;

    public float FloorY { get; private set; }

    public Bounds LevelBounds
    {
        get
        {
            if (backdrop != null && backdrop.sprite != null) return backdrop.bounds;
            return new Bounds(Vector3.zero, new Vector3(40f, 20f, 0f));
        }
    }

    private void OnEnable()
    {
        Current = this;
        Apply();
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private void Awake()
    {
        Current = this;
        Apply();
    }

    private void Update()
    {
        // In the editor this keeps everything lined up live while you tweak values.
        if (!Application.isPlaying) Apply();
    }

    public void Apply()
    {
        if (backdrop == null || backdrop.sprite == null) return;

        if (backdropHeight > 0f)
        {
            float spriteHeight = backdrop.sprite.bounds.size.y;
            if (spriteHeight > 0f)
            {
                float s = backdropHeight / spriteHeight;
                SetScale(backdrop.transform, new Vector3(s, s, 1f));
            }
        }

        Bounds b = backdrop.bounds;
        FloorY = b.min.y + b.size.y * floorHeight;

        if (ground != null)
        {
            SetPosition(ground.transform, new Vector3(b.center.x, FloorY - groundThickness * 0.5f, 0f));
            SetScale(ground.transform, Vector3.one);
            SetBox(ground, new Vector2(b.size.x, groundThickness));
        }

        float wallHeight = b.size.y * 2f;
        if (leftWall != null)
        {
            SetPosition(leftWall.transform, new Vector3(b.min.x - wallThickness * 0.5f, b.center.y, 0f));
            SetScale(leftWall.transform, Vector3.one);
            SetBox(leftWall, new Vector2(wallThickness, wallHeight));
        }
        if (rightWall != null)
        {
            SetPosition(rightWall.transform, new Vector3(b.max.x + wallThickness * 0.5f, b.center.y, 0f));
            SetScale(rightWall.transform, Vector3.one);
            SetBox(rightWall, new Vector2(wallThickness, wallHeight));
        }

        if (snapToFloor != null)
        {
            Physics2D.SyncTransforms();
            foreach (Transform t in snapToFloor)
                if (t != null) SnapToFloor(t);
        }
    }

    // Moves an object up or down so its feet (solid collider, sprite, or trigger) touch the floor.
    public void SnapToFloor(Transform t)
    {
        if (!TryGetBottom(t, out float bottom))
            bottom = t.position.y;

        float delta = FloorY + snapGap - bottom;
        if (Mathf.Abs(delta) > 0.001f)
            t.position += Vector3.up * delta;
    }

    private static bool TryGetBottom(Transform t, out float bottom)
    {
        bottom = 0f;

        foreach (Collider2D c in t.GetComponentsInChildren<Collider2D>())
        {
            if (!c.isTrigger && c.enabled)
            {
                bottom = c.bounds.min.y;
                return true;
            }
        }

        foreach (SpriteRenderer r in t.GetComponentsInChildren<SpriteRenderer>())
        {
            if (r.enabled && r.sprite != null)
            {
                bottom = r.bounds.min.y;
                return true;
            }
        }

        Collider2D any = t.GetComponentInChildren<Collider2D>();
        if (any != null)
        {
            bottom = any.bounds.min.y;
            return true;
        }
        return false;
    }

    private static void SetPosition(Transform t, Vector3 p)
    {
        if ((t.position - p).sqrMagnitude > 0.000001f) t.position = p;
    }

    private static void SetScale(Transform t, Vector3 s)
    {
        if ((t.localScale - s).sqrMagnitude > 0.000001f) t.localScale = s;
    }

    private static void SetBox(BoxCollider2D box, Vector2 size)
    {
        if ((box.size - size).sqrMagnitude > 0.000001f) box.size = size;
        if (box.offset != Vector2.zero) box.offset = Vector2.zero;
    }

    private void OnDrawGizmos()
    {
        if (backdrop == null || backdrop.sprite == null) return;
        Bounds b = backdrop.bounds;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(b.min.x, FloorY, 0f), new Vector3(b.max.x, FloorY, 0f));

        Gizmos.color = new Color(0f, 1f, 1f, 0.6f);
        Gizmos.DrawWireCube(b.center, b.size);
    }
}

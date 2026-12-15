using UnityEngine;

// Follows the player and never shows anything outside the backdrop (no blue borders).
// Put it on the Main Camera. If Target is empty it finds the object tagged "Player".
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow Settings")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -10f);
    [SerializeField] private float smoothTime = 0.15f;

    [Header("View")]
    [Tooltip("How much of the level you see. Bigger = more zoomed out. 0 keeps the Camera's own value.")]
    [SerializeField, Min(0f)] private float orthographicSize = 6f;
    [Tooltip("Zoom out so the whole height of the backdrop is visible.")]
    [SerializeField] private bool fitLevelHeight = false;

    [Header("Bounds")]
    [SerializeField] private bool clampToLevel = true;
    [SerializeField] private LevelLayout level; // optional, found automatically

    private Camera cam;
    private Vector3 currentVelocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        if (orthographicSize > 0f) cam.orthographicSize = orthographicSize;
    }

    private void Start()
    {
        if (level == null) level = LevelLayout.Current;
        if (fitLevelHeight && level != null)
            cam.orthographicSize = level.LevelBounds.extents.y;

        FindTargetIfMissing(true);
    }

    private void LateUpdate()
    {
        if (FindTargetIfMissing(true)) return;
        if (target == null) return;

        Vector3 desired = Clamp(target.position + offset);
        Vector3 next = Vector3.SmoothDamp(transform.position, desired, ref currentVelocity, smoothTime);
        transform.position = Clamp(next);
    }

    // Returns true if it just found a new target and jumped to it.
    private bool FindTargetIfMissing(bool snap)
    {
        if (target != null) return false;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return false;

        target = player.transform;
        if (snap)
        {
            transform.position = Clamp(target.position + offset);
            currentVelocity = Vector3.zero;
        }
        return true;
    }

    private Vector3 Clamp(Vector3 p)
    {
        p.z = offset.z;
        if (!clampToLevel) return p;
        if (level == null) level = LevelLayout.Current;
        if (level == null) return p;

        Bounds b = level.LevelBounds;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;

        p.x = b.size.x <= halfW * 2f ? b.center.x : Mathf.Clamp(p.x, b.min.x + halfW, b.max.x - halfW);
        p.y = b.size.y <= halfH * 2f ? b.center.y : Mathf.Clamp(p.y, b.min.y + halfH, b.max.y - halfH);
        return p;
    }

    public void SetTarget(Transform newTarget, bool snap = true)
    {
        target = newTarget;
        if (snap && target != null)
        {
            transform.position = Clamp(target.position + offset);
            currentVelocity = Vector3.zero;
        }
    }
}

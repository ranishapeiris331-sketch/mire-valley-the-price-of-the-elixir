using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class DriftingLayer : MonoBehaviour
{
    [Tooltip("Units per second. Negative drifts left, positive drifts right.")]
    [SerializeField] private float speed = 0.3f;
    [Tooltip("0 = fixed in the world. 1 = glued to the camera. Around 0.1-0.3 looks distant.")]
    [SerializeField, Range(0f, 1f)] private float parallax = 0.15f;

    private Transform[] tiles;
    private float tileWidth;
    private float y, z, offset;
    private Transform cam;

    private void Start()
    {
        var src = GetComponent<SpriteRenderer>();
        var camera = Camera.main;
        tileWidth = src.bounds.size.x;
        if (camera == null || tileWidth < 0.01f) { enabled = false; return; }

        cam = camera.transform;
        y = transform.position.y;
        z = transform.position.z;

        float viewWidth = camera.orthographicSize * 2f * camera.aspect;
        int count = Mathf.CeilToInt(viewWidth / tileWidth) + 3;
        tiles = new Transform[count];
        tiles[0] = transform;

        for (int i = 1; i < count; i++)
        {
            var go = new GameObject(name + "_tile" + i);
            go.transform.SetParent(transform.parent, false);
            go.transform.localScale = transform.localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = src.sprite;
            sr.color = src.color;
            sr.sharedMaterial = src.sharedMaterial;
            sr.sortingLayerID = src.sortingLayerID;
            sr.sortingOrder = src.sortingOrder;
            tiles[i] = go.transform;
        }
    }

    private void LateUpdate()
    {
        if (tiles == null) return;

        offset = Mathf.Repeat(offset + speed * Time.deltaTime, tileWidth);
        float camX = cam.position.x;
        float shift = offset + parallax * camX;
        int start = Mathf.FloorToInt((camX - shift) / tileWidth) - tiles.Length / 2;

        for (int i = 0; i < tiles.Length; i++)
            tiles[i].position = new Vector3((start + i) * tileWidth + shift, y, z);
    }
}
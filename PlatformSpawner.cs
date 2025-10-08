using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns platforms in vertical "layers", each layer containing 1..N platforms that
/// slightly vary in height and X but do not overlap horizontally or vertically.
/// Also supports spawning a "broken" variant and pools both types for efficiency.
/// </summary>
public class PlatformSpawner : MonoBehaviour
{
    [Header("Scene Refs")]
    public Transform player;
    public Camera cam;

    [Header("Prefabs")]
    public GameObject platformPrefab;        // normal
    public GameObject brokenPlatformPrefab;  // broken

    
    public float brokenChance;               // probability of broken per spawn

    [Header("Vertical spacing / view")]
    public float minVerticalGap;
    public float maxVerticalGap;
    public float layerThickness;
    public float spawnAhead;
    public float despawnPadding;
    public int initialCount;
    public float sidePadding;

    [Header("Layer contents")]
    public int maxPlatforms;                 // max per layer
    public int minPlatforms;                 // min per layer
    public float sameLayerPadding;           // extra spacing between platforms within a layer
    public int maxPlaceAttempts;             // retries to find a non-overlapping spot

    float highestSpawnY;                     // highest Y where we've spawned anything

    // Active instances (both types live here).
    readonly List<GameObject> active = new();

    // Separate pools per type to avoid prefab mismatches.
    readonly Queue<GameObject> poolNormal = new();
    readonly Queue<GameObject> poolBroken = new();

    // Half size used by the overlap check (computed from the normal prefab).
    Vector2 halfSize = new(0.5f, 0.15f);

    void Awake()
    {
        if (!cam)
            cam = Camera.main;

        CachePlatformHalfSize();
    }

    void Start()
    {
        // Guarantee one starter platform below the player/camera.
        float startY = player ? player.position.y - 2f : cam.transform.position.y - 2f;
        SpawnAt(new Vector2(cam.transform.position.x, startY));
        highestSpawnY = startY;

        // Fill the initial view.
        float cameraTop = cam.transform.position.y + cam.orthographicSize;
        float targetTop = cameraTop + spawnAhead;

        while (highestSpawnY < targetTop || active.Count < initialCount)
        {
            SpawnNextLayer();
        }
    }

    void Update()
    {
        // Keep spawning above the top of the screen to maintain a buffer.
        float cameraTop = cam.transform.position.y + cam.orthographicSize;
        float targetTop = cameraTop + spawnAhead;

        while (highestSpawnY < targetTop)
        {
            SpawnNextLayer();
        }

        // Despawn anything that falls well below the bottom.
        float cameraBottom = cam.transform.position.y - cam.orthographicSize;
        float cutoff = cameraBottom - despawnPadding;

        for (int i = active.Count - 1; i >= 0; i--)
        {
            var go = active[i];
            if (!go) { active.RemoveAt(i); continue; }

            if (go.transform.position.y < cutoff)
            {
                Despawn(i);
            }
        }
    }

    /// <summary>
    /// Spawns a new "layer" at some vertical gap above the previous layer.
    /// Each platform is placed within a thin vertical band (layerThickness) and
    /// must not overlap previously placed ones in this layer.
    /// </summary>
    void SpawnNextLayer()
    {
        float gap = Random.Range(minVerticalGap, maxVerticalGap);
        float baseY = highestSpawnY + gap;

        int count = Random.Range(minPlatforms, maxPlatforms + 1);

        var placedPositions = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
        {
            if (TryPlaceInLayer(baseY, out Vector2 pos, placedPositions))
            {
                SpawnAt(pos);
                placedPositions.Add(pos);
                highestSpawnY = Mathf.Max(highestSpawnY, pos.y);
            }
        }

        // If the layer ended up empty (very rare), place one fallback so progress continues.
        if (placedPositions.Count == 0)
        {
            Vector2 fallback = new Vector2(RandomXWithinCamera(), baseY + layerThickness * 0.5f);
            SpawnAt(fallback);
            highestSpawnY = Mathf.Max(highestSpawnY, fallback.y);
        }
    }

    /// <summary>
    /// Attempts to find a non-overlapping position for a platform inside the layer band.
    /// </summary>
    bool TryPlaceInLayer(float baseY, out Vector2 pos, List<Vector2> alreadyPlaced)
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        float minX = cam.transform.position.x - halfWidth + sidePadding + halfSize.x;
        float maxX = cam.transform.position.x + halfWidth - sidePadding - halfSize.x;

        for (int attempt = 0; attempt < maxPlaceAttempts; attempt++)
        {
            float y = baseY + Random.Range(0f, Mathf.Max(0.01f, layerThickness));
            float x = Random.Range(minX, maxX);

            var candidate = new Vector2(x, y);

            if (IsNonOverLapping(candidate, alreadyPlaced))
            {
                pos = candidate;
                return true;
            }
        }

        pos = default;
        return false;
    }

    /// <summary>
    /// Simple AABB-style overlap test against already-placed platforms in the same layer.
    /// </summary>
    bool IsNonOverLapping(Vector2 candidate, List<Vector2> alreadyPlaced)
    {
        foreach (var other in alreadyPlaced)
        {
            bool xOverlap = Mathf.Abs(candidate.x - other.x) < (halfSize.x * 2f + sameLayerPadding);
            bool yOverLap = Mathf.Abs(candidate.y - other.y) < (halfSize.y * 2f + sameLayerPadding);
            if (xOverlap && yOverLap)
                return false;
        }
        return true;
    }

    /// <summary>
    /// Picks a random X inside the camera frustum, padded so the platform never clips offscreen.
    /// </summary>
    float RandomXWithinCamera()
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        float minX = cam.transform.position.x - halfWidth + sidePadding;
        float maxX = cam.transform.position.x + halfWidth - sidePadding;
        return Random.Range(minX, maxX);
    }

    /// <summary>
    /// Spawns either a normal or broken platform (based on brokenChance) at the given position,
    /// reusing pooled objects when available.
    /// </summary>
    GameObject SpawnAt(Vector2 pos)
    {
        bool spawnBroken = brokenPlatformPrefab && Random.value < brokenChance;

        GameObject go = spawnBroken
            ? (poolBroken.Count > 0 ? poolBroken.Dequeue() : Instantiate(brokenPlatformPrefab))
            : (poolNormal.Count > 0 ? poolNormal.Dequeue() : Instantiate(platformPrefab));

        go.SetActive(true);
        go.transform.position = pos;
        active.Add(go);
        return go;
    }

    /// <summary>
    /// Returns a platform to its appropriate pool and restores default state for reuse.
    /// </summary>
    void Despawn(int index)
    {
        var go = active[index];
        active.RemoveAt(index);
        if (!go) return;

        // Ensure collider is enabled (and trigger for your trigger-based bounce).
        var col = go.GetComponent<Collider2D>();
        if (col) { col.enabled = true; col.isTrigger = true; }

        // If this was a broken platform that had been set Dynamic, reset to Static + zero velocities.
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb)
        {
            if (rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            rb.bodyType = RigidbodyType2D.Static; // reset so it behaves like a normal platform next time
            rb.gravityScale = 0f;
        }

        go.SetActive(false);

        // Route to the correct pool based on the presence of BrokenBounce.
        if (go.GetComponent<BrokenBounce>() != null)
            poolBroken.Enqueue(go);
        else
            poolNormal.Enqueue(go);
    }

    /// <summary>
    /// Attempts to compute the half-size of the platform based on the normal prefab's collider/renderer.
    /// Used to keep platforms from overlapping horizontally/vertically inside a layer.
    /// </summary>
    void CachePlatformHalfSize()
    {
        if (platformPrefab)
        {
            var col = platformPrefab.GetComponent<Collider2D>();
            if (col is BoxCollider2D box)
            {
                Vector3 los = platformPrefab.transform.lossyScale;
                Vector2 worldSize = Vector2.Scale(box.size, new Vector2(Mathf.Abs(los.x), Mathf.Abs(los.y)));
                halfSize = worldSize * 0.5f;
                return;
            }

            var rend = platformPrefab.GetComponentInChildren<Renderer>();
            if (rend)
            {
                Vector3 size = rend.bounds.size;
                halfSize = new Vector2(size.x * 0.5f, size.y * 0.5f);
                return;
            }
        }
    }
}

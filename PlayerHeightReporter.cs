using UnityEngine;

/// <summary>
/// Reports the player's maximum world Y to DoodleLogic (for scoring)
/// and triggers Game Over if they fall below the camera by a padding.
/// Uses the non-deprecated FindFirstObjectByType when no reference is assigned.
/// </summary>
public class PlayerHeightReporter : MonoBehaviour
{
    [Tooltip("Logic script that handles score, high score, and game over UI.")]
    public DoodleLogic logic;

    [Tooltip("Camera used for bottom-of-screen death check (defaults to main camera).")]
    public Camera cam;

    [Tooltip("How far below the camera bottom counts as a death.")]
    public float gameOverPadding = 2.5f;

    float maxY; // highest world Y reached so far

    void Start()
    {
        // Prefer serialized references; otherwise find at runtime (new API).
        if (!logic) logic = FindFirstObjectByType<DoodleLogic>();
        if (!cam) cam = Camera.main;

        maxY = transform.position.y;
        logic?.RegisterHeight(maxY);
    }

    void Update()
    {
        // Update score when we pass a new max height.
        if (transform.position.y > maxY)
        {
            maxY = transform.position.y;
            logic?.RegisterHeight(maxY);
        }

        // Simple "fell off screen" death check.
        float cameraBottom = cam.transform.position.y - cam.orthographicSize;
        if (transform.position.y < cameraBottom - gameOverPadding)
        {
            logic?.GameOver();
            enabled = false; // stop checking after death
        }
    }
}

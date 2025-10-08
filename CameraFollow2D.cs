using UnityEngine;

/// <summary>
/// Smoothly follows a target only upward (if neverLookDown = true),
/// locking the camera's X so the game progression is vertical.
/// </summary>
public class CameraFollow2D : MonoBehaviour
{
    [Header("Target")]
    public Transform target;      // player transform to follow

    [Header("Tuning")]
    public Vector2 offset;        // (unused currently) positional offset if needed later
    public float smoothTime = .15f;
    public bool neverLookDown = true;

    // Private state
    Vector3 _velocity = Vector3.zero; // SmoothDamp velocity
    float highestY;                   // highest Y reached so far (prevents looking down)
    float lockedX;                    // fixed X so the camera doesn't follow sideways

    void Start()
    {
        if (target != null)
        {
            lockedX = transform.position.x;
            highestY = transform.position.y;

            // Ensure orthographic camera for 2D
            Camera cam = GetComponent<Camera>();
            if (cam)
            {
                cam.orthographic = true;
            }
        }
    }

    // Update unused – we move in LateUpdate after all physics.
    void Update() { }

    void LateUpdate()
    {
        if (!target)
            return;

        // Desired vertical position based on the target.
        float desiredY = target.position.y;

        // If neverLookDown is true, clamp the camera so it never moves below its previous max.
        if (neverLookDown)
        {
            if (desiredY > highestY)
            {
                highestY = desiredY; // record new peak
            }
            desiredY = Mathf.Max(desiredY, highestY);
        }

        // Lock X, follow Y only, keep current Z.
        Vector3 desiredPos = new Vector3(lockedX, desiredY, transform.position.z);

        // Smoothly damp to avoid camera jitter.
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// A "broken" platform that behaves like a normal BouncePlatform on first contact,
/// then immediately breaks on the next frame and falls out of the world.
/// 
/// Implementation notes:
/// - Platforms are trigger-based in your project, so we mirror that (OnTriggerEnter2D).
/// - Body starts Static to behave like a normal collider-only platform.
/// - After the bounce frame, we flip to Dynamic and enable gravity so it drops.
/// - Uses Rigidbody2D.linearVelocity per project style.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BouncePlatform))]
public class BrokenBounce : MonoBehaviour
{
    [Tooltip("Gravity scale used after the platform breaks.")]
    public float fallGravity = 3f;

    bool hasBroken;          // ensures we only break once
    Collider2D col;          // cached collider reference
    Rigidbody2D rb;          // cached rigidbody reference

    void Awake()
    {
        col = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();

        // Start identical to your normal platform: trigger + static body (no gravity).
        rb.bodyType = RigidbodyType2D.Static;
        rb.gravityScale = 0f;
        if (col) col.isTrigger = true; // bounce in this project is trigger-based
    }

    void OnEnable()
    {
        hasBroken = false;

        if (col)
        {
            col.enabled = true;     // ensure collider re-enabled when reused from pool
            col.isTrigger = true;
        }

        if (rb)
        {
            // If the body was Dynamic before despawn, zero velocities while still Dynamic.
            if (rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            // Reset to Static so it behaves like a normal platform until it breaks again.
            rb.bodyType = RigidbodyType2D.Static;
            rb.gravityScale = 0f;
        }
    }

    /// <summary>
    /// Matches BouncePlatform's trigger logic. Once the player triggers a valid bounce,
    /// we defer the break to the next frame so the upward velocity already applied
    /// by BouncePlatform is not interrupted.
    /// </summary>
    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasBroken) return;
        if (!other.CompareTag("Player")) return;

        var playerRb = other.attachedRigidbody;
        if (!playerRb) return;

        // Only break when the player is falling onto the platform (consistent with bounce).
        if (playerRb.linearVelocity.y <= 0f)
        {
            StartCoroutine(BreakNextFrame());
        }
    }

    /// <summary>
    /// Waits one frame to allow the BouncePlatform to set the player's upward velocity,
    /// then disables support and makes the platform fall away.
    /// </summary>
    IEnumerator BreakNextFrame()
    {
        if (hasBroken) yield break;
        hasBroken = true;

        // Defer until the next frame so the bounce has already been applied.
        yield return null;

        // Remove support so the player doesn't land again.
        if (col) col.enabled = false;

        // Flip to Dynamic and drop with gravity.
        if (rb)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;  // Static → Dynamic
            rb.gravityScale = fallGravity;
            rb.constraints = RigidbodyConstraints2D.None;

            // Gentle downward nudge so it starts moving immediately even if at rest.
            var v = rb.linearVelocity;
            if (v.y > -0.1f) rb.linearVelocity = new Vector2(v.x, -0.1f);
        }
    }
}

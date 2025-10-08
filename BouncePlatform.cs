using UnityEngine;

/// <summary>
/// Adds an upward impulse to the player when they pass through this platform's trigger
/// while moving downward (classic Doodle Jump / trigger-based bounce).
/// </summary>
public class BouncePlatform : MonoBehaviour
{
    [Tooltip("Upward velocity to apply when the player hits the platform from above.")]
    public float bounceVelocity;

    // Start is present to match Unity's standard lifecycle, but unused here.
    void Start() { }

    // Update unused – bounce happens via trigger callback.
    void Update() { }

    /// <summary>
    /// Trigger-based bounce: only fires if the collider we touch is tagged "Player".
    /// Uses Rigidbody2D.linearVelocity (your project style) to set the upward speed.
    /// </summary>
    public void OnTriggerEnter2D(Collider2D collision)
    {
        // Ignore anything that's not the player.
        if (!collision.CompareTag("Player"))
            return;

        // Get the player's rigidbody – attachedRigidbody works even if the trigger is on a child.
        var rigidBody = collision.attachedRigidbody;
        if (rigidBody == null)
            return;

        // Only bounce if the player is falling or flat (prevents double-bounce while rising).
        if (rigidBody.linearVelocity.y <= 0f)
        {
            // Preserve X velocity; replace Y with the bounce speed.
            rigidBody.linearVelocity = new Vector2(rigidBody.linearVelocityX, bounceVelocity);
        }
    }
}

using UnityEngine;

/// <summary>
/// Simple horizontal movement controller for the player.
/// Uses Rigidbody2D.linearVelocity on FixedUpdate for smooth physics integration.
/// </summary>
public class DoodleScript : MonoBehaviour
{
    [Header("References")]
    public Rigidbody2D myRigidBody;

    [Header("Movement")]
    public float moveSpeed; // units/sec horizontally
    public float moveInput; // cached raw input (-1, 0, 1)

    // Start is kept for standard lifecycle completeness.
    void Start() { }

    void Update()
    {
        // Raw input avoids smoothing so the character feels snappy.
        moveInput = Input.GetAxisRaw("Horizontal");
    }

    void FixedUpdate()
    {
        // Preserve the current vertical velocity and update horizontal speed.
        myRigidBody.linearVelocity = new Vector2(moveInput * moveSpeed, myRigidBody.linearVelocity.y);
    }
}

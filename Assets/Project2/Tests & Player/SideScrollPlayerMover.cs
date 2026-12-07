using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class SideScrollPlayerMover : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float jumpForce = 12f;
    [SerializeField] bool topDown;

    Rigidbody2D body;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (topDown) body.gravityScale = 0f;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        var x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        var y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);

        if (topDown)
        {
            body.linearVelocity = new Vector2(x, y).normalized * speed;
            return;
        }

        body.linearVelocity = new Vector2(x * speed, body.linearVelocity.y);

        if (keyboard.spaceKey.wasPressedThisFrame)
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
    }
}
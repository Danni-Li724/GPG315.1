using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayerMover : MonoBehaviour
{
    [SerializeField] float speed = 6f;
    [SerializeField] float acceleration = 60f;

    Rigidbody2D body;
    Vector2 input;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
    }

    void Update()
    {
        var keyboard = Keyboard.current;

        if (keyboard == null)
        {
            input = Vector2.zero;
            return;
        }

        var x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        var y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);

        input = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    void FixedUpdate()
    {
        var targetVelocity = input * speed;
        body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
    }
}
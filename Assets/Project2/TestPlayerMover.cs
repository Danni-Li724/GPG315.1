using UnityEngine;

namespace SoloCamera.Explorations
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class TestPlayerMover : MonoBehaviour
    {
        [SerializeField] float speed = 7f;
        [SerializeField] float jumpForce = 12f;
        [SerializeField] LayerMask groundLayers = ~0;
        [SerializeField] float groundCheckDistance = 0.05f;

        readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        Rigidbody2D body;
        BoxCollider2D box;
        bool jumpQueued;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.freezeRotation = true;
        }

        void Update()
        {
            if (ExplorationInput.JumpPressed())
                jumpQueued = true;
        }

        void FixedUpdate()
        {
            var velocity = body.linearVelocity;
            velocity.x = ExplorationInput.Horizontal() * speed;

            if (jumpQueued && IsGrounded())
                velocity.y = jumpForce;

            jumpQueued = false;
            body.linearVelocity = velocity;
        }

        bool IsGrounded()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayers);

            var count = box.Cast(Vector2.down, filter, groundHits, groundCheckDistance);

            for (var i = 0; i < count; i++)
            {
                if (groundHits[i].normal.y > 0.5f)
                    return true;
            }

            return false;
        }
    }
}
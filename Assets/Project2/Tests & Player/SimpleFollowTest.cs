using UnityEngine;

namespace SoloCamera.Explorations
{
    public class SimpleFollowTest : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smoothTime = 0.15f;
        [SerializeField] bool useLateUpdate = true;

        Vector3 velocity;

        void Update()
        {
            if (!useLateUpdate)
                Follow(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (useLateUpdate)
                Follow(Time.deltaTime);
        }

        void Follow(float deltaTime)
        {
            if (target == null)
                return;

            var wanted = new Vector3(target.position.x, target.position.y, transform.position.z);

            if (smoothTime <= 0f)
            {
                transform.position = wanted;
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, wanted, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
        }
    }
}
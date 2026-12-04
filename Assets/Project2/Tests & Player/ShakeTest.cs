using UnityEngine;

namespace SoloCamera.Explorations
{
    public class ShakeTest : MonoBehaviour
    {
        [SerializeField] float amplitude = 0.3f;
        [SerializeField] float duration = 0.4f;
        [SerializeField] float frequency = 25f;
        [SerializeField] bool usePerlin = true;
        [SerializeField] bool ignoreTimeScale;

        Vector3 basePosition;
        float timer;
        float seed;

        void Awake()
        {
            basePosition = transform.localPosition;
        }

        void Update()
        {
            if (ExplorationInput.ShakePressed())
            {
                timer = duration;
                seed = Random.value * 1000f;
            }

            if (timer <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }

            var deltaTime = ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
            timer = Mathf.Max(0f, timer - deltaTime);

            var strength = amplitude * (timer / duration);
            var offset = usePerlin ? PerlinOffset(duration - timer) : Random.insideUnitCircle;

            transform.localPosition = basePosition + (Vector3)(offset * strength);
        }

        Vector2 PerlinOffset(float elapsed)
        {
            var t = elapsed * frequency;
            var x = Mathf.PerlinNoise(seed, t) * 2f - 1f;
            var y = Mathf.PerlinNoise(seed + 100f, t) * 2f - 1f;
            return new Vector2(x, y);
        }
    }
}
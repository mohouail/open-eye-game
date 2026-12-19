using System;
using System.Collections;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Makes a collectible read as "grab me": the art bobs, the glow behind it pulses, and a pickup
    /// scales up and fades out with a few sparkles. Only moves the Visual/Glow children, never the root, so the collider stays put.
    /// Buried items (negative PlanetSnap height) are drawn darker.
    /// </summary>
    public class CollectibleVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer visual;
        [SerializeField] SpriteRenderer glow;

        [Header("Bob")]
        [SerializeField] float bobHeight = 0.1f;
        [SerializeField] float bobsPerSecond = 1.5f;

        [Header("Glow pulse")]
        [SerializeField] float pulsesPerSecond = 0.5f;
        [SerializeField] float pulseScale = 0.12f;

        [Header("Pickup")]
        [SerializeField] float pickupTime = 0.2f;
        [SerializeField] float pickupScale = 1.8f;

        [Header("Buried")]
        [SerializeField] Color buriedTint = new Color(0.72f, 0.66f, 0.62f);

        Vector3 visualBase;
        Vector3 glowScale;
        float phase;
        bool pickedUp;

        void Awake()
        {
            visualBase = visual.transform.localPosition;
            glowScale = glow.transform.localScale;
            phase = UnityEngine.Random.value * Mathf.PI * 2f;

            if (TryGetComponent(out PlanetSnap snap) && snap.HeightAboveSurface < 0f)
            {
                visual.color *= buriedTint;
                glow.color *= buriedTint;
            }
        }

        void Update()
        {
            if (pickedUp) return;
            float t = Time.time * Mathf.PI * 2f;
            visual.transform.localPosition = visualBase + Vector3.up * (Mathf.Sin(t * bobsPerSecond + phase) * bobHeight);
            glow.transform.localScale = glowScale * (1f + Mathf.Sin(t * pulsesPerSecond + phase) * pulseScale);
        }

        public void PlayPickup(Action onDone)
        {
            pickedUp = true;
            if (RobotEffects.Instance != null) RobotEffects.Instance.PlaySparkles(visual.bounds.center);
            StartCoroutine(Pickup(onDone));
        }

        IEnumerator Pickup(Action onDone)
        {
            Color visualColor = visual.color, glowColor = glow.color;
            Vector3 bob = visual.transform.localPosition - visualBase;
            Vector3 glowFrom = glow.transform.localScale;

            for (float time = 0f; time < pickupTime; time += Time.deltaTime)
            {
                float t = time / pickupTime;
                float scale = Mathf.Lerp(1f, pickupScale, t);
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition = visualBase * scale + bob;   // the sprite's pivot isn't its centre
                glow.transform.localScale = glowFrom * scale;
                visual.color = Faded(visualColor, t);
                glow.color = Faded(glowColor, t);
                yield return null;
            }
            onDone?.Invoke();
        }

        static Color Faded(Color c, float t)
        {
            c.a *= 1f - t;
            return c;
        }
    }
}

using System.Collections;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Swaps the robot's art by state: drill sprite while Drilling/Surfacing, run sprite otherwise.
    /// Shakes the art when drilling is blocked by bedrock.
    /// Lives on the Robot root (logic); the SpriteRenderer is on the "Visual" child.
    /// </summary>
    [RequireComponent(typeof(RobotController))]
    public class RobotVisual : MonoBehaviour
    {
        [Tooltip("SpriteRenderer on the Visual child.")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Sprite runSprite;
        [SerializeField] Sprite drillSprite;

        [Header("Shake when bedrock blocks drilling")]
        [SerializeField] float shakeTime = 0.25f;
        [SerializeField] float shakeDistance = 0.08f;

        RobotController controller;
        Vector3 visualBase;

        void Awake()
        {
            controller = GetComponent<RobotController>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual != null) visualBase = visual.transform.localPosition;
        }

        void OnEnable()
        {
            controller.OnStateChanged += HandleStateChanged;
            controller.OnDrillBlocked += Shake;
            Apply(controller.State);
        }

        void OnDisable()
        {
            controller.OnStateChanged -= HandleStateChanged;
            controller.OnDrillBlocked -= Shake;
            if (visual != null) visual.transform.localPosition = visualBase;
        }

        void HandleStateChanged(JumpState from, JumpState to) => Apply(to);

        void Apply(JumpState state)
        {
            if (visual == null) return;
            bool underground = state == JumpState.Drilling || state == JumpState.Surfacing;
            Sprite next = underground && drillSprite != null ? drillSprite : runSprite;
            if (next != null) visual.sprite = next;
        }

        void Shake()
        {
            if (visual == null) return;
            StopAllCoroutines();
            StartCoroutine(ShakeRoutine());
        }

        IEnumerator ShakeRoutine()
        {
            const float swings = 3f;
            for (float t = 0f; t < shakeTime; t += Time.deltaTime)
            {
                float p = t / shakeTime;
                float x = Mathf.Sin(p * swings * 2f * Mathf.PI) * (1f - p) * shakeDistance;
                visual.transform.localPosition = visualBase + Vector3.right * x;
                yield return null;
            }
            visual.transform.localPosition = visualBase;
        }
    }
}

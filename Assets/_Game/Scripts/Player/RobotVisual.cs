using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Swaps the robot's art by state: drill sprite while Drilling/Surfacing, run sprite otherwise.
    /// Lives on the Robot root (logic); the SpriteRenderer is on the "Visual" child.
    /// </summary>
    [RequireComponent(typeof(RobotController))]
    public class RobotVisual : MonoBehaviour
    {
        [Tooltip("SpriteRenderer on the Visual child.")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Sprite runSprite;
        [SerializeField] Sprite drillSprite;

        RobotController controller;

        void Awake()
        {
            controller = GetComponent<RobotController>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        }

        void OnEnable()
        {
            controller.OnStateChanged += HandleStateChanged;
            Apply(controller.State);
        }

        void OnDisable()
        {
            controller.OnStateChanged -= HandleStateChanged;
        }

        void HandleStateChanged(JumpState from, JumpState to) => Apply(to);

        void Apply(JumpState state)
        {
            if (visual == null) return;
            bool underground = state == JumpState.Drilling || state == JumpState.Surfacing;
            Sprite next = underground && drillSprite != null ? drillSprite : runSprite;
            if (next != null) visual.sprite = next;
        }
    }
}

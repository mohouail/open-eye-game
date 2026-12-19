using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Turns hazard overlaps into lost lives. Since the robot never moves in Option 1, "respawn" means:
    /// after a hit, flash and ignore hazards for a moment, and never let the same hazard hit twice.
    /// </summary>
    [RequireComponent(typeof(RobotController))]
    public class RobotHealth : MonoBehaviour
    {
        [SerializeField] float invincibilityTime = 1.5f;
        [SerializeField] float flashInterval = 0.1f;
        [SerializeField] Color hitColor = new Color(1f, 0.35f, 0.35f);
        [Tooltip("Leave empty to use every SpriteRenderer on the robot and its children.")]
        [SerializeField] SpriteRenderer[] renderers;

        public bool IsInvincible => invincibleTimer > 0f;
        public event Action OnHit;

        RobotController controller;
        float invincibleTimer;
        Color[] originalColors;
        // A hazard that hit us is ignored until it has fully passed (we stop overlapping it).
        readonly HashSet<Hazard> spentHazards = new HashSet<Hazard>();

        void Awake()
        {
            controller = GetComponent<RobotController>();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<SpriteRenderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) originalColors[i] = renderers[i].color;
        }

        void Update()
        {
            if (invincibleTimer > 0f) invincibleTimer -= Time.deltaTime;
        }

        void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        void OnTriggerStay2D(Collider2D other) => TryHit(other);   // a hole you land in while already over it

        void OnTriggerExit2D(Collider2D other)
        {
            var hazard = other.GetComponentInParent<Hazard>();
            if (hazard != null) spentHazards.Remove(hazard);
        }

        void TryHit(Collider2D other)
        {
            var hazard = other.GetComponentInParent<Hazard>();
            if (hazard == null || spentHazards.Contains(hazard)) return;
            if (hazard.Effect != HazardEffect.LoseLife) return;   // stumbling is up to RobotController
            if (IsInvincible) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (!hazard.Hits(controller)) return;

            spentHazards.Add(hazard);
            hazard.NotifyHit();
            invincibleTimer = invincibilityTime;
            StopAllCoroutines();
            StartCoroutine(Flash());
            OnHit?.Invoke();

            if (GameManager.Instance != null) GameManager.Instance.LoseLife();
            else Debug.Log($"Hit {hazard.name} (no GameManager in scene)", this);
        }

        IEnumerator Flash()
        {
            bool visible = true;
            SetTint(hitColor);
            while (IsInvincible)
            {
                yield return new WaitForSeconds(flashInterval);   // first, so the start of the hit tilt is visible
                visible = !visible;
                SetVisible(visible);
            }
            SetVisible(true);
            SetTint(null);
        }

        void SetVisible(bool visible)
        {
            foreach (var r in renderers) if (r) r.enabled = visible;
        }

        void SetTint(Color? tint)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].color = tint ?? originalColors[i];
        }
    }
}

using System;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// A robot part to collect. Needs a trigger collider. Hidden items (not yet revealed, or collected)
    /// have their renderers and colliders turned off but stay active, so the tracker can still check
    /// whether they're on screen. Surface items can't be reached while drilling (intended);
    /// buried items (negative PlanetSnap height) can only be reached while drilling.
    /// </summary>
    public class Collectible : MonoBehaviour
    {
        public event Action<Collectible> OnCollected;

        public bool IsShown { get; private set; } = true;
        public bool IsCollected { get; private set; }

        Renderer[] renderers;
        Collider2D[] colliders;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider2D>(true);
        }

        public void SetShown(bool shown)
        {
            if (IsCollected) shown = false;
            IsShown = shown;
            if (renderers == null) Awake();
            foreach (var r in renderers) if (r) r.enabled = shown;
            foreach (var c in colliders) if (c) c.enabled = shown;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsShown || IsCollected) return;
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (other.GetComponentInParent<RobotController>() == null) return;

            IsCollected = true;
            if (TryGetComponent(out CollectibleVisual visual))
            {
                // Can't be touched any more, but stays visible for the short pickup animation.
                IsShown = false;
                foreach (var c in colliders) if (c) c.enabled = false;
                visual.PlayPickup(() => SetShown(false));
            }
            else SetShown(false);
            OnCollected?.Invoke(this);
        }
    }
}

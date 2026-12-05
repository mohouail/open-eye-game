using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Counts collected parts toward LevelData.requiredParts, reveals collectible waves, and completes the layer.
    /// A wave is revealed when the TOTAL collected reaches the number of items in all earlier waves
    /// (missed items from earlier waves stay collectible). Revealed items that are on screen wait until
    /// they've left the camera view, so nothing pops in where the player can see it.
    /// </summary>
    public class ProgressionTracker : MonoBehaviour
    {
        [Tooltip("Extra world units around the camera view that still count as 'on screen'.")]
        [SerializeField] float offscreenMargin = 1f;

        public int Collected { get; private set; }
        public int Required { get; private set; }

        /// <summary>(collected, required)</summary>
        public event Action<int, int> OnPartsChanged;

        readonly List<CollectibleWave> waves = new List<CollectibleWave>();
        readonly List<int> revealThresholds = new List<int>();   // total collected needed to reveal wave i
        readonly List<Collectible> pendingReveal = new List<Collectible>();
        int nextWave;
        Camera cam;

        void Start()
        {
            var level = LevelSpawner.ActiveLevel;
            var layout = LevelSpawner.ActiveLayout;
            Required = level != null ? level.requiredParts : 0;

            if (layout == null)
            {
                Debug.LogWarning("ProgressionTracker: no level layout spawned, nothing to collect.", this);
                OnPartsChanged?.Invoke(Collected, Required);
                return;
            }

            var all = layout.GetComponentsInChildren<Collectible>(true);
            foreach (var c in all) c.OnCollected += HandleCollected;

            if (all.Length < Required)
                Debug.LogWarning($"Layout '{layout.name}' has only {all.Length} collectibles but the level needs " +
                                 $"{Required}. The layer can't be completed.", layout);

            waves.AddRange(layout.GetComponentsInChildren<CollectibleWave>(true)
                .OrderBy(w => w.Number).ThenBy(w => w.transform.GetSiblingIndex()));

            int sum = 0;
            foreach (var w in waves)
            {
                revealThresholds.Add(sum);
                sum += w.Items.Length;
                foreach (var item in w.Items) item.SetShown(false);
            }

            // Wave 1 (and any items not in a wave) are visible from the start.
            RevealDueWaves(immediate: true);
            OnPartsChanged?.Invoke(Collected, Required);
        }

        void HandleCollected(Collectible item)
        {
            Collected++;
            OnPartsChanged?.Invoke(Collected, Required);
            RevealDueWaves(immediate: false);

            if (Required > 0 && Collected >= Required && GameManager.Instance != null)
                GameManager.Instance.CompleteLayer();
        }

        void RevealDueWaves(bool immediate)
        {
            while (nextWave < waves.Count && Collected >= revealThresholds[nextWave])
            {
                foreach (var item in waves[nextWave].Items)
                {
                    if (item.IsCollected || item.IsShown) continue;
                    if (!immediate && IsOnScreen(item)) pendingReveal.Add(item);
                    else item.SetShown(true);
                }
                nextWave++;
            }
        }

        void LateUpdate()
        {
            for (int i = pendingReveal.Count - 1; i >= 0; i--)
            {
                if (IsOnScreen(pendingReveal[i])) continue;
                pendingReveal[i].SetShown(true);
                pendingReveal.RemoveAt(i);
            }
        }

        bool IsOnScreen(Collectible item)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return false;

            Vector3 p = item.transform.position;
            Vector3 c = cam.transform.position;
            float halfH = cam.orthographicSize + offscreenMargin;
            float halfW = cam.orthographicSize * cam.aspect + offscreenMargin;
            return Mathf.Abs(p.x - c.x) <= halfW && Mathf.Abs(p.y - c.y) <= halfH;
        }
    }
}

using System;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// The energy that limits drilling, in seconds of underground time. RobotController drains it while underground;
    /// it refills slowly above ground, with every part collected, and with energy cells. Values are on LevelData.
    /// </summary>
    public class DrillEnergy : MonoBehaviour
    {
        public float CurrentEnergy { get; private set; }
        public float MaxEnergy => LevelSpawner.Settings.drillEnergyMax;
        public bool CanStart => CurrentEnergy >= LevelSpawner.Settings.drillEnergyMinToStart;

        /// <summary>(current, max)</summary>
        public event Action<float, float> OnEnergyChanged;
        /// <summary>The player tried to drill with too little energy.</summary>
        public event Action OnTooLow;

        RobotController robot;
        ProgressionTracker tracker;
        int partsSeen;

        void Awake() => robot = GetComponent<RobotController>();

        void Start()
        {
            Refill();
            tracker = FindAnyObjectByType<ProgressionTracker>();
            if (tracker != null) tracker.OnPartsChanged += HandleParts;
        }

        void OnDestroy()
        {
            if (tracker != null) tracker.OnPartsChanged -= HandleParts;
        }

        void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            Add((robot.IsUnderground ? -1f : LevelSpawner.Settings.drillEnergyRegen) * Time.fixedDeltaTime);
        }

        void HandleParts(int collected, int required)
        {
            if (collected > partsSeen) Add((collected - partsSeen) * LevelSpawner.Settings.drillEnergyPerPart);
            partsSeen = collected;
        }

        public void Refill() => Add(MaxEnergy);

        public void NotifyTooLow() => OnTooLow?.Invoke();

        void Add(float amount)
        {
            float next = Mathf.Clamp(CurrentEnergy + amount, 0f, MaxEnergy);
            if (next == CurrentEnergy) return;
            CurrentEnergy = next;
            OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
        }
    }
}

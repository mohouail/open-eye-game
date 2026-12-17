using System;
using UnityEngine;

namespace OpenEye
{
    [Flags]
    public enum Abilities
    {
        None  = 0,
        Jump  = 1 << 0,
        Drill = 1 << 1,
        Swim  = 1 << 2,
        Dash  = 1 << 3,
    }

    /// <summary>
    /// Settings for one level (layer). The obstacle/collectible placement lives in layoutPrefab,
    /// which you edit visually in prefab mode. Create with Assets > Create > Open Eye > Level Data.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_", menuName = "Open Eye/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string levelName = "New Level";

        [Header("Pacing (planet spin, degrees per second)")]
        [Tooltip("Speed at the start of the level, before any part is collected.")]
        [Min(0f)] public float startSpeed = 20f;
        [Tooltip("Added for every part collected.")]
        [Min(0f)] public float speedPerPart = 2f;
        [Tooltip("The planet never spins faster than this.")]
        [Min(0f)] public float maxSpeed = 40f;

        [Header("Drilling")]
        [Tooltip("Longest a single drill can last (seconds) before the robot surfaces on its own.")]
        [Min(0f)] public float maxDrillTime = 0.4f;

        [Header("Goal and look")]

        [Tooltip("Parts to collect to complete the layer.")]
        [Min(0)] public int requiredParts = 10;

        [Tooltip("Seconds to finish the level. At 0 the game is over.")]
        [Min(1f)] public float timeLimit = 480f;

        [Tooltip("Not used for now: the planet art has its own colours.")]
        public Color planetColor = new Color(0.35f, 0.75f, 0.55f);

        [Tooltip("What the robot can do in this level.")]
        public Abilities abilities = Abilities.Jump | Abilities.Drill;

        [Tooltip("Prefab with a LevelLayout on its root, holding obstacles and collectible waves.")]
        public LevelLayout layoutPrefab;

        [Header("Meteors")]
        public bool meteorsEnabled = true;
        [Tooltip("Random seconds between meteors (min, max).")]
        public Vector2 meteorInterval = new Vector2(2f, 3f);
        [Tooltip("Units per second.")]
        [Min(0.1f)] public float meteorSpeed = 4.5f;
        [Tooltip("Degrees below horizontal. They always come from the upper right.")]
        [Range(10f, 80f)] public float meteorAngle = 45f;
        [Tooltip("No meteor appears earlier than this many seconds after play starts.")]
        [Min(0f)] public float firstMeteorDelay = 8f;
        [Tooltip("How long the warning marker shows before each meteor appears.")]
        [Min(0f)] public float meteorWarningTime = 0.8f;

        /// <summary>Planet speed (deg/s) once this many parts have been collected.</summary>
        public float SpeedFor(int collected) => Mathf.Min(startSpeed + collected * speedPerPart, maxSpeed);

        public bool Has(Abilities ability) => (abilities & ability) == ability;
    }
}

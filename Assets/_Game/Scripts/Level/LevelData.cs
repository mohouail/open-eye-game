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

        [Header("Drill energy (1 energy = 1 second underground)")]
        [Tooltip("Energy when full, so also the longest single dig.")]
        [Min(0f)] public float drillEnergyMax = 2f;
        [Tooltip("Energy gained per second while not underground.")]
        [Min(0f)] public float drillEnergyRegen = 0.2f;
        [Tooltip("Energy gained for every part collected.")]
        [Min(0f)] public float drillEnergyPerPart = 0.5f;
        [Tooltip("Drilling can't start with less energy than this.")]
        [Min(0f)] public float drillEnergyMinToStart = 0.25f;

        [Header("Tunnel openings")]
        [Tooltip("An opening fills back in after this many full turns of the planet.")]
        [Min(1)] public int holeFillLaps = 2;
        [Tooltip("Seconds the planet stands still when the robot stumbles into an opening. The timer keeps running.")]
        [Min(0.1f)] public float stumbleTime = 0.6f;

        [Header("Goal")]
        [Tooltip("Parts to collect to complete the layer.")]
        [Min(0)] public int requiredParts = 10;

        [Tooltip("Seconds to finish the level. At 0 the game is over.")]
        [Min(1f)] public float timeLimit = 480f;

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

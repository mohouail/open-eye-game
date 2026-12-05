using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// One level = one asset. Create with Assets > Create > Open Eye > Level Data.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_", menuName = "Open Eye/Level Data")]
    public class LevelData : ScriptableObject
    {
        public string levelName = "New Level";

        [Tooltip("Planet spin in degrees per second. Higher = faster level.")]
        public float rotationSpeed = 50f;

        public List<ObstacleEntry> obstacles = new List<ObstacleEntry>();
    }

    [Serializable]
    public class ObstacleEntry
    {
        [Tooltip("Degrees ahead of the robot, measured clockwise from the top of the planet. " +
                 "0 = under the robot, 90 = right edge (arrives after 90 / rotationSpeed seconds).")]
        [Range(0f, 360f)] public float angle;
        public HazardType type = HazardType.Spike;
        [Tooltip("Extra distance above the surface (0 = sitting on the ground).")]
        public float height;
    }
}

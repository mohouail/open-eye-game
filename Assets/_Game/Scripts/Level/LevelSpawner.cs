using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Reads a LevelData asset, sets the planet speed, and places obstacles as children of the planet
    /// so they spin with it. Obstacle prefabs should have their pivot (root) on the ground line.
    /// </summary>
    public class LevelSpawner : MonoBehaviour
    {
        [Serializable]
        public struct HazardPrefab
        {
            public HazardType type;
            public Hazard prefab;
        }

        [SerializeField] LevelData level;
        [SerializeField] Planet planet;
        [SerializeField] List<HazardPrefab> prefabs = new List<HazardPrefab>();

        public LevelData Level => level;

        void Start()
        {
            if (level == null || planet == null)
            {
                Debug.LogError("LevelSpawner needs a LevelData and a Planet.", this);
                return;
            }
            planet.DegreesPerSecond = level.rotationSpeed;
            foreach (var entry in level.obstacles) Spawn(entry);
        }

        void Spawn(ObstacleEntry entry)
        {
            Hazard prefab = null;
            foreach (var p in prefabs) if (p.type == entry.type) { prefab = p.prefab; break; }
            if (prefab == null)
            {
                Debug.LogWarning($"No prefab for hazard type {entry.type}", this);
                return;
            }

            // Clockwise from world-up, so positive angles are "ahead" (to the right) of the robot.
            float rad = entry.angle * Mathf.Deg2Rad;
            Vector2 outward = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            Vector3 pos = planet.transform.position + (Vector3)(outward * (planet.Radius + entry.height));
            Quaternion rot = Quaternion.Euler(0f, 0f, -entry.angle);

            Hazard hazard = Instantiate(prefab, pos, rot, planet.transform);
            hazard.name = $"{prefab.name} @ {entry.angle:0}°";

            // If the planet is scaled, undo it so obstacles keep their prefab size.
            Vector3 parentScale = planet.transform.lossyScale;
            if (parentScale != Vector3.one)
            {
                Vector3 s = prefab.transform.localScale;
                hazard.transform.localScale = new Vector3(s.x / parentScale.x, s.y / parentScale.y, s.z / parentScale.z);
            }
        }
    }
}

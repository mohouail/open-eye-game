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

        [Tooltip("Planet spin in degrees per second. Higher = faster level.")]
        public float rotationSpeed = 50f;

        [Tooltip("Parts to collect to complete the layer.")]
        [Min(0)] public int requiredParts = 10;

        public Color planetColor = new Color(0.35f, 0.75f, 0.55f);

        [Tooltip("What the robot can do in this level.")]
        public Abilities abilities = Abilities.Jump | Abilities.Drill;

        [Tooltip("Prefab with a LevelLayout on its root, holding obstacles and collectible waves.")]
        public LevelLayout layoutPrefab;

        public bool Has(Abilities ability) => (abilities & ability) == ability;
    }
}

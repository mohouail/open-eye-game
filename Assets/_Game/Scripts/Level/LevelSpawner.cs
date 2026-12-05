using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Applies a LevelData (speed, colour) and spawns its layout prefab as a child of the planet,
    /// so everything in the layout spins with it. Runs in Awake so other scripts can use the layout in Start.
    /// </summary>
    public class LevelSpawner : MonoBehaviour
    {
        [SerializeField] LevelData level;
        [SerializeField] Planet planet;

        /// <summary>The level currently being played (null if no LevelSpawner in the scene).</summary>
        public static LevelData ActiveLevel { get; private set; }
        public static LevelLayout ActiveLayout { get; private set; }

        public LevelData Level => level;
        public LevelLayout Layout { get; private set; }

        void Awake()
        {
            ActiveLevel = level;
            ActiveLayout = null;

            if (level == null || planet == null)
            {
                Debug.LogError("LevelSpawner needs a LevelData and a Planet.", this);
                return;
            }

            planet.DegreesPerSecond = level.rotationSpeed;
            planet.SetColor(level.planetColor);

            if (level.layoutPrefab == null)
            {
                Debug.LogWarning($"Level '{level.levelName}' has no layoutPrefab.", level);
                return;
            }

            Layout = Instantiate(level.layoutPrefab, planet.transform);
            Layout.name = level.layoutPrefab.name;
            Transform t = Layout.transform;
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;

            // If the planet is scaled, undo it so the layout keeps its real size.
            Vector3 ps = planet.transform.lossyScale;
            if (ps != Vector3.one) t.localScale = new Vector3(1f / ps.x, 1f / ps.y, 1f / ps.z);

            if (Mathf.Abs(Layout.PlanetRadius - planet.Radius) > 0.01f)
                Debug.LogWarning($"Layout '{Layout.name}' was made for planet radius {Layout.PlanetRadius}, " +
                                 $"but the planet's radius is {planet.Radius}. Obstacles won't sit on the surface.", Layout);

            ActiveLayout = Layout;
        }

        void OnDestroy()
        {
            if (ActiveLevel == level) ActiveLevel = null;
            if (ActiveLayout == Layout) ActiveLayout = null;
        }
    }
}

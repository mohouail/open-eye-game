using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Sends meteors at the robot from the upper right while the game is Playing. All tuning is on LevelData.
    /// Each meteor aims at where the robot is when it spawns. Before that, a pulsing marker shows at the
    /// screen edge where it will enter (it follows the robot until the spawn, so it is always accurate).
    /// </summary>
    public class MeteorSpawner : MonoBehaviour
    {
        [SerializeField] Meteor meteorPrefab;
        [SerializeField] Sprite warningSprite;
        [Tooltip("How far outside the view the rock starts (a bit more than its radius).")]
        [SerializeField] float spawnMargin = 0.6f;
        [Tooltip("How far inside the view the warning marker sits.")]
        [SerializeField] float warningInset = 0.7f;

        LevelData level;
        Planet planet;
        Collider2D robot;
        Camera cam;
        SpriteRenderer warning;
        float timer;   // seconds until the next meteor appears

        void Start()
        {
            level = LevelSpawner.ActiveLevel;
            planet = FindAnyObjectByType<Planet>();
            var controller = FindAnyObjectByType<RobotController>();
            if (controller != null) robot = controller.GetComponent<Collider2D>();
            cam = Camera.main;

            if (level == null || !level.meteorsEnabled || meteorPrefab == null || robot == null || cam == null)
            {
                enabled = false;
                return;
            }

            warning = new GameObject("MeteorWarning").AddComponent<SpriteRenderer>();
            warning.sprite = warningSprite;
            warning.sortingOrder = 10;
            warning.enabled = false;
            timer = level.firstMeteorDelay;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying)
            {
                warning.enabled = false;
                return;
            }

            timer -= Time.deltaTime;
            float angle = level.meteorAngle * Mathf.Deg2Rad;
            Vector2 back = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));   // from the robot toward the upper right
            Vector2 target = robot.bounds.center;

            if (timer <= 0f)
            {
                warning.enabled = false;
                var meteor = Instantiate(meteorPrefab, EdgePoint(target, back, spawnMargin), Quaternion.identity);
                meteor.Launch(-back * level.meteorSpeed, planet, ViewRect(3f));
                timer = Random.Range(level.meteorInterval.x, level.meteorInterval.y);
            }
            else if (timer <= level.meteorWarningTime)
            {
                warning.enabled = true;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.PI * 2f * 4f);
                warning.transform.position = EdgePoint(target, back, -warningInset);
                warning.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.15f, pulse);
                warning.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.6f, 1f, pulse));
            }
            else warning.enabled = false;
        }

        /// <summary>Where the line from target along dir leaves the view, with the view grown by margin.</summary>
        Vector2 EdgePoint(Vector2 target, Vector2 dir, float margin)
        {
            Rect view = ViewRect(margin);
            float t = Mathf.Min((view.xMax - target.x) / dir.x, (view.yMax - target.y) / dir.y);
            return target + dir * t;
        }

        Rect ViewRect(float margin)
        {
            Vector2 half = new Vector2(cam.orthographicSize * cam.aspect + margin, cam.orthographicSize + margin);
            return new Rect((Vector2)cam.transform.position - half, half * 2f);
        }
    }
}

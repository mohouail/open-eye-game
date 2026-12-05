using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// One-click setup: Tools > Open Eye > Build Game Scene.
    /// Creates (only if missing) the prefabs, a first LevelData asset, and the Game scene, all wired up.
    /// Existing prefabs/level assets are reused, never overwritten, so your tweaks are safe.
    /// </summary>
    public static class GameSetupBuilder
    {
        const string Root = "Assets/_Game";
        const string PrefabDir = Root + "/Prefabs";
        const string SceneDir = Root + "/Scenes";
        const string LevelDir = Root + "/Levels";
        const string MaterialDir = Root + "/Materials";
        const string ScenePath = SceneDir + "/Game.unity";

        const float PlanetRadius = 10f;
        static readonly Vector3 PlanetPos = new Vector3(0f, -10f, 0f);   // surface top at y = 0
        static readonly Color Background = new Color(0.08f, 0.09f, 0.15f);

        // Sprites used in the research scenes (GUID + sub-asset id), so the look stays the same.
        const string RobotSpriteGuid = "207ee8102dd4143d288186ef0be518ee";  const long RobotSpriteId = -9095717837082945937;
        const string CircleSpriteGuid = "a86470a33a6bf42c4b3595704624658b"; const long CircleSpriteId = -2413806693520163455;
        const string SquareSpriteGuid = "311925a002f4447b3a28927169b83ea6"; const long SquareSpriteId = 7482667652216324306;

        [MenuItem("Tools/Open Eye/Build Game Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Open Eye", $"{ScenePath} already exists. Rebuild it?\n(Prefabs and level assets are kept.)", "Rebuild", "Cancel"))
                return;

            foreach (var dir in new[] { PrefabDir, SceneDir, LevelDir, MaterialDir }) EnsureFolder(dir);

            var noFriction = GetOrCreateNoFriction();
            var planetPrefab = GetOrCreate(PrefabDir + "/Planet.prefab", BuildPlanet);
            var robotPrefab = GetOrCreate(PrefabDir + "/Robot.prefab", () => BuildRobot(noFriction));
            var spikePrefab = GetOrCreate(PrefabDir + "/Spike.prefab", BuildSpike);
            var holePrefab = GetOrCreate(PrefabDir + "/Hole.prefab", BuildHole);
            var level = GetOrCreateLevel();

            BuildScene(planetPrefab, robotPrefab, spikePrefab, holePrefab, level);
            Debug.Log("[Open Eye] Game scene built: " + ScenePath);
        }

        // ---------------- Prefabs ----------------

        static GameObject BuildPlanet()
        {
            var go = new GameObject("Planet");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<CircleCollider2D>().radius = PlanetRadius;
            go.AddComponent<Planet>();

            // Visual is a child so the root stays at scale 1 (obstacles keep their real size).
            var body = new GameObject("Body");
            body.transform.SetParent(go.transform, false);
            var sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(CircleSpriteGuid, CircleSpriteId, "UI/Skin/Knob.psd");
            sr.color = new Color(0.35f, 0.75f, 0.55f);
            FitSprite(body.transform, sr.sprite, new Vector2(PlanetRadius * 2f, PlanetRadius * 2f));
            return go;
        }

        static GameObject BuildRobot(PhysicsMaterial2D noFriction)
        {
            var go = new GameObject("Robot");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(RobotSpriteGuid, RobotSpriteId, "UI/Skin/UISprite.psd");
            sr.sortingOrder = 5;
            FitSprite(go.transform, sr.sprite, new Vector2(0.8f, 1f));

            var box = go.AddComponent<BoxCollider2D>();
            if (sr.sprite != null) { box.size = sr.sprite.bounds.size; box.offset = sr.sprite.bounds.center; }

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.sharedMaterial = noFriction;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<RobotController>();
            go.AddComponent<RobotHealth>();
            return go;
        }

        static GameObject BuildSpike()
        {
            // Root = point on the ground. Visual + trigger sit above it.
            var go = NewHazardRoot("Spike", HazardType.Spike);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.45f, 0f);   // slightly sunk into the ground
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(SquareSpriteGuid, SquareSpriteId, "UI/Skin/UISprite.psd");
            sr.color = new Color(0.98f, 0.62f, 0.21f);
            sr.sortingOrder = 2;
            FitSprite(visual.transform, sr.sprite, new Vector2(0.6f, 1f));
            var box = visual.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            if (sr.sprite != null) box.size = sr.sprite.bounds.size * 0.9f;   // a bit forgiving
            return go;
        }

        static GameObject BuildHole()
        {
            var go = NewHazardRoot("Hole", HazardType.Hole);

            // Dark patch drawn over the planet surface.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(SquareSpriteGuid, SquareSpriteId, "UI/Skin/UISprite.psd");
            sr.color = Background;
            sr.sortingOrder = 1;
            FitSprite(visual.transform, sr.sprite, new Vector2(1.6f, 0.8f));

            // Trigger zone: covers where the robot's feet are when grounded. Only counts while grounded.
            var zone = new GameObject("Zone");
            zone.transform.SetParent(go.transform, false);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 0.6f);   // a bit narrower than the visual = forgiving edges
            box.offset = new Vector2(0f, 0.2f);
            return go;
        }

        static GameObject NewHazardRoot(string name, HazardType type)
        {
            var go = new GameObject(name);
            go.tag = "Obstacle";
            var hazard = go.AddComponent<Hazard>();
            var so = new SerializedObject(hazard);
            so.FindProperty("type").enumValueIndex = (int)type;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        // ---------------- Level ----------------

        static LevelData GetOrCreateLevel()
        {
            string path = LevelDir + "/Level_01.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (existing != null) return existing;

            var level = ScriptableObject.CreateInstance<LevelData>();
            level.levelName = "Level 1";
            level.rotationSpeed = 50f;
            level.obstacles = new List<ObstacleEntry>
            {
                new ObstacleEntry { angle = 60f,  type = HazardType.Spike },
                new ObstacleEntry { angle = 130f, type = HazardType.Hole },
                new ObstacleEntry { angle = 200f, type = HazardType.Spike },
                new ObstacleEntry { angle = 250f, type = HazardType.Spike },
                new ObstacleEntry { angle = 310f, type = HazardType.Hole },
            };
            AssetDatabase.CreateAsset(level, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);
            // Reload from disk: the in-memory instance can lose its asset link, leaving the scene reference empty.
            return AssetDatabase.LoadAssetAtPath<LevelData>(path);
        }

        // ---------------- Scene ----------------

        static void BuildScene(GameObject planetPrefab, GameObject robotPrefab, GameObject spikePrefab, GameObject holePrefab, LevelData level)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var planet = (GameObject)PrefabUtility.InstantiatePrefab(planetPrefab);
            planet.transform.position = PlanetPos;

            var robot = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab);
            robot.transform.position = new Vector3(0f, 1f, 0f);
            SetRef(robot.GetComponent<RobotController>(), "planetCollider", planet.GetComponent<CircleCollider2D>());

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 1.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            camGo.AddComponent<AudioListener>();
            SetRef(camGo.AddComponent<CameraFraming>(), "target", robot.transform);

            // Game manager + level spawner
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            var spawner = gmGo.AddComponent<LevelSpawner>();
            var sso = new SerializedObject(spawner);
            sso.FindProperty("level").objectReferenceValue = level;
            sso.FindProperty("planet").objectReferenceValue = planet.GetComponent<Planet>();
            var list = sso.FindProperty("prefabs");
            list.arraySize = 2;
            SetPrefabEntry(list.GetArrayElementAtIndex(0), HazardType.Spike, spikePrefab);
            SetPrefabEntry(list.GetArrayElementAtIndex(1), HazardType.Hole, holePrefab);
            sso.ApplyModifiedPropertiesWithoutUndo();

            BuildUI();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettingsFirst(ScenePath);
        }

        static void SetPrefabEntry(SerializedProperty element, HazardType type, GameObject prefab)
        {
            element.FindPropertyRelative("type").enumValueIndex = (int)type;
            element.FindPropertyRelative("prefab").objectReferenceValue = prefab.GetComponent<Hazard>();
        }

        static void BuildUI()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Lives (top-left)
            var lives = NewText(canvasGo.transform, "LivesText", "Lives: 3", 56, TextAnchor.UpperLeft);
            var lrt = lives.rectTransform;
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0f, 1f);
            lrt.anchoredPosition = new Vector2(40f, -30f);
            lrt.sizeDelta = new Vector2(500f, 80f);

            // Start panel
            var start = NewPanel(canvasGo.transform, "StartPanel");
            Place(NewText(start.transform, "Title", "OPEN EYE", 140, TextAnchor.MiddleCenter).rectTransform, 220f, 200f);
            Place(NewText(start.transform, "Hint", "W / Space / Tap to jump  ·  S to slam", 44, TextAnchor.MiddleCenter).rectTransform, 40f, 80f);
            var startBtn = NewButton(start.transform, "StartButton", "START");
            Place((RectTransform)startBtn.transform, -140f, 110f, 380f);

            // Game over panel
            var over = NewPanel(canvasGo.transform, "GameOverPanel");
            Place(NewText(over.transform, "Title", "GAME OVER", 120, TextAnchor.MiddleCenter).rectTransform, 160f, 180f);
            var restartBtn = NewButton(over.transform, "RestartButton", "RESTART");
            Place((RectTransform)restartBtn.transform, -80f, 110f, 380f);
            over.SetActive(false);

            var ui = canvasGo.AddComponent<GameUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("startPanel").objectReferenceValue = start;
            so.FindProperty("gameOverPanel").objectReferenceValue = over;
            so.FindProperty("livesText").objectReferenceValue = lives;
            so.FindProperty("startButton").objectReferenceValue = startBtn;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject NewPanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            return go;
        }

        static Text NewText(Transform parent, string name, string content, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = content;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        static Button NewButton(Transform parent, string name, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.type = Image.Type.Sliced;
            img.color = new Color(0.98f, 0.62f, 0.21f);
            var text = NewText(go.transform, "Label", label, 56, TextAnchor.MiddleCenter);
            text.color = new Color(0.1f, 0.1f, 0.15f);
            var trt = text.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        static void Place(RectTransform rt, float y, float height, float width = 1600f)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(width, height);
        }

        // ---------------- Helpers ----------------

        static GameObject GetOrCreate(string path, System.Func<GameObject> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var temp = build();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        static PhysicsMaterial2D GetOrCreateNoFriction()
        {
            string path = MaterialDir + "/NoFriction.physicsMaterial2D";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat != null) return mat;
            mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Sprite LoadSprite(string guid, long fileId, string builtinFallback)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path))
            {
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (obj is Sprite s && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out string _, out long id) && id == fileId)
                        return s;
                var first = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (first != null) return first;
            }
            Debug.LogWarning($"[Open Eye] Research sprite {guid} not found, using built-in {builtinFallback}.");
            return AssetDatabase.GetBuiltinExtraResource<Sprite>(builtinFallback);
        }

        /// <summary>Scales a transform so its sprite is exactly worldSize units big.</summary>
        static void FitSprite(Transform t, Sprite sprite, Vector2 worldSize)
        {
            if (sprite == null) return;
            Vector2 s = sprite.bounds.size;
            t.localScale = new Vector3(worldSize.x / s.x, worldSize.y / s.y, 1f);
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static void AddSceneToBuildSettingsFirst(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

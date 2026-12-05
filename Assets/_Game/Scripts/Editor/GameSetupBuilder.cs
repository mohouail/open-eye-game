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
    /// Tools > Open Eye > Build Game Scene: creates missing assets, then a fresh Game scene.
    /// Tools > Open Eye > Add Missing Pieces: creates missing assets and adds missing objects/UI to the
    /// OPEN scene. Neither one overwrites an existing asset: they only add what isn't there.
    /// </summary>
    public static class GameSetupBuilder
    {
        const string Root = "Assets/_Game";
        const string PrefabDir = Root + "/Prefabs";
        const string SceneDir = Root + "/Scenes";
        const string LevelDir = Root + "/Levels";
        const string MaterialDir = Root + "/Materials";
        const string ScenePath = SceneDir + "/Game.unity";
        const string LayoutPath = LevelDir + "/Layout_01.prefab";
        const string LevelPath = LevelDir + "/Level_01.asset";

        const float PlanetRadius = 10f;
        static readonly Vector3 PlanetPos = new Vector3(0f, -10f, 0f);   // surface top at y = 0
        static readonly Color Background = new Color(0.08f, 0.09f, 0.15f);

        // Level_01's obstacles from the old angle list, migrated into Layout_01.
        static readonly (float angle, HazardType type)[] Level01Obstacles =
        {
            (60f, HazardType.Spike), (130f, HazardType.Hole), (200f, HazardType.Spike),
            (250f, HazardType.Spike), (310f, HazardType.Hole),
        };
        // (angle, height above surface). 0.5 = reachable on the ground, 2.5 = needs a jump.
        static readonly (float angle, float height)[][] Level01Waves =
        {
            new[] { (20f, 0.5f), (35f, 0.5f), (85f, 2.5f), (100f, 0.5f), (165f, 0.5f) },
            new[] { (180f, 0.5f), (225f, 2.5f), (275f, 0.5f), (290f, 2.5f), (340f, 0.5f) },
        };

        // Sprites used in the research scenes (GUID + sub-asset id), so the look stays the same.
        const string RobotSpriteGuid = "207ee8102dd4143d288186ef0be518ee";  const long RobotSpriteId = -9095717837082945937;
        const string CircleSpriteGuid = "a86470a33a6bf42c4b3595704624658b"; const long CircleSpriteId = -2413806693520163455;
        const string SquareSpriteGuid = "311925a002f4447b3a28927169b83ea6"; const long SquareSpriteId = 7482667652216324306;

        struct GameAssets
        {
            public GameObject planet, robot, spike, hole, collectible;
            public LevelData level;
        }

        // ================= Menu items =================

        [MenuItem("Tools/Open Eye/Build Game Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Open Eye", $"{ScenePath} already exists. Rebuild it?\n(Prefabs and level assets are kept.)", "Rebuild", "Cancel"))
                return;

            var assets = EnsureAssets();
            BuildScene(assets);
            Debug.Log("[Open Eye] Game scene built: " + ScenePath);
        }

        [MenuItem("Tools/Open Eye/Add Missing Pieces")]
        public static void AddMissing()
        {
            var assets = EnsureAssets();

            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm == null)
            {
                Debug.Log("[Open Eye] Assets are up to date. Open the Game scene and run this again to add missing scene objects.");
                return;
            }

            if (gm.GetComponent<ProgressionTracker>() == null)
            {
                gm.gameObject.AddComponent<ProgressionTracker>();
                Debug.Log("[Open Eye] Added ProgressionTracker to " + gm.name);
            }

            var ui = Object.FindAnyObjectByType<GameUI>();
            if (ui == null) ui = CreateCanvas();
            EnsureUI(ui);

            var scene = gm.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Open Eye] Scene updated and saved: " + scene.path);
        }

        // ================= Assets (create only if missing) =================

        static GameAssets EnsureAssets()
        {
            foreach (var dir in new[] { PrefabDir, SceneDir, LevelDir, MaterialDir }) EnsureFolder(dir);

            var noFriction = GetOrCreateNoFriction();
            var a = new GameAssets
            {
                planet = GetOrCreate(PrefabDir + "/Planet.prefab", BuildPlanet),
                robot = GetOrCreate(PrefabDir + "/Robot.prefab", () => BuildRobot(noFriction)),
                spike = GetOrCreate(PrefabDir + "/Spike.prefab", BuildSpike),
                hole = GetOrCreate(PrefabDir + "/Hole.prefab", BuildHole),
                collectible = GetOrCreate(PrefabDir + "/Collectible.prefab", BuildCollectible),
            };

            // Older Spike/Hole prefabs were made before PlanetSnap existed: add it (nothing else changes).
            AddComponentIfMissing<PlanetSnap>(PrefabDir + "/Spike.prefab");
            AddComponentIfMissing<PlanetSnap>(PrefabDir + "/Hole.prefab");

            var layout = GetOrCreateLayout(a);
            a.level = GetOrCreateLevel(layout);
            return a;
        }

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
            // Root = point on the ground. Visual + trigger sit fully above it (drilling passes under).
            var go = NewHazardRoot("Spike", HazardType.Spike);
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.5f, 0f);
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

            // Trigger zone just above the surface: only counts while grounded.
            var zone = new GameObject("Zone");
            zone.transform.SetParent(go.transform, false);
            var box = zone.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 0.6f);
            box.offset = new Vector2(0f, 0.32f);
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
            go.AddComponent<PlanetSnap>();
            return go;
        }

        static GameObject BuildCollectible()
        {
            // Placeholder: yellow circle. Pivot = centre, so PlanetSnap height = height of its centre.
            var go = new GameObject("Collectible");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(CircleSpriteGuid, CircleSpriteId, "UI/Skin/Knob.psd");
            sr.color = new Color(1f, 0.85f, 0.2f);
            sr.sortingOrder = 4;
            FitSprite(go.transform, sr.sprite, new Vector2(0.6f, 0.6f));
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            if (sr.sprite != null) col.radius = sr.sprite.bounds.extents.x;
            go.AddComponent<PlanetSnap>();
            go.AddComponent<Collectible>();
            return go;
        }

        static LevelLayout GetOrCreateLayout(GameAssets a)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LevelLayout>(LayoutPath);
            if (existing != null) return existing;

            var root = new GameObject("Layout_01");
            root.AddComponent<LevelLayout>();   // default planetRadius = 10

            var obstacles = new GameObject("Obstacles");
            obstacles.transform.SetParent(root.transform, false);
            foreach (var (angle, type) in Level01Obstacles)
                PlaceInstance(type == HazardType.Hole ? a.hole : a.spike, obstacles.transform, angle, 0f);

            for (int w = 0; w < Level01Waves.Length; w++)
            {
                var wave = new GameObject($"Wave {w + 1}");
                wave.transform.SetParent(root.transform, false);
                wave.AddComponent<CollectibleWave>();
                foreach (var (angle, height) in Level01Waves[w])
                    PlaceInstance(a.collectible, wave.transform, angle, height);
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, LayoutPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Open Eye] Created " + LayoutPath);
            return prefab.GetComponent<LevelLayout>();
        }

        static void PlaceInstance(GameObject prefab, Transform parent, float angle, float height)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            var snap = go.GetComponent<PlanetSnap>();
            if (snap == null) snap = go.AddComponent<PlanetSnap>();
            snap.Set(angle, height);
            go.name = $"{prefab.name} {angle:0}°";
        }

        static LevelData GetOrCreateLevel(LevelLayout layout)
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
            if (level != null)
            {
                // Only fill in what's empty; never change values you've set.
                if (level.layoutPrefab == null)
                {
                    level.layoutPrefab = layout;
                    EditorUtility.SetDirty(level);   // re-saving also drops the old obstacle list from the file
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Open Eye] {LevelPath}: layoutPrefab set to {layout.name}");
                }
                return level;
            }

            level = ScriptableObject.CreateInstance<LevelData>();
            level.levelName = "Level 1";
            level.rotationSpeed = 50f;
            level.requiredParts = 10;
            level.abilities = Abilities.Jump | Abilities.Drill;
            level.layoutPrefab = layout;
            AssetDatabase.CreateAsset(level, LevelPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(LevelPath);
            // Reload from disk: the in-memory instance can lose its asset link, leaving the scene reference empty.
            return AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
        }

        // ================= Scene =================

        static void BuildScene(GameAssets a)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var planet = (GameObject)PrefabUtility.InstantiatePrefab(a.planet);
            planet.transform.position = PlanetPos;

            var robot = (GameObject)PrefabUtility.InstantiatePrefab(a.robot);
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

            // Game manager + level spawner + progression
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            var spawner = gmGo.AddComponent<LevelSpawner>();
            var sso = new SerializedObject(spawner);
            sso.FindProperty("level").objectReferenceValue = a.level;
            sso.FindProperty("planet").objectReferenceValue = planet.GetComponent<Planet>();
            sso.ApplyModifiedPropertiesWithoutUndo();
            gmGo.AddComponent<ProgressionTracker>();

            EnsureUI(CreateCanvas());

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettingsFirst(ScenePath);
        }

        // ================= UI (adds only what's missing) =================

        static GameUI CreateCanvas()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo.AddComponent<GameUI>();
        }

        static void EnsureUI(GameUI ui)
        {
            Transform canvas = ui.transform;

            var lives = FindOrCreate(canvas, "LivesText", () => CornerText(canvas, "LivesText", "Lives: 3", -30f));
            var parts = FindOrCreate(canvas, "PartsText", () => CornerText(canvas, "PartsText", "Parts: 0/10", -110f));

            var start = FindOrCreate(canvas, "StartPanel", () =>
            {
                var p = NewPanel(canvas, "StartPanel");
                Place(NewText(p.transform, "Title", "OPEN EYE", 140, TextAnchor.MiddleCenter).rectTransform, 220f, 200f);
                Place(NewText(p.transform, "Hint", "W / Tap to jump  ·  S to slam  ·  Space to drill", 44, TextAnchor.MiddleCenter).rectTransform, 40f, 80f);
                Place((RectTransform)NewButton(p.transform, "StartButton", "START").transform, -140f, 110f, 380f);
                return p.transform;
            });

            var over = FindOrCreate(canvas, "GameOverPanel", () =>
            {
                var p = NewPanel(canvas, "GameOverPanel");
                Place(NewText(p.transform, "Title", "GAME OVER", 120, TextAnchor.MiddleCenter).rectTransform, 160f, 180f);
                Place((RectTransform)NewButton(p.transform, "RestartButton", "RESTART").transform, -80f, 110f, 380f);
                p.SetActive(false);
                return p.transform;
            });

            var complete = FindOrCreate(canvas, "LayerCompletePanel", () =>
            {
                var p = NewPanel(canvas, "LayerCompletePanel");
                Place(NewText(p.transform, "Title", "LAYER COMPLETE", 120, TextAnchor.MiddleCenter).rectTransform, 160f, 180f);
                Place((RectTransform)NewButton(p.transform, "RestartButton", "RESTART").transform, -80f, 110f, 380f);
                p.SetActive(false);
                return p.transform;
            });

            // Wire only empty fields, so anything you've re-assigned by hand is kept.
            var so = new SerializedObject(ui);
            SetIfEmpty(so, "startPanel", start.gameObject);
            SetIfEmpty(so, "gameOverPanel", over.gameObject);
            SetIfEmpty(so, "layerCompletePanel", complete.gameObject);
            SetIfEmpty(so, "livesText", lives.GetComponent<Text>());
            SetIfEmpty(so, "partsText", parts.GetComponent<Text>());
            SetIfEmpty(so, "startButton", FindButton(start, "StartButton"));
            SetIfEmpty(so, "restartButton", FindButton(over, "RestartButton"));
            SetIfEmpty(so, "layerRestartButton", FindButton(complete, "RestartButton"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform FindOrCreate(Transform parent, string name, System.Func<Transform> create)
        {
            var t = parent.Find(name);
            if (t != null) return t;
            Debug.Log($"[Open Eye] Added UI: {name}");
            return create();
        }

        static Transform CornerText(Transform canvas, string name, string content, float y)
        {
            var t = NewText(canvas, name, content, 56, TextAnchor.UpperLeft);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(40f, y);
            rt.sizeDelta = new Vector2(500f, 80f);
            return t.transform;
        }

        static Button FindButton(Transform panel, string name)
        {
            var t = panel.Find(name);
            return t != null ? t.GetComponent<Button>() : null;
        }

        static void SetIfEmpty(SerializedObject so, string field, Object value)
        {
            var p = so.FindProperty(field);
            if (p != null && p.objectReferenceValue == null && value != null) p.objectReferenceValue = value;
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

        // ================= Helpers =================

        static GameObject GetOrCreate(string path, System.Func<GameObject> build)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var temp = build();
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            Debug.Log("[Open Eye] Created " + path);
            return prefab;
        }

        static void AddComponentIfMissing<T>(string prefabPath) where T : Component
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (asset == null || asset.GetComponent<T>() != null) return;

            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            contents.AddComponent<T>();
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
            Debug.Log($"[Open Eye] Added {typeof(T).Name} to {prefabPath}");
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
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}

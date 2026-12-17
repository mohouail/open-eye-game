using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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

        // Planet size and camera framing live in ArtSetup (shared with Tools > Open Eye > Apply Art Pass).
        const float PlanetRadius = ArtSetup.PlanetRadius;
        static readonly Color Background = new Color(0.08f, 0.09f, 0.15f);

        // Layout_01 barrels: every 30 degrees from 105, so the opening stretch is empty.
        static readonly float[] Level01Barrels = { 105f, 135f, 165f, 195f, 225f, 255f, 285f, 315f, 345f };
        // (angle, height of the fan's centre). 0.5 = run into it, above ~1.8 = needs a jump, negative = buried (drill).
        static readonly (float angle, float height)[][] Level01Waves =
        {
            new[] { (18f, 0.5f), (90f, 2.2f), (162f, 2.6f), (234f, 2.4f), (306f, 2.4f) },
            new[] { (54f, 3f), (126f, -1.9f), (198f, 2.8f), (270f, -2.3f), (342f, 2.6f) },
        };

        // Sprite used in the research scenes (GUID + sub-asset id), for the Hole placeholder.
        const string SquareSpriteGuid = "311925a002f4447b3a28927169b83ea6"; const long SquareSpriteId = 7482667652216324306;

        struct GameAssets
        {
            public GameObject planet, robot, barrel, hole, collectible;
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

            if (Object.FindAnyObjectByType<GameUI>() == null) UIBuilder.AddUIToScene();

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
                barrel = GetOrCreate(PrefabDir + "/Barrel.prefab", BuildBarrel),
                hole = GetOrCreate(PrefabDir + "/Hole.prefab", BuildHole),
                collectible = GetOrCreate(PrefabDir + "/Collectible.prefab", BuildCollectible),
            };

            // Older Barrel/Hole prefabs were made before PlanetSnap existed: add it (nothing else changes).
            AddComponentIfMissing<PlanetSnap>(PrefabDir + "/Barrel.prefab");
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
            body.AddComponent<SpriteRenderer>();
            ArtSetup.SetupPlanet(go);
            return go;
        }

        static GameObject BuildRobot(PhysicsMaterial2D noFriction)
        {
            // Root = logic + collider (pivot at the feet); art on the Visual child (ArtSetup).
            var go = new GameObject("Robot");
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.sharedMaterial = noFriction;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;

            go.AddComponent<RobotController>();
            go.AddComponent<RobotHealth>();
            ArtSetup.SetupRobot(go);
            return go;
        }

        static GameObject BuildBarrel()
        {
            // Root = point on the ground. Visual + trigger sit fully above it (drilling passes under).
            var go = NewHazardRoot("Barrel", HazardType.Spike);
            ArtSetup.SetupBarrel(go);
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
            // Fan. Root = centre of the item, so PlanetSnap height = height of its centre.
            var go = new GameObject("Collectible");
            ArtSetup.SetupCollectible(go);   // Visual child + trigger
            go.AddComponent<PlanetSnap>();
            go.AddComponent<Collectible>();
            GameplayPass.SetupCollectibleLook(go);
            return go;
        }

        static LevelLayout GetOrCreateLayout(GameAssets a)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LevelLayout>(LayoutPath);
            if (existing != null) return existing;

            var root = new GameObject("Layout_01");
            root.AddComponent<LevelLayout>();   // default planetRadius = ArtSetup.PlanetRadius (18.96)

            var obstacles = new GameObject("Obstacles");
            obstacles.transform.SetParent(root.transform, false);
            for (int w = 0; w < Level01Waves.Length; w++)
            {
                var wave = new GameObject($"Wave {w + 1}");
                wave.transform.SetParent(root.transform, false);
                wave.AddComponent<CollectibleWave>();
            }
            FillLevel01Layout(root, a.barrel, a.collectible);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, LayoutPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Open Eye] Created " + LayoutPath);
            return prefab.GetComponent<LevelLayout>();
        }

        /// <summary>Replaces everything in Obstacles, Wave 1 and Wave 2 with the Layout_01 design above.</summary>
        internal static void FillLevel01Layout(GameObject root, GameObject barrel, GameObject collectible)
        {
            Transform obstacles = ClearedChild(root, "Obstacles");
            foreach (float angle in Level01Barrels) PlaceInstance(barrel, obstacles, angle, 0f);

            for (int w = 0; w < Level01Waves.Length; w++)
            {
                Transform wave = ClearedChild(root, $"Wave {w + 1}");
                foreach (var (angle, height) in Level01Waves[w]) PlaceInstance(collectible, wave, angle, height);
            }
        }

        static Transform ClearedChild(GameObject root, string name)
        {
            Transform t = root.transform.Find(name);
            for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);
            return t;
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
            planet.transform.position = ArtSetup.PlanetPos;

            var robot = (GameObject)PrefabUtility.InstantiatePrefab(a.robot);
            robot.transform.position = Vector3.zero;   // pivot = feet, on the surface
            SetRef(robot.GetComponent<RobotController>(), "planetCollider", planet.GetComponent<CircleCollider2D>());

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = ArtSetup.CameraPos;
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = ArtSetup.CameraOrthoSize;
            UIBuilder.AddStarfield(cam);
            camGo.AddComponent<AudioListener>();
            var framing = camGo.AddComponent<CameraFraming>();
            SetRef(framing, "target", robot.transform);
            var fso = new SerializedObject(framing);
            fso.FindProperty("orthographicSize").floatValue = ArtSetup.CameraOrthoSize;
            fso.ApplyModifiedPropertiesWithoutUndo();

            // Game manager + level spawner + progression
            var gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();
            var spawner = gmGo.AddComponent<LevelSpawner>();
            var sso = new SerializedObject(spawner);
            // Load it again: NewScene unloads assets nothing references, so a.level may be gone by now.
            sso.FindProperty("level").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelData>(LevelPath);
            sso.FindProperty("planet").objectReferenceValue = planet.GetComponent<Planet>();
            sso.ApplyModifiedPropertiesWithoutUndo();
            gmGo.AddComponent<ProgressionTracker>();
            GameplayPass.EnsureMeteorSpawner(gmGo);

            UIBuilder.AddUIToScene();

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes(ScenePath);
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

        /// <summary>The build contains only the Game scene (research/sample scenes stay out of the web build).</summary>
        static void SetBuildScenes(string path)
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }
    }
}

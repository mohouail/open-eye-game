using System.Linq;
using UnityEditor;
using UnityEditor.Presets;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Art sizes, import settings and the "logic on root, art on a Visual child" setup for each prefab.
    /// Used by GameSetupBuilder (fresh builds) and by Tools > Open Eye > Apply Art Pass (existing assets).
    /// Rule: all art is exported @2x and imported at PPU 200, so sprites are their design size in units
    /// (1 unit = 100 design px). Never scale prefab roots or Visual children to fix sizes.
    /// </summary>
    public static class ArtSetup
    {
        public const string ArtDir = "Assets/_Game/Art";
        public const string RobotRunPath = ArtDir + "/Characters/robot_run@2x.png";
        public const string RobotDrillPath = ArtDir + "/Characters/robot_drill@2x.png";
        public const string FanPath = ArtDir + "/Collectibles/fan@2x.png";
        public const string MeteorPath = ArtDir + "/Projectiles/meteor@2x.png";
        public const string BarrelPath = ArtDir + "/Obstacles/barrel.png";   // 1x export; barrel@2x.png replaces it later
        public const string PlanetPath = ArtDir + "/World/planet.png";
        public const string PresetPath = ArtDir + "/Sprite_2x.preset";
        const string PresetFilter = "glob:\"" + ArtDir + "/**/*.png\"";

        // ---- World layout (1920x1080 artboard: 1 unit = 100 px at 1080p) ----
        /// <summary>Planet radius: 1896 px in the design doc. The storyboard arc fits this radius.</summary>
        public const float PlanetRadius = 18.96f;
        /// <summary>planet.png is 3959 px across with no margin, so this puts its outer edge exactly on the collider.</summary>
        public const float PlanetPixelsPerUnit = 3959f / (PlanetRadius * 2f);   // 104.4
        public static readonly Vector3 PlanetPos = new Vector3(0f, -PlanetRadius, 0f);   // surface top at y = 0
        public const float CameraOrthoSize = 5.4f;
        /// <summary>Storyboards: the planet's top is 117 px below the screen centre.</summary>
        public static readonly Vector3 CameraPos = new Vector3(0f, 1.17f, -10f);

        // ---- Fitted to the art ----
        /// <summary>robot_run has a stray mark 23 px (0.115 u) below the feet; this puts the feet on the pivot.</summary>
        public const float RobotFeetOffset = -0.115f;
        /// <summary>Slightly smaller than the drawn body (feet to top of head, arms/legs excluded) = forgiving.</summary>
        public static readonly Vector2 RobotColliderSize = new Vector2(0.7f, 1.55f);
        /// <summary>Barrel art is 0.82 x 1.02 u. Trigger is a bit smaller, lifted off the surface (drill passes under).</summary>
        public static readonly Vector2 BarrelTriggerSize = new Vector2(0.66f, 0.9f);
        public const float BarrelTriggerLift = 0.05f;
        /// <summary>RobotController.trenchDepthMultiplier default (2) x collider height. Layout gizmo preview only.</summary>
        public static float TrenchDepthPreview => 2f * RobotColliderSize.y;

        public static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning($"[Open Eye] Sprite not found at {path}. Run Tools > Open Eye > Apply Art Pass.");
            return s;
        }

        // ================= Import settings =================

        public static void ConfigureAllImporters()
        {
            ConfigureSprite(RobotRunPath, 200f, SpriteAlignment.BottomCenter);
            ConfigureSprite(RobotDrillPath, 200f, SpriteAlignment.BottomCenter);
            ConfigureSprite(FanPath, 200f, SpriteAlignment.BottomCenter);
            ConfigureSprite(MeteorPath, 200f, SpriteAlignment.Center);
            ConfigureSprite(BarrelPath, 100f, SpriteAlignment.BottomCenter);   // the only hand-set PPU (1x export)
        }

        static void ConfigureSprite(string path, float ppu, SpriteAlignment alignment)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError($"[Open Eye] No texture at {path}."); return; }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)alignment;
            s.spritePivot = alignment == SpriteAlignment.Center ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            ti.SetTextureSettings(s);
            ti.spritePixelsPerUnit = ppu;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        /// <summary>
        /// Saves robot_run's import settings as a Preset and makes it the Preset Manager default for PNGs
        /// under Assets/_Game/Art, so new sprites import at PPU 200 / Bottom Center automatically.
        /// </summary>
        public static void CreateDefaultPreset()
        {
            var source = AssetImporter.GetAtPath(RobotRunPath) as TextureImporter;
            if (source == null) { Debug.LogError("[Open Eye] robot_run not imported; preset skipped."); return; }

            // Per-asset data (sprite name/IDs/outline), not settings.
            var excluded = new[] { "m_SpriteSheet", "m_InternalIDToNameTable" };

            var preset = AssetDatabase.LoadAssetAtPath<Preset>(PresetPath);
            if (preset != null)
            {
                preset.UpdateProperties(source);
                preset.excludedProperties = excluded;
                EditorUtility.SetDirty(preset);
            }
            else
            {
                preset = new Preset(source) { excludedProperties = excluded };
                AssetDatabase.CreateAsset(preset, PresetPath);
            }
            AssetDatabase.SaveAssets();

            // Keep other defaults; ours goes last so it wins where filters overlap.
            var type = preset.GetPresetType();
            var defaults = Preset.GetDefaultPresetsForType(type).ToList();
            defaults.RemoveAll(d => d.filter == PresetFilter || d.preset == preset);
            defaults.Add(new DefaultPreset(PresetFilter, preset));
            Preset.SetDefaultPresetsForType(type, defaults.ToArray());
            Debug.Log($"[Open Eye] Preset Manager: {PresetPath} is the default TextureImporter for {PresetFilter}");
        }

        // ================= Prefab visuals (logic on root, art on "Visual") =================

        public static void SetupRobot(GameObject root)
        {
            root.transform.localScale = Vector3.one;
            var rootSr = root.GetComponent<SpriteRenderer>();
            if (rootSr != null) Object.DestroyImmediate(rootSr, true);

            var run = LoadSprite(RobotRunPath);
            var sr = GetOrCreateVisual(root, new Vector3(0f, RobotFeetOffset, 0f));
            sr.sprite = run;
            sr.color = Color.white;
            sr.sortingOrder = 5;

            var box = root.GetComponent<BoxCollider2D>();
            if (box == null) box = root.AddComponent<BoxCollider2D>();
            box.size = RobotColliderSize;
            box.offset = new Vector2(0f, RobotColliderSize.y * 0.5f);   // bottom on the pivot (feet)

            var visual = root.GetComponent<RobotVisual>();
            if (visual == null) visual = root.AddComponent<RobotVisual>();
            var so = new SerializedObject(visual);
            so.FindProperty("visual").objectReferenceValue = sr;
            so.FindProperty("runSprite").objectReferenceValue = run;
            so.FindProperty("drillSprite").objectReferenceValue = LoadSprite(RobotDrillPath);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetupBarrel(GameObject root)
        {
            root.transform.localScale = Vector3.one;
            var sr = GetOrCreateVisual(root, Vector3.zero);
            sr.sprite = LoadSprite(BarrelPath);
            sr.color = Color.white;
            sr.sortingOrder = 2;

            var box = sr.GetComponent<BoxCollider2D>();
            if (box == null) box = sr.gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = BarrelTriggerSize;
            box.offset = new Vector2(0f, BarrelTriggerLift + BarrelTriggerSize.y * 0.5f);
        }

        public static void SetupCollectible(GameObject root)
        {
            root.transform.localScale = Vector3.one;
            var rootSr = root.GetComponent<SpriteRenderer>();
            if (rootSr != null) Object.DestroyImmediate(rootSr, true);

            var fan = LoadSprite(FanPath);
            // Root = the item's centre (PlanetSnap height = height of the centre), so centre the art on it.
            var offset = fan != null ? -fan.bounds.center : Vector3.zero;
            var sr = GetOrCreateVisual(root, new Vector3(offset.x, offset.y, 0f));
            sr.sprite = fan;
            sr.color = Color.white;
            sr.sortingOrder = 4;

            var col = root.GetComponent<CircleCollider2D>();
            if (col == null) col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.offset = Vector2.zero;
            col.radius = fan != null ? fan.bounds.extents.x : 0.29f;
        }

        public static void SetupPlanet(GameObject root)
        {
            root.transform.localScale = Vector3.one;
            var col = root.GetComponent<CircleCollider2D>();
            if (col != null) col.radius = PlanetRadius;

            // The art's PPU sets its size (PlanetPixelsPerUnit), so the Body stays at scale 1, untinted.
            var body = root.transform.Find("Body");
            if (body == null) return;
            body.localPosition = Vector3.zero;
            body.localScale = Vector3.one;
            var sr = body.GetComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(PlanetPath);
            sr.color = Color.white;
        }

        static SpriteRenderer GetOrCreateVisual(GameObject root, Vector3 localPos)
        {
            var t = root.transform.Find("Visual");
            if (t == null)
            {
                t = new GameObject("Visual").transform;
                t.SetParent(root.transform, false);
            }
            t.localPosition = localPos;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            var sr = t.GetComponent<SpriteRenderer>();
            return sr != null ? sr : t.gameObject.AddComponent<SpriteRenderer>();
        }
    }

    /// <summary>Tools > Open Eye > Apply Art Pass: one-time upgrade of the existing assets and Game scene.</summary>
    public static class ArtPass
    {
        const string PrefabDir = "Assets/_Game/Prefabs";
        const string LayoutPath = "Assets/_Game/Levels/Layout_01.prefab";
        const string ScenePath = "Assets/_Game/Scenes/Game.unity";

        [MenuItem("Tools/Open Eye/Apply Art Pass")]
        public static void Apply()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.Refresh();

            ArtSetup.ConfigureAllImporters();
            ArtSetup.CreateDefaultPreset();

            EditPrefab(PrefabDir + "/Robot.prefab", ArtSetup.SetupRobot);
            EditPrefab(PrefabDir + "/Collectible.prefab", ArtSetup.SetupCollectible);
            EditPrefab(PrefabDir + "/Planet.prefab", ArtSetup.SetupPlanet);

            string spike = PrefabDir + "/Spike.prefab", barrel = PrefabDir + "/Barrel.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(spike) != null && AssetDatabase.LoadAssetAtPath<GameObject>(barrel) == null)
            {
                string err = AssetDatabase.RenameAsset(spike, "Barrel");   // keeps the GUID: layout references survive
                if (!string.IsNullOrEmpty(err)) { Debug.LogError("[Open Eye] Rename Spike -> Barrel failed: " + err); barrel = spike; }
            }
            EditPrefab(barrel, root => { root.name = "Barrel"; ArtSetup.SetupBarrel(root); });

            UpdateLayout(LayoutPath);
            AssetDatabase.SaveAssets();
            UpdateScene();
            Debug.Log("[Open Eye] Art pass applied.");
        }

        static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[Open Eye] Missing " + path); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[Open Eye] Updated " + path);
        }

        /// <summary>New planet radius, then re-snap every item so it sits on the new surface.</summary>
        static void UpdateLayout(string path)
        {
            EditPrefab(path, root =>
            {
                var layout = root.GetComponent<LevelLayout>();
                var so = new SerializedObject(layout);
                so.FindProperty("planetRadius").floatValue = ArtSetup.PlanetRadius;
                so.FindProperty("trenchDepthPreview").floatValue = ArtSetup.TrenchDepthPreview;
                so.ApplyModifiedPropertiesWithoutUndo();

                foreach (var snap in root.GetComponentsInChildren<PlanetSnap>(true))
                {
                    snap.Snap();
                    if (snap.name.StartsWith("Spike ")) snap.name = "Barrel " + snap.name.Substring(6);
                }
            });
        }

        static void UpdateScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var planet = Object.FindAnyObjectByType<Planet>();
            if (planet != null) { Undo.RecordObject(planet.transform, "Art pass"); planet.transform.position = ArtSetup.PlanetPos; }

            var robot = Object.FindAnyObjectByType<RobotController>();
            if (robot != null) { Undo.RecordObject(robot.transform, "Art pass"); robot.transform.position = Vector3.zero; }   // feet on the surface

            var framing = Object.FindAnyObjectByType<CameraFraming>();
            if (framing != null)
            {
                Undo.RecordObject(framing.transform, "Art pass");
                framing.transform.position = ArtSetup.CameraPos;
                var so = new SerializedObject(framing);
                so.FindProperty("orthographicSize").floatValue = ArtSetup.CameraOrthoSize;
                so.ApplyModifiedProperties();
                var cam = framing.GetComponent<Camera>();
                Undo.RecordObject(cam, "Art pass");
                cam.orthographicSize = ArtSetup.CameraOrthoSize;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Open Eye] Scene updated: " + ScenePath);
        }
    }
}

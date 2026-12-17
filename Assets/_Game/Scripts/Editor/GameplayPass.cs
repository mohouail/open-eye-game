using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Tools > Open Eye > Apply Gameplay Pass: import settings for the new art, fan glow/bob, meteor prefab,
    /// the Layout_01 design, and the MeteorSpawner in the Game scene. Safe to run again, but it REPLACES the
    /// contents of Layout_01 (Obstacles, Wave 1, Wave 2) with the design in GameSetupBuilder.
    /// </summary>
    public static class GameplayPass
    {
        const string Root = "Assets/_Game";
        const string HudDir = Root + "/Art/UI/HUD";
        const string WorldDir = Root + "/Art/World";
        const string GlowPath = Root + "/Art/FX/glow_soft.png";
        const string WarningPath = Root + "/Art/FX/meteor_warning.png";
        const string MyriadPath = Root + "/Fonts/MyriadPro-Regular.otf";
        const string BarrelPrefab = Root + "/Prefabs/Barrel.prefab";
        const string CollectiblePrefab = Root + "/Prefabs/Collectible.prefab";
        const string ProjectileDir = Root + "/Prefabs/Projectiles";
        const string MeteorPrefab = ProjectileDir + "/Meteor.prefab";
        const string LayoutPath = Root + "/Levels/Layout_01.prefab";
        const string ScenePath = Root + "/Scenes/Game.unity";

        static readonly string[] HudSprites =
        {
            "battery_3_lives", "battery_2_lives", "battery_1_life", "parts_counter_box",
            "parts_counter_fan_icon", "timer_box", "pause_button", "popup_fan_collected",
        };

        // Meteor art: the rock's centre is 126 px left of and 102 px below the sprite's centre (@2x, PPU 200).
        static readonly Vector3 MeteorVisualOffset = new Vector3(0.63f, 0.51f, 0f);
        const float MeteorTriggerRadius = 0.3f;   // the rock is drawn at about 0.36

        [MenuItem("Tools/Open Eye/Apply Gameplay Pass")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Open Eye] Stop Play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            StageUtility.GoToMainStage();   // close prefab mode, so it can't save an old layout over the new one
            AssetDatabase.Refresh();

            foreach (var name in HudSprites) ConfigureCentred($"{HudDir}/{name}.png", 100f);
            // 1x export, so PPU sets the size: 3959 px across = the planet's diameter in units.
            ConfigureCentred(WorldDir + "/planet.png", ArtSetup.PlanetPixelsPerUnit);
            ConfigureCentred(WorldDir + "/background_stars.png", 200f);
            ConfigureCentred(GlowPath, 200f);
            ConfigureCentred(WarningPath, 200f);

            // Adobe font, can't ship in a web build. Goes to the recycle bin, not deleted for good.
            if (AssetDatabase.LoadMainAssetAtPath(MyriadPath) != null) AssetDatabase.MoveAssetToTrash(MyriadPath);

            EditPrefab(CollectiblePrefab, SetupCollectibleLook);
            EnsureMeteorPrefab();
            var barrel = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelPrefab);
            var fan = AssetDatabase.LoadAssetAtPath<GameObject>(CollectiblePrefab);
            EditPrefab(LayoutPath, root => GameSetupBuilder.FillLevel01Layout(root, barrel, fan));

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EnsureMeteorSpawner(Object.FindAnyObjectByType<GameManager>().gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Open Eye] Gameplay pass applied.");
        }

        internal static void ConfigureCentred(string path, float ppu)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[Open Eye] No texture at " + path); return; }

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spritePivot = new Vector2(0.5f, 0.5f);
            ti.SetTextureSettings(s);
            ti.spritePixelsPerUnit = ppu;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        /// <summary>Adds the glow child and the bob/pulse/pickup component to a collectible.</summary>
        public static void SetupCollectibleLook(GameObject root)
        {
            var visual = root.transform.Find("Visual").GetComponent<SpriteRenderer>();

            var t = root.transform.Find("Glow");
            if (t == null)
            {
                t = new GameObject("Glow", typeof(SpriteRenderer)).transform;
                t.SetParent(root.transform, false);
            }
            t.localPosition = new Vector3(0f, 0f, 0.05f);   // same sorting order as the fan, slightly further away = behind it
            var glow = t.GetComponent<SpriteRenderer>();
            glow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath);
            glow.sortingOrder = visual.sortingOrder;

            var look = root.GetComponent<CollectibleVisual>();
            if (look == null) look = root.AddComponent<CollectibleVisual>();
            SetRef(look, "visual", visual);
            SetRef(look, "glow", glow);
        }

        static Meteor EnsureMeteorPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Meteor>(MeteorPrefab);
            if (existing != null) return existing;
            if (!AssetDatabase.IsValidFolder(ProjectileDir)) AssetDatabase.CreateFolder(Root + "/Prefabs", "Projectiles");

            // Root = centre of the rock: logic and trigger. Art on the Visual child.
            var go = new GameObject("Meteor") { tag = "Obstacle" };
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = MeteorTriggerRadius;
            go.AddComponent<Hazard>().Init(HazardType.Meteor, armed: true);

            var visual = new GameObject("Visual").AddComponent<SpriteRenderer>();
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = MeteorVisualOffset;
            visual.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtSetup.MeteorPath);
            visual.sortingOrder = 6;   // in front of the robot (5)

            SetRef(go.AddComponent<Meteor>(), "visual", visual.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, MeteorPrefab);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Meteor>();
        }

        public static void EnsureMeteorSpawner(GameObject gameManager)
        {
            var spawner = gameManager.GetComponent<MeteorSpawner>();
            if (spawner == null) spawner = gameManager.AddComponent<MeteorSpawner>();
            SetRef(spawner, "meteorPrefab", EnsureMeteorPrefab());
            SetRef(spawner, "warningSprite", AssetDatabase.LoadAssetAtPath<Sprite>(WarningPath));
        }

        static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

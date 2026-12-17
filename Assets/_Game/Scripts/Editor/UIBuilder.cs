using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Builds Prefabs/UI/GameUI.prefab and the Firjar font asset, and puts the UI and the starfield in a scene.
    /// Used by GameSetupBuilder (fresh builds) and by Tools > Open Eye > Apply UI Pass (the existing Game scene).
    /// Positions are in 1920x1080 reference pixels, measured on the render target in the design doc (P3A).
    /// </summary>
    public static class UIBuilder
    {
        const string Root = "Assets/_Game";
        const string HudDir = Root + "/Art/UI/HUD";
        const string RoundedBoxPath = Root + "/Art/UI/rounded_box.png";
        const string StarsPath = Root + "/Art/World/background_stars.png";
        const string FontSourcePath = Root + "/Fonts/Firjar-VariableFont_wdth,wght.ttf";
        const string FontAssetPath = Root + "/Fonts/Firjar SDF.asset";
        const string UIPrefabDir = Root + "/Prefabs/UI";
        const string UIPrefabPath = UIPrefabDir + "/GameUI.prefab";
        const string PlanetPrefabPath = Root + "/Prefabs/Planet.prefab";
        const string ScenePath = Root + "/Scenes/Game.unity";

        /// <summary>The starfield's own background colour, for any edge it doesn't cover.</summary>
        public static readonly Color StarfieldNavy = new Color32(16, 27, 42, 255);
        static readonly Color Cream = new Color32(240, 230, 204, 255);
        static readonly Color Ink = new Color32(5, 7, 8, 255);
        static readonly Color ButtonYellow = new Color32(246, 204, 88, 255);
        static readonly Color TimerRed = new Color32(255, 92, 76, 255);
        static readonly Color PanelDim = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color PanelBox = new Color32(10, 18, 28, 245);

        // Height of the digits in the render target, in reference pixels.
        const float TimerDigitHeight = 37f;
        const float PartsDigitHeight = 31f;

        // ================= Menu: upgrade the existing scene =================

        [MenuItem("Tools/Open Eye/Apply UI Pass")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Open Eye] Stop Play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool rebuild = AssetDatabase.LoadAssetAtPath<GameObject>(UIPrefabPath) != null &&
                EditorUtility.DisplayDialog("Open Eye: UI", UIPrefabPath + " already exists. Rebuild it from scratch?\n" +
                    "Changes made to the prefab by hand will be lost.", "Rebuild", "Keep it");
            StageUtility.GoToMainStage();
            AssetDatabase.Refresh();

            var planet = PrefabUtility.LoadPrefabContents(PlanetPrefabPath);
            ArtSetup.SetupPlanet(planet);
            PrefabUtility.SaveAsPrefabAsset(planet, PlanetPrefabPath);
            PrefabUtility.UnloadPrefabContents(planet);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!AddUIToScene(rebuild)) return;
            AddStarfield(Object.FindAnyObjectByType<CameraFraming>().GetComponent<Camera>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Open Eye] UI pass applied.");
        }

        // ================= Scene =================

        /// <summary>Replaces every Canvas and EventSystem in the open scene with the GameUI prefab and one EventSystem.</summary>
        public static bool AddUIToScene(bool rebuildPrefab = false)
        {
            var prefab = EnsureUIPrefab(rebuildPrefab);
            if (prefab == null) return false;

            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c != null && c.transform.parent == null) Object.DestroyImmediate(c.gameObject);
            foreach (var e in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(e.gameObject);

            var ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            ui.name = "Canvas";
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return true;
        }

        public static void AddStarfield(Camera cam)
        {
            GameplayPass.ConfigureCentred(StarsPath, 200f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = StarfieldNavy;

            var t = cam.transform.Find("Starfield");
            if (t == null)
            {
                t = new GameObject("Starfield", typeof(SpriteRenderer), typeof(CameraBackground)).transform;
                t.SetParent(cam.transform, false);
            }
            t.localPosition = new Vector3(0f, 0f, 50f);
            var sr = t.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(StarsPath);
            sr.sortingOrder = -100;
        }

        // ================= Font =================

        static TMP_FontAsset EnsureFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            if (Shader.Find("TextMeshPro/Distance Field") == null || Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[Open Eye] TMP isn't set up. Run Window > TextMeshPro > Import TMP Essential Resources, then try again.");
                return null;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            var asset = TMP_FontAsset.CreateFontAsset(source, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                                                      AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: false);
            // Printable ASCII: letters, digits, punctuation, ":" and "/".
            string characters = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray());
            if (!asset.TryAddCharacters(characters, out string missing))
                Debug.LogWarning($"[Open Eye] Firjar has no glyph (or no atlas space) for: {missing}");
            asset.atlasPopulationMode = AtlasPopulationMode.Static;

            asset.name = "Firjar SDF";
            AssetDatabase.CreateAsset(asset, FontAssetPath);
            asset.material.name = "Firjar SDF Material";
            asset.atlasTexture.name = "Firjar SDF Atlas";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontAssetPath);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        }

        // ================= Prefab =================

        static TMP_FontAsset font;

        static GameObject EnsureUIPrefab(bool rebuild)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(UIPrefabPath);
            if (existing != null && !rebuild) return existing;

            font = EnsureFont();
            if (font == null) return null;
            GameplayPass.ConfigureCentred(HudDir + "/timer_box_blank.png", 100f);
            GameplayPass.ConfigureCentred(HudDir + "/parts_counter_box_blank.png", 100f);
            GameplayPass.ConfigureCentred(RoundedBoxPath, 100f);
            var ti = (TextureImporter)AssetImporter.GetAtPath(RoundedBoxPath);
            ti.spriteBorder = Vector4.one * 36f;
            ti.SaveAndReimport();

            if (!AssetDatabase.IsValidFolder(UIPrefabDir)) AssetDatabase.CreateFolder(Root + "/Prefabs", "UI");
            var root = BuildUI();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, UIPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Open Eye] Built " + UIPrefabPath);
            return prefab;
        }

        static GameObject BuildUI()
        {
            var root = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var ui = new SerializedObject(root.AddComponent<GameUI>());

            // ---- HUD ----
            var hud = Stretch(root.transform, "HUD");
            Vector2 topLeftCorner = new Vector2(0f, 1f), topCentre = new Vector2(0.5f, 1f), topRightCorner = Vector2.one;
            var leftMiddle = new Vector2(0f, 0.5f);

            var topLeft = Rect(hud, "TopLeft", topLeftCorner, topLeftCorner, new Vector2(78f, -61f), new Vector2(277f, 214f));
            var battery = Picture(topLeft, "Battery", "battery_3_lives", topLeftCorner, topLeftCorner, Vector2.zero);
            var parts = Rect(topLeft, "PartsCounter", topLeftCorner, topLeftCorner, new Vector2(0f, -128f), new Vector2(253f, 86f));
            Picture(parts, "FanIcon", "parts_counter_fan_icon", leftMiddle, leftMiddle, Vector2.zero);
            var partsBox = Picture(parts, "CounterBox", "parts_counter_box_blank", leftMiddle, leftMiddle, new Vector2(106f, 0f));
            var partsText = DigitText(partsBox.transform, "PartsText", "0/10", PartsDigitHeight, 8f);

            var topCenter = Rect(hud, "TopCenter", topCentre, topCentre, new Vector2(0f, -68f), new Vector2(260f, 92f));
            var timerBox = Picture(topCenter, "Timer", "timer_box_blank", topCentre, topCentre, Vector2.zero);
            var timerText = DigitText(timerBox.transform, "TimerText", "08:00", TimerDigitHeight, 12f);

            var topRight = Rect(hud, "TopRight", topRightCorner, topRightCorner, new Vector2(-60f, -55f), new Vector2(88f, 92f));
            var pauseButton = MakeButton(Picture(topRight, "PauseButton", "pause_button", topRightCorner, topRightCorner, Vector2.zero));

            // ---- Popups ----
            var popups = Stretch(root.transform, "Popups");
            var popup = Picture(popups, "FanCollectedPopup", "popup_fan_collected", topCentre, new Vector2(0.5f, 0.5f), new Vector2(0f, -297f));
            var popupGroup = popup.gameObject.AddComponent<CanvasGroup>();
            popupGroup.blocksRaycasts = false;
            popup.gameObject.SetActive(false);

            // ---- Panels ----
            var panels = Stretch(root.transform, "Panels");

            var ready = Panel(panels, "ReadyPanel", new Vector2(1240f, 620f), out var readyBox);
            Label(readyBox, "Title", "Open Eye", 150f, 170f);
            Label(readyBox, "Prompt", "Press W or tap to start", 56f, 30f);
            Label(readyBox, "Controls", "W  jump     S  slam     Hold Space  drill     P  pause", 38f, -50f);
            var startButton = TextButton(readyBox, "StartButton", "Start", new Vector2(0f, -190f));

            var pause = Panel(panels, "PausePanel", new Vector2(760f, 560f), out var pauseBox);
            Label(pauseBox, "Title", "Paused", 110f, 160f);
            var resumeButton = TextButton(pauseBox, "ResumeButton", "Resume", new Vector2(0f, -10f));
            var pauseRestart = TextButton(pauseBox, "RestartButton", "Restart", new Vector2(0f, -150f));

            var over = Panel(panels, "GameOverPanel", new Vector2(900f, 560f), out var overBox);
            Label(overBox, "Title", "Game over", 110f, 150f);
            var overReason = Label(overBox, "Reason", "Out of lives", 56f, 20f);
            var overRestart = TextButton(overBox, "RestartButton", "Restart", new Vector2(0f, -140f));

            var complete = Panel(panels, "LayerCompletePanel", new Vector2(900f, 560f), out var completeBox);
            Label(completeBox, "Title", "Layer complete", 110f, 150f);
            Label(completeBox, "Reason", "All fans collected!", 56f, 20f);
            var completeRestart = TextButton(completeBox, "RestartButton", "Restart", new Vector2(0f, -140f));

            pause.SetActive(false);
            over.SetActive(false);
            complete.SetActive(false);

            // ---- Wiring ----
            Set(ui, "battery", battery);
            SetArray(ui, "batterySprites", HudSprite("battery_1_life"), HudSprite("battery_2_lives"), HudSprite("battery_3_lives"));
            Set(ui, "partsText", partsText);
            Set(ui, "timerText", timerText);
            ui.FindProperty("timerColor").colorValue = Cream;
            ui.FindProperty("timerLowColor").colorValue = TimerRed;
            Set(ui, "pauseButton", pauseButton);
            Set(ui, "popup", popupGroup);
            Set(ui, "readyPanel", ready);
            Set(ui, "pausePanel", pause);
            Set(ui, "gameOverPanel", over);
            Set(ui, "gameOverReason", overReason);
            Set(ui, "layerCompletePanel", complete);
            Set(ui, "startButton", startButton);
            Set(ui, "resumeButton", resumeButton);
            SetArray(ui, "restartButtons", pauseRestart, overRestart, completeRestart);
            ui.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // ================= Pieces =================

        static Sprite HudSprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{HudDir}/{name}.png");
            if (s == null) Debug.LogError($"[Open Eye] Missing HUD sprite {HudDir}/{name}.png");
            return s;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static RectTransform Stretch(Transform parent, string name, float inset = 0f)
        {
            var rt = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.one * inset;
            rt.offsetMax = -Vector2.one * inset;
            return rt;
        }

        /// <summary>A HUD sprite at its native size.</summary>
        static Image Picture(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            var img = Rect(parent, name, anchor, pivot, pos, Vector2.zero).gameObject.AddComponent<Image>();
            img.sprite = HudSprite(sprite);
            img.raycastTarget = false;
            img.SetNativeSize();
            return img;
        }

        static TMP_Text Text(RectTransform rt, string content, float size, Color color)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Capline;   // centred both ways, on the height of the capitals/digits
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Text centred in a box, sized so its digits are exactly digitHeight tall. Shrinks if it gets too wide.</summary>
        static TMP_Text DigitText(Transform box, string name, string content, float digitHeight, float padding)
        {
            float size = digitHeight * font.faceInfo.pointSize / font.faceInfo.capLine;
            var t = Text(Stretch(box, name, padding), content, size, Cream);
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.6f;
            return t;
        }

        static TMP_Text Label(Transform box, string name, string content, float size, float y)
        {
            var centre = new Vector2(0.5f, 0.5f);
            float width = ((RectTransform)box).sizeDelta.x - 80f;
            return Text(Rect(box, name, centre, centre, new Vector2(0f, y), new Vector2(width, size * 1.4f)), content, size, Cream);
        }

        static GameObject Panel(Transform parent, string name, Vector2 boxSize, out RectTransform box)
        {
            // Full-screen dim (also blocks clicks on the HUD) with a rounded box in the middle.
            var panel = Stretch(parent, name);
            panel.gameObject.AddComponent<Image>().color = PanelDim;
            var centre = new Vector2(0.5f, 0.5f);
            box = Rect(panel, "Box", centre, centre, Vector2.zero, boxSize);
            RoundedImage(box, PanelBox);
            return panel.gameObject;
        }

        static Image RoundedImage(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedBoxPath);
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        static Button TextButton(Transform box, string name, string label, Vector2 pos)
        {
            var centre = new Vector2(0.5f, 0.5f);
            var rt = Rect(box, name, centre, centre, pos, new Vector2(420f, 110f));
            var button = MakeButton(RoundedImage(rt, ButtonYellow));
            Text(Stretch(rt, "Label"), label, 56f, Ink);
            return button;
        }

        static Button MakeButton(Image img)
        {
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(0.88f, 0.88f, 0.88f);
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            c.disabledColor = Color.white;   // the pause button keeps its look while a panel is open
            b.colors = c;
            return b;
        }

        static void Set(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        static void SetArray(SerializedObject so, string field, params Object[] values)
        {
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}

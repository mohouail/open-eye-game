using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Tools > Open Eye > Create Title Scene: creates Scenes/Title.unity once and puts it first in the build list.
    /// Refuses if the scene exists: from then on the scene is the design, and it is edited by hand.
    /// Positions come from the storyboard (1920x1080).
    /// </summary>
    static class TitleSceneCreator
    {
        const string Root = "Assets/_Game/";
        const string ScenePath = Root + "Scenes/Title.unity";
        const string Art = Root + "Art/UI/Onboarding/";

        static readonly Color Cream = new Color32(0xF0, 0xE6, 0xCC, 0xFF);
        static readonly Color Ink = new Color32(0x05, 0x07, 0x08, 0xFF);
        static readonly Color Yellow = new Color32(0xF6, 0xCC, 0x58, 0xFF);
        static readonly Color PanelBox = new Color32(0x0A, 0x12, 0x1C, 0xF5);   // same as the game panels

        [MenuItem("Tools/Open Eye/Create Title Scene")]
        static void CreateFromMenu()
        {
            if (File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Open Eye: title scene",
                    $"{ScenePath} already exists, so nothing was changed.\n\nOpen it and edit it by hand.", "OK");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Create();
        }

        /// <summary>Also callable from the command line. Never replaces an existing scene.</summary>
        public static void Create()
        {
            if (File.Exists(ScenePath)) throw new IOException($"{ScenePath} already exists. It is never replaced.");

            // Load everything first, so a missing file can't leave a half-built scene behind.
            var stars = Load<Sprite>(Root + "Art/World/background_stars@2x.png");
            var planetArt = Load<GameObject>(Root + "Prefabs/Planet.prefab").GetComponentInChildren<SpriteRenderer>();
            var box = Load<Sprite>(Root + "Art/UI/rounded_box.png");
            var font = Load<TMP_FontAsset>(Root + "Fonts/Firjar SDF.asset");
            var buildingArt = Onboarding("openeye_building");
            var playArt = Onboarding("btn_play");
            var tutorialArt = Onboarding("btn_tutorial");
            var creditsArt = Onboarding("btn_credits");
            var missionArt = Onboarding("bubble_mission");
            var questionArt = Onboarding("bubble_do_you_accept");
            var acceptArt = Onboarding("btn_accept");
            var declineArt = Onboarding("btn_decline");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // World: same camera, planet position and starfield as the Game scene.
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 1.17f, -10f);
            camera.orthographic = true;
            camera.orthographicSize = 5.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x10, 0x1B, 0x2A, 0xFF);

            var material = planetArt.sharedMaterial;
            var starfield = World("Starfield", stars, material, -100, Vector3.zero);
            starfield.SetParent(camera.transform, false);
            starfield.localPosition = new Vector3(0f, 0f, 50f);
            starfield.gameObject.AddComponent<CameraBackground>();
            World("Planet", planetArt.sprite, material, 0, new Vector3(0f, -18.96f, 0f));
            var building = World("Building", buildingArt, material, 10, new Vector3(-4.1f, -1.64f, 0f));

            // Canvas: same settings as GameUI.
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            var canvas = canvasGo.transform;

            var menu = Group("Menu", canvas);
            var play = ArtButton("PlayButton", menu, playArt, 433f, 95f);
            var tutorial = ArtButton("TutorialButton", menu, tutorialArt, 433f, -70f);
            tutorial.interactable = false;   // until there is a tutorial
            var credits = ArtButton("CreditsButton", menu, creditsArt, 433f, -235f);

            // Bubbles: the pivot is the tip of the tail, so they grow out of the building.
            var mission = Picture("MissionBubble", canvas, missionArt, 328f, 325f).rectTransform;
            mission.pivot = new Vector2(0f, 1f - 127f / 1029f);
            mission.anchoredPosition = new Vector2(328f, 325f);

            var question = Group("Question", canvas);
            var bubble = Picture("QuestionBubble", question, questionArt, 328f, 325f).rectTransform;
            bubble.pivot = new Vector2(0f, 1f - 127f / 433f);
            bubble.anchoredPosition = new Vector2(328f, 325f);
            var accept = ArtButton("AcceptButton", question, acceptArt, -338f, -376f);
            var decline = ArtButton("DeclineButton", question, declineArt, 339f, -376f);
            var wrong = Text("WrongAnswer", question, font, "Wrong answer, soldier.", 44f, Cream, 0f, -492f, 1200f, 62f);

            // Credits: dark translucent box like the game panels.
            var panel = Group("CreditsPanel", canvas);
            panel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
            var boxImage = Picture("Box", panel, box, 0f, 0f);
            boxImage.type = Image.Type.Sliced;
            boxImage.color = PanelBox;
            boxImage.rectTransform.sizeDelta = new Vector2(1400f, 800f);
            var b = boxImage.transform;
            Text("Title", b, font, "Credits", 110f, Cream, 0f, 290f, 1280f, 154f);
            Text("Studio", b, font, "Zawali Studio", 64f, Yellow, 0f, 165f, 1280f, 90f);
            Text("Samira", b, font, "Samira Awad: Game Producer & Graphic Designer", 44f, Cream, 0f, 65f, 1280f, 62f);
            Text("Malak", b, font, "Malak Hefnawy: Graphic Designer & Illustrator", 44f, Cream, 0f, -15f, 1280f, 62f);
            Text("Mohamed", b, font, "Mohamed Ouail Salama: Programmer", 44f, Cream, 0f, -95f, 1280f, 62f);
            var back = ArtButton("BackButton", b, box, 0f, -280f);
            back.image.type = Image.Type.Sliced;
            back.image.color = Yellow;
            back.image.rectTransform.sizeDelta = new Vector2(420f, 110f);
            var label = Text("Label", back.transform, font, "Back", 56f, Ink, 0f, 0f, 0f, 0f).rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.sizeDelta = Vector2.zero;

            // Adding the module in the editor also fills in the default UI actions.
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<EventSystem>().firstSelectedGameObject = play.gameObject;

            var title = new SerializedObject(canvasGo.AddComponent<TitleScreen>());
            void Set(string field, Object value) => title.FindProperty(field).objectReferenceValue = value;
            Set("menu", menu.gameObject);
            Set("playButton", play);
            Set("creditsButton", credits);
            Set("creditsPanel", panel.gameObject);
            Set("backButton", back);
            Set("missionBubble", mission);
            Set("question", question.gameObject);
            Set("questionBubble", bubble);
            Set("acceptButton", accept);
            Set("declineButton", decline);
            Set("wrongAnswer", wrong.gameObject);
            Set("building", building);
            title.ApplyModifiedPropertiesWithoutUndo();

            // Saved showing the menu only. TitleScreen turns the rest on when needed.
            mission.gameObject.SetActive(false);
            question.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"Created {ScenePath} and put it first in the build list. From now on, edit the scene by hand.");
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException($"Can't create the title scene: {path} is missing.");
        }

        static Sprite Onboarding(string name) => Load<Sprite>($"{Art}{name}@2x.png");

        static Transform World(string name, Sprite sprite, Material material, int order, Vector3 position)
        {
            var renderer = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.transform.position = position;
            return renderer.transform;
        }

        static RectTransform Group(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        static Image Picture(string name, Transform parent, Sprite sprite, float x, float y)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.raycastTarget = false;
            image.SetNativeSize();
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            return image;
        }

        static Button ArtButton(string name, Transform parent, Sprite sprite, float x, float y)
        {
            var image = Picture(name, parent, sprite, x, y);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = colors.selectedColor = Color.white;   // UIButtonFeedback shows these by size
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            button.colors = colors;
            image.gameObject.AddComponent<UIButtonFeedback>();
            return button;
        }

        static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string content, float size, Color color,
            float x, float y, float width, float height)
        {
            var text = new GameObject(name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            text.rectTransform.anchoredPosition = new Vector2(x, y);
            return text;
        }
    }
}

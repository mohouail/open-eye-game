using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>
    /// The title screen (on the Canvas of Title.unity): menu, credits and the mission intro.
    /// Menu -> Play -> Mission -> any key -> Question -> Accept -> Game scene. Escape goes back to the menu.
    /// Only shows, hides and animates what is in the scene; positions, art and texts are edited there.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after the EventSystem: a press that changes the screen can't also press a new button
    public class TitleScreen : MonoBehaviour
    {
        enum Screen { Menu, Credits, Mission, Question }

        [Header("Menu")]
        [SerializeField] GameObject menu;
        [SerializeField] Button playButton;
        [SerializeField] Button creditsButton;

        [Header("Credits")]
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Button backButton;

        [Header("Mission intro")]
        [Tooltip("Scales in from its pivot: keep the pivot on the tip of the bubble's tail.")]
        [SerializeField] RectTransform missionBubble;
        [Tooltip("Parent of the second bubble, Accept, Decline and the wrong answer line.")]
        [SerializeField] GameObject question;
        [Tooltip("Scales in from its pivot, like the mission bubble.")]
        [SerializeField] RectTransform questionBubble;
        [SerializeField] Button acceptButton;
        [SerializeField] Button declineButton;
        [SerializeField] GameObject wrongAnswer;
        [SerializeField] float bubbleTime = 0.25f;
        [SerializeField] float shakeTime = 0.4f;
        [SerializeField] float shakeDistance = 18f;

        [Header("Building")]
        [SerializeField] Transform building;
        [Tooltip("The building slides to this x for the intro, to stand next to the bubble. " +
                 "In the menu it stands where it is placed in the scene.")]
        [SerializeField] float buildingIntroX = -0.39f;
        [SerializeField] float slideTime = 0.35f;

        Screen current;
        int changedFrame;
        float buildingMenuX;
        Vector2 declineHome;
        Coroutine shake;
        InputAction cancelAction, navigateAction;

        void Awake()
        {
            cancelAction = InputSystem.actions.FindAction("UI/Cancel", throwIfNotFound: true);
            navigateAction = InputSystem.actions.FindAction("UI/Navigate", throwIfNotFound: true);
            buildingMenuX = building.position.x;
            declineHome = ((RectTransform)declineButton.transform).anchoredPosition;

            playButton.onClick.AddListener(() => Show(Screen.Mission));
            creditsButton.onClick.AddListener(() => Show(Screen.Credits));
            backButton.onClick.AddListener(() => Show(Screen.Menu));
            acceptButton.onClick.AddListener(() => SceneLoader.Load(SceneLoader.Game));
            declineButton.onClick.AddListener(Decline);
        }

        void Start() => Show(Screen.Menu);

        void Update()
        {
            // The press that opened this screen must not also act on it.
            if (SceneLoader.IsLoading || Time.frameCount == changedFrame) return;

            if (cancelAction.WasPressedThisFrame())
            {
                if (current == Screen.Credits) Show(Screen.Menu, creditsButton);
                else if (current != Screen.Menu) Show(Screen.Menu);
            }
            else if (current == Screen.Mission)
            {
                if (AnyPress()) Show(Screen.Question);
            }
            // Clicking next to the buttons deselects them. The next arrow press brings the selection back.
            else if (navigateAction.WasPressedThisFrame() && EventSystem.current.currentSelectedGameObject == null)
                Select(DefaultButton());
        }

        void Show(Screen next, Button selected = null)
        {
            StopAllCoroutines();
            current = next;
            changedFrame = Time.frameCount;

            menu.SetActive(next == Screen.Menu);
            creditsPanel.SetActive(next == Screen.Credits);
            missionBubble.gameObject.SetActive(next == Screen.Mission);
            question.SetActive(next == Screen.Question);
            wrongAnswer.SetActive(false);
            ((RectTransform)declineButton.transform).anchoredPosition = declineHome;   // in case it was shaking

            bool intro = next == Screen.Mission || next == Screen.Question;
            StartCoroutine(SlideBuilding(intro ? buildingIntroX : buildingMenuX));
            if (next == Screen.Mission) StartCoroutine(ScaleIn(missionBubble));
            if (next == Screen.Question) StartCoroutine(ScaleIn(questionBubble));

            Select(selected != null ? selected : DefaultButton());
        }

        Button DefaultButton() => current switch
        {
            Screen.Menu => playButton,
            Screen.Credits => backButton,
            Screen.Question => acceptButton,
            _ => null,   // Mission: any key continues
        };

        static void Select(Button button)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button != null ? button.gameObject : null);
        }

        void Decline()
        {
            wrongAnswer.SetActive(true);
            if (shake != null) StopCoroutine(shake);
            shake = StartCoroutine(Shake((RectTransform)declineButton.transform));
        }

        static bool AnyPress()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame) return true;
            if (Gamepad.current == null) return false;
            foreach (var control in Gamepad.current.allControls)
                if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
            return false;
        }

        IEnumerator ScaleIn(RectTransform bubble)
        {
            for (float t = 0f; t < bubbleTime; t += Time.deltaTime)
            {
                bubble.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t / bubbleTime);
                yield return null;
            }
            bubble.localScale = Vector3.one;
        }

        IEnumerator SlideBuilding(float targetX)
        {
            Vector3 p = building.position;
            float startX = p.x;
            for (float t = 0f; t < slideTime && startX != targetX; t += Time.deltaTime)
            {
                p.x = Mathf.SmoothStep(startX, targetX, t / slideTime);
                building.position = p;
                yield return null;
            }
            p.x = targetX;
            building.position = p;
        }

        IEnumerator Shake(RectTransform button)
        {
            for (float t = 0f; t < shakeTime; t += Time.deltaTime)
            {
                float fade = 1f - t / shakeTime;
                button.anchoredPosition = declineHome + Vector2.right * (Mathf.Sin(t * 50f) * shakeDistance * fade);
                yield return null;
            }
            button.anchoredPosition = declineHome;
            shake = null;
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>
    /// Put it on any Button: grows slightly while hovered or selected, shrinks a little while pressed.
    /// Works while the game is paused. Does nothing while the button isn't interactable.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        [SerializeField] float hoverScale = 1.05f;
        [SerializeField] float pressedScale = 0.95f;
        [Tooltip("Seconds to grow or shrink.")]
        [Min(0.01f)]
        [SerializeField] float time = 0.1f;
        [Tooltip("Hovering also selects the button, so mouse and keyboard never highlight two at once. Turn it off " +
                 "for buttons that are visible during play (HUD): gamepad A would press a selected button.")]
        [SerializeField] bool selectOnHover = true;

        Selectable selectable;
        Vector3 baseScale;
        float scale = 1f;
        float submitTimer;   // a keyboard/gamepad press has no "up", so it shows for a moment
        bool hovered, selected, pressed;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            hovered = selected = pressed = false;
            submitTimer = 0f;
            scale = 1f;
            transform.localScale = baseScale;
        }

        void Update()
        {
            submitTimer -= Time.unscaledDeltaTime;
            float target = 1f;
            if (selectable.IsInteractable())
            {
                if (pressed || submitTimer > 0f) target = pressedScale;
                else if (hovered || selected) target = hoverScale;
            }
            if (Mathf.Approximately(scale, target)) return;
            float speed = Mathf.Max(hoverScale - 1f, 1f - pressedScale) / time;
            scale = Mathf.MoveTowards(scale, target, speed * Time.unscaledDeltaTime);
            transform.localScale = baseScale * scale;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (selectOnHover && selectable.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData) => hovered = pressed = false;
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;
        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;
        public void OnSubmit(BaseEventData eventData) => submitTimer = time;
    }
}

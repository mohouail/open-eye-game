using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>
    /// Every scene change goes through SceneLoader.Load: fade to black, load, fade back.
    /// Creates itself on first use and survives scene changes, so no scene has to contain it.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public const string Title = "Title";
        public const string Game = "Game";

        const float FadeTime = 0.3f;   // each way

        static SceneLoader instance;

        /// <summary>True from the moment a change is requested until the new scene is there. Ignore input meanwhile.</summary>
        public static bool IsLoading => instance != null && instance.loading;

        bool loading;
        Image black;

        /// <summary>Does nothing if a scene change is already running.</summary>
        public static void Load(string sceneName)
        {
            if (IsLoading) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"Scene '{sceneName}' isn't in the build list (File > Build Profiles). " +
                               "For the title screen, run Tools > Open Eye > Create Title Scene.");
                return;
            }
            if (instance == null) instance = Create();
            instance.StopAllCoroutines();   // the previous change may still be fading back in
            instance.StartCoroutine(instance.LoadRoutine(sceneName));
        }

        static SceneLoader Create()
        {
            var go = new GameObject("SceneLoader", typeof(Canvas), typeof(SceneLoader));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var image = new GameObject("Black", typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(go.transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            image.raycastTarget = false;
            image.color = Color.clear;

            var loader = go.GetComponent<SceneLoader>();
            loader.black = image;
            return loader;
        }

        IEnumerator LoadRoutine(string sceneName)
        {
            loading = true;
            yield return null;   // Load is usually called from a button: let the EventSystem finish with that click
            if (EventSystem.current != null) EventSystem.current.enabled = false;   // no more UI input in the old scene

            yield return Fade(1f);
            Time.timeScale = 1f;   // only now, so a paused game doesn't move during the fade
            yield return SceneManager.LoadSceneAsync(sceneName);
            loading = false;
            yield return Fade(0f);
        }

        IEnumerator Fade(float target)
        {
            float alpha = black.color.a;
            while (!Mathf.Approximately(alpha, target))
            {
                // Capped, so the long frame right after loading doesn't skip the fade.
                alpha = Mathf.MoveTowards(alpha, target, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeTime);
                black.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }
        }
    }
}

using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Scales this sprite to cover its parent camera's whole view at any aspect ratio (cropping, never stretching).
    /// A child of the camera, so it stays still while the planet turns.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [ExecuteAlways]
    public class CameraBackground : MonoBehaviour
    {
        const float Overscan = 1.01f;   // hides the image's soft edge pixels

        Camera cam;
        SpriteRenderer sr;

        void LateUpdate()
        {
            if (cam == null) cam = GetComponentInParent<Camera>();
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (cam == null || sr.sprite == null) return;

            Vector2 size = sr.sprite.bounds.size;
            float viewHeight = cam.orthographicSize * 2f;
            float scale = Mathf.Max(viewHeight * cam.aspect / size.x, viewHeight / size.y) * Overscan;
            if (!Mathf.Approximately(transform.localScale.x, scale))
                transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// README constraint #2: we move the camera, not the robot. Keeps the robot at a fixed horizontal
    /// fraction of the screen (e.g. 0.3 = left third), so the player sees further ahead on any aspect ratio.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class CameraFraming : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Range(0.05f, 0.95f)]
        [SerializeField] float targetScreenX = 0.3f;

        Camera cam;

        void LateUpdate()
        {
            if (target == null) return;
            if (cam == null) cam = GetComponent<Camera>();

            float halfWidth = cam.orthographicSize * cam.aspect;
            Vector3 p = transform.position;
            p.x = target.position.x + (0.5f - targetScreenX) * 2f * halfWidth;
            transform.position = p;
        }
    }
}

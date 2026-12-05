using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Keeps the robot horizontally centred. The camera's height (vertical framing) is left as placed
    /// in the scene. Orthographic size is exposed here so you can zoom out to see more of the planet.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class CameraFraming : MonoBehaviour
    {
        [SerializeField] Transform target;
        [Tooltip("Half the visible height in world units. Bigger = zoomed out.")]
        [Min(0.1f)]
        [SerializeField] float orthographicSize = 5f;

        Camera cam;

        void LateUpdate()
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographic = true;
            if (!Mathf.Approximately(cam.orthographicSize, orthographicSize))
                cam.orthographicSize = orthographicSize;

            if (target == null) return;
            Vector3 p = transform.position;
            if (!Mathf.Approximately(p.x, target.position.x))
            {
                p.x = target.position.x;
                transform.position = p;
            }
        }
    }
}

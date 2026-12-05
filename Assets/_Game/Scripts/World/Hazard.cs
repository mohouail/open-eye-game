using UnityEngine;

namespace OpenEye
{
    public enum HazardType
    {
        Spike,  // hits on any contact (jump over it)
        Hole,   // hits only while the robot is standing on it (jump over it, or don't land in it)
    }

    /// <summary>
    /// Put on the root of every obstacle prefab. Its colliders must be triggers.
    /// Holes are trigger zones on the surface, not real gaps: the planet stays one CircleCollider2D,
    /// and the robot never leaves the top (README constraint #1).
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField] HazardType type = HazardType.Spike;

        public HazardType Type => type;

        public bool Hits(RobotController robot)
        {
            switch (type)
            {
                case HazardType.Hole: return robot.IsGrounded;
                default: return true;
            }
        }
    }
}

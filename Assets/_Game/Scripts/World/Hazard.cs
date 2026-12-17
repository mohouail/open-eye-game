using System;
using UnityEngine;

namespace OpenEye
{
    // New values go at the END: prefabs store the number, not the name.
    public enum HazardType
    {
        Spike,  // hits on any contact (jump over it)
        Hole,   // hits only while the robot is standing on it (jump over it, or don't land in it)
        Trench, // dug by the robot's drill; same rule as Hole, but only once armed
        Meteor, // falls from the sky; hits on any contact unless the robot is underground
    }

    /// <summary>
    /// Put on the root of every obstacle prefab. Its colliders must be triggers and sit fully ABOVE the
    /// surface line, so a drilling robot (underground) never overlaps them.
    /// Holes and trenches are trigger zones on the surface, not real gaps: the planet stays one
    /// CircleCollider2D, and the robot never leaves the top (README constraint #1).
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField] HazardType type = HazardType.Spike;

        public HazardType Type => type;

        /// <summary>Unarmed hazards never hit. Used by trenches while they are being dug.</summary>
        public bool Armed { get; set; } = true;

        /// <summary>Raised when this hazard has just cost the robot a life.</summary>
        public event Action OnHitRobot;
        public void NotifyHit() => OnHitRobot?.Invoke();

        /// <summary>For hazards built from code (e.g. Trench).</summary>
        public void Init(HazardType hazardType, bool armed)
        {
            type = hazardType;
            Armed = armed;
        }

        public bool Hits(RobotController robot)
        {
            if (!Armed) return false;
            switch (type)
            {
                case HazardType.Hole:
                case HazardType.Trench:
                    return robot.IsGrounded;
                case HazardType.Meteor:
                    return !robot.IsUnderground;
                default:
                    return true;
            }
        }
    }
}

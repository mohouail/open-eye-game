using System;
using UnityEngine;

namespace OpenEye
{
    // New values go at the END: prefabs store the number, not the name.
    public enum HazardType
    {
        Obstacle, // hits on any contact (jump over it, or drill under it)
        Hole,     // hits only while the robot is standing on it (jump over it, or don't land in it)
        Opening,  // entry or exit of a tunnel; same rule as Hole, but only once armed
        Meteor,   // falls from the sky; hits on any contact unless the robot is underground
    }

    /// <summary>What a hit does. New values go at the END.</summary>
    public enum HazardEffect
    {
        LoseLife, // handled by RobotHealth
        Stumble,  // costs time, never a life; handled by RobotController
    }

    /// <summary>
    /// Put on the root of every obstacle prefab. Its colliders must be triggers and sit fully ABOVE the
    /// surface line, so a drilling robot (underground) never overlaps them.
    /// Holes and openings are trigger zones on the surface, not real gaps: the planet stays one CircleCollider2D.
    /// </summary>
    public class Hazard : MonoBehaviour
    {
        [SerializeField] HazardType type = HazardType.Obstacle;
        [SerializeField] HazardEffect effect = HazardEffect.LoseLife;

        public HazardEffect Effect => effect;

        /// <summary>Unarmed hazards never hit. Used by tunnel openings until the robot has left them.</summary>
        public bool Armed { get; set; } = true;

        /// <summary>Raised when this hazard has just cost the robot a life.</summary>
        public event Action OnHitRobot;
        public void NotifyHit() => OnHitRobot?.Invoke();

        /// <summary>For hazards built from code (e.g. TunnelOpening).</summary>
        public void Init(HazardType hazardType, HazardEffect hazardEffect, bool armed)
        {
            type = hazardType;
            effect = hazardEffect;
            Armed = armed;
        }

        public bool Hits(RobotController robot)
        {
            if (!Armed) return false;
            switch (type)
            {
                case HazardType.Hole:
                case HazardType.Opening:
                    return robot.IsGrounded;
                case HazardType.Meteor:
                    return !robot.IsUnderground;
                default:
                    return true;
            }
        }
    }
}

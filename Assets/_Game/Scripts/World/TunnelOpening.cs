using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// The hole a tunnel leaves in the surface, at its entry or its exit. A trigger as wide as the robot with a
    /// Hazard that makes a grounded robot stumble. It is harmless until the dig is over and the robot has fully
    /// left it (the same when a later dig passes through it), and it fills in after LevelData.holeFillLaps turns of the planet.
    /// </summary>
    [RequireComponent(typeof(EdgeCollider2D), typeof(Hazard))]
    public class TunnelOpening : MonoBehaviour
    {
        const float TriggerLift = 0.1f;        // the edge sits this far above the surface...
        const float TriggerEdgeRadius = 0.05f; // ...and is this thick, so it stays fully above the surface line
        const float CloseTime = 0.4f;

        /// <summary>1 = open, 0 = filled in. The tunnel draws the shaft this wide.</summary>
        public float OpenAmount { get; private set; } = 1f;

        Tunnel tunnel;
        Planet planet;
        Collider2D robotCollider;
        RobotController robot;
        EdgeCollider2D edge;
        Hazard hazard;
        float madeAtRotation;
        bool mayArm;
        int stepsSinceAllowed;

        public static TunnelOpening Create(string name, Tunnel tunnel, Planet planet, float angle, float width, Collider2D robotCollider)
        {
            var go = new GameObject(name);
            go.layer = tunnel.gameObject.layer;
            go.transform.SetParent(tunnel.transform, false);
            go.transform.localPosition = PlanetMesh.Polar(angle, planet.Radius);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);   // up = away from the planet

            var o = go.AddComponent<TunnelOpening>();   // also adds the collider and the Hazard
            o.tunnel = tunnel;
            o.planet = planet;
            o.robotCollider = robotCollider;
            o.robot = robotCollider.GetComponent<RobotController>();
            o.madeAtRotation = planet.TotalRotation;

            o.edge = go.GetComponent<EdgeCollider2D>();
            o.edge.isTrigger = true;
            o.edge.edgeRadius = TriggerEdgeRadius;
            o.edge.points = new[] { new Vector2(-width * 0.5f, TriggerLift), new Vector2(width * 0.5f, TriggerLift) };

            o.hazard = go.GetComponent<Hazard>();
            o.hazard.Init(HazardType.Opening, HazardEffect.Stumble, armed: false);
            return o;
        }

        /// <summary>The dig is over: arm as soon as the robot has left.</summary>
        public void AllowArming() => mayArm = true;

        void FixedUpdate()
        {
            // A new collider has no contacts until physics has run: give it a step before trusting IsTouching.
            if (!mayArm || ++stepsSinceAllowed <= 2) return;

            if (edge.enabled)
            {
                if (edge.IsTouching(robotCollider))
                {
                    // Never arm or fill in under the robot. Passing through while digging disarms it again, so surfacing
                    // into an older opening doesn't trip the robot either.
                    if (robot.IsUnderground) hazard.Armed = false;
                    return;
                }
                hazard.Armed = true;

                var level = LevelSpawner.Settings;
                if (Mathf.Abs(planet.TotalRotation - madeAtRotation) < level.holeFillLaps * 360f) return;
                hazard.Armed = false;
                edge.enabled = false;
            }

            OpenAmount = Mathf.MoveTowards(OpenAmount, 0f, Time.fixedDeltaTime / CloseTime);
            tunnel.Rebuild();
            if (OpenAmount <= 0f) enabled = false;
        }
    }
}

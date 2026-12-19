using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// The robot's animation frames and timings, used by RobotAnimator. The asset is Data/RobotAnimSet.
    /// Every frame must have its pivot on the feet, so swapping frames never moves the robot.
    /// </summary>
    [CreateAssetMenu(menuName = "Open Eye/Robot Anim Set", fileName = "RobotAnimSet")]
    public class RobotAnimSet : ScriptableObject
    {
        [Header("Ready (before play, and after the game ends)")]
        public Sprite ready;
        [Tooltip("How much taller and shorter the robot gets while breathing (0.02 = 2%).")]
        [Range(0f, 0.2f)] public float breathAmount = 0.02f;
        [Min(0f)] public float breathsPerSecond = 0.4f;

        [Header("Run")]
        public Sprite[] run;
        [Tooltip("Frames per second when the planet turns at runReferenceSpeed. Goes up and down with the planet's speed.")]
        [Min(0f)] public float runFps = 10f;
        [Tooltip("Planet speed (degrees per second) at which the legs run at exactly runFps.")]
        [Min(0.1f)] public float runReferenceSpeed = 20f;

        [Header("Jump")]
        public Sprite jumpTakeoff;
        public Sprite jumpRise;
        public Sprite jumpTop;
        [Tooltip("Also while slamming.")]
        public Sprite jumpFall;
        public Sprite jumpLand;
        [Min(0f)] public float takeoffTime = 0.07f;
        [Tooltip("jumpTop shows while the vertical speed is below this (units per second; a jump starts at 12).")]
        [Min(0f)] public float topSpeed = 3f;
        [Min(0f)] public float landTime = 0.1f;

        [Header("Landing squash")]
        public Vector2 squashScale = new Vector2(1.1f, 0.85f);
        [Min(0f)] public float squashTime = 0.1f;

        [Header("Dig")]
        [Tooltip("Spread over the way down, however long that takes.")]
        public Sprite[] digDown;
        [Tooltip("Turning into the tunnel at the bottom. Spread over digTurnTime.")]
        public Sprite[] digTurn;
        [Min(0f)] public float digTurnTime = 0.1f;
        [Tooltip("Held while travelling underground, with the drill shake.")]
        public Sprite digTravel;
        [Tooltip("Spread over the way up, however long that takes.")]
        public Sprite[] digUp;
        [Tooltip("Degrees to each side.")]
        [Min(0f)] public float drillShakeAngle = 1.5f;
        [Min(0f)] public float drillShakesPerSecond = 20f;

        [Header("Stumble")]
        public Sprite[] stumble;
        [Min(0f)] public float stumbleFps = 8f;
        [Tooltip("Degrees to each side, around the feet.")]
        [Min(0f)] public float stumbleRockAngle = 8f;
        [Min(0f)] public float stumbleRocksPerSecond = 3f;

        [Header("Hit")]
        [Tooltip("Tilt right after a hit, in degrees (positive = knocked backward). Eases back to 0.")]
        public float hitTilt = 15f;
        [Min(0f)] public float hitTiltTime = 0.3f;

        [Header("Drilling blocked by bedrock")]
        [Min(0f)] public float blockedShakeTime = 0.25f;
        [Min(0f)] public float blockedShakeDistance = 0.08f;
    }
}

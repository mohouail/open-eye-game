using UnityEngine;

namespace OpenEye
{
    // New values go at the END: prefabs store the number, not the name.
    public enum PickupType
    {
        EnergyCell, // refills the drill energy
        RepairKit,  // +1 life, up to the maximum
    }

    /// <summary>
    /// A bonus item, usually buried (negative PlanetSnap height). Doesn't count toward requiredParts and isn't part
    /// of the waves. The look follows the type; CollectibleVisual does the bobbing, glow and pickup animation.
    /// </summary>
    [DefaultExecutionOrder(-10)]   // set the colours before CollectibleVisual darkens buried items
    [RequireComponent(typeof(CollectibleVisual), typeof(Collider2D))]
    public class Pickup : MonoBehaviour
    {
        [SerializeField] PickupType type;

        [Header("Look by type")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] Sprite energySprite;
        [SerializeField] Color energyGlow = new Color(0.25f, 0.9f, 1f);
        [SerializeField] Sprite repairSprite;
        [SerializeField] Color repairGlow = new Color(0.35f, 1f, 0.45f);

        bool collected;

        void Awake() => ApplyLook();

        void ApplyLook()
        {
            if (visual == null || glow == null) return;
            visual.sprite = type == PickupType.EnergyCell ? energySprite : repairSprite;
            glow.color = type == PickupType.EnergyCell ? energyGlow : repairGlow;
        }

#if UNITY_EDITOR
        // Show the right icon when the type is changed in the Inspector. Sprites can't be set inside OnValidate.
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying && !UnityEditor.EditorUtility.IsPersistent(this)) ApplyLook();
        };
#endif

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            var robot = other.GetComponentInParent<RobotController>();
            if (robot == null) return;

            collected = true;
            GetComponent<Collider2D>().enabled = false;
            GetComponent<CollectibleVisual>().PlayPickup(() => gameObject.SetActive(false));

            if (type == PickupType.EnergyCell) robot.Energy.Refill();
            else if (gm != null) gm.AddLife(1);
        }
    }
}

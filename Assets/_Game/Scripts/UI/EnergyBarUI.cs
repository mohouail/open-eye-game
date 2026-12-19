using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace OpenEye
{
    /// <summary>
    /// HUD bar for the drill energy. The fill Image must be of type Filled (it needs a Source Image for that).
    /// Flashes when the player tries to drill with too little energy.
    /// </summary>
    public class EnergyBarUI : MonoBehaviour
    {
        [SerializeField] Image fill;
        [Tooltip("Optional. Flashes together with the fill, so the flash also shows when the bar is empty.")]
        [SerializeField] Image background;

        [Header("Flash when the energy is too low")]
        [SerializeField] Color flashColor = new Color(1f, 0.3f, 0.25f);
        [SerializeField] float flashTime = 0.45f;
        [SerializeField] int flashes = 3;

        DrillEnergy energy;
        Color fillColor, backgroundColor;

        void Awake()
        {
            fillColor = fill.color;
            if (background != null) backgroundColor = background.color;
        }

        void OnEnable()
        {
            energy = FindAnyObjectByType<DrillEnergy>();
            if (energy == null) return;
            energy.OnEnergyChanged += Show;
            energy.OnTooLow += Flash;
            Show(energy.CurrentEnergy, energy.MaxEnergy);
        }

        void OnDisable()
        {
            SetFlash(0f);
            if (energy == null) return;
            energy.OnEnergyChanged -= Show;
            energy.OnTooLow -= Flash;
        }

        void Show(float current, float max) => fill.fillAmount = max > 0f ? current / max : 0f;

        void Flash()
        {
            StopAllCoroutines();
            StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            for (float t = 0f; t < flashTime; t += Time.deltaTime)
            {
                SetFlash(Mathf.Abs(Mathf.Sin(t / flashTime * flashes * Mathf.PI)));
                yield return null;
            }
            SetFlash(0f);
        }

        void SetFlash(float amount)
        {
            fill.color = Color.Lerp(fillColor, flashColor, amount);
            if (background != null) background.color = Color.Lerp(backgroundColor, flashColor, amount);
        }
    }
}

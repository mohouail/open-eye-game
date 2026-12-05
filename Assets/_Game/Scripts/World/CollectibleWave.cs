using UnityEngine;

namespace OpenEye
{
    /// <summary>
    /// Marks a group of collectibles inside a layout. Name the GameObject "Wave 1", "Wave 2", ...
    /// Wave 1 is visible at start; each next wave appears once the total collected reaches the number
    /// of items in all earlier waves (see ProgressionTracker).
    /// </summary>
    public class CollectibleWave : MonoBehaviour
    {
        /// <summary>The number in the name ("Wave 3" -> 3), or int.MaxValue if there is none.</summary>
        public int Number
        {
            get
            {
                string digits = "";
                foreach (char c in name) if (char.IsDigit(c)) digits += c;
                return int.TryParse(digits, out int n) ? n : int.MaxValue;
            }
        }

        public Collectible[] Items => GetComponentsInChildren<Collectible>(true);
    }
}

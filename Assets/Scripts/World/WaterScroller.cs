using UnityEngine;

namespace Riverhold
{
    /// <summary>Animates the two river material textures so the water appears to flow.</summary>
    public class WaterScroller : MonoBehaviour
    {
        Material matVertical;
        Material matHorizontal;

        public void Init(Material vertical, Material horizontal)
        {
            matVertical = vertical;
            matHorizontal = horizontal;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            if (matVertical != null)
                matVertical.mainTextureOffset = new Vector2(Mathf.Sin(t * 0.35f) * 0.035f, -t * 0.16f);
            if (matHorizontal != null)
                matHorizontal.mainTextureOffset = new Vector2(t * 0.16f, Mathf.Sin(t * 0.31f) * 0.035f);
        }
    }
}

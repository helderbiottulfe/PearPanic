using UnityEngine;
using UnityEngine.UI;

namespace PearlPanic
{
    public class Bar : MonoBehaviour
    {
        public Image fill;

        public void Set(float value)
        {
            value = Mathf.Clamp01(value);
            RectTransform rt = fill.rectTransform;
            rt.anchorMax = new Vector2(value, 1f);
            fill.enabled = value > 0.001f;
        }
    }
}

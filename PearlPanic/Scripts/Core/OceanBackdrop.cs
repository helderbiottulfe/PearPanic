using System.Collections.Generic;
using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// The scenery behind the action, made from Unity 2D primitives: a sand floor (Square) and
    /// swaying seaweed (Capsule), plus drifting bubbles. The water colour is the camera background,
    /// which changes for each dive.
    /// </summary>
    public class OceanBackdrop : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sand;
        [SerializeField] List<SpriteRenderer> weeds = new List<SpriteRenderer>();
        [SerializeField] List<Color> weedColors = new List<Color>();

        float bubbleTimer;

        public static OceanBackdrop Create(Transform parent = null)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject("Ocean Backdrop");
            if (parent != null) go.transform.SetParent(parent, false);
            var b = go.AddComponent<OceanBackdrop>();
            b.Build();
            return b;
        }

        void Build()
        {
            float halfW = Arena.HalfWidth + 1.5f;

            var weedRoot = new GameObject("Seaweed").transform;
            weedRoot.SetParent(transform, false);
            int weedCount = Mathf.RoundToInt(halfW * 1.4f);
            for (int i = 0; i < weedCount; i++)
            {
                Color c = Color.Lerp(new Color(0.18f, 0.55f, 0.35f), new Color(0.35f, 0.7f, 0.3f), Random.value);
                var w = GameAssets.MakeSprite("Seaweed " + (i + 1), GameAssets.Capsule, weedRoot, -60, c);
                float h = Random.Range(0.5f, 1.1f);   // the capsule is 1 x 2 units
                w.transform.localScale = new Vector3(0.18f, h, 1f);
                w.transform.localPosition = new Vector3(Random.Range(-halfW, halfW), Arena.FloorY + h * 0.7f, 0f);
                weeds.Add(w);
                weedColors.Add(c);
            }

            sand = GameAssets.MakeSprite("Sand", GameAssets.Square, transform, -40, new Color(0.86f, 0.73f, 0.47f));
            float sandTop = Arena.FloorY + 0.1f, sandBottom = -Arena.CameraSize - 0.5f;
            sand.transform.localPosition = new Vector3(0f, (sandTop + sandBottom) / 2f, 0f);
            sand.transform.localScale = new Vector3(halfW * 2f + 2f, sandTop - sandBottom, 1f);
        }

        /// <summary>Colours the scene for a dive: water (camera background), sand and seaweed.</summary>
        public void ApplyTheme(Color top, Color bottom, float lightRays, Color sandTint)
        {
            Camera cam = Camera.main;
            if (cam != null) cam.backgroundColor = Color.Lerp(bottom, top, 0.5f);
            sand.color = new Color(0.86f * sandTint.r, 0.73f * sandTint.g, 0.47f * sandTint.b, 1f);
            float k = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(lightRays / 0.2f));
            for (int i = 0; i < weeds.Count && i < weedColors.Count; i++)
            {
                Color c = weedColors[i];
                weeds[i].color = new Color(c.r * k, c.g * k, c.b * k, 1f);
            }
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < weeds.Count; i++)
                weeds[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f + i * 0.9f) * 7f);

            bubbleTimer -= Time.deltaTime;
            if (bubbleTimer <= 0f)
            {
                bubbleTimer = Random.Range(0.25f, 0.7f);
                Fx.Bubbles(new Vector2(Random.Range(-Arena.HalfWidth, Arena.HalfWidth), Arena.FloorY + 0.1f), 1, 0.1f, Random.Range(0.15f, 0.3f));
            }
        }
    }
}

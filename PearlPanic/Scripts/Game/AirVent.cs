using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// Sits on the seabed and blows a column of bubbles. Pip refills air while inside the column.
    /// In deep levels vents "flicker": they switch off for a while, then sputter back on.
    /// </summary>
    public class AirVent : MonoBehaviour
    {
        const float Scale = 1.3f;
        public const float ColumnHalfWidth = 0.75f;
        public const float ColumnHeight = 4.4f;

        [Tooltip("Switches off for a few seconds now and then (deep dives).")]
        public bool flickers;
        [SerializeField] SpriteRenderer sr;
        [SerializeField] SpriteRenderer beam;

        bool on = true;
        float timer;
        float bubbleTimer;

        public bool IsOn => on;

        void Awake()
        {
            ResetState();
        }

        /// <summary>Turns the vent back on (called when a dive starts).</summary>
        public void ResetState()
        {
            on = true;
            timer = Random.Range(5f, 8f);
        }

        public static AirVent Create(Transform parent, float x, bool flickers)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject("Air Vent");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, Arena.FloorY, 0f);
            var v = go.AddComponent<AirVent>();
            v.flickers = flickers;

            v.beam = GameAssets.MakeSprite("Bubble Column", GameAssets.Capsule, go.transform, 3, new Color(0.6f, 0.95f, 1f, 0.12f));
            v.beam.transform.localPosition = new Vector3(0f, ColumnHeight * 0.5f, 0f);
            v.beam.transform.localScale = new Vector3(ColumnHalfWidth * 2f, ColumnHeight * 0.5f, 1f); // capsule is 1 x 2 units

            v.sr = GameAssets.MakeSprite("Sprite", GameAssets.AirVent, go.transform, 8);
            v.sr.transform.localScale = Vector3.one * Scale;
            v.sr.transform.localPosition = new Vector3(0f, 0.5f * Scale - 0.12f, 0f); // stand on the sand
            return v;
        }

        public bool Contains(Vector2 p)
        {
            Vector2 b = transform.position;
            return on && Mathf.Abs(p.x - b.x) < ColumnHalfWidth && p.y > b.y - 0.2f && p.y < b.y + ColumnHeight;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool live = GameManager.Instance != null && GameManager.Instance.IsPlaying;

            if (flickers && live)
            {
                timer -= dt;
                if (timer <= 0f)
                {
                    on = !on;
                    timer = on ? Random.Range(6f, 9f) : Random.Range(3.5f, 5f);
                    if (on) Fx.Bubbles((Vector2)transform.position + Vector2.up * 0.5f, 10, 0.4f, 0.35f);
                }
            }

            // Warn just before switching off: the column sputters
            bool sputter = flickers && on && timer < 1.5f && Mathf.Repeat(Time.time, 0.3f) < 0.15f;
            Color c = beam.color;
            float targetA = on ? (sputter ? 0.05f : 0.12f + Mathf.Sin(Time.time * 4f) * 0.02f) : 0f;
            c.a = Mathf.MoveTowards(c.a, targetA, dt * 0.8f);
            beam.color = c;
            sr.color = on ? Color.white : new Color(0.6f, 0.6f, 0.7f);

            bubbleTimer -= dt;
            if (bubbleTimer <= 0f)
            {
                bubbleTimer = on ? (sputter ? 0.25f : 0.07f) : 0.9f;
                Vector2 mouth = (Vector2)transform.position + new Vector2(Random.Range(-0.3f, 0.3f), 0.5f);
                Fx.Bubbles(mouth, 1, 0.1f, on ? Random.Range(0.25f, 0.45f) : 0.18f);
            }
        }
    }
}

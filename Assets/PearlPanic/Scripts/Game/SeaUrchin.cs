using UnityEngine;

namespace PearlPanic
{
    /// <summary>Sits on the seabed. Rolling urchins patrol left and right along the sand.</summary>
    public class SeaUrchin : Hazard
    {
        const float Scale = 1.3f;
        // The urchin is drawn in the bottom part of its 48px image, so its body centre is below the sprite centre.
        const float BodyOffset = 8.5f / GameAssets.ArtPixelsPerUnit * Scale;

        [Tooltip("Rolls left and right along the seabed.")]
        public bool rolling;
        public float speed = 1.2f;
        [SerializeField] Transform spin;

        Vector3 startPosition;
        float dir = 1f;
        float seed;

        public static SeaUrchin Create(Transform parent, float x, bool rolling, float speed)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject(rolling ? "Sea Urchin (rolling)" : "Sea Urchin");
            go.transform.SetParent(parent, false);
            float bodyRadius = 0.4f * Scale;
            go.transform.position = new Vector3(x, Arena.FloorY + bodyRadius - 0.05f, 0f);
            var u = go.AddComponent<SeaUrchin>();
            u.rolling = rolling;
            u.speed = speed;

            // Pivot child at the body centre so rolling spins around the middle
            u.spin = new GameObject("Spin").transform;
            u.spin.SetParent(go.transform, false);
            var sr = GameAssets.MakeSprite("Sprite", GameAssets.SeaUrchin, u.spin, 14);
            sr.transform.localScale = Vector3.one * Scale;
            sr.transform.localPosition = new Vector3(0f, BodyOffset, 0f);
            return u;
        }

        void Awake()
        {
            if (spin == null && transform.childCount > 0) spin = transform.GetChild(0);
            startPosition = transform.position;
            seed = Random.value * 10f;
            ResetState();
        }

        public override void ResetState()
        {
            transform.position = startPosition;
            dir = Random.value < 0.5f ? -1f : 1f;
            if (spin == null) return;
            spin.localRotation = Quaternion.identity;
            spin.localScale = Vector3.one;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (rolling && Live)
            {
                Vector3 p = transform.position;
                p.x += dir * speed * dt;
                if (p.x < Arena.MinX + 0.5f) { p.x = Arena.MinX + 0.5f; dir = 1f; }
                if (p.x > Arena.MaxX - 0.5f) { p.x = Arena.MaxX - 0.5f; dir = -1f; }
                transform.position = p;
                spin.Rotate(0f, 0f, -dir * speed / (0.5f * Scale) * Mathf.Rad2Deg * dt);
            }
            // Spikes "breathe"
            float s = 1f + Mathf.Sin(Time.time * 3f + seed) * 0.04f;
            if (!rolling) spin.localScale = new Vector3(s, 2f - s, 1f);
        }

        public override bool Hits(Vector2 point, float radius)
        {
            return Vector2.Distance(point, transform.position) < radius + 0.42f * Scale;
        }

        public override float KeepAway => rolling ? 0.8f : 1.2f;
    }
}

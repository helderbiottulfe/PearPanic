using UnityEngine;

namespace PearlPanic
{
    /// <summary>Drifts around in little pulses. "Following" jellyfish slowly steer toward Pip.</summary>
    public class Jellyfish : Hazard
    {
        const float Scale = 1.25f;

        [Tooltip("How hard each pulse pushes the jellyfish.")]
        public float speed = 0.8f;
        [Tooltip("Follows Pip instead of wandering.")]
        public bool follows;
        [SerializeField] Transform visual;

        Vector3 startPosition;
        Vector2 velocity;
        Vector2 target;
        float pulseTimer;
        float pulseAnim;
        float seed;

        public static Jellyfish Create(Transform parent, Vector2 pos, float speed, bool follows)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject(follows ? "Jellyfish (follower)" : "Jellyfish");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var j = go.AddComponent<Jellyfish>();
            j.speed = speed;
            j.follows = follows;
            var sr = GameAssets.MakeSprite("Sprite", GameAssets.Jellyfish, go.transform, 15);
            if (follows) sr.color = new Color(1f, 0.8f, 0.8f);
            j.visual = sr.transform;
            j.visual.localScale = Vector3.one * Scale;
            j.startPosition = go.transform.position;
            return j;
        }

        void Awake()
        {
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            startPosition = transform.position;
            seed = Random.value * 10f;
            ResetState();
        }

        public override void ResetState()
        {
            transform.position = startPosition;
            velocity = Vector2.zero;
            pulseTimer = Random.Range(0f, 1.2f);
            PickTarget();
        }

        void PickTarget()
        {
            target = Arena.RandomPoint(0.8f, Arena.FloorY + 1.4f, Arena.TopY - 0.6f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector2 pos = transform.position;

            if (Live)
            {
                Vector2 goal = follows ? PlayerPos : target;
                if (!follows && Vector2.Distance(pos, target) < 0.6f) PickTarget();

                pulseTimer -= dt;
                if (pulseTimer <= 0f)
                {
                    // Push off in a pulse toward the goal (with a bit of randomness)
                    pulseTimer = Random.Range(0.9f, 1.4f);
                    Vector2 dir = (goal - pos).normalized + Random.insideUnitCircle * 0.35f;
                    velocity += dir.normalized * speed * (follows ? 1.1f : 1.6f);
                    pulseAnim = 1f;
                }
            }
            velocity *= 1f - Mathf.Clamp01(1.4f * dt);
            velocity.y += Mathf.Sin(Time.time * 0.8f + seed) * 0.15f * dt; // lazy drift

            pos += velocity * dt;
            float minY = Arena.FloorY + 0.9f, maxY = Arena.TopY - 0.4f;
            if (pos.x < Arena.MinX + 0.3f || pos.x > Arena.MaxX - 0.3f) velocity.x = -velocity.x;
            if (pos.y < minY || pos.y > maxY) velocity.y = -velocity.y;
            pos.x = Mathf.Clamp(pos.x, Arena.MinX + 0.3f, Arena.MaxX - 0.3f);
            pos.y = Mathf.Clamp(pos.y, minY, maxY);
            transform.position = pos;

            // Squash on each pulse, then relax
            pulseAnim = Mathf.MoveTowards(pulseAnim, 0f, dt * 2.5f);
            float s = pulseAnim;
            visual.localScale = new Vector3(Scale * (1f + 0.18f * s), Scale * (1f - 0.15f * s), 1f);
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(-velocity.x * 8f, -15f, 15f));
        }

        public override bool Hits(Vector2 point, float radius)
        {
            Vector2 c = transform.position;
            // Bell (upper part) and tentacles (lower part)
            if (Vector2.Distance(point, c + new Vector2(0f, 0.22f)) < radius + 0.4f) return true;
            if (Vector2.Distance(point, c + new Vector2(0f, -0.25f)) < radius + 0.26f) return true;
            return false;
        }
    }
}

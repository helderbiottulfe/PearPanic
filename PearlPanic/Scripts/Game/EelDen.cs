using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// A rocky den on the side of the arena. Every few seconds it shakes and flashes a warning
    /// across its row, then the eel lunges out, holds, and pulls back in.
    /// Move it up or down in the scene to change which row it attacks.
    /// </summary>
    public class EelDen : Hazard
    {
        const float Scale = 1.35f;
        const float WarnTime = 1.1f;
        const float StrikeSpeed = 20f;
        const float HoldTime = 0.35f;
        const float RetractSpeed = 8f;
        const float HalfThickness = 0.26f;

        enum State { Resting, Warning, Striking, Holding, Retracting }

        [Tooltip("Den sits on the right wall and the eel lunges left.")]
        public bool rightSide;
        [Tooltip("Shortest and longest rest between lunges (seconds).")]
        public float restMin = 3f, restMax = 5.5f;

        [SerializeField] SpriteRenderer den;
        [SerializeField] SpriteRenderer head;
        [SerializeField] SpriteRenderer bodyPart;
        [SerializeField] SpriteRenderer warning;
        [SerializeField] Transform eel;

        State state = State.Resting;
        float timer;
        float side;           // +1: den on the left, eel lunges right. -1: den on the right.
        float reach;          // how far the eel can go
        float extent;         // current length from the den centre
        float restExtent;
        Vector3 denHome;

        public static EelDen Create(Transform parent, bool rightSide, float y, float restMin, float restMax)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject(rightSide ? "Eel Den (right)" : "Eel Den (left)");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(EdgeX(rightSide), y, 0f);
            // Mirror the whole den for the right side so the eel faces into the arena
            go.transform.localScale = new Vector3(rightSide ? -1f : 1f, 1f, 1f);

            var d = go.AddComponent<EelDen>();
            d.rightSide = rightSide;
            d.restMin = restMin;
            d.restMax = restMax;

            d.warning = GameAssets.MakeSprite("Warning Stripe", GameAssets.Square, go.transform, 2, new Color(1f, 0.2f, 0.25f, 0f));
            d.den = GameAssets.MakeSprite("Den", GameAssets.EelDen, go.transform, 16);
            d.den.transform.localScale = Vector3.one * Scale;

            d.eel = new GameObject("Eel").transform;
            d.eel.SetParent(go.transform, false);
            d.eel.localPosition = new Vector3(0f, -1.5f / GameAssets.ArtPixelsPerUnit * Scale, 0f);
            d.bodyPart = GameAssets.MakeSprite("Body", GameAssets.EelBody, d.eel, 17);
            d.head = GameAssets.MakeSprite("Head", GameAssets.EelHead, d.eel, 18);
            d.head.transform.localScale = Vector3.one * Scale;
            d.Setup();
            return d;
        }

        static float EdgeX(bool right)
        {
            float half = Arena.HalfWidth;
            return right ? half - 0.45f : -half + 0.45f;
        }

        void Awake()
        {
            if (den == null) return; // still being built by Create()
            Setup();
        }

        /// <summary>Snaps the den to its wall for the current screen shape and hides the eel.</summary>
        void Setup()
        {
            Vector3 p = transform.position;
            transform.position = new Vector3(EdgeX(rightSide), p.y, p.z);
            transform.localScale = new Vector3(rightSide ? -1f : 1f, 1f, 1f);
            side = rightSide ? -1f : 1f;
            reach = Arena.HalfWidth * 2f - 1.6f;
            restExtent = 0.5f * Scale; // the eel head peeking out, matching the den art
            denHome = Vector3.zero;
            warning.transform.localPosition = new Vector3(reach / 2f, 0f, 0f);
            warning.transform.localScale = new Vector3(reach, HalfThickness * 2.4f, 1f);
            ResetState();
        }

        public override void ResetState()
        {
            state = State.Resting;
            extent = restExtent;
            timer = Random.Range(restMin, restMax) + 1.5f;
            den.transform.localPosition = denHome;
            Color w = warning.color; w.a = 0f; warning.color = w;
            SetEelVisible(false);
        }

        void SetEelVisible(bool visible)
        {
            head.enabled = visible;
            bodyPart.enabled = visible;
        }

        void LayoutEel()
        {
            float headLen = head.sprite.bounds.size.x * Scale;
            head.transform.localPosition = new Vector3(extent, Mathf.Sin(Time.time * 18f) * 0.03f, 0f);
            float bodyLen = Mathf.Max(0f, extent - headLen + 0.05f);
            float sliceWidth = bodyPart.sprite.bounds.size.x;
            bodyPart.transform.localScale = new Vector3(bodyLen / sliceWidth, Scale, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            den.transform.localPosition = denHome;
            Color w = warning.color;
            w.a = 0f;

            if (!Live)
            {
                // Freeze during banners; pull the eel back in if a dive just ended
                if (state != State.Resting && state != State.Warning)
                {
                    extent = Mathf.MoveTowards(extent, restExtent, RetractSpeed * dt);
                    LayoutEel();
                    if (extent <= restExtent + 0.001f) { state = State.Resting; SetEelVisible(false); timer = restMax; }
                }
                else if (state == State.Warning) state = State.Resting;
                warning.color = w;
                return;
            }

            switch (state)
            {
                case State.Resting:
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        state = State.Warning;
                        timer = WarnTime;
                        Sfx.Play("warn", 0.6f);
                    }
                    break;

                case State.Warning:
                    timer -= dt;
                    float k = 1f - timer / WarnTime;
                    den.transform.localPosition = denHome + (Vector3)(Random.insideUnitCircle * 0.06f * (0.5f + k));
                    w.a = (Mathf.Repeat(timer, 0.2f) > 0.1f ? 0.28f : 0.12f) * (0.4f + k);
                    if (timer <= 0f)
                    {
                        state = State.Striking;
                        extent = restExtent;
                        SetEelVisible(true);
                        Sfx.Play("lunge", 0.8f);
                        Fx.Shake(0.08f, 0.2f);
                    }
                    break;

                case State.Striking:
                    extent += StrikeSpeed * dt;
                    if (extent >= reach) { extent = reach; state = State.Holding; timer = HoldTime; }
                    break;

                case State.Holding:
                    timer -= dt;
                    if (timer <= 0f) state = State.Retracting;
                    break;

                case State.Retracting:
                    extent -= RetractSpeed * dt;
                    if (extent <= restExtent)
                    {
                        extent = restExtent;
                        state = State.Resting;
                        timer = Random.Range(restMin, restMax);
                        SetEelVisible(false);
                    }
                    break;
            }

            warning.color = w;
            if (state == State.Striking || state == State.Holding || state == State.Retracting) LayoutEel();
        }

        public override bool Hits(Vector2 point, float radius)
        {
            if (state != State.Striking && state != State.Holding && state != State.Retracting) return false;
            if (extent <= restExtent + 0.2f) return false;
            Vector2 start = eel.position;
            Vector2 end = start + new Vector2(side * extent, 0f);
            float minX = Mathf.Min(start.x, end.x), maxX = Mathf.Max(start.x, end.x);
            Vector2 closest = new Vector2(Mathf.Clamp(point.x, minX, maxX), start.y);
            return Vector2.Distance(point, closest) < radius + HalfThickness * Scale * 0.9f;
        }

        public override float KeepAway => 1.3f;
    }
}

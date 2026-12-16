using System.Collections.Generic;
using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// Lightweight pooled sprite particles (sparkles, bubbles, debris) and camera shake.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        struct Particle
        {
            public SpriteRenderer sr;
            public Vector2 vel;
            public float life, maxLife, gravity, size, wobble, seed;
            public Color color;
            public bool shrink;
        }

        static Fx instance;
        readonly List<Particle> live = new List<Particle>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

        Camera cam;
        Vector3 camHome;
        float shakeTime, shakeDuration, shakeAmount;

        public static Fx Ensure()
        {
            if (instance == null) instance = FindAnyObjectByType<Fx>();
            if (instance == null)
            {
                var go = new GameObject("FX");
                instance = go.AddComponent<Fx>();
            }
            return instance;
        }

        void Awake()
        {
            instance = this;
            cam = Camera.main;
            if (cam != null) camHome = cam.transform.position;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        SpriteRenderer Get(Sprite sprite, int order)
        {
            SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
            if (sr == null)
            {
                var go = new GameObject("p");
                go.transform.SetParent(transform, false);
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        void Spawn(Sprite sprite, Vector2 pos, Vector2 vel, Color color, float life, float size, float gravity, float wobble, bool shrink, int order)
        {
            SpriteRenderer sr = Get(sprite, order);
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * size;
            sr.color = color;
            live.Add(new Particle
            {
                sr = sr, vel = vel, life = life, maxLife = life, gravity = gravity,
                size = size, wobble = wobble, seed = Random.value * 10f, color = color, shrink = shrink
            });
        }

        // ------------------------------------------------------------------ public API

        public static void Burst(Vector2 pos, Color color, int count, float speed, float size = 0.1f, float gravity = -2f)
        {
            Fx fx = Ensure();
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f) * speed;
                fx.Spawn(GameAssets.Square, pos, dir, color, Random.Range(0.35f, 0.7f), size * Random.Range(0.7f, 1.3f), gravity, 0f, true, 40);
            }
        }

        public static void Bubbles(Vector2 pos, int count, float spread = 0.2f, float size = 0.35f)
        {
            Fx fx = Ensure();
            for (int i = 0; i < count; i++)
            {
                Vector2 p = pos + Random.insideUnitCircle * spread;
                // A small, see-through Circle primitive
                fx.Spawn(GameAssets.Circle, p, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.6f)),
                    new Color(0.75f, 0.92f, 1f, 0.55f), Random.Range(1.2f, 2.2f), size * 0.4f * Random.Range(0.6f, 1.2f), 0.6f, 1.2f, false, 30);
            }
        }

        public static void Shake(float amount, float duration)
        {
            Fx fx = Ensure();
            if (amount < fx.shakeAmount && fx.shakeTime > 0f) return;
            fx.shakeAmount = amount;
            fx.shakeDuration = duration;
            fx.shakeTime = duration;
        }

        public static void Clear()
        {
            if (instance == null) return;
            foreach (var p in instance.live)
            {
                if (p.sr == null) continue;
                p.sr.gameObject.SetActive(false);
                instance.pool.Push(p.sr);
            }
            instance.live.Clear();
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Particle p = live[i];
                p.life -= dt;
                if (p.life <= 0f || p.sr == null)
                {
                    if (p.sr != null) { p.sr.gameObject.SetActive(false); pool.Push(p.sr); }
                    live.RemoveAt(i);
                    continue;
                }
                p.vel.y += p.gravity * dt;
                p.vel *= 1f - 1.5f * dt;
                Vector3 pos = p.sr.transform.position;
                pos.x += (p.vel.x + Mathf.Sin(Time.time * 4f + p.seed) * p.wobble * 0.5f) * dt;
                pos.y += p.vel.y * dt;
                p.sr.transform.position = pos;

                float k = p.life / p.maxLife;
                Color c = p.color;
                c.a *= Mathf.Clamp01(k * 2.5f);
                p.sr.color = c;
                if (p.shrink) p.sr.transform.localScale = Vector3.one * p.size * Mathf.Lerp(0.3f, 1f, k);
                live[i] = p;
            }

            if (cam == null) { cam = Camera.main; if (cam != null) camHome = cam.transform.position; }
            if (cam != null)
            {
                if (shakeTime > 0f)
                {
                    shakeTime -= Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(shakeTime / Mathf.Max(0.01f, shakeDuration));
                    Vector2 o = Random.insideUnitCircle * shakeAmount * k;
                    cam.transform.position = camHome + new Vector3(o.x, o.y, 0f);
                }
                else
                {
                    shakeAmount = 0f;
                    cam.transform.position = camHome;
                }
            }
        }
    }
}

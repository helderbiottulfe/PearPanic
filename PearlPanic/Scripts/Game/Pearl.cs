using UnityEngine;

namespace PearlPanic
{
    public enum PearlType { White, Pink, Black }

    /// <summary>
    /// A collectable pearl. Pink and black pearls are worth more but fade away.
    /// The three pearl prefabs in Assets/PearlPanic/Prefabs use this component.
    /// </summary>
    public class Pearl : MonoBehaviour
    {
        public const float Radius = 0.3f;

        public PearlType type;
        public int value = 10;
        [Tooltip("Seconds before the pearl fades away. 0 or less = never fades.")]
        public float lifetime = -1f;

        [SerializeField] SpriteRenderer sr;
        [SerializeField] SpriteRenderer glow;

        float age;
        float seed;
        Vector3 home;

        void Awake()
        {
            home = transform.position;
            seed = Random.value * 10f;
        }

        /// <summary>Spawns a pearl from a prefab (or builds one if no prefab is set).</summary>
        public static Pearl Spawn(Pearl prefab, PearlType type, Transform parent, Vector2 pos)
        {
            Pearl p = prefab != null
                ? Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity, parent)
                : Create(parent, type, pos);
            p.home = new Vector3(pos.x, pos.y, 0f);
            p.age = 0f;
            p.transform.localScale = Vector3.zero; // pops in
            return p;
        }

        /// <summary>Builds a pearl GameObject from the sprites (the scene builder uses this to make the prefabs).</summary>
        public static Pearl Create(Transform parent, PearlType type, Vector2 pos)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject(type + " Pearl");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<Pearl>();
            p.type = type;
            p.home = pos;

            Color glowColor;
            switch (type)
            {
                case PearlType.Pink:
                    p.value = 25; p.lifetime = 10f; glowColor = new Color(1f, 0.55f, 0.85f, 0.35f);
                    p.sr = GameAssets.MakeSprite("Sprite", GameAssets.PinkPearl, go.transform, 10);
                    break;
                case PearlType.Black:
                    p.value = 50; p.lifetime = 6f; glowColor = new Color(0.75f, 0.5f, 1f, 0.45f);
                    p.sr = GameAssets.MakeSprite("Sprite", GameAssets.BlackPearl, go.transform, 10);
                    break;
                default:
                    p.value = 10; p.lifetime = -1f; glowColor = new Color(1f, 1f, 1f, 0.25f);
                    p.sr = GameAssets.MakeSprite("Sprite", GameAssets.WhitePearl, go.transform, 10);
                    break;
            }
            p.glow = GameAssets.MakeSprite("Glow", GameAssets.Circle, go.transform, 9, glowColor * new Color(1f, 1f, 1f, 0.6f));
            p.glow.transform.localScale = Vector3.one * 0.8f;
            return p;
        }

        /// <summary>Used for decoration on the main menu.</summary>
        public void NeverFade() => lifetime = -1f;

        /// <summary>Returns false when the pearl has faded away and should be removed.</summary>
        public bool Tick(float dt)
        {
            age += dt;
            float pop = Mathf.Clamp01(age / 0.25f);
            float scale = pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f) : 1f; // little overshoot
            transform.localScale = Vector3.one * scale * (1f + Mathf.Sin(Time.time * 4f + seed) * 0.04f);
            transform.position = home + new Vector3(0f, Mathf.Sin(Time.time * 2f + seed) * 0.08f, 0f);

            float g = 0.8f + Mathf.Sin(Time.time * 5f + seed) * 0.2f;
            glow.transform.localScale = Vector3.one * 0.8f * g;

            if (lifetime > 0f)
            {
                float left = lifetime - age;
                if (left <= 0f) return false;
                bool show = left > 2.5f || Mathf.Repeat(left, left < 1f ? 0.12f : 0.25f) > 0.06f;
                sr.enabled = show;
                glow.enabled = show;
            }
            return true;
        }

        public Color BurstColor
        {
            get
            {
                switch (type)
                {
                    case PearlType.Pink: return new Color(1f, 0.6f, 0.85f);
                    case PearlType.Black: return new Color(0.75f, 0.55f, 1f);
                    default: return Color.white;
                }
            }
        }
    }
}

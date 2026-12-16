using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// Loads the student-made sprites (Resources/Sprites) and Unity's built-in 2D primitive shapes
    /// (Square, Circle, Capsule, 9-Sliced), which the editor copies into Resources/Primitives from the
    /// 2D Sprite package. Everything else (sand, bubbles, UI panels, hearts) is a primitive with a colour.
    /// Works in edit mode too, so the scene builder can place real sprites in the scenes.
    /// </summary>
    public static class GameAssets
    {
        public const float ArtPixelsPerUnit = 48f;

        // Student art
        public static Sprite Pip, WhitePearl, PinkPearl, BlackPearl, Jellyfish, SeaUrchin, EelDen, AirVent;
        // Parts cropped from the student's EELDEN.png
        public static Sprite EelHead, EelBody;
        // Unity 2D primitives
        public static Sprite Square, Circle, Capsule, Sliced;

        public static Font UIFont;

        static bool loaded;

        public static void EnsureLoaded()
        {
            if (loaded && Pip != null && Square != null) return;
            loaded = true;

            Pip = LoadArt("Sprites/PIP");
            WhitePearl = LoadArt("Sprites/WHITEPEARL");
            PinkPearl = LoadArt("Sprites/PINKPEARL");
            BlackPearl = LoadArt("Sprites/BLACKPEARL");
            Jellyfish = LoadArt("Sprites/JELLFISH");
            SeaUrchin = LoadArt("Sprites/SEAURCHIN");
            EelDen = LoadArt("Sprites/EELDEN");
            AirVent = LoadArt("Sprites/AIRVENT");
            EelHead = LoadArt("Sprites/EelParts/EelHead");
            EelBody = LoadArt("Sprites/EelParts/EelBody");

            Square = LoadArt("Primitives/Square");
            Circle = LoadArt("Primitives/Circle");
            Capsule = LoadArt("Primitives/Capsule");
            Sliced = LoadArt("Primitives/9-Sliced");

            UIFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Sprite LoadArt(string path)
        {
            Sprite s = Resources.Load<Sprite>(path);
            if (s != null) return s;
            Debug.LogError("[Pearl Panic] Missing sprite Resources/" + path + ".png (for primitives, use Pearl Panic > Import 2D Primitives)");
            return null;
        }

        // ------------------------------------------------------------------ helpers for scene building

        public static SpriteRenderer MakeSprite(string name, Sprite sprite, Transform parent, int order, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (tint.HasValue) sr.color = tint.Value;
            return sr;
        }
    }
}

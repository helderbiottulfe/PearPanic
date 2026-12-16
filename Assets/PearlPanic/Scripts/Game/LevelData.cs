using UnityEngine;

namespace PearlPanic
{
    /// <summary>
    /// Settings for one dive. All five dives are defined in <see cref="All"/>; tweak the numbers
    /// here to rebalance the game (e.g. after playtesting).
    /// </summary>
    public class LevelData
    {
        public string name;
        public string tip;
        public float duration;          // seconds the dive lasts
        public int quota;               // points needed to pass

        public float pearlInterval;     // seconds between pearl spawns
        public int maxPearls;
        public float pinkChance;
        public float blackChance;

        public float airDrain;          // air lost per second (air is 0..100)

        public int jellyfish;
        public float jellySpeed;
        public int followingJellyfish;  // how many of them slowly chase Pip

        public int urchins;
        public int rollingUrchins;

        public EelSpot[] eelDens = new EelSpot[0];
        public float eelRestMin = 3f, eelRestMax = 5.5f;

        public float[] vents;           // x positions as a fraction of the arena half-width (-1..1)
        public bool ventsFlicker;       // vents switch on and off

        // look
        public Color waterTop, waterBottom, sandTint;
        public float lightRays;         // how bright the seaweed looks (lower = deeper)

        public struct EelSpot
        {
            public bool rightSide;
            public float y;
            public EelSpot(bool rightSide, float y) { this.rightSide = rightSide; this.y = y; }
        }

        public static readonly LevelData[] All =
        {
            new LevelData
            {
                name = "Sunlit Shallows",
                tip = "Collect pearls to fill the quota bar. Swim into the vent's bubbles to refill your air.",
                duration = 60f, quota = 150,
                pearlInterval = 1.3f, maxPearls = 6, pinkChance = 0.22f, blackChance = 0.04f,
                airDrain = 3.6f,
                jellyfish = 1, jellySpeed = 0.6f, followingJellyfish = 0,
                urchins = 2, rollingUrchins = 0,
                vents = new[] { 0f },
                waterTop = new Color(0.33f, 0.78f, 0.9f), waterBottom = new Color(0.1f, 0.45f, 0.66f),
                sandTint = Color.white, lightRays = 0.2f,
            },
            new LevelData
            {
                name = "Coral Garden",
                tip = "An eel lives in that den! When it shakes and flashes, get out of its row.",
                duration = 65f, quota = 230,
                pearlInterval = 1.25f, maxPearls = 6, pinkChance = 0.28f, blackChance = 0.07f,
                airDrain = 4.0f,
                jellyfish = 2, jellySpeed = 0.8f, followingJellyfish = 0,
                urchins = 3, rollingUrchins = 0,
                eelDens = new[] { new EelSpot(false, 1.0f) },
                eelRestMin = 3.5f, eelRestMax = 6f,
                vents = new[] { -0.55f, 0.55f },
                waterTop = new Color(0.27f, 0.66f, 0.85f), waterBottom = new Color(0.08f, 0.36f, 0.58f),
                sandTint = new Color(0.97f, 0.92f, 0.92f), lightRays = 0.17f,
            },
            new LevelData
            {
                name = "Jelly Drift",
                tip = "Watch out, an urchin is rolling along the seabed. Tap SPACE to dash out of trouble.",
                duration = 70f, quota = 320,
                pearlInterval = 1.2f, maxPearls = 7, pinkChance = 0.3f, blackChance = 0.09f,
                airDrain = 4.5f,
                jellyfish = 4, jellySpeed = 1.0f, followingJellyfish = 0,
                urchins = 3, rollingUrchins = 1,
                eelDens = new[] { new EelSpot(true, -0.6f) },
                eelRestMin = 3f, eelRestMax = 5.5f,
                vents = new[] { 0f },
                waterTop = new Color(0.24f, 0.5f, 0.78f), waterBottom = new Color(0.12f, 0.2f, 0.48f),
                sandTint = new Color(0.88f, 0.85f, 0.95f), lightRays = 0.13f,
            },
            new LevelData
            {
                name = "Eel Canyon",
                tip = "Two eel dens, and some jellyfish will follow you. The vents now switch on and off!",
                duration = 75f, quota = 400,
                pearlInterval = 1.15f, maxPearls = 7, pinkChance = 0.32f, blackChance = 0.11f,
                airDrain = 5.0f,
                jellyfish = 3, jellySpeed = 1.1f, followingJellyfish = 1,
                urchins = 4, rollingUrchins = 2,
                eelDens = new[] { new EelSpot(false, 1.7f), new EelSpot(true, -1.1f) },
                eelRestMin = 2.8f, eelRestMax = 5f,
                vents = new[] { -0.6f, 0.6f }, ventsFlicker = true,
                waterTop = new Color(0.15f, 0.36f, 0.55f), waterBottom = new Color(0.05f, 0.15f, 0.3f),
                sandTint = new Color(0.75f, 0.75f, 0.82f), lightRays = 0.09f,
            },
            new LevelData
            {
                name = "The Abyss",
                tip = "It's dark down here and the air goes fast. Stay calm and plan every breath!",
                duration = 80f, quota = 480,
                pearlInterval = 1.1f, maxPearls = 8, pinkChance = 0.34f, blackChance = 0.14f,
                airDrain = 5.4f,
                jellyfish = 4, jellySpeed = 1.2f, followingJellyfish = 2,
                urchins = 4, rollingUrchins = 2,
                eelDens = new[] { new EelSpot(false, 2.1f), new EelSpot(true, 0.2f), new EelSpot(false, -1.6f) },
                eelRestMin = 3.2f, eelRestMax = 6f,
                vents = new[] { -0.35f, 0.45f }, ventsFlicker = true,
                waterTop = new Color(0.07f, 0.16f, 0.32f), waterBottom = new Color(0.02f, 0.04f, 0.12f),
                sandTint = new Color(0.55f, 0.55f, 0.65f), lightRays = 0.04f,
            },
        };
    }
}

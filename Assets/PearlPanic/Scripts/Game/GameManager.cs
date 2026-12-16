using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PearlPanic
{
    /// <summary>
    /// Runs the game loop: five timed dives, each with a pearl quota.
    /// Dive intro -> play (collect pearls, manage air, dodge hazards) -> dive result -> next dive,
    /// ending in Victory (all 5 dives cleared) or Game Over (all hearts lost).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int MaxLives = 3;
        const float MaxAir = 100f;
        const float VentRefill = 45f;
        const float ComboWindow = 2.2f;
        const float IntroTime = 3.4f;
        const float ResultTime = 3.4f;

        enum State { Intro, Playing, DiveOver, Paused, GameOver, Victory }

        State state = State.Intro;
        State stateBeforePause;
        public bool IsPlaying => state == State.Playing;

        [Header("Scene objects (filled in by Pearl Panic > Rebuild Scenes)")]
        public Player player;
        [SerializeField] GameHUD hud;
        [SerializeField] OceanBackdrop backdrop;
        [SerializeField] DiveLayout[] dives = new DiveLayout[0];
        [SerializeField] Transform pearlRoot;

        [Header("Pearl prefabs")]
        [SerializeField] Pearl whitePearlPrefab;
        [SerializeField] Pearl pinkPearlPrefab;
        [SerializeField] Pearl blackPearlPrefab;

        readonly List<Pearl> pearls = new List<Pearl>();
        readonly List<Hazard> hazards = new List<Hazard>();
        readonly List<AirVent> vents = new List<AirVent>();

        int levelIndex;
        int lives;
        int score;
        int levelStartScore;
        int levelPoints;
        float timeLeft;
        float air;
        float pearlTimer;
        float comboTimer;
        int comboCount;
        float lowAirBeep;
        float ventSound;
        float quotaBannerTimer;
        bool quotaMet;
        int lastTick;

        // stats for the end screens / playtesting
        float playTime;
        int whiteCount, pinkCount, blackCount, heartsLost, divesRetried;

        LevelData Level => LevelData.All[levelIndex];

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            GameAssets.EnsureLoaded();
            Sfx.Ensure();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            Arena.SetupCamera(new Color(0.05f, 0.2f, 0.35f));
            Fx.Ensure();
            BuildMissingPieces();
            UIKit.EnsureEventSystem();
            hud.Bind(Resume, Restart, GoToMenu);
            foreach (DiveLayout d in dives) if (d != null) d.gameObject.SetActive(false);
            Sfx.Music(true);
            NewGame();
        }

        /// <summary>
        /// Everything normally comes from the scene (see PearlPanicSceneBuilder). Anything missing
        /// is built here instead, so the game still runs from an empty scene.
        /// </summary>
        void BuildMissingPieces()
        {
            if (backdrop == null) backdrop = OceanBackdrop.Create();
            if (player == null)
            {
                player = Player.Create(null);
                player.transform.position = new Vector3(Arena.MinX + 2f, 0.3f, 0f);
            }
            if (hud == null) hud = GameHUD.Create();
            if (pearlRoot == null) pearlRoot = new GameObject("Pearls").transform;

            if (dives == null || dives.Length < LevelData.All.Length)
            {
                var root = new GameObject("Dives").transform;
                dives = new DiveLayout[LevelData.All.Length];
                for (int i = 0; i < dives.Length; i++) dives[i] = DiveLayout.Build(root, i);
            }
        }

        /// <summary>Called by the editor scene builder to hook up scene objects and prefabs.</summary>
        public void Assign(Player player, GameHUD hud, OceanBackdrop backdrop, DiveLayout[] dives, Transform pearlRoot,
            Pearl white, Pearl pink, Pearl black)
        {
            this.player = player; this.hud = hud; this.backdrop = backdrop; this.dives = dives;
            this.pearlRoot = pearlRoot;
            whitePearlPrefab = white; pinkPearlPrefab = pink; blackPearlPrefab = black;
        }

        void NewGame()
        {
            Time.timeScale = 1f;
            hud.HideAllPanels();
            hud.HideBanner();
            score = 0;
            lives = MaxLives;
            playTime = 0f;
            whiteCount = pinkCount = blackCount = heartsLost = divesRetried = 0;
            Sfx.MusicPitch(1f);
            Sfx.Music(true);
            StartLevel(0);
        }

        void StartLevel(int index)
        {
            StopAllCoroutines();
            StartCoroutine(LevelIntro(index));
        }

        IEnumerator LevelIntro(int index)
        {
            levelIndex = index;
            BuildLevel();
            levelStartScore = score;
            levelPoints = 0;
            timeLeft = Level.duration;
            air = MaxAir;
            comboCount = 0;
            comboTimer = 0f;
            quotaMet = false;
            quotaBannerTimer = 0f;
            lastTick = -1;
            pearlTimer = 0.5f;
            player.ResetTo(new Vector2(Arena.MinX + 2f, 0.3f));

            state = State.Intro;
            hud.SetLevel(levelIndex, LevelData.All.Length, Level.name);
            hud.ShowBanner($"DIVE {levelIndex + 1}: {Level.name.ToUpper()}",
                $"Quota: <color=#FFD75C>{Level.quota} points</color> in {Level.duration:0} seconds\n<size=30>{Level.tip}</size>",
                UIKit.Gold);
            Sfx.Play("quota", 0.6f);
            yield return new WaitForSeconds(IntroTime);

            hud.ShowBanner("GO!", "", UIKit.Aqua);
            Sfx.Play("click");
            state = State.Playing;
            yield return new WaitForSeconds(0.7f);
            if (state == State.Playing && quotaBannerTimer <= 0f) hud.HideBanner();
        }

        void BuildLevel()
        {
            Fx.Clear();
            foreach (Pearl p in pearls) if (p != null) Destroy(p.gameObject);
            pearls.Clear();

            LevelData L = Level;
            backdrop.ApplyTheme(L.waterTop, L.waterBottom, L.lightRays, L.sandTint);

            for (int i = 0; i < dives.Length; i++)
                if (dives[i] != null && i != levelIndex) dives[i].gameObject.SetActive(false);
            dives[levelIndex].Activate(hazards, vents);
        }

        // ------------------------------------------------------------------ main loop

        void Update()
        {
            if (GameInput.MutePressed()) Sfx.Muted = !Sfx.Muted;

            if (GameInput.PausePressed())
            {
                if (state == State.Playing || state == State.Intro) Pause();
                else if (state == State.Paused)
                {
                    if (hud.HowToOpen) hud.HideHowTo();
                    else Resume();
                }
            }

            if (state == State.Paused || state == State.GameOver || state == State.Victory) return;

            float dt = Time.deltaTime;
            bool dashed = player.Tick(state == State.Playing, dt);

            if (state != State.Playing)
            {
                TickPearls(dt, false);
                RefreshHud();
                return;
            }

            playTime += dt;
            timeLeft -= dt;
            if (timeLeft <= 5.5f && timeLeft > 0f)
            {
                int s = Mathf.CeilToInt(timeLeft);
                if (s != lastTick) { lastTick = s; Sfx.Play("tick", 0.8f); }
            }
            Sfx.MusicPitch(timeLeft <= 10f ? 1.08f : 1f);

            UpdateAir(dt, dashed);
            if (state != State.Playing) return; // ran out of air on the last heart

            pearlTimer -= dt;
            if (pearlTimer <= 0f)
            {
                pearlTimer = Level.pearlInterval * Random.Range(0.75f, 1.25f);
                if (pearls.Count < Level.maxPearls) SpawnPearl();
            }
            TickPearls(dt, true);

            if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) comboCount = 0;
            }

            if (quotaBannerTimer > 0f)
            {
                quotaBannerTimer -= dt;
                if (quotaBannerTimer <= 0f) hud.HideBanner();
            }

            if (!player.IsInvulnerable)
            {
                foreach (Hazard h in hazards)
                {
                    if (h != null && h.Hits(player.Position, Player.Radius))
                    {
                        LoseHeart("OUCH!", (h is EelDen) ? player.Position + Vector2.down : h.Center);
                        break;
                    }
                }
            }

            if (state == State.Playing && timeLeft <= 0f)
            {
                timeLeft = 0f;
                StartCoroutine(DiveOver());
            }

            RefreshHud();
        }

        void UpdateAir(float dt, bool dashed)
        {
            if (dashed) air -= Player.DashAirCost;

            bool inVent = false;
            foreach (AirVent v in vents) if (v != null && v.Contains(player.Position)) inVent = true;

            if (inVent)
            {
                air += VentRefill * dt;
                ventSound -= dt;
                if (ventSound <= 0f && air < MaxAir) { ventSound = 0.16f; Sfx.Play("air", 0.5f); }
            }
            else air -= Level.airDrain * dt;
            air = Mathf.Clamp(air, 0f, MaxAir);

            if (air < 25f && !inVent)
            {
                lowAirBeep -= dt;
                if (lowAirBeep <= 0f) { lowAirBeep = air < 12f ? 0.45f : 0.9f; Sfx.Play("low", 0.7f); }
            }

            if (air <= 0f)
            {
                air = MaxAir;
                LoseHeart("OUT OF AIR!", (Vector2)player.Position + Vector2.down);
            }
        }

        void RefreshHud()
        {
            hud.SetHearts(lives);
            hud.SetTimer(timeLeft);
            hud.SetScore(score);
            hud.SetAir(air / MaxAir);
            hud.SetDash(player.DashReady);
            hud.SetQuota(levelPoints, Level.quota);
            hud.SetCombo(ComboMultiplier, comboTimer / ComboWindow);
        }

        // ------------------------------------------------------------------ pearls

        int ComboMultiplier => comboCount >= 6 ? 3 : comboCount >= 3 ? 2 : 1;

        void SpawnPearl()
        {
            LevelData L = Level;
            float r = Random.value;
            PearlType type = r < L.blackChance ? PearlType.Black : r < L.blackChance + L.pinkChance ? PearlType.Pink : PearlType.White;

            Vector2 pos = Vector2.zero;
            for (int tries = 0; tries < 30; tries++)
            {
                pos = Arena.RandomPoint(0.5f, Arena.FloorY + 0.7f, Arena.TopY - 0.5f);
                if (IsGoodPearlSpot(pos)) break;
            }
            Pearl prefab = type == PearlType.Black ? blackPearlPrefab : type == PearlType.Pink ? pinkPearlPrefab : whitePearlPrefab;
            pearls.Add(Pearl.Spawn(prefab, type, pearlRoot, pos));
        }

        bool IsGoodPearlSpot(Vector2 pos)
        {
            if (Vector2.Distance(pos, player.Position) < 2f) return false;
            foreach (Pearl p in pearls) if (p != null && Vector2.Distance(pos, p.transform.position) < 1.2f) return false;
            foreach (Hazard h in hazards) if (h != null && Vector2.Distance(pos, h.Center) < h.KeepAway) return false;
            return true;
        }

        void TickPearls(float dt, bool canCollect)
        {
            for (int i = pearls.Count - 1; i >= 0; i--)
            {
                Pearl p = pearls[i];
                if (p == null) { pearls.RemoveAt(i); continue; }
                if (!p.Tick(dt))
                {
                    Fx.Burst(p.transform.position, new Color(1f, 1f, 1f, 0.5f), 5, 1.5f, 0.06f, 0f);
                    Destroy(p.gameObject);
                    pearls.RemoveAt(i);
                    continue;
                }
                if (canCollect && Vector2.Distance(p.transform.position, player.Position) < Player.Radius + Pearl.Radius)
                {
                    Collect(p);
                    Destroy(p.gameObject);
                    pearls.RemoveAt(i);
                }
            }
        }

        void Collect(Pearl p)
        {
            comboCount = comboTimer > 0f ? comboCount + 1 : 1;
            comboTimer = ComboWindow;
            int mult = ComboMultiplier;
            int points = p.value * mult;
            score += points;
            levelPoints += points;

            switch (p.type)
            {
                case PearlType.Pink: pinkCount++; Sfx.Play("pearlPink"); break;
                case PearlType.Black: blackCount++; Sfx.Play("pearlBlack"); Fx.Shake(0.05f, 0.15f); break;
                default: whiteCount++; Sfx.Play("pearl"); break;
            }

            Vector2 at = p.transform.position;
            Fx.Burst(at, p.BurstColor, p.type == PearlType.Black ? 18 : 12, 4f, 0.09f, -1f);
            Fx.Burst(at, UIKit.Gold, 4, 2.5f, 0.07f, -1f);
            string text = mult > 1 ? $"+{points} x{mult}" : $"+{points}";
            hud.Popup(text, at, p.type == PearlType.White ? Color.white : p.BurstColor);

            if (!quotaMet && levelPoints >= Level.quota)
            {
                quotaMet = true;
                Sfx.Play("quota");
                hud.ShowBanner("QUOTA MET!", "Keep collecting pearls for a higher score!", UIKit.Gold);
                quotaBannerTimer = 2f;
            }
        }

        // ------------------------------------------------------------------ damage, results

        void LoseHeart(string reason, Vector2 from)
        {
            lives--;
            heartsLost++;
            comboCount = 0;
            comboTimer = 0f;
            Sfx.Play("hurt");
            Fx.Shake(0.3f, 0.35f);
            Fx.Burst(player.Position, UIKit.Danger, 16, 5f, 0.1f, -2f);
            hud.Popup(reason, player.Position, UIKit.Danger);

            if (lives <= 0)
            {
                lives = 0;
                GameOver();
                return;
            }
            player.Hurt(from);
        }

        IEnumerator DiveOver()
        {
            state = State.DiveOver;
            quotaBannerTimer = 0f;
            Sfx.MusicPitch(1f);
            bool last = levelIndex == LevelData.All.Length - 1;

            if (levelPoints >= Level.quota)
            {
                int bonus = 100 * (levelIndex + 1);
                score += bonus;
                string heart = "";
                if (lives < MaxLives && !last) { lives++; heart = "\n<color=#FF6B78>+1 heart restored</color>"; }
                Sfx.Play("clear");
                hud.ShowBanner("DIVE COMPLETE!",
                    $"You collected {levelPoints} points (quota {Level.quota})\nDive bonus <color=#FFD75C>+{bonus}</color>{heart}",
                    UIKit.Gold);
                RefreshHud();
                yield return new WaitForSeconds(ResultTime);
                hud.HideBanner();
                if (last) Victory();
                else StartLevel(levelIndex + 1);
            }
            else
            {
                lives--;
                heartsLost++;
                score = levelStartScore;
                Sfx.Play("lose");
                Fx.Shake(0.2f, 0.3f);
                bool dead = lives <= 0;
                hud.ShowBanner("QUOTA MISSED",
                    $"You needed {Level.quota} points but got {levelPoints}.\n" +
                    (dead ? "That was your last heart..." : "<color=#FF6B78>-1 heart</color>. Take a breath and try this dive again!"),
                    UIKit.Danger);
                RefreshHud();
                yield return new WaitForSeconds(ResultTime);
                hud.HideBanner();
                if (dead) { lives = 0; GameOver(); }
                else { divesRetried++; StartLevel(levelIndex); }
            }
        }

        void GameOver()
        {
            StopAllCoroutines();
            state = State.GameOver;
            hud.HideBanner();
            RefreshHud();
            player.SetVisible(false);
            Fx.Bubbles(player.Position, 20, 0.5f, 0.4f);
            Sfx.Play("gameover");
            Sfx.MusicPitch(0.85f);
            bool best = SaveData.SubmitScore(score);
            hud.ShowGameOver(
                $"Final score: <color=#FFD75C>{score:N0}</color>{(best ? "  <color=#7FE3FF>NEW BEST!</color>" : "")}\n" +
                $"Reached dive {levelIndex + 1} of {LevelData.All.Length}: {Level.name}\n" +
                $"Best score: {SaveData.BestScore:N0}     Time played: {FormatTime(playTime)}");
        }

        void Victory()
        {
            StopAllCoroutines();
            int heartBonus = lives * 250;
            score += heartBonus;
            state = State.Victory;
            RefreshHud();
            Sfx.Play("clear");
            Fx.Burst(player.Position, UIKit.Gold, 40, 6f, 0.12f, -1f);
            bool best = SaveData.SubmitScore(score);
            hud.ShowVictory(best ? "NEW BEST SCORE!" : "ALL DIVES COMPLETE!",
                $"Pip made it through all {LevelData.All.Length} dives!\n\n" +
                $"Pearls: {whiteCount} white, {pinkCount} pink, {blackCount} black\n" +
                $"Hearts left: {lives}  (bonus +{heartBonus})     Dives retried: {divesRetried}\n" +
                $"Time played: {FormatTime(playTime)}\n\n" +
                $"<size=46><color=#FFD75C>Final score: {score:N0}</color></size>\nBest: {SaveData.BestScore:N0}");
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ menu actions

        void Pause()
        {
            stateBeforePause = state;
            state = State.Paused;
            Time.timeScale = 0f;
            hud.ShowPause(true);
        }

        void Resume()
        {
            if (state != State.Paused) return;
            Time.timeScale = 1f;
            state = stateBeforePause;
            hud.ShowPause(false);
        }

        void Restart()
        {
            StopAllCoroutines();
            player.SetVisible(true);
            NewGame();
        }

        void GoToMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(SceneNames.Menu)) SceneManager.LoadScene(SceneNames.Menu);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

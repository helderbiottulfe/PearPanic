using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PearlPanic
{
    
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene objects (filled in by Pearl Panic > Rebuild Scenes)")]
        [SerializeField] Canvas menuCanvas;
        [SerializeField] OceanBackdrop backdrop;
        [SerializeField] Transform decor;
        [SerializeField] SpriteRenderer pipSprite;
        [SerializeField] List<Pearl> pearls = new List<Pearl>();
        [SerializeField] GameObject mainPanel, howToPanel, creditsPanel;
        [SerializeField] Button playButton, howToButton, creditsButton, quitButton, howToBack, creditsBack;
        [SerializeField] RectTransform title;
        [SerializeField] Text bestText;

        void Awake()
        {
            Time.timeScale = 1f;
            GameAssets.EnsureLoaded();
            Sfx.Ensure();
        }

        void Start()
        {
            Arena.SetupCamera(new Color(0.05f, 0.25f, 0.4f));
            Fx.Ensure();
            if (mainPanel == null) BuildScene(); // running from an empty scene
            UIKit.EnsureEventSystem();

            LevelData first = LevelData.All[0];
            backdrop.ApplyTheme(first.waterTop, first.waterBottom, first.lightRays, first.sandTint);

            playButton.onClick.AddListener(Play);
            howToButton.onClick.AddListener(ShowHowTo);
            creditsButton.onClick.AddListener(ShowCredits);
            quitButton.onClick.AddListener(Quit);
            howToBack.onClick.AddListener(BackToMain);
            creditsBack.onClick.AddListener(BackToMain);
            bestText.text = $"BEST SCORE  {SaveData.BestScore:N0}";
            BackToMain();

            Sfx.Music(true, true);
            Sfx.MusicPitch(1f);
        }

        // ---------- building (editor scene builder + fallback)

        /// <summary>Creates every menu object. Called by the editor scene builder (and at runtime if the scene is empty).</summary>
        public void BuildScene()
        {
            GameAssets.EnsureLoaded();
            backdrop = OceanBackdrop.Create();
            LevelData first = LevelData.All[0];
            backdrop.ApplyTheme(first.waterTop, first.waterBottom, first.lightRays, first.sandTint);
            BuildDecor();
            BuildUI();
        }

        void BuildDecor()
        {
            decor = new GameObject("Menu Decor").transform;
            pipSprite = GameAssets.MakeSprite("Pip", GameAssets.Pip, decor, 20);
            pipSprite.transform.localScale = Vector3.one * 2f;
            pipSprite.transform.position = new Vector3(0f, -2.3f, 0f);

            float hw = Arena.HalfWidth;
            AirVent.Create(decor, -hw + 2.2f, false);
            SeaUrchin.Create(decor, hw - 2.5f, false, 0f);
            SeaUrchin.Create(decor, -hw + 4.3f, false, 0f);
            Jellyfish.Create(decor, new Vector2(hw - 2.2f, 1.2f), 0.5f, false);
            Jellyfish.Create(decor, new Vector2(-hw + 2.5f, 2.2f), 0.5f, false);

            pearls.Clear();
            pearls.Add(Pearl.Create(decor, PearlType.White, new Vector2(-hw + 3.6f, -1.6f)));
            pearls.Add(Pearl.Create(decor, PearlType.Pink, new Vector2(hw - 3.4f, -0.6f)));
            pearls.Add(Pearl.Create(decor, PearlType.Black, new Vector2(hw - 1.5f, -2.3f)));
            pearls.Add(Pearl.Create(decor, PearlType.White, new Vector2(-hw + 1.4f, 0.2f)));
            foreach (Pearl p in pearls) p.NeverFade();
        }

        void BuildUI()
        {
            menuCanvas = UIKit.CreateCanvas("Menu Canvas", 10);
            Transform root = menuCanvas.transform;

            mainPanel = UIKit.Node("Main Panel", root).gameObject;
            UIKit.Stretch((RectTransform)mainPanel.transform);
            Transform m = mainPanel.transform;

            title = UIKit.Node("Title", m);
            UIKit.Place(title, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1400f, 200f));
            Text t = UIKit.MakeLabel(title, "PEARL PANIC", 170, UIKit.Gold);
            UIKit.Stretch(t.rectTransform);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = UIKit.Ink; o.effectDistance = new Vector2(6f, -6f);

            Text sub = UIKit.MakeLabel(m, "Dive deep. Grab the pearls. Don't panic!", 42, Color.white);
            sub.gameObject.name = "Subtitle";
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(1400f, 60f));

            Vector2 size = new Vector2(500f, 96f);
            playButton = AddButton(m, "PLAY", size, 0);
            howToButton = AddButton(m, "HOW TO PLAY", size, 1);
            creditsButton = AddButton(m, "CREDITS", size, 2);
            quitButton = AddButton(m, "QUIT", size, 3);

            bestText = UIKit.MakeLabel(m, "BEST SCORE  0", 36, UIKit.Aqua);
            bestText.gameObject.name = "Best Score";
            UIKit.Place(bestText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(800f, 50f));

            Text footer = UIKit.MakeLabel(m, "Helder Biottulfe  ·  77750        Keyboard, mouse or gamepad   ·   M to mute", 26,
                new Color(1f, 1f, 1f, 0.75f));
            footer.gameObject.name = "Footer";
            UIKit.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1600f, 40f));

            howToPanel = HowToPlayPanel.Build(root, null, out howToBack);
            BuildCredits(root);
        }

        Button AddButton(Transform parent, string label, Vector2 size, int slot)
        {
            Button b = UIKit.MakeButton(parent, label, null, size, 44);
            UIKit.Place((RectTransform)b.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f - slot * 115f), size);
            return b;
        }

        void BuildCredits(Transform root)
        {
            Image dim = UIKit.MakePanel(root, "Credits", new Color(0f, 0.02f, 0.06f, 0.7f), false);
            UIKit.Stretch(dim.rectTransform);
            Image panel = UIKit.MakePanel(dim.transform, "Panel", UIKit.PanelColor, true, true);
            UIKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 680f));

            Text heading = UIKit.MakeLabel(panel.transform, "CREDITS", 64, UIKit.Gold);
            UIKit.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 80f));

            Text body = UIKit.MakeLabel(panel.transform,
                "<b>PEARL PANIC</b>\n\n" +
                "Created by <color=#FFD75C>Helder Biottulfe</color>\nStudent number 77750\n\n" +
                "Character, pearl, hazard and vent sprites drawn by the student.\n" +
                "Music: \"Monkeys Spinning Monkeys\" and \"Sneaky Snitch\"\n" +
                "Kevin MacLeod (incompetech.com)\n" +
                "Licensed under Creative Commons: By Attribution 4.0\n" +
                "https://creativecommons.org/licenses/by/4.0/\n" +
                "Sound effects from Pixabay (pixabay.com).\n" +
                "Built with Unity 6.6.",
                26, Color.white);
            UIKit.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1000f, 440f));

            creditsBack = UIKit.MakeButton(panel.transform, "BACK", null, new Vector2(320f, 84f));
            UIKit.Place((RectTransform)creditsBack.transform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(320f, 84f));

            creditsPanel = dim.gameObject;
            creditsPanel.SetActive(false);
        }

        // ---------- actions

        void Play()
        {
            if (Application.CanStreamedLevelBeLoaded(SceneNames.Game))
            {
                SceneManager.LoadScene(SceneNames.Game);
                return;
            }
            // Fallback if the Game scene is not in Build Settings: run the game in this scene.
            Debug.LogWarning("[Pearl Panic] 'Game' scene not in Build Settings; starting the game in the current scene.");
            Destroy(menuCanvas.gameObject);
            Destroy(decor.gameObject);
            Destroy(backdrop.gameObject);
            Fx.Clear();
            new GameObject("Game Manager").AddComponent<GameManager>();
            Destroy(gameObject);
        }

        void ShowHowTo()
        {
            mainPanel.SetActive(false);
            howToPanel.SetActive(true);
            UIKit.Select(howToBack.gameObject);
        }

        void ShowCredits()
        {
            mainPanel.SetActive(false);
            creditsPanel.SetActive(true);
            UIKit.Select(creditsBack.gameObject);
        }

        void BackToMain()
        {
            howToPanel.SetActive(false);
            creditsPanel.SetActive(false);
            mainPanel.SetActive(true);
            UIKit.Select(playButton.gameObject);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // -------------- animation

        void Update()
        {
            if (GameInput.MutePressed()) Sfx.Muted = !Sfx.Muted;
            if (GameInput.PausePressed() && !mainPanel.activeSelf) BackToMain();

            float t = Time.time;
            if (pipSprite != null)
            {
                // Pip swims a lazy figure-eight in the lower half of the screen
                Transform pip = pipSprite.transform;
                Vector3 prev = pip.position;
                pip.position = new Vector3(Mathf.Sin(t * 0.35f) * 6.2f, -2.3f + Mathf.Sin(t * 0.7f) * 0.6f, 0f);
                float dx = pip.position.x - prev.x;
                if (Mathf.Abs(dx) > 0.0005f) pipSprite.flipX = dx < 0f;
                pip.rotation = Quaternion.Euler(0, 0, Mathf.Cos(t * 0.9f) * 12f * (pipSprite.flipX ? -1f : 1f));
                if (Random.value < Time.deltaTime * 1.5f) Fx.Bubbles(pip.position + new Vector3(pipSprite.flipX ? -0.4f : 0.4f, 0.6f, 0f), 1, 0.05f, 0.3f);
            }
            for (int i = 0; i < pearls.Count; i++) if (pearls[i] != null) pearls[i].Tick(Time.deltaTime);

            if (title != null) title.localScale = Vector3.one * (1f + Mathf.Sin(t * 1.6f) * 0.02f);
        }
    }
}

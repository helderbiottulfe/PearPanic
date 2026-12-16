using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PearlPanic
{
    /// <summary>In-game interface: hearts, timer, score, air and quota bars, banners, score pop-ups and end screens.</summary>
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] List<Image> hearts = new List<Image>();
        [SerializeField] Text levelText, timerText, scoreText, quotaText, comboText, airLabel;
        [SerializeField] Bar airBar, quotaBar, dashBar;
        [SerializeField] Image quotaFill, airFill;

        [SerializeField] RectTransform banner;
        [SerializeField] Text bannerTitle, bannerSub;

        [SerializeField] GameObject pausePanel, howToPanel, gameOverPanel, victoryPanel;
        [SerializeField] Button resumeButton, pauseHowToButton, pauseRestartButton, pauseMenuButton, howToBack;
        [SerializeField] Button gameOverRetry, gameOverMenu, victoryAgain, victoryMenu;
        [SerializeField] Text gameOverStats, victoryStats, victoryTitle;
        [SerializeField] RectTransform popupLayer;

        float bannerAge = 99f;

        class PopupItem { public RectTransform rt; public Text text; public Vector3 world; public float age; }
        readonly List<PopupItem> popups = new List<PopupItem>();
        readonly Stack<PopupItem> popupPool = new Stack<PopupItem>();

        /// <summary>Builds the whole HUD (used by the scene builder, or at runtime if the scene has no HUD).</summary>
        public static GameHUD Create()
        {
            var hud = new GameObject("HUD").AddComponent<GameHUD>();
            hud.Build();
            return hud;
        }

        /// <summary>Hooks the HUD's buttons up to the game. Called by GameManager when the game starts.</summary>
        public void Bind(UnityAction resume, UnityAction restart, UnityAction menu)
        {
            resumeButton.onClick.AddListener(resume);
            pauseHowToButton.onClick.AddListener(ShowHowTo);
            pauseRestartButton.onClick.AddListener(restart);
            pauseMenuButton.onClick.AddListener(menu);
            howToBack.onClick.AddListener(HideHowTo);
            gameOverRetry.onClick.AddListener(restart);
            gameOverMenu.onClick.AddListener(menu);
            victoryAgain.onClick.AddListener(restart);
            victoryMenu.onClick.AddListener(menu);
            HideAllPanels();
            HideBanner();
        }

        void Build()
        {
            canvas = UIKit.CreateCanvas("HUD Canvas", 10);
            canvas.gameObject.name = "HUD Canvas";
            canvas.transform.SetParent(transform, false);
            Transform root = canvas.transform;

            popupLayer = UIKit.Node("Popups", root);
            UIKit.Stretch(popupLayer);

            // ---------------- top bar
            Image bar = UIKit.MakePanel(root, "Top Bar", new Color(0.02f, 0.07f, 0.14f, 0.7f), false);
            RectTransform brt = bar.rectTransform;
            brt.anchorMin = new Vector2(0f, 1f); brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(0f, 92f);

            for (int i = 0; i < 3; i++)
            {
                Image h = UIKit.MakeIcon(bar.transform, GameAssets.Circle, new Vector2(52f, 52f)); // one Circle per life
                h.color = UIKit.Danger;
                UIKit.Place(h.rectTransform, new Vector2(0f, 0.5f), new Vector2(28f + i * 66f, 0f), new Vector2(52f, 52f));
                hearts.Add(h);
            }

            levelText = UIKit.MakeLabel(bar.transform, "", 34, Color.white, TextAnchor.MiddleLeft);
            UIKit.Place(levelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(260f, 0f), new Vector2(560f, 60f));

            timerText = UIKit.MakeLabel(bar.transform, "0:00", 60, Color.white);
            UIKit.Place(timerText.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 80f));

            scoreText = UIKit.MakeLabel(bar.transform, "SCORE 0", 40, UIKit.Gold, TextAnchor.MiddleRight);
            UIKit.Place(scoreText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(520f, 60f));

            // ---------------- second row: air (left) and quota (right)
            airLabel = UIKit.MakeLabel(root, "AIR", 30, UIKit.Aqua, TextAnchor.MiddleLeft);
            UIKit.Place(airLabel.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -100f), new Vector2(80f, 40f));
            airBar = UIKit.MakeBar(root, "Air Bar", new Vector2(420f, 36f), UIKit.Aqua);
            UIKit.Place((RectTransform)airBar.transform, new Vector2(0f, 1f), new Vector2(110f, -102f), new Vector2(420f, 36f));
            airFill = airBar.fill;

            Text dashLabel = UIKit.MakeLabel(root, "DASH", 22, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft);
            UIKit.Place(dashLabel.rectTransform, new Vector2(0f, 1f), new Vector2(550f, -104f), new Vector2(80f, 30f));
            dashBar = UIKit.MakeBar(root, "Dash Bar", new Vector2(120f, 24f), new Color(1f, 0.75f, 0.35f));
            UIKit.Place((RectTransform)dashBar.transform, new Vector2(0f, 1f), new Vector2(630f, -107f), new Vector2(120f, 24f));

            quotaText = UIKit.MakeLabel(root, "QUOTA 0 / 0", 30, Color.white, TextAnchor.MiddleRight);
            UIKit.Place(quotaText.rectTransform, new Vector2(1f, 1f), new Vector2(-470f, -100f), new Vector2(360f, 40f));
            quotaBar = UIKit.MakeBar(root, "Quota Bar", new Vector2(420f, 36f), UIKit.Pink);
            UIKit.Place((RectTransform)quotaBar.transform, new Vector2(1f, 1f), new Vector2(-30f, -102f), new Vector2(420f, 36f));
            quotaFill = quotaBar.fill;

            comboText = UIKit.MakeLabel(root, "", 34, UIKit.Gold, TextAnchor.MiddleRight);
            UIKit.Place(comboText.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -146f), new Vector2(400f, 44f));

            // ---------------- centre banner
            banner = UIKit.Node("Banner", root);
            UIKit.Place(banner, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1400f, 300f));
            banner.pivot = new Vector2(0.5f, 0.5f);
            bannerTitle = UIKit.MakeLabel(banner, "", 96, UIKit.Gold);
            UIKit.Place(bannerTitle.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1400f, 130f));
            bannerTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            var ol = bannerTitle.gameObject.AddComponent<Outline>();
            ol.effectColor = UIKit.Ink; ol.effectDistance = new Vector2(4f, -4f);
            bannerSub = UIKit.MakeLabel(banner, "", 38, Color.white);
            UIKit.Place(bannerSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(1200f, 150f));
            bannerSub.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.gameObject.SetActive(false);

            // ---------------- pause menu
            pausePanel = MakeEndPanel(root, "PAUSED", out Text _, out Transform pp, 640f);
            resumeButton = AddMenuButton(pp, "RESUME", 0);
            pauseHowToButton = AddMenuButton(pp, "HOW TO PLAY", 1);
            pauseRestartButton = AddMenuButton(pp, "RESTART", 2);
            pauseMenuButton = AddMenuButton(pp, "MAIN MENU", 3);

            howToPanel = HowToPlayPanel.Build(root, null, out howToBack);

            // ---------------- game over
            gameOverPanel = MakeEndPanel(root, "GAME OVER", out Text goTitle, out Transform gp, 700f);
            goTitle.color = UIKit.Danger;
            gameOverStats = UIKit.MakeLabel(gp, "", 34, Color.white);
            UIKit.Place(gameOverStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(900f, 220f));
            gameOverStats.rectTransform.pivot = new Vector2(0.5f, 1f);
            gameOverRetry = AddMenuButton(gp, "TRY AGAIN", 2.6f);
            gameOverMenu = AddMenuButton(gp, "MAIN MENU", 3.6f);

            // ---------------- victory
            victoryPanel = MakeEndPanel(root, "ALL DIVES COMPLETE!", out victoryTitle, out Transform vp, 850f);
            victoryStats = UIKit.MakeLabel(vp, "", 32, Color.white);
            UIKit.Place(victoryStats.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(900f, 360f));
            victoryStats.rectTransform.pivot = new Vector2(0.5f, 1f);
            victoryAgain = AddMenuButton(vp, "PLAY AGAIN", 4.1f);
            victoryMenu = AddMenuButton(vp, "MAIN MENU", 5.1f);
        }

        GameObject MakeEndPanel(Transform root, string title, out Text titleText, out Transform body, float height)
        {
            Image dim = UIKit.MakePanel(root, title + " Screen", new Color(0f, 0.02f, 0.06f, 0.65f), false);
            UIKit.Stretch(dim.rectTransform);
            Image panel = UIKit.MakePanel(dim.transform, "Panel", UIKit.PanelColor, true, true);
            UIKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, height));
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            titleText = UIKit.MakeLabel(panel.transform, title, 72, UIKit.Gold);
            UIKit.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(960f, 90f));
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            body = panel.transform;
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        Button AddMenuButton(Transform panel, string label, float slot)
        {
            Button b = UIKit.MakeButton(panel, label, null, new Vector2(460f, 90f));
            var rt = (RectTransform)b.transform;
            UIKit.Place(rt, new Vector2(0.5f, 1f), new Vector2(0f, -150f - slot * 110f), new Vector2(460f, 90f));
            rt.pivot = new Vector2(0.5f, 1f);
            return b;
        }

        // ------------------------------------------------------------------ live values

        public void SetHearts(int lives)
        {
            for (int i = 0; i < hearts.Count; i++) hearts[i].color = i < lives ? UIKit.Danger : new Color(0.15f, 0.2f, 0.3f, 1f);
        }

        public void SetLevel(int index, int count, string name) => levelText.text = $"DIVE {index + 1}/{count}  <color=#7FE3FF>{name}</color>";

        public void SetTimer(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            timerText.text = $"{s / 60}:{s % 60:00}";
            bool urgent = seconds <= 10f && seconds > 0f;
            timerText.color = urgent ? Color.Lerp(Color.white, UIKit.Danger, Mathf.PingPong(Time.time * 3f, 1f)) : Color.white;
            timerText.rectTransform.localScale = Vector3.one * (urgent ? 1f + Mathf.PingPong(Time.time * 2f, 0.1f) : 1f);
        }

        public void SetScore(int score) => scoreText.text = $"SCORE {score:N0}";

        public void SetAir(float air01)
        {
            airBar.Set(air01);
            bool low = air01 < 0.25f;
            Color c = low ? Color.Lerp(UIKit.Danger, Color.white, Mathf.PingPong(Time.time * 4f, 1f)) : UIKit.Aqua;
            airFill.color = c;
            airLabel.color = low ? UIKit.Danger : UIKit.Aqua;
        }

        public void SetDash(float ready01) => dashBar.Set(ready01);

        public void SetQuota(int points, int quota)
        {
            quotaBar.Set(quota > 0 ? points / (float)quota : 1f);
            bool met = points >= quota;
            quotaFill.color = met ? UIKit.Gold : UIKit.Pink;
            quotaText.text = met ? $"<color=#FFD75C>QUOTA MET</color> {points} / {quota}" : $"QUOTA {points} / {quota}";
        }

        public void SetCombo(int multiplier, float timeLeft01)
        {
            comboText.text = multiplier > 1 ? $"COMBO x{multiplier}" : "";
            comboText.color = new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, Mathf.Clamp01(timeLeft01 * 2f));
        }

        // ------------------------------------------------------------------ banner & popups

        public void ShowBanner(string title, string sub, Color color)
        {
            banner.gameObject.SetActive(true);
            bannerTitle.text = title;
            bannerTitle.color = color;
            bannerSub.text = sub;
            bannerAge = 0f;
        }

        public void HideBanner() => banner.gameObject.SetActive(false);

        public void Popup(string text, Vector3 world, Color color)
        {
            PopupItem p = popupPool.Count > 0 ? popupPool.Pop() : null;
            if (p == null)
            {
                Text t = UIKit.MakeLabel(popupLayer, "", 40, Color.white);
                t.rectTransform.sizeDelta = new Vector2(400f, 60f);
                p = new PopupItem { rt = t.rectTransform, text = t };
            }
            p.rt.gameObject.SetActive(true);
            p.text.text = text;
            p.text.color = color;
            p.world = world;
            p.age = 0f;
            popups.Add(p);
        }

        void Update()
        {
            if (banner.gameObject.activeSelf)
            {
                bannerAge += Time.unscaledDeltaTime;
                float pop = Mathf.Clamp01(bannerAge / 0.3f);
                float s = pop < 1f ? Mathf.Lerp(0.6f, 1.08f, pop) : 1f + Mathf.Sin(Time.unscaledTime * 2f) * 0.015f;
                banner.localScale = Vector3.one * s;
            }

            Camera cam = Camera.main;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                PopupItem p = popups[i];
                p.age += Time.deltaTime;
                if (p.age > 0.9f || cam == null)
                {
                    p.rt.gameObject.SetActive(false);
                    popups.RemoveAt(i);
                    popupPool.Push(p);
                    continue;
                }
                Vector3 screen = cam.WorldToScreenPoint(p.world + Vector3.up * (0.4f + p.age * 1.2f));
                p.rt.position = screen;
                Color c = p.text.color;
                c.a = Mathf.Clamp01((0.9f - p.age) * 3f);
                p.text.color = c;
                p.rt.localScale = Vector3.one * (p.age < 0.1f ? Mathf.Lerp(0.5f, 1.2f, p.age / 0.1f) : 1f);
            }
        }

        // ------------------------------------------------------------------ panels

        public void ShowPause(bool show)
        {
            pausePanel.SetActive(show);
            howToPanel.SetActive(false);
            if (show) UIKit.Select(resumeButton.gameObject);
        }

        public bool HowToOpen => howToPanel.activeSelf;

        void ShowHowTo()
        {
            pausePanel.SetActive(false);
            howToPanel.SetActive(true);
            UIKit.Select(howToBack.gameObject);
        }

        public void HideHowTo()
        {
            howToPanel.SetActive(false);
            pausePanel.SetActive(true);
            UIKit.Select(resumeButton.gameObject);
        }

        public void ShowGameOver(string stats)
        {
            gameOverStats.text = stats;
            gameOverPanel.SetActive(true);
            UIKit.Select(gameOverRetry.gameObject);
        }

        public void ShowVictory(string title, string stats)
        {
            victoryTitle.text = title;
            victoryStats.text = stats;
            victoryPanel.SetActive(true);
            UIKit.Select(victoryAgain.gameObject);
        }

        public void HideAllPanels()
        {
            pausePanel.SetActive(false);
            howToPanel.SetActive(false);
            gameOverPanel.SetActive(false);
            victoryPanel.SetActive(false);
        }
    }
}

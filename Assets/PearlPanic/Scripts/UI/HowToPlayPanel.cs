using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PearlPanic
{
    /// <summary>The "How to Play" screen, shared by the main menu and the pause menu.</summary>
    public static class HowToPlayPanel
    {
        public static GameObject Build(Transform canvas, UnityAction onBack, out Button backButton)
        {
            // Dim everything behind the panel
            Image dim = UIKit.MakePanel(canvas, "How To Play", new Color(0f, 0.02f, 0.06f, 0.7f), false);
            UIKit.Stretch(dim.rectTransform);

            Image panel = UIKit.MakePanel(dim.transform, "Panel", UIKit.PanelColor, true, true);
            UIKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640f, 940f));
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Transform p = panel.transform;

            Text title = UIKit.MakeLabel(p, "HOW TO PLAY", 64, UIKit.Gold);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 80f));

            // ---------------- left column: goal, air, controls
            float lx = 60f, colW = 720f;
            AddHeading(p, "THE GOAL", new Vector2(lx, -130f), colW);
            AddBody(p,
                "Guide <b>Pip</b> the diver through <b>5 dives</b>. Each dive lasts a set time. " +
                "Collect enough pearl points to meet the <color=#FFD75C>quota</color> before time runs out.\n" +
                "Miss the quota and you lose a heart and retry the dive. Clear all 5 dives to win!\n" +
                "Grab pearls quickly one after another to build a <color=#FFD75C>combo (up to x3)</color>.",
                new Vector2(lx, -180f), colW, 230f);

            AddHeading(p, "AIR", new Vector2(lx, -430f), colW);
            AddBody(p,
                "Pip's air runs low as you swim. Float in the bubbles above an <color=#7FE3FF>Air Vent</color> to refill. " +
                "Running out of air or touching a hazard costs a <color=#FF6B78>heart</color>. Lose all 3 and the game is over.",
                new Vector2(lx, -480f), colW, 150f);

            AddHeading(p, "CONTROLS", new Vector2(lx, -650f), colW);
            AddBody(p,
                "<b>Swim:</b> WASD / Arrow keys / Left stick\n" +
                "<b>Dash:</b> Space or Shift / (A) button  (uses a little air)\n" +
                "<b>Pause:</b> Esc or P / Start        <b>Mute:</b> M",
                new Vector2(lx, -700f), colW, 130f);

            // ---------------- right column: what everything is
            float rx = 860f;
            AddHeading(p, "PEARLS & HELPERS", new Vector2(rx, -130f), 700f);
            AddRow(p, GameAssets.WhitePearl, "<b>White Pearl</b>  10 pts. Common.", new Vector2(rx, -185f));
            AddRow(p, GameAssets.PinkPearl, "<b>Pink Pearl</b>  25 pts. Fades after 10 seconds.", new Vector2(rx, -265f));
            AddRow(p, GameAssets.BlackPearl, "<b>Black Pearl</b>  50 pts. Rare, fades after 6 seconds!", new Vector2(rx, -345f));
            AddRow(p, GameAssets.AirVent, "<b>Air Vent</b>  Refills air. Deep vents switch on and off.", new Vector2(rx, -425f));

            AddHeading(p, "DANGERS", new Vector2(rx, -520f), 700f);
            AddRow(p, GameAssets.Jellyfish, "<b>Jellyfish</b>  Drifts around. Some follow you!", new Vector2(rx, -575f));
            AddRow(p, GameAssets.SeaUrchin, "<b>Sea Urchin</b>  Spiky. Some roll along the seabed.", new Vector2(rx, -655f));
            AddRow(p, GameAssets.EelDen, "<b>Eel Den</b>  Shakes and flashes, then the eel lunges across its row.", new Vector2(rx, -735f));

            backButton = UIKit.MakeButton(p, "BACK", onBack, new Vector2(320f, 84f));
            UIKit.Place((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(320f, 84f));
            backButton.transform.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);

            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        static void AddHeading(Transform parent, string text, Vector2 topLeft, float width)
        {
            Text t = UIKit.MakeLabel(parent, text, 36, UIKit.Aqua, TextAnchor.UpperLeft);
            UIKit.Place(t.rectTransform, new Vector2(0f, 1f), topLeft, new Vector2(width, 44f));
        }

        static void AddBody(Transform parent, string text, Vector2 topLeft, float width, float height)
        {
            Text t = UIKit.MakeLabel(parent, text, 27, Color.white, TextAnchor.UpperLeft, FontStyle.Normal);
            t.lineSpacing = 1.1f;
            UIKit.Place(t.rectTransform, new Vector2(0f, 1f), topLeft, new Vector2(width, height));
        }

        static void AddRow(Transform parent, Sprite icon, string text, Vector2 topLeft)
        {
            Image i = UIKit.MakeIcon(parent, icon, new Vector2(72f, 72f));
            UIKit.Place(i.rectTransform, new Vector2(0f, 1f), topLeft, new Vector2(72f, 72f));
            Text t = UIKit.MakeLabel(parent, text, 27, Color.white, TextAnchor.MiddleLeft, FontStyle.Normal);
            UIKit.Place(t.rectTransform, new Vector2(0f, 1f), topLeft + new Vector2(92f, 0f), new Vector2(620f, 72f));
        }
    }
}

using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace PearlPanic
{
    /// <summary>Small helpers for building the uGUI menus and HUD from code.</summary>
    public static class UIKit
    {
        public static readonly Color Ink = new Color(0.05f, 0.08f, 0.13f, 1f);
        public static readonly Color PanelColor = new Color(0.03f, 0.1f, 0.2f, 0.94f);
        public static readonly Color PanelEdge = new Color(0.45f, 0.8f, 0.95f, 1f);
        public static readonly Color Gold = new Color(1f, 0.84f, 0.36f, 1f);
        public static readonly Color Pink = new Color(0.96f, 0.6f, 0.86f, 1f);
        public static readonly Color Aqua = new Color(0.45f, 0.88f, 1f, 1f);
        public static readonly Color Danger = new Color(1f, 0.38f, 0.42f, 1f);
        public static readonly Color ButtonColor = new Color(0.1f, 0.5f, 0.68f, 1f);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            GameAssets.EnsureLoaded();
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            EventSystem es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                go.AddComponent<InputSystemUIInputModule>();
#else
                go.AddComponent<StandaloneInputModule>();
#endif
            }
#if ENABLE_INPUT_SYSTEM
            // Give the UI module the Input System's standard UI controls (mouse, keyboard, gamepad).
            var module = es.GetComponent<InputSystemUIInputModule>();
            if (module != null && Application.isPlaying) module.AssignDefaultActions();
#endif
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchor to one point of the parent and set position/size in reference pixels.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image MakePanel(Transform parent, string name, Color color, bool rounded = true, bool outline = false)
        {
            RectTransform rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded)
            {
                img.sprite = GameAssets.Sliced; // Unity's 9-Sliced 2D primitive
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.6f;
            }
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = PanelEdge;
                o.effectDistance = new Vector2(4f, -4f);
            }
            return img;
        }

        public static Text MakeLabel(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            RectTransform rt = Node("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = GameAssets.UIFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = new Vector2(3f, -3f);
            return t;
        }

        public static Image MakeIcon(Transform parent, Sprite sprite, Vector2 size)
        {
            RectTransform rt = Node("Icon", parent);
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Button MakeButton(Transform parent, string label, UnityAction onClick, Vector2 size, int fontSize = 40)
        {
            Image img = MakePanel(parent, "Button " + label, Color.white);
            img.rectTransform.sizeDelta = size;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = ButtonColor;
            cb.highlightedColor = new Color(0.2f, 0.68f, 0.86f, 1f);
            cb.selectedColor = new Color(0.95f, 0.62f, 0.25f, 1f);
            cb.pressedColor = new Color(0.8f, 0.45f, 0.15f, 1f);
            cb.disabledColor = new Color(0.3f, 0.35f, 0.4f, 0.7f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            if (onClick != null) btn.onClick.AddListener(onClick); // runtime-only; scene buttons are bound by their controller

            var o = img.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(4f, -4f);

            Text t = MakeLabel(img.transform, label, fontSize, Color.white);
            Stretch(t.rectTransform);
            img.gameObject.AddComponent<ButtonJuice>();
            return btn;
        }

        /// <summary>Simple bar: a background with a fill child whose width follows Set(0..1).</summary>
        public static Bar MakeBar(Transform parent, string name, Vector2 size, Color fill)
        {
            Image bg = MakePanel(parent, name, new Color(0f, 0f, 0f, 0.45f));
            bg.rectTransform.sizeDelta = size;
            var o = bg.gameObject.AddComponent<Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(3f, -3f);
            Image f = MakePanel(bg.transform, "Fill", fill);
            RectTransform frt = f.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.offsetMin = new Vector2(5f, 5f);
            frt.offsetMax = new Vector2(-5f, -5f);
            var bar = bg.gameObject.AddComponent<Bar>();
            bar.fill = f;
            return bar;
        }

        public static void Select(GameObject go)
        {
            if (EventSystem.current != null && go != null) EventSystem.current.SetSelectedGameObject(go);
        }
    }
}

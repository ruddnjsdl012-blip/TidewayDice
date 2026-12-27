using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tideway
{
    public enum Face { Body, Bold, Display }
    public enum Tone { Dark, Gold, Aqua, Quiet, Danger }

    public static class Look
    {
        public static readonly Color Ink = C(0x052530);
        public static readonly Color Deep = C(0x051C25);
        public static readonly Color Sea = C(0x0A3A40);
        public static readonly Color Paper = C(0xFFF0CD);
        public static readonly Color Gold = C(0xFFCF79);
        public static readonly Color Brass = C(0xCCA865);
        public static readonly Color Mint = C(0x82E9CC);
        public static readonly Color Fog = C(0xB4D0C9);
        public static readonly Color Pale = C(0xDBE9DB);
        public static readonly Color Coral = C(0xFF9779);
        public static readonly Color LineInk = C(0xD3AF69, .58f);
        public static readonly Color Shadow = C(0x001116, .6f);
        public const TextAnchor Left = TextAnchor.MiddleLeft;
        public const TextAnchor Mid = TextAnchor.MiddleCenter;
        public const TextAnchor Right = TextAnchor.MiddleRight;
        private static Font _body, _bold, _display;
        private static readonly Dictionary<string, Texture2D> Art = new Dictionary<string, Texture2D>();

        public static Color C(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);

        public static Color Alpha(Color c, float a) { c.a = a; return c; }

        public static RectTransform Node(Transform parent, string title, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w * .5f, -y - h * .5f);
            return rect;
        }

        public static Deco Panel(Transform p, float x, float y, float w, float h,
            Color tint, Color? edge = null, float cut = 0, float border = 1.4f, Color? bottom = null)
        {
            var d = Node(p, "Inlay", x, y, w, h).gameObject.AddComponent<Deco>();
            d.raycastTarget = false;
            d.color = tint;
            d.Bottom = bottom ?? tint;
            d.Edge = edge ?? Color.clear;
            d.Bevel = cut;
            d.Border = border;
            return d;
        }

        public static void Line(Transform p, float x, float y, float length, Color? tint = null, float width = 1.5f) =>
            Panel(p, x, y, length, width, tint ?? LineInk);

        public static void Rule(Transform p, float x, float y, float length, Color? tint = null)
        {
            Color c = tint ?? Brass;
            Line(p, x, y, length * .5f - 13, Alpha(c, .66f));
            Line(p, x + length * .5f + 13, y, length * .5f - 13, Alpha(c, .66f));
            Icon(p, Mark.Diamond, x + length * .5f - 8, y - 7, 16, c);
        }

        public static Emblem Icon(Transform p, Mark icon, float x, float y, float size, Color color, Color? fill = null)
        {
            var m = Node(p, icon.ToString(), x, y, size, size).gameObject.AddComponent<Emblem>();
            m.Kind = icon;
            m.color = color;
            m.Fill = fill ?? Sea;
            m.raycastTarget = false;
            return m;
        }

        public static Text Label(Transform p, string value, float x, float y, float w, float h,
            int size, Color tint, TextAnchor align = Mid, Face face = Face.Body)
        {
            if (!_body) _body = Resources.Load<Font>("Fonts/IBMPlexSansKR-Medium");
            if (!_bold) _bold = Resources.Load<Font>("Fonts/IBMPlexSansKR-Bold");
            if (!_display) _display = Resources.Load<Font>("Fonts/Limelight-Regular");
            var t = Node(p, "Type", x, y, w, h).gameObject.AddComponent<Text>();
            t.raycastTarget = false;
            t.font = face == Face.Display ? _display : face == Face.Bold ? _bold : _body;
            t.fontSize = size;
            t.color = tint;
            t.supportRichText = false;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = value;
            return t;
        }

        public static RawImage Picture(Transform p, string key, float x, float y, float w, float h, bool crop = true)
        {
            if (!Art.TryGetValue(key, out var art) || !art)
            {
                art = Resources.Load<Texture2D>("Art/" + key);
                Art[key] = art;
            }
            var picture = Node(p, key, x, y, w, h).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.texture = art;
            if (crop && art)
            {
                float ratio = w * art.height / (h * art.width);
                picture.uvRect = ratio >= 1 ? new Rect(0, (1 - 1 / ratio) / 2, 1, 1 / ratio) :
                    new Rect((1 - ratio) / 2, 0, ratio, 1);
            }
            return picture;
        }

        public static RectTransform ButtonFace(Transform p, float x, float y, float w, float h,
            string caption, Tone tone = Tone.Dark, int size = 23, Mark? icon = null, bool enabled = true)
        {
            var button = Node(p, "Action", x, y, w, h);
            bool lit = enabled && (tone == Tone.Gold || tone == Tone.Aqua);
            Color from = !enabled ? C(0x173639) : tone == Tone.Gold ? C(0xFFE8A1) :
                tone == Tone.Aqua ? C(0xACEED8) : tone == Tone.Danger ? C(0x723E37) :
                tone == Tone.Quiet ? C(0x041920, .48f) : C(0x16474B);
            Color to = !enabled ? C(0x12292D) : tone == Tone.Gold ? C(0xEBAC51) :
                tone == Tone.Aqua ? C(0x57C6AF) : tone == Tone.Danger ? C(0x492B28) :
                tone == Tone.Quiet ? C(0x041920, .55f) : C(0x092C35);
            Color border = !enabled ? C(0x54716A) : lit ? Alpha(Paper, .82f) :
                tone == Tone.Danger ? Coral : tone == Tone.Quiet ? Alpha(Fog, .33f) : Brass;
            Color ink = !enabled ? C(0x78968F) : lit ? Deep : tone == Tone.Quiet ? Pale : Paper;
            float cut = h > 60 ? 12 : 8;
            Panel(button, 0, 4, w, h, Shadow, null, cut);
            Panel(button, 0, 0, w, h, from, border, cut, 1.6f, to);
            if (lit) Panel(button, 5, 5, w - 10, h - 10, Color.clear, Alpha(Ink, .32f), cut - 3, 1f);
            if (icon.HasValue)
            {
                float s = Mathf.Min(size * 1.38f, h - 14);
                float ix = caption == "" ? (w - s) * .5f : w - s - h * .32f;
                Icon(button, icon.Value, ix, (h - s) * .5f, s, ink);
            }
            if (caption != "")
                Label(button, caption, 4, -1, w - (icon.HasValue ? 42 : 8), h, size, ink, Mid, Face.Bold);
            return button;
        }
    }

    public sealed class Hotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action Press;
        public bool Hovering { get; private set; }
        public bool Motion;
        private bool _down;
        private float _scale = 1;
        private Deco _hover;

        public void Bind(Action press, bool motion)
        {
            Press = press;
            Motion = motion;
            var bounds = ((RectTransform)transform).rect;
            var hit = gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            _hover = Look.Panel(transform, 1, 1, bounds.width - 2, bounds.height - 2,
                Look.C(0xFFF1CB, .08f), Look.Alpha(Look.Paper, .85f), 9, 2);
            _hover.enabled = false;
        }

        public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) _down = true; }
        public void OnPointerUp(PointerEventData e) => _down = false;
        public void OnPointerEnter(PointerEventData e) { Hovering = true; _hover.enabled = true; }
        public void OnPointerExit(PointerEventData e) { Hovering = false; _hover.enabled = false; }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && isActiveAndEnabled) Press?.Invoke();
        }

        private void Update()
        {
            float goal = Motion ? (_down ? .975f : Hovering ? 1.018f : 1f) : 1;
            if (_scale == goal) return;
            _scale = Mathf.MoveTowards(_scale, goal, Time.unscaledDeltaTime * .45f);
            transform.localScale = Vector3.one * _scale;
        }
    }
}

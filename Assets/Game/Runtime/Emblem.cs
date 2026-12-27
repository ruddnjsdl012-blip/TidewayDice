using UnityEngine;
using UnityEngine.UI;

namespace Tideway
{
    public enum Mark
    {
        Rose, Wheel, Anchor, Ebb, Beacon, Flood, Lantern, Net, Winch, Chip, Tick,
        Arrow, Back, Menu, Close, Info, Play, Diamond, Sun, Cross, Trophy, Log, Wave
    }

    // 100 x 100 단위의 벡터 원화. 선, 원, 부채꼴을 UI 메시 한 장에 합친다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Emblem : MaskableGraphic
    {
        public Mark Kind;
        public Color Fill;
        private VertexHelper _mesh;
        private float _scale;
        private Vector2 _origin;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _mesh = vh;
            Rect r = rectTransform.rect;
            _origin = r.center;
            _scale = Mathf.Min(r.width, r.height) / 100f;
            switch (Kind)
            {
                case Mark.Chip:
                    Disc(0, -2, 48, Look.C(0x071B20, .85f));
                    Disc(0, 2, 47, Fill);
                    Ring(0, 2, 44.5f, 2, color);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = 30f * i;
                        Arc(0, 2, 40, 8, a - 7, a + 7, color, 4);
                    }
                    Ring(0, 2, 34, 1.5f, color);
                    Ring(0, 2, 30, 1f, Look.Alpha(color, .7f));
                    break;
                case Mark.Rose:
                    Ring(0, 0, 32, 1.8f, color);
                    Ring(0, 0, 37, 1, color);
                    for (int i = 0; i < 8; ++i)
                    {
                        var tip = Polar(i * 45f, i % 2 == 0 ? 49 : 29);
                        Tri(Polar(i * 45 - 23, 13), Vector2.zero, tip, color);
                        Tri(Polar(i * 45 + 23, 13), Vector2.zero, tip, Look.Alpha(color, .45f));
                    }
                    Disc(0, 0, 5, color);
                    break;
                case Mark.Wheel:
                    Ring(0, 0, 33, 5, color);
                    Ring(0, 0, 26, 2, color);
                    Ring(0, 0, 10, 4, color);
                    for (int i = 0; i < 8; i++)
                    {
                        Stroke(Polar(i * 45, 11), Polar(i * 45, 45), 4.2f, color);
                        Vector2 p = Polar(i * 45, 44);
                        Disc(p.x, p.y, 4, color);
                    }
                    break;
                case Mark.Anchor:
                    Ring(0, 34, 9, 5, color);
                    Line(0, 25, 0, -38, 6);
                    Line(-23, 11, 23, 11, 5);
                    Arc(0, 0, 38, 6, 195, 345, color, 28);
                    for (int d = -1; d <= 1; d += 2)
                        Tri(new Vector2(46 * d, -18), new Vector2(39 * d, 1), new Vector2(24 * d, -13), color);
                    break;
                case Mark.Wave:
                case Mark.Ebb:
                case Mark.Flood:
                    int sign = Kind == Mark.Ebb ? -1 : 1;
                    if (Kind != Mark.Wave)
                    {
                        Line(-17, 2 + sign * 9, 0, 2 + sign * 27, 5);
                        Line(0, 2 + sign * 27, 17, 2 + sign * 9, 5);
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float y = -sign * (8 + i * 15);
                        for (int j = -36; j < 36; j += 3)
                            Line(j, y + 4 * Mathf.Cos(j * Mathf.PI / 18), j + 3, y + 4 * Mathf.Cos((j + 3) * Mathf.PI / 18), 4);
                    }
                    break;
                case Mark.Beacon:
                case Mark.Lantern:
                    Line(-24, -34, 24, -34, 4);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        Line(17 * d, -33, 9 * d, 6, 4);
                        Line(10 * d, 5, 10 * d, 22, 4);
                        Line(16 * d, 22, 0, 34, 4);
                        Line(19 * d, 16, 40 * d, 23, 4);
                        Line(19 * d, 11, 40 * d, 5, 4);
                    }
                    Line(-16, 5, 16, 5, 4);
                    Line(-16, 22, 16, 22, 4);
                    Line(-14, -20, 11, -8, 4);
                    Disc(0, 14, 3, color);
                    break;
                case Mark.Net:
                    Ring(0, 0, 35, 5, color);
                    Ring(0, 0, 19, 4, color);
                    for (int i = 0; i < 4; i++) Arc(0, 0, 27, 15, i * 90 + 31, i * 90 + 59, color, 6);
                    break;
                case Mark.Winch:
                    for (int i = 0; i < 3; i++)
                    {
                        int y = 20 - i * 20;
                        Line(-32, y + 7, 0, y - 8, 6);
                        Line(0, y - 8, 32, y + 7, 6);
                    }
                    break;
                case Mark.Tick:
                    Line(-32, 0, -10, -22, 8);
                    Line(-10, -22, 34, 23, 8);
                    break;
                case Mark.Arrow:
                case Mark.Back:
                    int s = Kind == Mark.Arrow ? 1 : -1;
                    Line(-38 * s, 0, 36 * s, 0, 6);
                    Line(12 * s, 24, 37 * s, 0, 6);
                    Line(12 * s, -24, 37 * s, 0, 6);
                    break;
                case Mark.Menu:
                    for (int i = -1; i <= 1; i++) Line(-32, i * 20, 32, i * 20, 6);
                    break;
                case Mark.Close:
                    Line(-27, 27, 27, -27, 7);
                    Line(-27, -27, 27, 27, 7);
                    break;
                case Mark.Cross:
                    Line(-26, 0, 26, 0, 6);
                    Line(0, -26, 0, 26, 6);
                    break;
                case Mark.Info:
                    Ring(0, 0, 38, 5, color);
                    Disc(0, 17, 4.8f, color);
                    Line(0, 4, 0, -20, 6);
                    break;
                case Mark.Play:
                    Tri(new Vector2(-19, 31), new Vector2(28, 0), new Vector2(-19, -31), color);
                    break;
                case Mark.Diamond:
                    Tri(new Vector2(-31, 0), new Vector2(0, 44), new Vector2(31, 0), color);
                    Tri(new Vector2(-31, 0), new Vector2(0, -44), new Vector2(31, 0), color);
                    break;
                case Mark.Sun:
                    Disc(0, 0, 18, color);
                    for (int i = 0; i < 12; i++)
                        Stroke(Polar(i * 30, 26), Polar(i * 30, 40), 4, color);
                    break;
                case Mark.Trophy:
                    Arc(0, 12, 21, 5, 180, 360, color, 18);
                    Line(-21, 12, -21, 31, 5);
                    Line(21, 12, 21, 31, 5);
                    Line(-26, 31, 26, 31, 5);
                    Line(0, -10, 0, -31, 5);
                    Line(-18, -32, 18, -32, 6);
                    Arc(20, 14, 15, 5, -90, 90, color, 14);
                    Arc(-20, 14, 15, 5, 90, 270, color, 14);
                    break;
                case Mark.Log:
                    for (int i = -1; i <= 1; ++i)
                    {
                        Line(-12, 22 * i, 37, 22 * i, 5);
                        Disc(-28, 22 * i, 4, color);
                    }
                    break;
            }
            _mesh = null;
        }

        private static Vector2 Polar(float deg, float r) =>
            new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;

        private void Line(float ax, float ay, float bx, float by, float w) =>
            Stroke(new Vector2(ax, ay), new Vector2(bx, by), w, color);

        private void Stroke(Vector2 a, Vector2 b, float w, Color ink)
        {
            Vector2 normal = Vector2.Perpendicular((b - a).normalized) * (w * .5f);
            Quad(a - normal, b - normal, b + normal, a + normal, ink);
        }

        private void Disc(float x, float y, float r, Color ink) =>
            Arc(x, y, r * .5f, r, 0, 360, ink, r > 10 ? 72 : 18);

        private void Ring(float x, float y, float r, float width, Color ink) =>
            Arc(x, y, r, width, 0, 360, ink, 80);

        private void Arc(float x, float y, float r, float w, float start, float end, Color ink, int count)
        {
            var c = new Vector2(x, y);
            int first = _mesh.currentVertCount;
            for (int i = 0; i <= count; i++)
            {
                float a = Mathf.Lerp(start, end, i / (float)count);
                V(c + Polar(a, r - w * .5f), ink);
                V(c + Polar(a, r + w * .5f), ink);
                if (i == 0) continue;
                int j = first + i * 2;
                _mesh.AddTriangle(j - 2, j - 1, j);
                _mesh.AddTriangle(j, j - 1, j + 1);
            }
        }

        private void V(Vector2 p, Color ink) => _mesh.AddVert(_origin + p * _scale, ink, Vector2.zero);
        private void Tri(Vector2 a, Vector2 b, Vector2 c, Color ink)
        {
            int j = _mesh.currentVertCount;
            V(a, ink); V(b, ink); V(c, ink);
            _mesh.AddTriangle(j, j + 1, j + 2);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ink)
        {
            int j = _mesh.currentVertCount;
            V(a, ink); V(b, ink); V(c, ink); V(d, ink);
            _mesh.AddTriangle(j, j + 1, j + 2);
            _mesh.AddTriangle(j + 2, j + 3, j);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace Tideway
{
    // 테이블 테두리는 텍스처를 늘리지 않고 모서리의 너비를 유지한다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Deco : MaskableGraphic
    {
        public Color Bottom;
        public Color Edge;
        public float Bevel, Border;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width <= 0 || r.height <= 0) return;
            float k = Mathf.Min(Bevel, Mathf.Min(r.width, r.height) * .5f);
            var top = color;
            for (int i = 0; i < 8; ++i)
            {
                Vector2 p = Corner(r, i, k);
                vh.AddVert(p, Color.Lerp(Bottom, top, (p.y - r.yMin) / r.height), Vector2.zero);
            }
            for (int i = 1; i < 7; ++i) vh.AddTriangle(0, i, i + 1);
            if (Border <= 0 || Edge.a <= 0) return;
            var inner = new Rect(r.x + Border, r.y + Border, r.width - Border * 2, r.height - Border * 2);
            for (int i = 0; i < 8; i++)
            {
                vh.AddVert(Corner(r, i, k), Edge, Vector2.zero);
                vh.AddVert(Corner(inner, i, Mathf.Max(0, k - .58f * Border)), Edge, Vector2.zero);
            }
            for (int i = 0; i < 8; i++)
            {
                int j = 8 + 2 * i, l = 8 + 2 * ((i + 1) % 8);
                vh.AddTriangle(j, j + 1, l);
                vh.AddTriangle(l, j + 1, l + 1);
            }
        }

        private static Vector2 Corner(Rect r, int i, float k)
        {
            switch (i)
            {
                case 0: return new Vector2(r.xMin + k, r.yMax);
                case 1: return new Vector2(r.xMax - k, r.yMax);
                case 2: return new Vector2(r.xMax, r.yMax - k);
                case 3: return new Vector2(r.xMax, r.yMin + k);
                case 4: return new Vector2(r.xMax - k, r.yMin);
                case 5: return new Vector2(r.xMin + k, r.yMin);
                case 6: return new Vector2(r.xMin, r.yMin + k);
                default: return new Vector2(r.xMin, r.yMax - k);
            }
        }
    }
}

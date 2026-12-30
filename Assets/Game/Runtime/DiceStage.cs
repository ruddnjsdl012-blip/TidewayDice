using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Tideway.Look;

namespace Tideway
{
    // 렌더 타깃과 둥근 메시를 항해 전체에서 재사용한다. 정지한 판은 재렌더하지 않는다.
    public sealed class DiceStage : MonoBehaviour
    {
        private static readonly Vector3[] Side =
        {
            Vector3.zero, Vector3.back, Vector3.right, Vector3.up,
            Vector3.down, Vector3.left, Vector3.forward
        };
        private readonly Transform[] _dice = new Transform[3];
        private readonly MeshRenderer[] _renderers = new MeshRenderer[3];
        private readonly RawImage[] _shadows = new RawImage[3];
        private readonly int[] _values = new int[3];
        private bool _rightOnly;
        private RenderTexture _target;
        private Camera _lens;
        private Texture2D _occlusion;
        private Material _red, _ivory, _cover;
        private Mesh _mesh;

        private void Awake()
        {
            _target = new RenderTexture(1440, 552, 24, RenderTextureFormat.ARGB32)
            {
                name = "Dice / offscreen", useMipMap = false, antiAliasing = 2
            };
            _target.Create();
            _lens = new GameObject("Dice / camera", typeof(Camera)).GetComponent<Camera>();
            _lens.transform.SetParent(transform, false);
            _lens.transform.localPosition = new Vector3(0, 0, -10);
            _lens.enabled = false;
            _lens.orthographic = true;
            _lens.orthographicSize = 1.38f;
            _lens.nearClipPlane = .1f;
            _lens.farClipPlane = 16;
            _lens.cullingMask = 1 << 30;
            _lens.backgroundColor = Color.clear;
            _lens.clearFlags = CameraClearFlags.SolidColor;
            _lens.allowHDR = false;
            _lens.targetTexture = _target;
            if (Camera.main) Camera.main.cullingMask &= ~(1 << 30);
            _mesh = BeveledCube();
            _red = Enamel(C(0xE24C37), C(0xFFEAB5), false);
            _ivory = Enamel(C(0xFFF0CB), C(0x0D2B35), false);
            _cover = Enamel(C(0x18605F), Paper, true);
            _occlusion = SoftShadow();

            for (int i = 0; i < 3; i++)
            {
                var die = new GameObject("Die " + i, typeof(MeshRenderer), typeof(MeshFilter)) { layer = 30 };
                _dice[i] = die.transform;
                die.transform.SetParent(transform, false);
                die.GetComponent<MeshFilter>().sharedMesh = _mesh;
                _renderers[i] = die.GetComponent<MeshRenderer>();
            }
        }

        private static Material Enamel(Color body, Color dot, bool hidden)
        {
            var mat = new Material(Resources.Load<Shader>("Art/Dice"));
            mat.SetColor("_Body", body);
            mat.SetColor("_Dots", dot);
            mat.SetFloat("_Hidden", hidden ? 1 : 0);
            return mat;
        }

        public void Show(Transform parent, float x, float y, int red, int left, int right, bool rolling, bool rightOnly = false)
        {
            _rightOnly = rightOnly;
            _values[0] = red; _values[1] = left; _values[2] = right;
            var box = Node(parent, "Dice tray", x, y, 720, 276);
            for (int i = 0; i < 3; i++)
            {
                float cx = 360 + (i - 1) * 202;
                var shade = Node(box, "Velvet shadow", cx - 115, 83, 250, 182).gameObject.AddComponent<RawImage>();
                shade.texture = _occlusion;
                shade.raycastTarget = false;
                _shadows[i] = shade;
                _renderers[i].sharedMaterial = i == 0 ? _red : _values[i] == 0 ? _cover : _ivory;
            }
            var live = Node(box, "Throw", 0, 0, 720, 276).gameObject.AddComponent<RawImage>();
            live.texture = _target;
            live.raycastTarget = false;
            // 첫 번째 흰 눈을 보여 준 뒤에도 마지막 주사위는 가려 둔다.
            for (int i = 1; i < 3; i++)
            {
                if (_values[i] == 0)
                    Label(box, "?", i == 1 ? 297 : 525, 104, 100, 100, 62, Gold, Mid, Face.Display);
            }
            Evaluate(rolling ? 0 : 1);
        }

        public void Evaluate(float phase)
        {
            for (int i = 0; i < 3; ++i)
            {
                // 동시 공개 때만 두 주사위가 약간 다른 시점에 멈춘다.
                bool moving = i == 2 ? _values[2] != 0 : i == 1 && !_rightOnly && _values[1] != 0;
                float speed = i == 1 && _values[2] != 0 ? 1.14f : 1;
                float t = moving ? Mathf.Clamp01(phase * speed) : 1;
                int face = Mathf.Max(_values[i], 1);
                float angle = _values[i] == 0 ? 0 : i == 0 ? -9 : i == 1 ? 7 : -5;
                var rest = Quaternion.Euler(-13, i == 2 ? -12 : 12, angle) *
                    Quaternion.FromToRotation(Side[face], Vector3.back);

                // 착지마다 체공 시간과 회전 속도를 낮추고, 마지막 모서리 흔들림을 가라앉힌다.
                float height = 0, lateral = 0, slide = 0;
                Quaternion pose = rest;
                if (t < 1)
                {
                    float first = Mathf.Clamp01(t / .61f);
                    float second = Mathf.Clamp01((t - .61f) / .26f);
                    float third = Mathf.Clamp01((t - .87f) / .13f);
                    height = Parabola(first) + .182f * Parabola(second) + .045f * Parabola(third);
                    float dir = i == 1 ? 1 : -1;
                    float tumble = (1 - first) * 514 + (1 - second) * 66 + (1 - third) * 8;
                    var axis = new Vector3(dir, .58f, .28f * dir);
                    float rock = dir * (16 * Parabola(second) - 6 * Parabola(third));
                    pose = Quaternion.AngleAxis(rock, Vector3.forward) *
                        Quaternion.AngleAxis(tumble, axis) * rest;
                    slide = (1 - t) * (1 - t);
                    lateral = i == 1 ? .035f * height : .13f * height + .19f * slide;
                }
                _dice[i].localRotation = pose;
                _dice[i].localPosition = new Vector3((i - 1) * 2.02f + lateral, .13f * height - .09f * slide, -height);
                _dice[i].localScale = Vector3.one * (1.26f + .07f * height);

                // 조명이 왼쪽 위에 있어 뜬 주사위의 그림자는 오른쪽 아래로 퍼진다.
                var shade = _shadows[i];
                if (shade)
                {
                    shade.rectTransform.anchoredPosition = new Vector2(
                        370 + (i - 1) * 202 + lateral * 100 + 15 * height, -174 - 9 * slide - 11 * height);
                    shade.rectTransform.localScale = Vector3.one * (1 + .17f * height);
                    shade.color = Alpha(Color.white, 1 - .62f * height);
                }
            }
            if (!_target.IsCreated()) _target.Create();
            _lens.Render();
        }

        private static float Parabola(float t) => 4 * t * (1 - t);

        private static Texture2D SoftShadow()
        {
            var image = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[128 * 128];
            for (int y = 0; y < 128; ++y)
            for (int x = 0; x < 128; ++x)
            {
                float dx = (x - 63.5f) / 64, dy = (y - 63.5f) / 64;
                float f = Mathf.Pow(Mathf.Clamp01(1 - dx * dx - dy * dy), 1.75f);
                pixels[y * 128 + x] = new Color32(0, 4, 8, (byte)(222 * f));
            }
            image.SetPixels32(pixels);
            image.Apply(false, true);
            return image;
        }

        private static Mesh BeveledCube()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector3>();
            var triangles = new List<int>();
            const int n = 24;
            for (int face = 1; face <= 6; ++face)
            {
                var normal = Side[face];
                Vector3 u = Mathf.Abs(normal.y) > .5f ? Vector3.right : Vector3.Cross(normal, Vector3.up);
                Vector3 v = Vector3.Cross(u, normal);
                int start = points.Count;
                for (int y = 0; y <= n; y++)
                for (int x = 0; x <= n; x++)
                {
                    float a = 2f * x / n - 1, b = 2f * y / n - 1;
                    Vector3 p = normal + u * a + v * b;
                    Vector3 core = Vector3.Min(Vector3.one * .77f, Vector3.Max(-Vector3.one * .77f, p));
                    Vector3 outward = (p - core).normalized;
                    points.Add((core + outward * .23f) * .5f);
                    normals.Add(outward);
                    uv.Add(new Vector3(a, b, face));
                    if (x == n || y == n) continue;
                    int j = start + y * (n + 1) + x;
                    triangles.Add(j); triangles.Add(j + n + 1); triangles.Add(j + 1);
                    triangles.Add(j + 1); triangles.Add(j + n + 1); triangles.Add(j + n + 2);
                }
            }
            var mesh = new Mesh { name = "Rounded six-sided die" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void OnDestroy()
        {
            if (_lens) _lens.targetTexture = null;
            if (_target) _target.Release();
            Destroy(_target);
            Destroy(_mesh);
            Destroy(_red); Destroy(_ivory); Destroy(_cover);
            Destroy(_occlusion);
        }
    }
}

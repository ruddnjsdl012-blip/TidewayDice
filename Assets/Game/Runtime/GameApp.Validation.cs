using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Tideway.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tideway
{
    // -tidewayQA만 사용하는 격리된 로컬 검증. 일반 실행의 PlayerPrefs를 읽거나 쓰지 않는다.
    public sealed partial class GameApp
    {
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private readonly HashSet<string> _layout = new HashSet<string>();
        private readonly StringBuilder _trace = new StringBuilder("step,button,before,after,port,seed,balance\n");
        private int _clicked, _screens, _qaErrors;
        private bool _validationDone;

        partial void BeginValidation()
        {
            Directory.CreateDirectory(_validationDir);
            Application.logMessageReceived += TrackError;
            bool tour = Array.IndexOf(Environment.GetCommandLineArgs(), "-recordTour") >= 0;
            StartCoroutine(Watchdog(tour ? 600 : 110));
            StartCoroutine(tour ? RecordTour() : ValidatePlayer());
        }

        private void TrackError(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception) _qaErrors++;
        }

        private IEnumerator Watchdog(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < deadline && _qaErrors == 0 && !_validationDone) yield return null;
            if (!_validationDone)
            {
                Debug.LogError("TIDEWAY_QA_STOP view=" + View + " errors=" + _qaErrors);
                Application.Quit(3);
            }
        }

        private void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("TIDEWAY_QA_FAIL " + View + " " + label);
        }

        private IEnumerator Click(string id)
        {
            while (!Ready) yield return null;
            // 교체한 캔버스의 Graphic.depth가 설정되는 실제 렌더 단계까지 기다린다.
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (SpotNeedsRender(id)) RenderForReadback(false);
            Check(_buttons.TryGetValue(id, out var spot), "Missing " + id);
            var rect = (RectTransform)spot.transform;
            var e = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(_canvas.GetComponent<Canvas>().worldCamera, rect.TransformPoint(rect.rect.center)),
                button = PointerEventData.InputButton.Left, clickCount = 1
            };
            _hits.Clear();
            EventSystem.current.RaycastAll(e, _hits);
            Check(_hits.Count > 0 && _hits[0].gameObject.GetComponentInParent<Hotspot>() == spot,
                $"Blocked {id} at {e.position}, depth={spot.GetComponent<Image>().depth}, hits={_hits.Count}, " +
                (_hits.Count == 0 ? "no hit" : _hits[0].gameObject.name));
            var target = _hits[0].gameObject;
            var before = View;
            ExecuteEvents.ExecuteHierarchy(target, e, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, e, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, e, ExecuteEvents.pointerClickHandler);
            _clicked++;
            _trace.Append($"{_clicked},{id},{before},{View},{(_run?.PortIndex ?? -1) + 1},{_run?.Seed ?? 0},{_run?.Chips ?? 0}\n");
            yield return null;
        }

        private bool SpotNeedsRender(string id) =>
            _buttons.TryGetValue(id, out var spot) && spot.GetComponent<Image>().depth < 0;

        // 페이징이나 창 가림 여부와 관계없이 실제 게임용 카메라로 동일한 캔버스를 그린다.
        private Texture2D RenderForReadback(bool read)
        {
            var lens = _canvas.GetComponent<Canvas>().worldCamera;
            var old = lens.targetTexture;
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            try
            {
                lens.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                lens.Render();
                if (!read) return null;
                RenderTexture.active = target;
                var pixels = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                pixels.Apply(false);
                return pixels;
            }
            finally
            {
                lens.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private IEnumerator Snapshot(string name)
        {
            while (!Ready) yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            foreach (var g in _root.GetComponentsInChildren<Graphic>())
                Check(g.TryGetComponent<CanvasRenderer>(out _), $"Missing renderer on {g.name}");
            foreach (var t in _root.GetComponentsInChildren<Text>())
            {
                if (t.preferredWidth - t.rectTransform.rect.width > 3 || t.preferredHeight - t.rectTransform.rect.height > 5)
                {
                    var r = t.rectTransform.rect;
                    _layout.Add($"{name} | {t.text.Replace("\n", " / ")} | {t.preferredWidth:F0}x{t.preferredHeight:F0} in {r.width}x{r.height}");
                }
                foreach (char ch in t.text)
                    if (!char.IsWhiteSpace(ch) && !t.font.HasCharacter(ch))
                        _layout.Add($"Missing glyph U+{(int)ch:X4} in {t.font.name}");
            }
            yield return null;
            var frame = RenderForReadback(true);
            Check(frame && frame.width == Screen.width, "Readback failed");
            int colored = 0;
            for (int y = 1; y < frame.height; y += 35)
            for (int x = 1; x < frame.width; x += 35)
                if (frame.GetPixel(x, y).maxColorComponent > .25f) colored++;
            Debug.Log($"TIDEWAY_READBACK {name} colored={colored} viewport={Screen.width}x{Screen.height} canvas={_canvas.rect} root={_root.rect}");
            Check(colored >= 12, "Blank capture " + name);
            File.WriteAllBytes(Path.Combine(_validationDir, name + ".png"), frame.EncodeToPNG());
            Destroy(frame);
            _screens++;
            Debug.Log("TIDEWAY_CAPTURE " + name + " " + View);
        }

        private IEnumerator ValidatePlayer()
        {
            _validationSeed = 287054;
            while (!Application.isBatchMode && !UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
            yield return new WaitForSecondsRealtime(.35f);
            yield return null;
            yield return null;
            Check(AudioReady, "Audio import");
            yield return Snapshot("01-title");
            yield return Click("rules");
            yield return Snapshot("02-how");
            yield return Click("primary");
            yield return Snapshot("03-odds");
            yield return Click("primary");
            yield return Click("options");
            yield return Snapshot("04-options");
            yield return Click("toggle0");
            yield return Click("toggle1");
            yield return Click("toggle0");
            yield return Click("toggle1");
            yield return Click("close");
            yield return Click("primary");
            yield return Snapshot("05-chart");
            yield return Click("choice0");
            Check(_run.Red == 3, "Seed mismatch");
            yield return Click("choice1");
            yield return Click("stake2");
            yield return Snapshot("06-table");
            yield return Click("primary");
            Check(_rolling, "Dice motion did not start");
            yield return Snapshot("07-steer");
            Check(_run.Sum == 12 && _run.Correction == -1 && _run.Chips == 60, "Premature settle");
            yield return Click("options");
            yield return Click("home");
            yield return Snapshot("08-resume");
            yield return Click("fresh");
            yield return Snapshot("09-confirm");
            yield return Click("cancel");
            yield return Click("primary");
            Check(_run.Phase == Phase.Reveal && _run.Sum == 12 && _run.Correction == -1, "Restore reveal");
            yield return Click("steer");
            Check(_run.Chips == 100, "Helm reward");
            yield return Snapshot("10-outfit");
            yield return Click("choice0");
            yield return Click("options");
            yield return Click("toggle2");
            yield return Click("close");
            Check(_book.quick, "Quick mode");
            yield return ContinueRoute(false);
            Check(_run.Phase == Phase.Arrived && _run.Chips == 235 && _book.wins == 1, "Arrival");
            yield return Snapshot("12-arrival");
            yield return Click("rate3");
            Check(_book.records[0].rating == 3, "Local rating");
            yield return Click("primary");
            _validationSeed = 287045;
            yield return Click("primary");
            yield return ContinueRoute(false);
            Check(_run.Phase == Phase.Stranded && _run.Chips == 60 && _book.total == 2, "Stranding");
            yield return Snapshot("13-stranded");
            yield return Click("primary");
            yield return Click("daily");
            Check(_run.Daily, "Daily mode");
            yield return Click("choice1");
            Check(_run.Outer && _run.Target == 125 && _run.Gain(Band.Beacon, 20) == 43, "Offshore bonus");
            yield return Snapshot("14-offshore");
            yield return Click("options");
            yield return Click("home");
            _validationSeed = 287043;
            yield return Click("fresh");
            yield return Click("confirm");
            yield return ContinueRoute(true);
            Check(_book.total == 3 && _book.pending == null, "Final checkpoint");
            yield return Click("log");
            yield return Snapshot("15-log");
            yield return Click("log2");
            yield return Snapshot("16-detail");
            yield return Click("next");
            yield return Click("primary");
            yield return Click("export");
            Check(_exportInfo.StartsWith("CSV"), "Export");
            yield return Click("close");
            yield return Click("primary");
            Check(View == "Home" && _qaErrors == 0, "Exit state");

            // 동일한 세 눈으로 세 선택을 재현한다. 기존 CSV 집계에는 실험 항해를 넣지 않는다.
            _validationSeed = 287054;
            for (int pick = 0; pick < 3; ++pick)
            {
                _book.pending = null;
                Redraw();
                yield return Click("duel");
                yield return Click("choice0");
                Check(!_picked && !_buttons.ContainsKey("primary"), "Manual selection");
                if (pick == 0) yield return Snapshot("17-no-default");
                yield return Click("choice1");
                yield return Click("stake2");
                yield return Click("primary");
                Check(_run.Phase == Phase.Fork && _run.Right == 0 && _run.Left == 6, "Fork");
                if (pick == 0)
                {
                    yield return Click("options");
                    yield return Click("home");
                    yield return Click("primary");
                    Check(_run.Phase == Phase.Fork && _run.Right == 0, "Restored fork");
                    yield return Snapshot("18-fork");
                }
                yield return Click("choice" + pick);
                Check(_run.Sum == 12 && _run.Phase == Phase.Reveal, "Last die");
                yield return Snapshot("19-choice-" + pick);
                if (pick == 0) yield return Click("steer");
                else yield return Click("primary");
                Check(_run.Chips == (pick == 0 ? 100 : pick == 1 ? 80 : 20), "Choice payout");
                yield return Click("options");
                yield return Click("home");
            }
            File.WriteAllText(Path.Combine(_validationDir, "ui.csv"), _trace.ToString());
            File.WriteAllLines(Path.Combine(_validationDir, "layout.txt"), _layout);
            string result = $"{{\"width\":{Screen.width},\"height\":{Screen.height},\"clicks\":{_clicked}," +
                $"\"screens\":{_screens},\"errors\":{_qaErrors},\"layout\":{_layout.Count}," +
                $"\"runs\":{_book.total},\"wins\":{_book.wins},\"end\":\"{View}\",\"isolated\":true}}";
            File.WriteAllText(Path.Combine(_validationDir, "summary.json"), result + "\n");
            Debug.Log("TIDEWAY_QA_OK " + result);
            _validationDone = true;
            Application.logMessageReceived -= TrackError;
            Application.Quit(_layout.Count == 0 ? 0 : 4);
        }

        private IEnumerator ContinueRoute(bool offshore)
        {
            int limit = 64;
            while (!_run.Finished && --limit > 0)
            {
                if (_run.Phase == Phase.Chart) yield return Click(offshore ? "choice1" : "choice0");
                else if (_run.Phase == Phase.Outfit) yield return Click(_run.Has(Gear.Rudder) ? "choice2" : "choice0");
                else if (_run.Phase == Phase.Bet)
                {
                    int side = _run.Helms > 0 && (_run.Red == 3 || _run.Red == 4) ? 1 : _run.Red <= 3 ? 0 : 2;
                    yield return Click("choice" + side);
                    yield return Click("stake" + MaxStake());
                    yield return Click("primary");
                    if (_run.Seed == 287054 && _run.Turns.Count == 2) yield return Snapshot("11-hit");
                }
                else if (_run.Phase == Phase.Reveal) yield return Click(_run.Correction != 0 ? "steer" : "primary");
            }
            Check(limit > 0, "Non-terminating voyage");
        }
    }
}

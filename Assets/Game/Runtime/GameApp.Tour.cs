using System;
using System.Collections;
using System.IO;
using System.Text;
using Tideway.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using static Tideway.Look;

namespace Tideway
{
    // 실제 게임의 카메라와 입력 경로를 통해 한 항해를 24fps로 기록한다.
    // 격리 검증 옵션과 -recordTour를 함께 지정해야만 파일을 쓴다.
    public sealed partial class GameApp
    {
        private bool _filming;
        private int _filmFrame;
        private float StageTime => _filming ? _filmFrame / 24f : Time.unscaledTime;

        private IEnumerator RecordTour()
        {
            _validationSeed = 287054;
            _filming = true;
            Time.captureFramerate = 24;
            while (!Application.isBatchMode && !UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
            yield return null;
            var cuts = new (float at, string button)[]
            {
                (2.1f, "primary"), (4.3f, "choice0"),
                (5.7f, "choice1"), (6.7f, "stake2"), (8.0f, "primary"), (11.0f, "steer"),
                (13.4f, "choice0"), (15f, "choice0"),
                (16.3f, "primary"), (18.3f, "steer"),
                (19.45f, "primary"), (21.15f, "primary"),
                (22.18f, "primary"), (23.85f, "primary"),
                (24.90f, "primary"), (26.50f, "steer"),
                (27.65f, "primary"), (29.3f, "primary"),
                (31.0f, "choice2"), (32.4f, "choice0"),
                (33.25f, "primary"), (34.75f, "primary"),
                (35.4f, "choice1"), (36.02f, "primary"), (37.55f, "primary"),
                (38.22f, "choice1"), (38.82f, "primary"), (40.3f, "primary"),
                (41.25f, "primary"), (43.1f, "primary")
            };
            var folder = Path.Combine(_validationDir, "Frames");
            Directory.CreateDirectory(folder);
            var cues = new StringBuilder("frame,sound,action,view\n");
            Vector2 previous = new Vector2(800, -627);
            var cursor = Node(_canvas, "Demo pointer", 0, 0, 0, 0);
            Icon(cursor, Mark.Diamond, -12, -11, 28, Deep);
            Icon(cursor, Mark.Diamond, -11, -11, 22, Paper);
            Icon(cursor, Mark.Diamond, -7, -7, 14, C(0xE4542D));
            int next = 0;
            var cam = _canvas.GetComponent<Canvas>().worldCamera;
            for (_filmFrame = 0; _filmFrame < 48 * 24; ++_filmFrame)
            {
                yield return null;
                if (_qaErrors > 0) yield break;
                cursor.SetAsLastSibling();
                Canvas.ForceUpdateCanvases();
                if (next < cuts.Length)
                {
                    var item = cuts[next];
                    int due = Mathf.RoundToInt(item.at * 24);
                    if (_filmFrame >= due - 13 && _buttons.TryGetValue(item.button, out var button))
                    {
                        var r = (RectTransform)button.transform;
                        float padding = r.rect.height > 140 ? .36f : .18f;
                        Vector2 target = _canvas.InverseTransformPoint(r.TransformPoint(
                            new Vector3(r.rect.width * .22f, -r.rect.height * padding, 0)));
                        target += new Vector2(800, -450);
                        float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(due - 13, due - 3, _filmFrame));
                        cursor.anchoredPosition = Vector2.Lerp(previous, target, t);
                        var pointer = new PointerEventData(EventSystem.current)
                        {
                            position = RectTransformUtility.WorldToScreenPoint(cam, cursor.position),
                            button = PointerEventData.InputButton.Left
                        };
                        if (_filmFrame == due - 3) button.OnPointerEnter(pointer);
                        if (_filmFrame == due)
                        {
                            if (SpotNeedsRender(item.button)) RenderForReadback(false);
                            _hits.Clear();
                            EventSystem.current.RaycastAll(pointer, _hits);
                            Check(_hits.Count > 0 && _hits[0].gameObject.GetComponentInParent<Hotspot>() == button,
                                "Tour hit test " + item.button);
                            string sound = _run?.Phase == Phase.Bet && item.button == "primary" ? "roll" :
                                _run?.Phase == Phase.Reveal && (item.button == "steer" || _run.Hit) ? "gain" : "chip";
                            cues.Append($"{_filmFrame},{sound},{item.button},{View}\n");
                            ExecuteEvents.ExecuteHierarchy(_hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                            previous = target;
                            next++;
                            cursor.SetAsLastSibling();
                        }
                    }
                    if (_filmFrame > due) throw new InvalidOperationException("Missing movie input " + item.button + " at " + View);
                }
                else cursor.gameObject.SetActive(false);
                var frame = RenderForReadback(true);
                File.WriteAllBytes(Path.Combine(folder, _filmFrame.ToString("D4") + ".jpg"), frame.EncodeToJPG(96));
                Destroy(frame);
                if (_filmFrame % 120 == 0) Debug.Log("TIDEWAY_TOUR_FRAME " + _filmFrame);
            }
            Check(_run.Phase == Phase.Arrived && _run.Chips == 235 && _run.Turns.Count == 10, "Tour result");
            File.WriteAllText(Path.Combine(_validationDir, "cues.csv"), cues.ToString());
            Debug.Log("TIDEWAY_TOUR_OK 1152 frames");
            _validationDone = true;
            Application.Quit(0);
        }
    }
}

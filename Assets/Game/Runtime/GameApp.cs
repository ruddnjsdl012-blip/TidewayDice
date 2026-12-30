using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Tideway.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Tideway.Look;

namespace Tideway
{
    public sealed partial class GameApp : MonoBehaviour
    {
        private enum Overlay { None, Rules, Options, Log, Replace, Detail, Exit }
        private static readonly string[] Bands = { "썰물", "등대", "밀물" };
        private static readonly string[] Ranges = { "3 ~ 9", "10 · 11", "12 ~ 18" };
        private static readonly Mark[] Symbols = { Mark.Ebb, Mark.Beacon, Mark.Flood };
        private static readonly string[] Upgrades = { "보조 키", "안전망", "빛의 렌즈", "대형 윈치" };
        private static readonly Mark[] Badges = { Mark.Wheel, Mark.Net, Mark.Lantern, Mark.Winch };
        private static readonly Color[] Accents = { Mint, Gold, Coral };
        private readonly Dictionary<string, Hotspot> _buttons = new Dictionary<string, Hotspot>();
        private TableRules _rules;
        private Voyage _run, _detail;
        private PlayerJournal _book;
        private DiceStage _stage;
        private SalonAudio _sound;
        private RectTransform _canvas, _root;
        private Overlay _overlay;
        private bool _home = true, _newDaily, _rolling;
        private float _startRoll, _autoAt;
        private bool _newShowdown, _rightOnly, _picked;
        private bool AutoResult => _run != null && _run.Showdown && _run.Phase == Phase.Reveal &&
            !_rolling && _run.Correction == 0;
        private int _stakeIndex = 1;
        private Band _band;
        private int _w, _h, _logPage, _detailPage, _rulePage;
        private int _inputFrame = -1;
        private string _exportInfo;
        private bool _isolated;
        private int _validationSeed;
        private string _validationDir;

        public string View => _overlay != Overlay.None ? _overlay.ToString() :
            _home ? "Home" : _rolling ? "Rolling" : _run.Phase.ToString();
        public Voyage Current => _run;
        public RectTransform Page => _root;
        public bool AudioReady => _sound.Ready;
        public bool Ready => !_rolling && _inputFrame != Time.frameCount;
        public IReadOnlyDictionary<string, Hotspot> Buttons => _buttons;
        public int Count => _book.total;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            _rules = JsonUtility.FromJson<TableRules>(Resources.Load<TextAsset>("Rules/voyage").text);
            _rules.Validate();
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
            int tutorial = TidewayPractice();
            _practice = tutorial != 0;
            _newShowdown = tutorial == 2;
#else
            string[] args = Environment.GetCommandLineArgs();
            _isolated = Array.IndexOf(args, "-tidewayQA") >= 0;
#endif
            if (_isolated)
            {
                _validationDir = Path.Combine(Directory.GetCurrentDirectory(), "LocalOnly", "PlayerQA");
                _validationSeed = 287043;
            }
            _book = PlayerJournal.Load(_rules, _isolated || _practice);
            _sound = gameObject.AddComponent<SalonAudio>();
            _sound.Open(_book);
            var dice = new GameObject("Dice studio");
            dice.transform.SetParent(transform, false);
            _stage = dice.AddComponent<DiceStage>();

            var c = new GameObject("Tideway / HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = (RectTransform)c.transform;
            _canvas.SetParent(transform, false);
            var display = c.GetComponent<Canvas>();
            display.renderMode = RenderMode.ScreenSpaceCamera;
            display.worldCamera = Camera.main;
            display.planeDistance = 2f;
            display.worldCamera.allowHDR = false;
            var scaler = c.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!EventSystem.current)
            {
                var e = new GameObject("Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                e.GetComponent<EventSystem>().sendNavigationEvents = false;
                e.transform.SetParent(transform, false);
            }
            if (_practice) NewVoyage();
            else Redraw();
            if (_isolated) BeginValidation();
        }

        private void Update()
        {
            if (_w != Screen.width || _h != Screen.height) Redraw();
            if (_rolling)
            {
                float t = (StageTime - _startRoll) / (_run.Showdown ? (_rightOnly ? .69f : .5f) : .68f);
                _stage.Evaluate(Mathf.Clamp01(t));
                if (t >= 1)
                {
                    _rolling = false;
                    _inputFrame = Time.frameCount;
                    RevealFeedback();
                    Redraw();
                }
                return;
            }
            // 메뉴가 열려 있거나 다른 탭에 있을 때는 결과를 넘기지 않는다.
            if (AutoResult)
            {
                if (_overlay != Overlay.None || !Application.isFocused) _autoAt = StageTime + 1.55f;
                else if (StageTime >= _autoAt)
                {
                    _inputFrame = Time.frameCount;
                    Settle(false);
                    return;
                }
            }
            var keyboard = Keyboard.current;
            if (!Ready || _isolated || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_overlay != Overlay.None) Close();
                else Show(Overlay.Options);
                return;
            }

            if (keyboard.f1Key.wasPressedThisFrame) { Tap(_overlay == Overlay.Rules ? "close" : "rules"); return; }
            if (_overlay == Overlay.None && _home && keyboard.cKey.wasPressedThisFrame)
            {
                Tap(_book.pending == null ? "primary" : "fresh");
                return;
            }
            if (_overlay == Overlay.None && _run != null && _run.Phase == Phase.Fork &&
                (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) { Tap("choice0"); return; }
            if (keyboard.digit1Key.wasPressedThisFrame) { Tap("choice0"); return; }
            if (keyboard.digit2Key.wasPressedThisFrame) { Tap("choice1"); return; }
            if (keyboard.digit3Key.wasPressedThisFrame) { Tap("choice2"); return; }
            if (keyboard.digit4Key.wasPressedThisFrame) { Tap("choice3"); return; }
            if (keyboard.leftArrowKey.wasPressedThisFrame) { Tap("stake" + Mathf.Max(0, _stakeIndex - 1)); return; }
            if (keyboard.rightArrowKey.wasPressedThisFrame) { Tap("stake" + Mathf.Min(2, _stakeIndex + 1)); return; }
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                Tap(_home && _overlay == Overlay.None && _book.pending == null ? "duel" : "primary");
            if (keyboard.rKey.wasPressedThisFrame) Tap("steer");
        }

        private void Redraw()
        {
            _w = Screen.width;
            _h = Screen.height;
            if (_root)
            {
                _root.gameObject.SetActive(false);
                Destroy(_root.gameObject);
            }
            _buttons.Clear();
            _root = Node(_canvas, View, 0, 0, 1600, 900);
            _root.anchorMin = _root.anchorMax = new Vector2(.5f, .5f);
            _root.anchoredPosition = Vector2.zero;
            Panel(_root, -8000, -8000, 17600, 16900, C(0x04191D));
            Picture(_root, _home ? "Nightliner" : "Compass", 0, 0, 1600, 900);
            if (_home) DrawHome();
            else if (_run.Phase == Phase.Chart) DrawChart();
            else if (_run.Phase == Phase.Outfit) DrawGear();
            else if (_run.Finished) DrawSummary();
            else DrawTable();

            ReportBrowserScreen();
            if (_overlay == Overlay.None) return;
            _buttons.Clear();
            Panel(_root, -6000, -6000, 13600, 12900, C(0x010D14, .79f)).raycastTarget = true;
            switch (_overlay)
            {
                case Overlay.Rules: DrawRules(); break;
                case Overlay.Options: DrawOptions(); break;
                case Overlay.Log: DrawLog(); break;
                case Overlay.Detail: DrawDetail(); break;
                case Overlay.Exit:
                case Overlay.Replace: DrawConfirm(); break;
            }
        }

        private void Bind(RectTransform rect, string id, Action action, bool sound = true)
        {
            rect.name = id;
            var spot = rect.gameObject.AddComponent<Hotspot>();
            spot.Bind(() =>
            {
                if (!Ready || !_buttons.TryGetValue(id, out var current) || current != spot) return;
                _inputFrame = Time.frameCount;
                if (sound) _sound.Chip();
                action();
            }, !_book.quick);
            _buttons.Add(id, spot);
        }

        private RectTransform ActionButton(Transform parent, string id, string text, float x, float y, float w, float h,
            Action action, Tone tone = Tone.Dark, int size = 23, Mark? icon = null, bool active = true, bool sound = true)
        {
            var face = ButtonFace(parent, x, y, w, h, text, tone, size, icon, active);
            if (active) Bind(face, id, action, sound);
            return face;
        }

        private void Tap(string key)
        {
            if (_buttons.TryGetValue(key, out Hotspot item)) item.Press();
        }

        private void Show(Overlay overlay)
        {
            _overlay = overlay;
            _rulePage = _logPage = _detailPage = 0;
            _exportInfo = "";
            Redraw();
        }

        private void Close()
        {
            _overlay = _overlay == Overlay.Detail ? Overlay.Log : Overlay.None;
            Redraw();
        }

        private void Home()
        {
            _overlay = Overlay.None;
            _home = true;
            _run = null;
            Redraw();
        }

        private void RequestNew(bool daily, bool showdown = false)
        {
            _newDaily = daily;
            _newShowdown = showdown;
            if (_book.pending != null) Show(Overlay.Replace);
            else NewVoyage();
        }

        private void NewVoyage()
        {
            int seed = _newDaily ? int.Parse(DateTime.UtcNow.AddHours(9).ToString("yyyyMMdd", CultureInfo.InvariantCulture)) :
                (_practice ? 287054 : _isolated ? _validationSeed : Guid.NewGuid().GetHashCode() & int.MaxValue);
            _run = new Voyage(_rules, seed == 0 ? 1 : seed, _newDaily, _newShowdown);
            _home = false;
            _overlay = Overlay.None;
            _stakeIndex = 1;
            if (_practice && !_newDaily)
            {
                _run.Chart(false);
                _stakeIndex = 2;
            }
            Advance();
        }

        private void Resume()
        {
            _run = Voyage.Restore(_rules, _book.pending);
            _home = false;
            _stakeIndex = Mathf.Min(1, MaxStake());
            _autoAt = StageTime + 1.55f;
            SetDefaultBand();
            Redraw();
        }

        private void SetDefaultBand()
        {
            _picked = !_run.Showdown || _run.Phase != Phase.Bet || (_practice && _run.Turns.Count == 0);
            _band = _run.Phase == Phase.Reveal || _run.Phase == Phase.Fork ? _run.Guess :
                _practice && !_run.Daily && _run.Turns.Count == 0 ? Band.Beacon :
                _run.Red <= 3 ? Band.Ebb : Band.Flood;
        }

        private int MaxStake() => _run.Chips >= _rules.stakes[2] ? 2 : _run.Chips >= _rules.stakes[1] ? 1 : 0;

        private void Advance()
        {
            _book.Checkpoint(_run);
            _stakeIndex = Mathf.Min(_stakeIndex, MaxStake());
            SetDefaultBand();
            Redraw();
        }

        private void Roll()
        {
            if (!_picked) return;
            _run.Roll(_band, _rules.stakes[_stakeIndex]);
            AnimateRoll(false);
        }

        private void FinalDie(Band band, bool doubleDown)
        {
            _run.Finish(band, doubleDown);
            AnimateRoll(true);
        }

        private void AnimateRoll(bool lastOnly)
        {
            _rightOnly = lastOnly;
            _sound.Throw();
            _rolling = !_book.quick;
            _startRoll = StageTime;
            if (!_rolling) RevealFeedback();
            Advance();
        }

        private void RevealFeedback()
        {
            if (!AutoResult) return;
            _autoAt = StageTime + (_book.quick ? .95f : 1.55f);
            _sound.Chip(_run.Hit);
        }

        private void Settle(bool steer)
        {
            bool paidSound = AutoResult;
            var turn = _run.Settle(steer);
            if (!paidSound) _sound.Chip(turn.Won);
            Advance();
        }

        private void Export()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                if (TidewaySaveCsv(_book.BuildCsv(_rules), _practice ? 1 : 0) == 0)
                    throw new IOException("Browser download denied");
                _exportInfo = "CSV 다운로드 요청 완료   ·   브라우저 다운로드 목록을 확인하세요";
#else
                string path = _book.Export(_rules, _isolated ? _validationDir : Application.persistentDataPath);
                _exportInfo = "CSV 저장 완료   ·   경로를 복사했습니다";
                if (!_isolated) GUIUtility.systemCopyBuffer = path;
#endif
                Debug.Log("TIDEWAY_EXPORT_OK");
            }
            catch (Exception)
            {
                _exportInfo = "저장 실패   ·   폴더 접근 권한을 확인해 주세요";
            }
            Redraw();
        }

        private static string Signed(int amount) => amount > 0 ? "+" + amount : amount.ToString();
        private static string Percent(int n) => (100f * n / 36).ToString("0.#", CultureInfo.InvariantCulture) + "%";

        private string GearInfo(Gear gear)
        {
            switch (gear)
            {
                case Gear.Rudder: return "항구마다 조타권 1개 추가";
                case Gear.Net: return $"항구 첫 실패 시 {_rules.refund}칩 환급";
                case Gear.Lantern: return $"등대 적중 시 {_rules.beacon}칩 추가";
                default: return $"{_rules.stakes[2]}칩 베팅 적중 시 {_rules.heavy}칩 추가";
            }
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        partial void BeginValidation();
    }
}

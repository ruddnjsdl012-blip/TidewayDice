using System;
using Tideway.Core;
using UnityEngine;
using static Tideway.Look;

namespace Tideway
{
    public sealed partial class GameApp
    {
        private RectTransform Modal(string heading, float w, float h)
        {
            var m = Node(_root, "Dialog", (1600 - w) * .5f, (900 - h) * .5f, w, h);
            Card(m, Brass);
            Icon(m, Mark.Rose, 41, 29, 55, Gold);
            Label(m, heading, 110, 23, w - 225, 67, 33, Paper, Left, Face.Bold);
            ActionButton(m, "close", "", w - 94, 30, 52, 52, Close, Tone.Quiet, 22, Mark.Close);
            Line(m, 43, 106, w - 86);
            return m;
        }

        private void DrawOptions()
        {
            var p = Modal("설정과 메뉴", 690, 636);
            string[] labels = { "배경 음악", "효과음", "빠른 진행   ·   굴림 연출 생략" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                float y = 134 + i * 82;
                bool enabled = i == 0 ? !_book.muteMusic : i == 1 ? !_book.muteEffects : _book.quick;
                Label(p, labels[i], 55, y, 412, 60, 23, Paper, Left);
                ActionButton(p, "toggle" + i, enabled ? "켜짐" : "꺼짐", 475, y + 2, 155, 56,
                    () =>
                    {
                        if (k == 0) _book.muteMusic = !_book.muteMusic;
                        else if (k == 1) _book.muteEffects = !_book.muteEffects;
                        else _book.quick = !_book.quick;
                        _book.Commit();
                        _sound.Configure(_book);
                        Redraw();
                    }, enabled ? Tone.Aqua : Tone.Quiet, 21);
            }
            Rule(p, 57, 393, 576);
            Label(p, _practice ? "연습 중입니다. 새로고침하면 초기화됩니다." :
                _home ? "오늘의 항해는 한국 시각 자정에 바뀝니다." :
                _run.Finished ? "항해 결과를 일지에서 다시 볼 수 있습니다." : "진행 상황은 선택할 때마다 자동 저장됩니다.",
                37, 409, 616, 46, 20, Fog);
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_home) ActionButton(p, "how", "게임 방법", 54, 478, 277, 69, () => Show(Overlay.Rules), Tone.Dark);
#else
            if (_home) ActionButton(p, "quit", "게임 종료", 54, 478, 277, 69, () => Show(Overlay.Exit), Tone.Dark);
#endif
            else ActionButton(p, "home", "출항 화면", 54, 478, 277, 69, Home, Tone.Dark);
            ActionButton(p, "primary", "돌아가기", 350, 478, 282, 69, Close, Tone.Gold);
            Label(p, "TIDEWAY DICE     /     " + Application.version, 35, 568, 620, 38, 16, Brass, Mid, Face.Bold);
        }

        private void DrawConfirm()
        {
            bool exit = _overlay == Overlay.Exit;
            var p = Modal(exit ? "게임 종료" : "기존 항해 종료", 765, 360);
            Label(p, exit ? "게임을 종료할까요?" : "새 항해를 시작하면 이어하기 기록이 사라집니다.",
                50, 132, 665, 79, 24, Paper);
            ActionButton(p, "cancel", "취소", 55, 241, 308, 66, Close);
            ActionButton(p, "confirm", exit ? "종료" : "새 항해 시작", 385, 241, 324, 66, () =>
            {
                if (exit) Quit();
                else NewVoyage();
            }, Tone.Danger);
        }

        private void DrawRules()
        {
            var p = Modal("게임 방법", 1030, 730);
            string[] titles = _rulePage == 0 ? new[] { "일반은 한 번에, 승부는 도중에 한 번 더", "빨간 눈을 먼저 확인하세요", "구간과 판돈을 선택하세요", "한 칸 차이는 조타로 살릴 수 있어요" } :
                new[] { "확률은 빨간 눈에 따라 바뀝니다", "다음 항구에 장비를 가져가세요", "칩과 기록 점수는 쓰임이 다릅니다", "승부 항해는 마지막 눈을 따로 굴릴 수 있습니다" };
            string[] bodies = _rulePage == 0 ? new[]
            {
                $"시작 자금은 {_rules.start}칩입니다. 각 항구에서 정해진 기회 안에 목표 칩을 모으세요.\n세 항구를 통과하면 완주합니다. 외항은 목표와 적중 보상이 모두 큽니다.",
                "이미 보이는 빨간 주사위에 흰 주사위 두 개를 더한 합을 예측합니다.\n썰물은 3~9, 등대는 10~11, 밀물은 12~18입니다.",
                $"판돈은 {string.Join(", ", _rules.stakes)}칩입니다. 적중하면 표시된 순익을 얻고 실패하면 판돈을 잃습니다.\n남은 기회가 없거나 최소 판돈보다 칩이 적으면 항해가 끝납니다.",
                $"예를 들어 등대에 걸고 합계가 9라면 조타권으로 10을 만들 수 있습니다.\n항구마다 조타권 {_rules.helm}개를 받습니다. 승부 항해에서 더블을 고르면 이번 손익이 두 배입니다."
            } : new[]
            {
                "흰 주사위 두 개의 조합은 36가지입니다. 빨간 눈이 3일 때 등대는 11가지입니다.\n조타권이 있으면 9가지를 더 살릴 수 있습니다. 막대의 금색 부분이 이만큼입니다.",
                "입항하면 장비를 무료로 하나 얻습니다. 장비 효과와 초과 칩은 다음 항구로 넘어갑니다.\n이미 다음 목표를 채웠다면 항로를 선택한 직후에 입항합니다.",
                $"외항은 목표가 {_rules.outerTarget}칩 높고 적중할 때마다 {_rules.outerBonus}칩을 더 줍니다. 외항을 통과할 때마다\n기록에 {_rules.outerPoints}점이 추가됩니다. 최고 기록은 완주했을 때만 갱신됩니다.",
                "전환은 조타권 1개로 적중 눈이 2개 이상 많은 구간에 옮깁니다. 더블은 항구마다 한 번,\n적중 눈 2~5개에 판돈의 두 배를 보유해야 합니다. 둘 다 그 판은 조타할 수 없습니다."
            };
            for (int i = 0; i < 4; ++i)
            {
                float y = 126 + 119 * i;
                Label(p, "0" + (i + 1 + 4 * _rulePage), 46, y, 75, 52, 28, Gold, Mid, Face.Display);
                Label(p, titles[i], 134, y, 821, 46, 24, Paper, Left, Face.Bold);
                Label(p, bodies[i], 134, y + 42, 852, 68, 20, Pale, Left);
            }
            Line(p, 43, 610, 944);
            Label(p, $"{_rulePage + 1}   /   2", 63, 631, 185, 56, 20, Fog, Left);
            if (_rulePage == 1) ActionButton(p, "previous", "이전", 503, 633, 186, 56, () => { _rulePage--; Redraw(); });
            ActionButton(p, "primary", _rulePage == 0 ? "다음" : "확인", 708, 633, 264, 56, () =>
            {
                if (_rulePage == 1) Close();
                else { _rulePage++; Redraw(); }
            }, Tone.Gold, 22, Mark.Arrow);
        }

        private void DrawLog()
        {
            var p = Modal("항해 일지", 1040, 754);
            int size = _book.records.Count;
            Label(p, $"총 {_book.total}회     /     완주 {_book.wins}회     /     최고 {_book.best}점",
                51, 119, 650, 61, 23, Gold, Left, Face.Bold);
            Label(p, "최근 12회만 상세 기록 보관", 647, 121, 340, 57, 18, Fog, Right);
            if (size == 0)
            {
                Icon(p, Mark.Log, 466, 252, 108, Brass);
                Label(p, "첫 항해를 마치면 이곳에 결과가 남습니다.", 69, 383, 902, 72, 26, Pale);
            }
            for (int index = 0; index < 6; index++)
            {
                int k = _logPage * 6 + index;
                if (k >= size) break;
                var entry = _book.records[k];
                var row = Node(p, "Record", 48, 186 + 68 * index, 944, 61);
                Panel(row, 0, 0, 944, 61, index % 2 == 0 ? Alpha(Sea, .83f) : Alpha(Deep, .7f), Alpha(Brass, .32f), 7);
                Label(row, entry.arrived ? "완주" : "종료", 22, 2, 79, 56, 21, entry.arrived ? Mint : Coral, Left, Face.Bold);
                Label(row, (entry.log.showdown ? "승부  " : entry.log.daily ? "오늘  " : "일반  ") + entry.log.seed, 119, 2, 259, 56, 19, Pale, Left);
                Label(row, $"{entry.ports}항구  /  {entry.rolls}판", 370, 2, 202, 56, 19, Pale);
                Label(row, entry.rating == 0 ? "의견 없음" : "난이도 " + entry.rating, 582, 2, 145, 56, 18, Fog);
                Label(row, entry.points + "점", 728, 2, 124, 56, 21, Gold, Right, Face.Bold);
                Icon(row, Mark.Arrow, 884, 15, 31, Paper);
                Bind(row, "log" + index, () =>
                {
                    _detail = Voyage.Restore(_rules, entry.log);
                    _detailPage = 0;
                    _overlay = Overlay.Detail;
                    Redraw();
                });
            }
            if (size > 6) ActionButton(p, "flip", _logPage == 0 ? "이전 기록" : "최근 기록", 49, 626, 190, 56,
                () => { _logPage = 1 - _logPage; Redraw(); }, Tone.Quiet, 20);
            if (size > 0) ActionButton(p, "export", ExportAction, 664, 626, 324, 56, Export, Tone.Dark, 20);
            string note = _practice ? "연습 기록은 페이지를 닫거나 새로고침하면 사라집니다." :
                "기록을 선택하면 매 판의 결과를 볼 수 있습니다. 이 기기에만 저장됩니다.";
            Label(p, string.IsNullOrEmpty(_exportInfo) ? note : _exportInfo,
                53, 688, 935, 38, 17, Fog, Left);
        }

        private void DrawDetail()
        {
            var p = Modal("항해 상세   /   " + _detail.Seed, 1080, 776);
            string[] cols = { "항구", "주사위", "선택", "판돈", "조타", "손익", "잔액" };
            float[] x = { 46, 190, 376, 523, 649, 785, 913 };
            for (int i = 0; i < 7; ++i)
                Label(p, cols[i], x[i], 116, i == 1 ? 169 : 120, 48, 20, Gold, Mid, Face.Bold);
            for (int i = 0; i < 9; i++)
            {
                int k = _detailPage * 9 + i;
                if (k >= _detail.Turns.Count) break;
                var t = _detail.Turns[k];
                string[] values = { (t.PortIndex + 1) + (t.Outer ? " 외항" : " 내항"), $"{t.Red} + {t.Left} + {t.Right}",
                    t.Switched ? Bands[(int)t.OriginalGuess] + "→" + Bands[(int)t.Guess] : Bands[(int)t.Guess],
                    t.Stake + (t.Doubled ? " × 2" : ""), t.Switched ? "전환" : t.Correction != 0 ? Signed(t.Correction) : "·",
                    Signed(t.Change), t.Balance.ToString() };
                float y = 170 + i * 53;
                if (i % 2 == 0) Panel(p, 44, y, 992, 50, Alpha(Sea, .71f));
                for (int c = 0; c < 7; c++)
                    Label(p, values[c], x[c], y, c == 1 ? 169 : 120, 50, 21,
                        c == 5 ? t.Won ? Mint : Coral : Paper);
            }
            Line(p, 44, 661, 992);
            Label(p, $"총 {_detail.Turns.Count}판   ·   최종 {_detail.Chips}칩", 56, 681, 360, 55, 20, Gold, Left);
            if (_detail.Turns.Count > 9) ActionButton(p, "next", _detailPage == 0 ? "다음 장" : "이전 장", 530, 679,
                211, 58, () => { _detailPage = 1 - _detailPage; Redraw(); }, Tone.Dark, 21);
            ActionButton(p, "primary", "일지로 돌아가기", 768, 679, 254, 58, Close, Tone.Gold, 21);
        }
    }
}

using System;
using Tideway.Core;
using UnityEngine;
using static Tideway.Look;

namespace Tideway
{
    public sealed partial class GameApp
    {
        private void DrawHome()
        {
            Panel(_root, 0, 660, 1600, 240, Color.clear, null, 0, 0, C(0x00191F, .95f));
            Panel(_root, 0, 0, 1600, 120, C(0x01171C, .42f), null, 0, 0, Color.clear);
            Icon(_root, Mark.Rose, 65, 39, 52, Gold);
            Label(_root, "M O O N L I T    L I N E S", 130, 45, 335, 42, 18, Gold, Left, Face.Bold);
            ActionButton(_root, "options", "설정", 1412, 43, 122, 52, () => Show(Overlay.Options), Tone.Quiet, 20, Mark.Menu);

            const float x = 68, w = 570;
            Rule(_root, x + 31, 157, w - 62, Brass);
            Label(_root, "TIDEWAY", x - 1, 166, w, 134, 106, Paper, Mid, Face.Display);
            Label(_root, "DICE", x - 2, 265, w, 160, 130, Gold, Mid, Face.Display);
            Line(_root, x + 25, 442, 118, Brass);
            Line(_root, x + w - 143, 442, 118, Brass);
            Label(_root, "달 빛    항 로", x, 412, w, 52, 29, Paper, Mid, Face.Bold);
            Label(_root, "마지막 한 알. 구간을 바꿀까, 두 배로 걸까?", x - 1, 471, w, 46, 23, Pale);

            bool resume = _book.pending != null;
            const float top = 541;
            if (resume)
            {
                ActionButton(_root, "primary", "이어서 항해", x + 35, top, 500, 78, Resume, Tone.Gold, 28, Mark.Arrow);
                ActionButton(_root, "duel", "새 승부", x + 35, top + 94, 156, 63, () => RequestNew(false, true), Tone.Aqua, 22);
                ActionButton(_root, "fresh", "일반 항해", x + 207, top + 94, 156, 63, () => RequestNew(false), Tone.Dark, 21);
                ActionButton(_root, "daily", "오늘의 항해", x + 379, top + 94, 156, 63, () => RequestNew(true), Tone.Dark, 21);
            }
            else
            {
                ActionButton(_root, "duel", "승부 항해", x + 55, top, 460, 79, () => RequestNew(false, true), Tone.Gold, 29, Mark.Play);
                ActionButton(_root, "primary", "일반 항해", x + 55, top + 94, 222, 63, () => RequestNew(false), Tone.Dark, 22);
                ActionButton(_root, "daily", "오늘의 항해", x + 293, top + 94, 222, 63, () => RequestNew(true), Tone.Dark, 22, Mark.Sun);
            }
            ActionButton(_root, "rules", "게임 방법", x + 55, top + 174, 222, 53, () => Show(Overlay.Rules), Tone.Quiet, 20, Mark.Info);
            ActionButton(_root, "log", "항해 일지", x + 293, top + 174, 222, 53, () => Show(Overlay.Log), Tone.Quiet, 20, Mark.Log);
            Icon(_root, Mark.Diamond, 68, 836, 16, Gold);
            Label(_root, _book.Recovered ? "일부 기록이 손상되어 복구 가능한 항해만 불러왔습니다." :
                "가상 칩 전용     /     구매 및 환전 불가", 98, 824, 650, 39, 17, Fog, Left);
            Label(_root, _book.wins > 0 ? $"최고 기록   {_book.best}점      ·      완주   {_book.wins}회" :
                "T I D E W A Y     /     V O L .   0 2", 918, 822, 616, 42, 18, Gold, Right, Face.Bold);
        }

        private void TopBar()
        {
            Panel(_root, 0, 0, 1600, 98, C(0x051D25, .96f), null, 0, 0, C(0x051D25, .84f));
            Line(_root, 0, 96, 1600, Brass, 1.7f);
            Icon(_root, Mark.Rose, 45, 20, 56, Gold);
            Label(_root, "TIDEWAY", 114, 15, 200, 38, 28, Paper, Left, Face.Display);
            Label(_root, "D  I  C  E", 115, 49, 126, 30, 19, Gold, Left, Face.Display);
            for (int i = 0; i < 3; ++i)
            {
                float x = 469 + i * 241;
                bool reached = _run.Completed > i, here = _run.PortIndex == i;
                Color ink = here ? Gold : reached ? Mint : Fog;
                Icon(_root, reached ? Mark.Tick : here ? Mark.Rose : Mark.Diamond, x, 30, 35, ink);
                Label(_root, _rules.ports[i].name, x + 45, 23, 142, 48, 22, ink, Left, here ? Face.Bold : Face.Body);
                if (i < 2) Line(_root, x + 161, 47, 59, reached ? Mint : Alpha(Fog, .4f));
            }
            ActionButton(_root, "rules", "규칙", 1314, 22, 112, 52, () => Show(Overlay.Rules), Tone.Quiet, 19, Mark.Info);
            ActionButton(_root, "options", "메뉴", 1438, 22, 112, 52, () => Show(Overlay.Options), Tone.Quiet, 19, Mark.Menu);
        }

        private void PageTitle(string small, string title, string sub)
        {
            TopBar();
            Label(_root, small, 200, 122, 1200, 41, 19, Gold, Mid, Face.Bold);
            Label(_root, title, 130, 162, 1340, 77, 50, Paper, Mid, Face.Bold);
            Label(_root, sub, 100, 242, 1400, 46, 23, Pale);
        }

        private void BottomNote(string note)
        {
            Panel(_root, 0, 808, 1600, 92, C(0x041D23, .78f), null, 0, 0, C(0x02161C, .94f));
            Line(_root, 0, 808, 1600, Alpha(Brass, .49f));
            Icon(_root, Mark.Diamond, 68, 844, 16, Brass);
            Label(_root, note, 100, 828, 1090, 49, 19, Pale, Left);
            string id = _run.Showdown ? "승부 항해   /   " : _run.Daily ? "오늘의 항해   /   " : "항해 번호   /   ";
            Label(_root, id + _run.Seed, 1120, 828, 411, 49, 19, Gold, Right, Face.Bold);
        }

        private void DrawChart()
        {
            PageTitle($"P O R T    0{_run.PortIndex + 1}    /    0{_rules.ports.Length}",
                _run.Port.name + " 항로 선택",
                $"현재 {_run.Chips}칩   ·   {_run.Port.turns}판 안에 목표 칩을 모으면 {(_run.PortIndex == 2 ? "항해를 완주합니다" : "다음 항구로 이동합니다")}");
            for (int i = 0; i < 2; i++)
            {
                bool outer = i == 1;
                int goal = _run.GoalFor(outer);
                bool dock = _run.Chips >= goal;
                var card = Node(_root, outer ? "Open Sea" : "Harbor", 166 + i * 656, 320, 612, 464);
                Card(card, outer ? Coral : Gold);
                Picture(card, outer ? "Offshore" : "Harbor", 13, 13, 586, 195);
                Line(card, 13, 208, 586, Brass);
                var tint = outer ? Coral : Mint;
                Label(card, outer ? "외항" : "내항", 36, 220, 115, 60, 37, Paper, Left, Face.Bold);
                Label(card, outer ? "거친 파도" : "잔잔한 바다", 127, 228, 200, 49, 21, tint, Left, Face.Bold);
                Label(card, $"목표  {goal}칩", 315, 222, 258, 58, 31, Gold, Right, Face.Bold);
                Label(card, outer ? $"매 적중 +{_rules.outerBonus}칩   ·   통과하면 기록 +{_rules.outerPoints}점" :
                    "낮은 목표   ·   기본 보상", 37, 280, 537, 43, 22, Pale, Left);
                Label(card, dock ? "이미 목표를 달성했습니다." : $"추가로 필요한 칩   {goal - _run.Chips}개",
                    37, 321, 537, 37, 19, Fog, Left);
                ButtonFace(card, 32, 374, 548, 63, dock ? "바로 입항" : outer ? "외항으로 출항" : "내항으로 출항",
                    outer ? Tone.Dark : Tone.Gold, 23, Mark.Arrow);
                Bind(card, "choice" + i, () => { _run.Chart(outer); Advance(); });
            }
            BottomNote(_run.PortIndex == 0 ? "첫 항해라면 내항을 추천합니다. 남은 칩은 다음 항구로 이어집니다." :
                "외항의 추가 점수는 항구 목표에 쓰는 칩과 별도로 계산합니다.");
        }

        private static void Card(RectTransform p, Color accent)
        {
            float w = p.rect.width, h = p.rect.height;
            Panel(p, 0, 8, w, h, Shadow, null, 18);
            Panel(p, 0, 0, w, h, C(0x113F45), accent, 18, 1.7f, C(0x041F29));
            Panel(p, 6, 6, w - 12, h - 12, Color.clear, Alpha(accent, .3f), 14, 1);
        }

        private void DrawGear()
        {
            PageTitle("P O R T    C L E A R", _run.Port.name + " 입항 성공",
                $"보유 {_run.Chips}칩   ·   남은 항해에 적용할 장비 하나를 무료로 선택하세요");
            int count = 5 - _run.Completed;
            float width = count == 4 ? 328 : 376;
            int slot = 0;
            for (int i = 0; i < 4; ++i)
            {
                Gear g = (Gear)i;
                if (_run.Has(g)) continue;
                float x = 800 - (width * count + 23 * (count - 1)) * .5f + slot * (width + 23);
                var card = Node(_root, "Outfit", x, 332, width, 410);
                var ink = i == 1 || i == 3 ? Mint : Gold;
                Card(card, Alpha(ink, .75f));
                Label(card, $"0{i + 1}   /   EQUIPMENT", 16, 28, width - 32, 33, 16, ink, Mid, Face.Bold);
                Icon(card, Badges[i], width / 2 - 60, 68, 120, ink);
                Rule(card, 47, 198, width - 94, ink);
                Label(card, Upgrades[i], 10, 212, width - 20, 56, 30, Paper, Mid, Face.Bold);
                Label(card, GearInfo(g), 8, 267, width - 16, 44, 20, Pale);
                ButtonFace(card, 28, 326, width - 56, 54, "장착", Tone.Dark, 22);
                Bind(card, "choice" + slot, () => { _run.Install(g); Advance(); });
                slot++;
            }
            BottomNote("장비 효과는 이번 항해가 끝날 때까지 유지됩니다.");
        }

        private void DrawSummary()
        {
            bool ok = _run.Phase == Phase.Arrived;
            PageTitle(ok ? "V O Y A G E    C L E A R" : "E N D    O F    V O Y A G E",
                ok ? "달빛 항로 완주" : "항해 종료", ok ? $"세 항구를 모두 통과했습니다. 이번 기록은 {_run.Score}점입니다." :
                _run.Chips < _rules.stakes[0] ? "최소 판돈이 부족합니다. 새 항해는 기본 칩으로 다시 시작합니다." :
                $"{_run.Port.name}까지 {_run.Target - _run.Chips}칩이 부족했습니다. 다음에는 항로와 판돈을 바꿔 보세요.");
            var card = Node(_root, "Receipt", 231, 316, 1138, 432);
            Card(card, ok ? Gold : Brass);
            var art = Picture(card, ok ? "Harbor" : "Offshore", 15, 15, 420, 402);
            var uv = art.uvRect;
            uv.x = ok ? .55f : .40f;
            art.uvRect = uv;
            Panel(card, 15, 171, 420, 246, Color.clear, null, 0, 0, C(0x001923, .98f));
            Icon(card, ok ? Mark.Trophy : Mark.Anchor, 48, 265, 58, Gold);
            Label(card, $"{_run.Completed} / 3  항구 통과", 53, 326, 365, 60, 31, Paper, Left, Face.Bold);
            var result = _book.records[0];
            string[] heads = { "남은 칩", "외항 보너스", "플레이 판수" };
            string[] vals = { $"{_run.Chips}", "+" + _run.Medals * _rules.outerPoints, $"{_run.Turns.Count}" };
            for (int i = 0; i < 3; ++i)
            {
                Label(card, heads[i], 466 + 214 * i, 35, 184, 40, 20, Fog);
                Label(card, vals[i], 466 + 214 * i, 76, 184, 68, 44, Gold, Mid, Face.Display);
            }
            Line(card, 480, 156, 609);
            Label(card, result.rating == 0 ? "이번 항해의 난이도는 어땠나요?" :
                _practice ? "연습 중에만 난이도 의견을 보관합니다." : "이 기기에 난이도 의견을 저장했습니다.",
                463, 173, 642, 42, 22, Paper, Mid, Face.Bold);
            for (int i = 1; i <= 5; ++i)
            {
                int rating = i;
                ActionButton(card, "rate" + i, i.ToString(), 615 + 71 * (i - 1), 230, 58, 54,
                    () => { result.rating = rating; _book.Commit(); Redraw(); },
                    i == result.rating ? Tone.Gold : Tone.Quiet, 21);
            }
            Label(card, "쉬움", 489, 232, 103, 48, 18, Fog, Right);
            Label(card, "어려움", 977, 232, 114, 48, 18, Fog, Left);
            ActionButton(card, "log", "항해 일지", 479, 327, 270, 66, () => Show(Overlay.Log), Tone.Dark, 22, Mark.Log);
            ActionButton(card, "primary", "출항 화면", 767, 327, 319, 66, Home, Tone.Gold, 23, Mark.Arrow);
            BottomNote("일지에서 매 판의 주사위와 손익을 다시 볼 수 있습니다.");
        }
    }
}

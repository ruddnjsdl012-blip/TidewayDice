using Tideway.Core;
using UnityEngine;
using static Tideway.Look;

namespace Tideway
{
    public sealed partial class GameApp
    {
        private void DrawTable()
        {
            TopBar();
            bool fork = _run.Phase == Phase.Fork;
            bool reveal = _run.Phase == Phase.Reveal || fork;
            bool open = reveal && !fork && !_rolling;
            int stake = reveal ? _run.Stake : _rules.stakes[_stakeIndex];
            int gain = reveal ? _run.WinAmount : _run.Gain(_band, stake);
            int cost = reveal ? _run.LossAmount : _run.Cost(stake);

            DrawBalance();
            DrawEquipment();
            Label(_root, $"{(_run.Outer ? "외항" : "내항")}      /      이번 항구  {_run.Used + 1}판째",
                508, 119, 584, 40, 21, Gold, Mid, Face.Bold);
            _stage.Show(_root, 440, 128, _run.Red, _run.Left, _run.Right, _rolling, _rolling && _rightOnly);
            for (int i = 0; i < 3; ++i)
            {
                string die = i == 0 ? "공개  " + _run.Red : fork && i == 2 ? "마지막 눈" :
                    i == 1 && ((fork && !_rolling) || (_rolling && _rightOnly)) ? "흰 눈  " + _run.Left :
                    !open ? _rolling ? "굴리는 중" : "미공개" :
                    "흰 눈  " + (i == 1 ? _run.Left : _run.Right);
                Label(_root, die, 513 + 202 * i, 354, 170, 41, 20, i == 0 ? Coral : Pale, Mid, Face.Bold);
                if (i < 2 && !_rolling) Icon(_root, Mark.Cross, 682 + 202 * i, 246, 34, Brass);
            }

            if (fork && !_rolling) { DrawFork(); return; }
            if (!open)
            {
                Label(_root, _rolling ? "주사위를 굴립니다" : !_picked ? "빨간 눈을 보고 구간을 고르세요" : "세 눈의 합은 어느 구간일까요?",
                    270, 395, 1060, 63, 35, Paper, Mid, Face.Bold);
            }
            else
            {
                bool rescue = _run.Correction != 0;
                string status = _run.Hit ? $"적중   +{gain}칩" :
                    rescue ? "한 칸 차이   ·   조타 가능" : $"빗나감   {Signed(-cost)}칩";
                string choice = _run.Doubled ? "더블    /    " : _run.Switched ? "전환    /    " : "";
                Label(_root, $"{choice}합계  {_run.Sum}     /     {Bands[(int)Odds.Of(_run.Sum)]}     ·     {status}",
                    175, 395, 1250, 63, 34, _run.Hit ? Mint : rescue ? Gold : Coral, Mid, Face.Bold);
            }

            for (int i = 0; i < 3; ++i) DrawBand((Band)i, stake, reveal);

            if (AutoResult)
            {
                int delta = _run.Hit ? gain : -cost;
                Label(_root, $"보유  {_run.Chips}칩    →    {After(delta)}", 112, 700, 780, 74, 29, Paper, Left, Face.Bold);
                ActionButton(_root, "primary", "바로 정산", 1060, 708, 378, 67, () => Settle(false), Tone.Dark, 23);
                BottomNote("자동 정산 중      /      다음 판은 구간을 고를 때까지 기다립니다.");
                return;
            }
            if (!reveal) DrawWager(stake);
            else if (open)
            {
                int adjustment = _run.Correction;
                int net = _run.Hit ? gain : -cost;
                string confirm = _run.Hit ? $"+{gain}칩 받기" : $"{Signed(net)}칩 정산";
                if (adjustment != 0)
                {
                    // 두 선택 뒤의 보유 칩을 나란히 보여 줘서 암산 없이 고르게 한다.
                    Label(_root, $"조타하면 합계 {_run.Sum}  →  {_run.Sum + adjustment}    ·    {Bands[(int)_band]} 적중\n" +
                        $"조타 후 {After(gain)}      /      정산 후 {After(-cost)}",
                        116, 699, 657, 92, 22, Paper, Left);
                    ActionButton(_root, "primary", confirm, 779, 706, 252, 77, () => Settle(false), Tone.Dark, 24, null, true, false);
                    ActionButton(_root, "steer", $"조타   {Signed(adjustment)}     +{gain}칩", 1053, 706, 420, 77,
                        () => Settle(true), Tone.Gold, 26, Mark.Wheel, true, false);
                }
                else
                {
                    string next = _run.Chips + net >= _run.Target ? "목표 달성   ·   정산하면 입항합니다." :
                        _run.Remaining == 1 || _run.Chips + net < _rules.stakes[0] ? "이번 판을 정산하면 항해가 끝납니다." :
                        $"정산 후 보유    {_run.Chips + net}칩        /        남은 기회    {_run.Remaining - 1}회";
                    Label(_root, next, 149, 699, 842, 92, 25, Paper, Left, Face.Bold);
                    ActionButton(_root, "primary", confirm, 1025, 706, 430, 77, () => Settle(false), Tone.Gold,
                        26, Mark.Arrow, true, false);
                }
            }
            else Label(_root, "·      ·      ·", 400, 706, 800, 77, 38, Gold);
            string hint = reveal ? (_run.Correction != 0 && open ? "R  조타권 사용       /       Space  조타 없이 정산" :
                "결과는 공개한 눈까지 포함한 세 주사위의 합입니다.") :
                "1 · 2 · 3  구간 선택       /       좌우 방향키  판돈 변경       /       Space  굴리기";
            BottomNote(hint);
        }

        private string After(int change)
        {
            int chips = _run.Chips + change;
            return $"{chips}칩" + (chips >= _run.Target ? " (목표 달성)" : "");
        }

        private void DrawBalance()
        {
            const float x = 107;
            Label(_root, "보유 칩", x, 154, 125, 40, 21, Fog, Left, Face.Bold);
            Label(_root, $"목표   {_run.Target}", x + 116, 154, 190, 40, 22, Gold, Right, Face.Bold);
            Icon(_root, Mark.Chip, x - 4, 204, 67, Paper, C(0xA1602F));
            Label(_root, _run.Chips.ToString(), x + 78, 191, 230, 89, 60, Paper, Left, Face.Display);
            Panel(_root, x, 285, 304, 9, C(0x001C24));
            Panel(_root, x, 285, 304 * Mathf.Clamp01(_run.Chips / (float)_run.Target), 9, Gold);
            Label(_root, $"목표까지   {_run.Target - _run.Chips}칩", x, 307, 307, 40, 20, Pale, Left);
            Label(_root, $"남은 기회   {_run.Remaining}회", x, 355, 190, 40, 21, Gold, Left, Face.Bold);
            for (int i = 0; i < _run.Port.turns; i++)
            {
                float width = 144f / _run.Port.turns;
                Icon(_root, Mark.Diamond, x + 162 + width * i, 364, Mathf.Min(23, width),
                    i < _run.Remaining ? Gold : Alpha(Fog, .32f));
            }
        }

        private void DrawEquipment()
        {
            const float x = 1190;
            Icon(_root, Mark.Wheel, x - 3, 148, 56, Gold);
            Label(_root, $"조타권   {_run.Helms}개", x + 67, 147, 250, 60, 28, Paper, Left, Face.Bold);
            Label(_root, _run.Showdown ? (_run.DoubleReady ? "더블   ·   1회 가능" : "더블   ·   사용 완료") :
                _run.Helms > 0 ? "합이 한 칸 빗나가면 구제" : "다음 항구에서 충전",
                x, 209, 325, 44, 20, Fog, Left);
            Line(_root, x, 263, 302);
            int slot = 0;
            for (int i = 0; i < 4; ++i)
            {
                if (!_run.Has((Gear)i)) continue;
                float y = 280 + slot++ * 54;
                Icon(_root, Badges[i], x, y, 39, Mint);
                Label(_root, GearSummary(i), x + 50, y - 3, 257, 44,
                    21, Pale, Left, Face.Bold);
            }
            if (slot == 0)
            {
                Label(_root, "첫 입항 후 장비 획득", x, 276, 340, 44, 20, Fog, Left);
                Label(_root, _run.Outer ? $"외항 적중 보너스   +{_rules.outerBonus}칩" : "내항   ·   기본 보상", x, 320, 340, 44, 20, Fog, Left);
            }
        }

        private string GearSummary(int i)
        {
            if (i == 0) return "보조 키   ·   조타권 +1";
            if (i == 1) return _run.NetReady ? $"안전망   ·   환급 {_rules.refund}칩" : "안전망   ·   사용함";
            if (i == 2) return $"등대 적중   +{_rules.beacon}칩";
            return $"{_rules.stakes[2]}칩 적중   +{_rules.heavy}칩";
        }

        private void DrawBand(Band band, int stake, bool reveal)
        {
            int i = (int)band;
            bool selected = _picked && _band == band;
            bool answer = reveal && !_rolling && Odds.Of(_run.Sum) == band;
            var tint = Accents[i];
            var card = Node(_root, "Prediction", 113 + i * 464, 481, 446, 189);
            Color outline = selected ? Gold : answer ? Mint : Alpha(Brass, .58f);
            Panel(card, 0, 6, 446, 189, Shadow, null, 14);
            Panel(card, 0, 0, 446, 189, selected ? C(0x24594F) : C(0x0B343B, .95f),
                outline, 14, selected ? 3.2f : answer ? 2.4f : 1.5f, selected ? C(0x0F3A39) : C(0x061F2A));
            if (selected)
            {
                Panel(card, 7, 7, 432, 175, Color.clear, Alpha(Gold, .4f), 10, 1);
                Icon(card, Mark.Diamond, 210, -12, 26, Gold);
            }
            Icon(card, Symbols[i], 22, 17, 65, tint);
            Label(card, Bands[i], 98, 18, 134, 59, 32, Paper, Left, Face.Bold);
            Label(card, Ranges[i], 221, 18, 192, 59, 30, tint, Right, Face.Bold);
            Line(card, 30, 86, 386, Alpha(outline, .52f));
            int hits = Odds.Hits(_run.Red, band);
            Label(card, Percent(hits), 31, 94, 186, 53, 33, Paper, Left, Face.Bold);
            Label(card, $"+{(selected && reveal ? _run.WinAmount : _run.Gain(band, stake))}칩", 225, 94, 188, 53, 30, Gold, Right, Face.Bold);
            // 막대 전체가 36가지다. 진한 부분은 바로 적중, 금색은 조타로 살릴 수 있는 경우다.
            int covered = hits + (_run.Helms > 0 && !(reveal && (_run.Switched || _run.Doubled)) ? Odds.Saves(_run.Red, band) : 0);
            Panel(card, 32, 141, 382, 7, C(0x001C24));
            Panel(card, 32, 141, 382 * covered / 36f, 7, Alpha(Gold, .5f));
            Panel(card, 32, 141, 382 * hits / 36f, 7, tint);
            Label(card, covered > hits ? $"조타권을 쓰면  {Percent(covered)}" : $"{hits}/36", 32, 149, 292, 32, 18,
                covered > hits ? Pale : Fog, Left, Face.Bold);
            Label(card, answer && !selected ? "결과" : selected ? "선택" : "적중 시", 326, 149, 87, 32,
                17, selected ? Gold : answer ? Mint : Fog, Right, Face.Bold);
            if (!reveal) Bind(card, "choice" + i, () => { _band = band; _picked = true; Redraw(); });
        }

        private void DrawWager(int stake)
        {
            Label(_root, "판돈", 125, 703, 96, 77, 24, Pale, Left, Face.Bold);
            for (int i = 0; i < 3; ++i)
            {
                int slot = i;
                int amount = _rules.stakes[i];
                bool active = amount <= _run.Chips;
                var chip = Node(_root, "Chip", 199 + i * 108, 695, 94, 94);
                var fill = i == 0 ? C(0x1E7773) : i == 1 ? C(0x28577F) : C(0xA03932);
                bool chosen = i == _stakeIndex;
                if (chosen)
                {
                    Icon(chip, Mark.Chip, -5, -5, 104, Gold, Gold);
                    Icon(chip, Mark.Diamond, 38, -16, 18, Gold);
                }
                Icon(chip, Mark.Chip, 0, 0, 94, active ? Paper : Alpha(Fog, .38f), active ? fill : Deep);
                Label(chip, amount.ToString(), 5, 5, 84, 79, 28, active ? Paper : Fog, Mid, Face.Bold);
                if (active) Bind(chip, "stake" + i, () => { _stakeIndex = slot; Redraw(); });
            }
            Label(_root, !_picked ? "위 세 구간 중 하나를 선택" : $"{Bands[(int)_band]}   ·   {stake}칩 베팅", 550, 695, 430, 49, 25, Paper, Mid, Face.Bold);
            Label(_root, !_picked ? "썰물 3~9   /   등대 10~11   /   밀물 12~18" : $"적중  {After(_run.Gain(_band, stake))}     /     실패  {After(-_run.Cost(stake))}",
                540, 743, 450, 42, 21, Pale);
            ActionButton(_root, "primary", "주사위 굴리기", 1025, 703, 440, 79, Roll, Tone.Gold, 27, Mark.Play,
                _picked, false);
        }
    }
}

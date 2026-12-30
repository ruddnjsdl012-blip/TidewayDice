using Tideway.Core;
using UnityEngine;
using static Tideway.Look;

namespace Tideway
{
    public sealed partial class GameApp
    {
        private void DrawFork()
        {
            Label(_root, $"두 눈의 합   {_run.Red + _run.Left}       /       마지막 한 알, 어떻게 걸까요?",
                150, 393, 1300, 65, 34, Paper, Mid, Face.Bold);
            int count = _run.CanDouble ? 2 : 1;
            for (int i = 0; i < 3; i++) if (_run.CanSwitch((Band)i)) count++;
            int slot = 0;
            ForkCard(slot++, count, _run.OriginalGuess, false);
            for (int i = 0; i < 3; i++)
                if (_run.CanSwitch((Band)i)) ForkCard(slot++, count, (Band)i, false);
            if (_run.CanDouble) ForkCard(slot, count, _run.OriginalGuess, true);
            BottomNote("마지막 눈  1 ~ 6       /       초록  적중       /       금색  조타 가능       /       카드를 고르면 마지막 눈을 굴립니다.");
        }

        private void ForkCard(int slot, int count, Band band, bool twice)
        {
            bool change = band != _run.OriginalGuess;
            bool helm = !change && !twice && _run.Helms > 0;
            int mult = twice ? 2 : 1;
            int gain = _run.Gain(band, _run.Stake) * mult;
            int loss = _run.Cost(_run.Stake) * mult;
            float width = count == 2 ? 540 : 446;
            float x = 800 - (width + 18) * count / 2 + 9 + slot * (width + 18);
            Color accent = twice ? Coral : change ? Gold : Mint;
            var card = Node(_root, "LastDie", x, 467, width, 322);
            Panel(card, 0, 6, width, 322, Shadow, null, 15);
            Panel(card, 0, 0, width, 322, C(0x123F44), Alpha(accent, .8f), 15, 2, C(0x051E28));
            string name = Bands[(int)band];
            Icon(card, Symbols[(int)band], 27, 16, 46, Accents[(int)band]);
            Label(card, name + "   " + Ranges[(int)band], 85, 10, 224, 55, 26, Paper, Left, Face.Bold);
            Label(card, $"적중  {_run.HitsFor(band)}/6", width - 161, 12, 135, 51, 22, Mint, Right, Face.Bold);
            for (int die = 1; die <= 6; ++die)
            {
                int sum = _run.Red + _run.Left + die;
                bool hit = Odds.Of(sum) == band;
                bool rescue = helm && Odds.Correction(band, sum) != 0;
                Color face = hit ? Mint : rescue ? Gold : Deep;
                float dx = width / 2 - 185 + (die - 1) * 63;
                Panel(card, dx, 77, 55, 53, face, hit || rescue ? Paper : Alpha(Fog, .5f), 8);
                Label(card, die.ToString(), dx, 76, 55, 53, 28, hit || rescue ? Deep : Fog, Mid, Face.Bold);
            }
            Label(card, $"적중  +{gain}칩      /      실패  {Signed(-loss)}칩", 5, 135, width - 10, 53, 25, Paper, Mid, Face.Bold);
            string hint = twice ? "손익 두 배   ·   조타 불가" : change ? "조타권 1개 사용   ·   추가 조타 불가" :
                helm && _run.SavesFor(band) > 0 ? "한 칸 차이는 조타권으로 구제" : "판돈과 구간을 그대로 유지";
            Label(card, hint, 4, 185, width - 8, 38, 20, Pale);
            string action = twice ? "더블" : change ? "전환" : "유지";
            ButtonFace(card, 21, 234, width - 42, 67, $"{slot + 1}     {name} {action}",
                twice ? Tone.Danger : change ? Tone.Gold : Tone.Aqua, 25);
            Bind(card, "choice" + slot, () => FinalDie(band, twice));
        }
    }
}

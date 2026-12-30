using System;

namespace Tideway.Core
{
    public enum Phase { Chart, Bet, Reveal, Outfit, Arrived, Stranded, Fork }
    public enum Band { Ebb, Beacon, Flood }
    public enum Gear { Rudder, Net, Lantern, Winch }

    [Serializable]
    public sealed class Port
    {
        public string name;
        public int goal;
        public int turns;
    }

    // Unity JsonUtility와 독립 시뮬레이터가 같은 JSON 원본을 읽는다.
    [Serializable]
    public sealed class TableRules
    {
        public int revision;
        public int start;
        public int[] stakes;
        public int[] profit;
        public int outerTarget;
        public int outerBonus;
        public int outerPoints;
        public int helm;
        public int refund;
        public int beacon;
        public int heavy;
        public Port[] ports;

        public void Validate()
        {
            if (revision < 1 || start < 1 || start > 10000 || stakes == null || stakes.Length != 3 ||
                profit == null || profit.Length != 3 || ports == null || ports.Length != 3)
                throw new ArgumentException("기본 자금, 판돈 3종, 배율 3종, 항구 3곳이 필요합니다.");
            int previous = 0;
            for (int i = 0; i < 3; i++)
            {
                if (stakes[i] <= previous || stakes[i] > start || profit[i] < 1 || profit[i] > 20)
                    throw new ArgumentException("판돈은 오름차순, 배율은 1~20 범위여야 합니다.");
                previous = stakes[i];
            }
            if (outerTarget < 0 || outerTarget > 1000 || outerBonus < 0 || outerBonus > 100 ||
                outerPoints < 0 || outerPoints > 1000 || helm < 0 || helm > 5 ||
                refund < 0 || refund > stakes[0] || beacon < 0 || beacon > 100 || heavy < 0 || heavy > 100)
                throw new ArgumentOutOfRangeException(nameof(outerBonus), "항로와 장비 수치를 확인하세요.");
            previous = start;
            foreach (Port p in ports)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.name) || p.turns < 1 || p.turns > 20 ||
                    p.goal <= previous || p.goal > 100000)
                    throw new ArgumentException("항구 목표는 매번 커져야 하며 기회는 1~20회입니다.");
                previous = p.goal;
            }
        }
    }

    public static class Odds
    {
        private static readonly int[,] Counts = new int[7, 3];
        private static readonly int[,] Near = new int[7, 3];

        static Odds()
        {
            for (int a = 1; a <= 6; a++)
            for (int b = 1; b <= 6; b++)
            for (int c = 1; c <= 6; c++)
            {
                int sum = a + b + c;
                Counts[a, (int)Of(sum)]++;
                for (int i = 0; i < 3; i++)
                    if (Correction((Band)i, sum) != 0) Near[a, i]++;
            }
        }

        public static Band Of(int sum)
        {
            if (sum < 3 || sum > 18) throw new ArgumentOutOfRangeException(nameof(sum));
            return sum <= 9 ? Band.Ebb : sum <= 11 ? Band.Beacon : Band.Flood;
        }

        // 조타는 합계만 한 칸 조정한다. 실제 주사위의 눈과 기본 확률은 보존한다.
        public static int Correction(Band band, int sum)
        {
            if (Of(sum) == band) return 0;
            if (sum > 3 && Of(sum - 1) == band) return -1;
            if (sum < 18 && Of(sum + 1) == band) return 1;
            return 0;
        }

        public static int Hits(int red, Band band) => Counts[red, (int)band];
        public static int Saves(int red, Band band) => Near[red, (int)band];
    }

    // 게임 리플레이용 고정 난수열. 연출은 이 스트림을 사용하지 않는다.
    internal struct Dice
    {
        private uint _state;

        internal Dice(int seed)
        {
            _state = unchecked((uint)seed);
            if (_state == 0) throw new ArgumentOutOfRangeException(nameof(seed));
        }

        internal int Roll()
        {
            // xorshift32의 영이 아닌 출력 중 6의 배수만큼만 받는다.
            do
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
            } while (_state > 4294967292u);
            return 1 + (int)(_state % 6);
        }
    }
}

using System;
using System.Collections.Generic;

namespace Tideway.Core
{
    [Serializable]
    public sealed class Logbook
    {
        public int version;
        public int seed;
        public bool daily;
        public List<int> orders = new List<int>();
    }

    public readonly struct Turn
    {
        public readonly int Red, Left, Right, Stake, PortIndex, Number, Change, Balance, Correction;
        public readonly Band Guess;
        public readonly bool Outer;

        public int Sum => Red + Left + Right;
        public bool Won => Odds.Of(Sum + Correction) == Guess;

        internal Turn(Voyage run, int correction, int change)
        {
            PortIndex = run.PortIndex;
            Number = run.Used + 1;
            Outer = run.Outer;
            Red = run.Red;
            Left = run.Left;
            Right = run.Right;
            Guess = run.Guess;
            Stake = run.Stake;
            Correction = correction;
            Change = change;
            Balance = run.Chips + change;
        }
    }

    public sealed class Voyage
    {
        private readonly List<Turn> _turns = new List<Turn>();
        private readonly List<int> _orders = new List<int>();
        private int _gearBits;
        private Dice _dice;

        public TableRules Rules { get; }
        public int Seed { get; }
        public bool Daily { get; }
        public Phase Phase { get; private set; }
        public int PortIndex { get; private set; }
        public Port Port => Rules.ports[PortIndex];
        public int Target => GoalFor(Outer);
        public bool Outer { get; private set; }
        public int Completed { get; private set; }
        public int Medals { get; private set; }
        public int Chips { get; private set; }
        public int Used { get; private set; }
        public int Remaining => Port.turns - Used;
        public int Helms { get; private set; }
        public bool NetReady { get; private set; }
        public int Red { get; private set; }
        public int Left { get; private set; }
        public int Right { get; private set; }
        public int Sum => Red + Left + Right;
        public int Correction => Phase == Phase.Reveal && Helms > 0 ? Odds.Correction(Guess, Sum) : 0;
        public int Stake { get; private set; }
        public Band Guess { get; private set; }
        public bool Hit => Phase == Phase.Reveal && Odds.Of(Sum) == Guess;
        public bool Finished => Phase == Phase.Arrived || Phase == Phase.Stranded;
        public int Score => Chips + Medals * Rules.outerPoints;
        public IReadOnlyList<Turn> Turns => _turns;
        public int OrderCount => _orders.Count;

        public Voyage(TableRules rules, int seed, bool daily = false)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Rules.Validate();
            Seed = seed;
            Daily = daily;
            Chips = rules.start;
            Phase = Phase.Chart;
            _dice = new Dice(seed);
        }

        public int GoalFor(bool outer) => Port.goal + (outer ? Rules.outerTarget : 0);
        public bool Has(Gear gear) => (_gearBits & (1 << (int)gear)) != 0;

        public int Gain(Band band, int stake)
        {
            int gain = Rules.profit[(int)band] * stake;
            if (Outer) gain += Rules.outerBonus;
            if (band == Band.Beacon && Has(Gear.Lantern)) gain += Rules.beacon;
            if (stake == Rules.stakes[2] && Has(Gear.Winch)) gain += Rules.heavy;
            return gain;
        }

        public int Cost(int stake) => stake - (NetReady ? Rules.refund : 0);

        public void Chart(bool outer)
        {
            Require(Phase.Chart);
            Outer = outer;
            Used = 0;
            Helms = Rules.helm + (Has(Gear.Rudder) ? 1 : 0);
            NetReady = Has(Gear.Net);
            _orders.Add(outer ? 2 : 1);
            Proceed();
        }

        public void Roll(Band guess, int stake)
        {
            Require(Phase.Bet);
            int index = Array.IndexOf(Rules.stakes, stake);
            if ((uint)guess >= 3 || index < 0 || stake > Chips)
                throw new ArgumentException("선택할 수 없는 구간이나 판돈입니다.");

            Guess = guess;
            Stake = stake;
            Left = _dice.Roll();
            Right = _dice.Roll();
            Phase = Phase.Reveal;
            _orders.Add(10 + 3 * (int)guess + index);
        }

        public Turn Settle(bool steer)
        {
            Require(Phase.Reveal);
            if (steer && Correction == 0)
                throw new InvalidOperationException("한 칸 차이일 때만 조타할 수 있습니다.");

            int change = (Hit || steer) ? Gain(Guess, Stake) : -Cost(Stake);
            var turn = new Turn(this, steer ? Correction : 0, change);
            if (steer) Helms--;
            if (!turn.Won) NetReady = false;
            _turns.Add(turn);
            _orders.Add(steer ? 21 : 20);
            Chips = turn.Balance;
            Used++;
            Proceed();
            return turn;
        }

        private void Proceed()
        {
            // 초과 수익은 다음 항구로 이월된다. 이미 도달했다면 무리한 추가 판을 강요하지 않는다.
            if (Chips >= Target)
            {
                Completed++;
                if (Outer) Medals++;
                Phase = Completed == Rules.ports.Length ? Phase.Arrived : Phase.Outfit;
            }
            else if (Remaining <= 0 || Chips < Rules.stakes[0])
            {
                Phase = Phase.Stranded;
            }
            else
            {
                Red = _dice.Roll();
                Left = Right = 0;
                Phase = Phase.Bet;
            }
        }

        public void Install(Gear gear)
        {
            Require(Phase.Outfit);
            if ((uint)gear >= 4 || Has(gear))
                throw new ArgumentException("이미 장착했거나 존재하지 않는 장비입니다.");

            _gearBits |= 1 << (int)gear;
            _orders.Add(30 + (int)gear);
            PortIndex++;
            Used = 0;
            Outer = false;
            Phase = Phase.Chart;
        }

        private void Require(Phase required)
        {
            if (Phase != required) throw new InvalidOperationException($"현재 단계 {Phase}, 필요한 단계 {required}");
        }

        public Logbook Save() => new Logbook
        {
            version = Rules.revision, seed = Seed, daily = Daily, orders = new List<int>(_orders)
        };

        // 잔액과 주사위를 로드하지 않고 명령을 재생해 저장 직전의 합법적인 상태를 복원한다.
        public static Voyage Restore(TableRules rules, Logbook log)
        {
            if (log == null || log.version != rules.revision || log.orders == null || log.orders.Count > 125)
                throw new ArgumentException("저장 형식 또는 밸런스 버전이 다릅니다.");

            var run = new Voyage(rules, log.seed, log.daily);
            foreach (int order in log.orders)
            {
                if (order == 1 || order == 2) run.Chart(order == 2);
                else if (order >= 10 && order <= 18)
                    run.Roll((Band)((order - 10) / 3), rules.stakes[(order - 10) % 3]);
                else if (order == 20 || order == 21) run.Settle(order == 21);
                else if (order >= 30 && order <= 33) run.Install((Gear)(order - 30));
                else throw new ArgumentException("읽을 수 없는 항해 명령입니다.");
            }
            return run;
        }
    }
}

using System.Globalization;
using System.Text;
using System.Text.Json;
using Tideway.Core;

internal static partial class Program
{
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };
    private static int _checks;

    public static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Console.OutputEncoding = Encoding.UTF8;
        if (args.Length > 0 && args[0] == "--showdown")
            return CompareShowdown(args.Length > 1 ? args[1] : null);
        if (args.Length > 0 && args[0] == "--holdout")
            return CompareHeldOut(args.Length > 1 ? args[1] : "LocalOnly/holdout");
        var settings = args.Length > 0 ? args[0] : "Assets/Resources/Rules/voyage.json";
        var rules = JsonSerializer.Deserialize<TableRules>(File.ReadAllText(settings), Json);
        rules.Validate();
        int count = args.Length > 1 ? int.Parse(args[1]) : 10000;
        if (count <= 0 || count > 1000000) throw new ArgumentOutOfRangeException(nameof(count));
        var report = args.Length > 2 ? args[2] : "LocalOnly/lab";
        Directory.CreateDirectory(report);

        CheckOdds(report);
        Exercise(rules);
        var csv = new StringBuilder();
        csv.AppendLine("policy,samples,passed1,passed2,arrived,clearPct,meanTurns,meanChips,turns,helmsUsed,steerPct,netMean");
        foreach (Policy policy in Enum.GetValues<Policy>())
        {
            var random = new Random(287043);
            int port1 = 0, port2 = 0, won = 0, turns = 0, helms = 0;
            long final = 0;
            for (int i = 0; i < count; i++)
            {
                var game = new Voyage(rules, random.Next(1, int.MaxValue));
                while (!game.Finished) Step(game, policy);
                if (game.Completed >= 1) port1++;
                if (game.Completed >= 2) port2++;
                if (game.Phase == Phase.Arrived) won++;
                final += game.Chips;
                turns += game.Turns.Count;
                foreach (var turn in game.Turns) if (turn.Correction != 0) helms++;
            }
            csv.AppendLine($"{policy},{count},{port1},{port2},{won},{won * 100d / count:F2}," +
                $"{(double)turns / count:F2},{(double)final / count:F2},{turns},{helms}," +
                $"{helms * 100d / turns:F2},{(double)final / count - rules.start:F2}");
        }
        File.WriteAllText(Path.Combine(report, "simulation.csv"), csv.ToString().Replace("\r\n", "\n"));
        Console.Write(csv);
        var coverage = new
        {
            schema = 1, revision = rules.revision, seedSource = "System.Random(287043), .NET 10",
            runsPerPolicy = count, checks = _checks, diceTriples = 216, replayRuns = 1024,
            policies = Enum.GetNames<Policy>(), status = "ok"
        };
        File.WriteAllText(Path.Combine(report, "checks.json"), JsonSerializer.Serialize(coverage, Json).Replace("\r\n", "\n") + "\n");
        Console.WriteLine($"Lab OK | {_checks} checks | 216 outcomes | 1024 replays");
        return 0;
    }

    private enum Policy { FixedLow, ReadRed, Navigator, Offshore, Beacon, NoHelm }

    // 동일 시드로 노선, 조타권, 구간 선택의 효과를 분리한다. 모든 정책의 판돈과 장비 우선순위는 같다.
    private static void Step(Voyage v, Policy policy)
    {
        switch (v.Phase)
        {
            case Phase.Chart:
                v.Chart(policy == Policy.Offshore);
                break;
            case Phase.Outfit:
                v.Install(v.Has(Gear.Rudder) ? Gear.Winch : Gear.Rudder);
                break;
            case Phase.Reveal:
                v.Settle(policy != Policy.NoHelm && v.Correction != 0);
                break;
            case Phase.Bet:
                Band side = v.Red <= 3 ? Band.Ebb : Band.Flood;
                if (policy == Policy.FixedLow) side = Band.Ebb;
                if (policy == Policy.Beacon || ((policy == Policy.Navigator || policy == Policy.Offshore ||
                    policy == Policy.NoHelm) && v.Red >= 3 && v.Red <= 4 && v.Helms > 0)) side = Band.Beacon;
                int stake = v.Rules.stakes.Last(n => n <= v.Chips);
                v.Roll(side, stake);
                break;
            default: throw new Exception("완료 뒤 추가 동작");
        }
    }

    private static void CheckOdds(string report)
    {
        var text = new StringBuilder("red,ebb,beacon,flood,ebbSteer,beaconSteer,floodSteer\n");
        for (int a = 1; a <= 6; ++a)
        {
            var sums = new int[19];
            for (int b = 1; b <= 6; ++b)
            for (int c = 1; c <= 6; ++c) sums[a + b + c]++;
            int[] hits = { sums[3..10].Sum(), sums[10] + sums[11], sums[12..].Sum() };
            int[] near = { sums[10], sums[9] + sums[12], sums[11] };
            Verify(hits.Sum() == 36 && hits.Min() > 0);
            for (int i = 0; i < 3; i++)
            {
                Verify(Odds.Hits(a, (Band)i) == hits[i]);
                Verify(Odds.Saves(a, (Band)i) == near[i]);
                Verify(hits[i] == Odds.Hits(7 - a, (Band)(2 - i)));
            }
            text.Append($"{a},{string.Join(',', hits)},{string.Join(',', near)}\n");
        }
        File.WriteAllText(Path.Combine(report, "odds.csv"), text.ToString());
    }

    private static void Exercise(TableRules rules)
    {
        var random = new Random(287043);
        for (int i = 0; i < 1024; ++i)
        {
            var game = new Voyage(rules, random.Next(1, int.MaxValue), i % 2 == 0);
            while (!game.Finished)
            {
                Step(game, (Policy)(i % 6));
                var log = JsonSerializer.Deserialize<Logbook>(JsonSerializer.Serialize(game.Save(), Json), Json);
                var copy = Voyage.Restore(rules, log);
                Verify(copy.Chips == game.Chips && copy.Red == game.Red && copy.Left == game.Left && copy.Right == game.Right);
                Verify(copy.Phase == game.Phase && copy.Helms == game.Helms && copy.Score == game.Score);
                Verify(copy.PortIndex == game.PortIndex && copy.Remaining == game.Remaining && copy.Daily == game.Daily);
                Verify(game.Chips == rules.start + game.Turns.Sum(t => t.Change) && game.Chips >= 0);
                Verify(game.OrderCount <= 125 && game.Helms >= 0 && game.Remaining >= 0);
            }
            Verify((game.Phase == Phase.Arrived) == (game.Completed == rules.ports.Length));
            foreach (Turn turn in game.Turns)
            {
                Verify(Math.Abs(turn.Correction) <= 1 && turn.Balance >= 0);
                Verify(turn.Won ? turn.Change > 0 : turn.Change <= 0);
            }
        }
    }

    private static void Verify(bool valid)
    {
        _checks++;
        if (!valid) throw new Exception($"검사 {_checks} 실패");
    }
}

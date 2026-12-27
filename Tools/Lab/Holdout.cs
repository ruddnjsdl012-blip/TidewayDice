using System.Text;
using System.Text.Json;
using Tideway.Core;

internal static partial class Program
{
    // 한 번 정한 규칙을 다른 표본에서도 확인한다. 2차 실험 후 게임 수치는 바꾸지 않는다.
    private static int CompareHeldOut(string destination)
    {
        const int count = 20000;
        var used = new HashSet<int>();
        var previous = new Random(287043);
        for (int i = 0; i < count; ++i) used.Add(previous.Next(1, int.MaxValue));
        var fresh = new Random(710247);
        var seeds = new List<int>();
        while (seeds.Count < count)
        {
            int seed = fresh.Next(1, int.MaxValue);
            if (used.Add(seed)) seeds.Add(seed);
        }
        var first = JsonSerializer.Deserialize<TableRules>(File.ReadAllText("Docs/Lab/v1/rules.json"), Json);
        var release = File.ReadAllText("Assets/Resources/Rules/voyage.json");
        var results = new StringBuilder("scenario,samples,navigator,beacon,offshore,navigatorPct,beaconPct,offshorePct,navMinusBeaconPp,navOnly,beaconOnly,both,neither\n");
        foreach (string variant in new[] { "v1", "v2", "oldCenter", "oldOuterGoal", "oldOuterBonus", "oldGoals", "oldTurns" })
        {
            var rule = JsonSerializer.Deserialize<TableRules>(release, Json);
            switch (variant)
            {
                case "v1": rule = first; break;
                case "oldCenter": rule.profit[1] = first.profit[1]; break;
                case "oldOuterGoal": rule.outerTarget = first.outerTarget; break;
                case "oldOuterBonus": rule.outerBonus = first.outerBonus; break;
                case "oldGoals":
                    for (int i = 0; i < rule.ports.Length; ++i) rule.ports[i].goal = first.ports[i].goal;
                    break;
                case "oldTurns":
                    for (int i = 0; i < rule.ports.Length; ++i) rule.ports[i].turns = first.ports[i].turns;
                    break;
            }
            rule.Validate();
            int navOnly = 0, beaconOnly = 0, both = 0, neither = 0, offshore = 0;
            foreach (int seed in seeds)
            {
                bool Won(Policy policy)
                {
                    var game = new Voyage(rule, seed);
                    while (!game.Finished) Step(game, policy);
                    return game.Phase == Phase.Arrived;
                }
                bool nav = Won(Policy.Navigator);
                bool beacon = Won(Policy.Beacon);
                if (nav && beacon) both++;
                else if (nav) navOnly++;
                else if (beacon) beaconOnly++;
                else neither++;
                if (Won(Policy.Offshore)) offshore++;
            }

            Verify(navOnly + beaconOnly + both + neither == count);
            int n = navOnly + both, b = beaconOnly + both;
            decimal Rate(int value) => 100m * value / count;
            results.Append($"{variant},{count},{n},{b},{offshore},{Rate(n):F3},{Rate(b):F3}," +
                $"{Rate(offshore):F3},{Rate(n - b):F3},{navOnly},{beaconOnly},{both},{neither}\n");
        }
        Directory.CreateDirectory(destination);
        File.WriteAllText(Path.Combine(destination, "comparison.csv"), results.ToString());
        Console.Write(results);
        return 0;
    }
}

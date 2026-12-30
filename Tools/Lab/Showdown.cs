using System.Text;
using System.Text.Json;
using Tideway.Core;

internal static partial class Program
{
    private enum ForkPolicy { Stay, Adapt, Reckless }

    // 승부 선택만 바꾼 비교. 내항, 최초 구간, 최대 판돈과 장비 우선순위는 Navigator를 따른다.
    private static int CompareShowdown(string destination)
    {
        const int samples = 20000;
        var rules = JsonSerializer.Deserialize<TableRules>(File.ReadAllText("Assets/Resources/Rules/voyage.json"), Json);
        var csv = new StringBuilder("policy,samples,passed1,arrived,clearPct,turns,forks,kept,switched,doubled,steers,switchOffered,doubleOffered,changedRuns,forkPct,keepPct,switchPct,doublePct\n");
        foreach (ForkPolicy policy in Enum.GetValues<ForkPolicy>())
        {
            var random = new Random(287043);
            int port1 = 0, won = 0, turns = 0, forks = 0, swaps = 0, doubles = 0, steers = 0;
            int switchOffered = 0, doubleOffered = 0, changedRuns = 0;
            for (int i = 0; i < samples; i++)
            {
                var run = new Voyage(rules, random.Next(1, int.MaxValue), showdown: true);
                bool changed = false;
                while (!run.Finished)
                {
                    if (run.Phase == Phase.Fork)
                    {
                        forks++;
                        if (run.CanDouble) doubleOffered++;
                        if (run.CanSwitch(Band.Ebb) || run.CanSwitch(Band.Beacon) || run.CanSwitch(Band.Flood)) switchOffered++;
                        ResolveFork(run, policy);
                        if (run.Doubled) doubles++;
                        if (run.Switched) swaps++;
                        changed |= run.Doubled || run.Switched;
                    }
                    else
                    {
                        if (run.Correction != 0) steers++;
                        Step(run, Policy.Navigator);
                    }
                    if (i < 1024)
                    {
                        var copy = Voyage.Restore(rules, run.Save());
                        Verify(copy.Showdown && copy.Phase == run.Phase && copy.OrderCount == run.OrderCount);
                        Verify(copy.Chips == run.Chips && copy.Helms == run.Helms && copy.DoubleReady == run.DoubleReady);
                        Verify(copy.Red == run.Red && copy.Left == run.Left && copy.Right == run.Right);
                        Verify(copy.Guess == run.Guess && copy.OriginalGuess == run.OriginalGuess && copy.Doubled == run.Doubled);
                        Verify(run.Chips >= 0 && run.Helms >= 0 && run.Chips == rules.start + run.Turns.Sum(t => t.Change));
                    }
                }
                if (changed) changedRuns++;
                if (run.Completed >= 1) port1++;
                if (run.Phase == Phase.Arrived) won++;
                turns += run.Turns.Count;
            }
            int kept = forks - swaps - doubles;
            static string Pct(int n, int d) => d == 0 ? "" : (100m * n / d).ToString("F3");
            csv.Append($"{policy},{samples},{port1},{won},{Pct(won,samples)},{turns},{forks},{kept},{swaps},{doubles},{steers},");
            csv.Append($"{switchOffered},{doubleOffered},{changedRuns},{Pct(forks,turns)},{Pct(kept,forks)},{Pct(swaps,forks)},{Pct(doubles,forks)}\n");
        }
        if (destination != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destination)));
            File.WriteAllText(destination, csv.ToString());
        }
        Console.Write(csv);
        return 0;
    }

    private static void ResolveFork(Voyage v, ForkPolicy policy)
    {
        if (policy != ForkPolicy.Adapt)
        {
            v.Finish(v.Guess, policy == ForkPolicy.Reckless && v.CanDouble);
            return;
        }

        // 가능한 마지막 눈 6개에 대한 이번 판의 손익 합. 보유 자원의 미래 가치는 제외하고 동률이면 유지한다.
        int Value(Band band, int hits) => hits * v.Gain(band, v.Stake) - (6 - hits) * v.Cost(v.Stake);
        Band choice = v.Guess;
        int direct = v.HitsFor(choice);
        int best = Value(choice, direct + (v.Helms > 0 ? v.SavesFor(choice) : 0));
        for (int i = 0; i < 3; i++)
        {
            Band band = (Band)i;
            if (!v.CanSwitch(band)) continue;
            int value = Value(band, v.HitsFor(band));
            if (value <= best) continue;
            choice = band;
            best = value;
        }
        if (v.CanDouble && 2 * Value(v.Guess, direct) > best) v.Finish(v.Guess, true);
        else v.Finish(choice);
    }
}

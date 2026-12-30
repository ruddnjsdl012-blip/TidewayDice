using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Tideway.Core;
using UnityEngine;

namespace Tideway
{
    [Serializable]
    public sealed class Passage
    {
        public Logbook log;
        public int serial, chips, points, ports, rolls, rating;
        public bool arrived;
    }

    [Serializable]
    public sealed class PlayerJournal
    {
        private const string Key = "Tideway.Log.v2";
        public int version;
        public bool muteMusic, muteEffects, quick;
        public int total, wins, best;
        public Logbook pending;
        public List<Passage> records = new List<Passage>();
        [NonSerialized] public bool Isolated;
        [NonSerialized] public bool Recovered;

        public static PlayerJournal Load(TableRules rules, bool isolated)
        {
            if (isolated || !PlayerPrefs.HasKey(Key))
                return new PlayerJournal { version = rules.revision, Isolated = isolated };
            return Decode(rules, PlayerPrefs.GetString(Key));
        }

        // 기록 한 건이 깨져도 같은 기기에서 진행 중인 다른 항해를 버리지 않는다.
        // 테스트도 PlayerPrefs에 손대지 않고 실제 직렬화 형식을 왕복할 수 있다.
        public static PlayerJournal Decode(TableRules rules, string json)
        {
            PlayerJournal profile;
            try
            {
                profile = JsonUtility.FromJson<PlayerJournal>(json);
            }
            catch (ArgumentException)
            {
                profile = null;
            }
            if (profile == null || profile.version != rules.revision || profile.records == null ||
                profile.records.Count > 12 || profile.total < profile.records.Count ||
                profile.wins < 0 || profile.wins > profile.total || profile.best < 0)
                return new PlayerJournal { version = rules.revision, Recovered = true };

            for (int i = profile.records.Count - 1; i >= 0; --i)
            {
                var row = profile.records[i];
                var result = TryReplay(rules, row?.log);
                if (result == null || !result.Finished)
                {
                    profile.records.RemoveAt(i);
                    profile.Recovered = true;
                    continue;
                }

                // 이전 버전의 일지에는 항해 번호가 없을 수 있다.
                if (row.serial <= 0 || row.serial > profile.total) row.serial = profile.total - i;
                bool arrived = result.Phase == Phase.Arrived;
                if (row.arrived != arrived || row.ports != result.Completed || row.rolls != result.Turns.Count ||
                    row.points != result.Score || row.chips != result.Chips || row.rating < 0 || row.rating > 5)
                {
                    row.arrived = arrived;
                    row.ports = result.Completed;
                    row.rolls = result.Turns.Count;
                    row.points = result.Score;
                    row.chips = result.Chips;
                    if (row.rating < 0 || row.rating > 5) row.rating = 0;
                    profile.Recovered = true;
                }
            }

            // JsonUtility는 null인 직렬화 클래스에 기본값을 채워 읽을 수도 있다.
            if (profile.pending == null || profile.pending.seed == 0) profile.pending = null;
            else
            {
                var result = TryReplay(rules, profile.pending);
                if (result == null || result.Finished)
                {
                    profile.pending = null;
                    profile.Recovered = true;
                }
            }
            return profile;
        }

        private static Voyage TryReplay(TableRules rules, Logbook log)
        {
            try { return Voyage.Restore(rules, log); }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        public void Commit()
        {
            if (Isolated) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public void Checkpoint(Voyage game)
        {
            pending = game.Save();
            if (game.Finished)
            {
                bool success = game.Phase == Phase.Arrived;
                total++;
                if (success)
                {
                    wins++;
                    best = Math.Max(best, game.Score);
                }
                records.Insert(0, new Passage
                {
                    serial = total, log = pending, points = game.Score, chips = game.Chips, ports = game.Completed,
                    rolls = game.Turns.Count, arrived = success
                });
                if (records.Count > 12) records.RemoveAt(12);
                pending = null;
            }
            Commit();
        }

        public string BuildCsv(TableRules rules)
        {
            // 완료된 승부 항해가 없으면 기존 내보내기와 같은 형식으로 남긴다.
            bool extended = records.Exists(row => row.log.showdown);
            var csv = new StringBuilder("revision,run,seed,daily,arrived,rating,port,outer,roll,red,left,right,band,stake,hitCases,adjust,delta,balance");
            if (extended) csv.Append(",mode,initialBand,doubled,switched");
            csv.Append('\n');
            for (int i = 0; i < records.Count; ++i)
            {
                Passage row = records[i];
                var game = Voyage.Restore(rules, row.log);
                foreach (Turn t in game.Turns)
                {
                    csv.Append($"{rules.revision},{row.serial},{row.log.seed},{row.log.daily},{row.arrived}," +
                        $"{row.rating},{t.PortIndex + 1},{t.Outer},{t.Number},{t.Red},{t.Left},{t.Right}," +
                        $"{t.Guess},{t.Stake},{Odds.Hits(t.Red, t.Guess)},{t.Correction},{t.Change},{t.Balance}");
                    if (extended)
                    {
                        string mode = game.Showdown ? "Showdown" : "Classic";
                        csv.Append($",{mode},{t.OriginalGuess},{t.Doubled},{t.Switched}");
                    }
                    csv.Append('\n');
                }
            }
            return csv.ToString();
        }

        public string Export(TableRules rules, string directory)
        {
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "tideway-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".csv");
            File.WriteAllText(file, BuildCsv(rules), new UTF8Encoding(false));
            return file;
        }
    }
}

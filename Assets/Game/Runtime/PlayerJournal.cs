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
        public int chips, points, ports, rolls, rating;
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
            var empty = new PlayerJournal { version = rules.revision, Isolated = isolated };
            if (isolated || !PlayerPrefs.HasKey(Key)) return empty;
            try
            {
                var profile = JsonUtility.FromJson<PlayerJournal>(PlayerPrefs.GetString(Key));
                if (profile == null || profile.version != rules.revision || profile.records == null ||
                    profile.records.Count > 12) throw new ArgumentException("기록 형식 오류");
                profile.records.RemoveAll(p => p == null || p.log == null || p.log.seed == 0);
                if (profile.pending != null && profile.pending.seed != 0)
                {
                    try
                    {
                        if (Voyage.Restore(rules, profile.pending).Finished) profile.pending = null;
                    }
                    catch (Exception)
                    {
                        profile.pending = null;
                        profile.Recovered = true;
                    }
                }
                else profile.pending = null;
                return profile;
            }
            catch (Exception)
            {
                empty.Recovered = true;
                return empty;
            }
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
                    log = pending, points = game.Score, chips = game.Chips, ports = game.Completed,
                    rolls = game.Turns.Count, arrived = success
                });
                if (records.Count > 12) records.RemoveAt(12);
                pending = null;
            }
            Commit();
        }

        public string Export(TableRules rules, string directory)
        {
            var csv = new StringBuilder("revision,run,seed,daily,arrived,rating,port,outer,roll,red,left,right,band,stake,hitCases,adjust,delta,balance\n");
            for (int i = 0; i < records.Count; ++i)
            {
                Passage row = records[i];
                var game = Voyage.Restore(rules, row.log);
                foreach (Turn t in game.Turns)
                {
                    csv.Append($"{rules.revision},{total - i},{row.log.seed},{row.log.daily},{row.arrived}," +
                        $"{row.rating},{t.PortIndex + 1},{t.Outer},{t.Number},{t.Red},{t.Left},{t.Right}," +
                        $"{t.Guess},{t.Stake},{Odds.Hits(t.Red, t.Guess)},{t.Correction},{t.Change},{t.Balance}\n");
                }
            }
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "tideway-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".csv");
            File.WriteAllText(file, csv.ToString(), new UTF8Encoding(false));
            return file;
        }
    }
}

using NUnit.Framework;
using Tideway.Core;
using UnityEngine;

namespace Tideway.Tests
{
    public sealed class JournalTests
    {
        private TableRules _rules;
        private PlayerJournal _journal;

        [SetUp]
        public void OpenIsolatedJournal()
        {
            _rules = JsonUtility.FromJson<TableRules>(Resources.Load<TextAsset>("Rules/voyage").text);
            _journal = PlayerJournal.Load(_rules, true);
        }

        private Voyage AtReveal()
        {
            var run = new Voyage(_rules, 287054, true);
            run.Chart(false);
            run.Roll(Band.Beacon, 20);
            return run;
        }

        private void AddPassage(int seed)
        {
            var run = new Voyage(_rules, seed);
            for (int i = 0; i < 48 && !run.Finished; ++i)
            {
                switch (run.Phase)
                {
                    case Phase.Chart: run.Chart(false); break;
                    case Phase.Bet: run.Roll(Band.Ebb, 5); break;
                    case Phase.Reveal: run.Settle(false); break;
                    case Phase.Outfit: run.Install(run.Has(Gear.Net) ? Gear.Rudder : Gear.Net); break;
                }
            }
            Assert.IsTrue(run.Finished);
            _journal.Checkpoint(run);
        }

        private PlayerJournal RoundTrip()
        {
            return PlayerJournal.Decode(_rules, JsonUtility.ToJson(_journal));
        }

        [Test]
        public void SerializedPendingRevealCanBeSettledOnce()
        {
            _journal.Checkpoint(AtReveal());
            _journal.muteMusic = _journal.quick = true;
            var decoded = RoundTrip();
            Assert.IsTrue(decoded.quick && decoded.muteMusic);
            Assert.IsFalse(decoded.Recovered);
            var game = Voyage.Restore(_rules, decoded.pending);
            Assert.IsTrue(game.Daily);
            Assert.AreEqual(12, game.Sum);
            game.Settle(true);
            Assert.AreEqual(100, game.Chips);
            Assert.Throws<System.InvalidOperationException>(() => game.Settle(true));
        }

        [Test]
        public void RetainTwelveRunsAndLifetimeCount()
        {
            for (int i = 1; i <= 14; ++i) AddPassage(i);
            _journal.records[0].rating = 4;
            var decoded = RoundTrip();
            Assert.IsFalse(decoded.Recovered);
            Assert.IsNull(decoded.pending);
            Assert.AreEqual(14, decoded.total);
            Assert.AreEqual(12, decoded.records.Count);
            Assert.AreEqual(14, decoded.records[0].serial);
            Assert.AreEqual(4, decoded.records[0].rating);
            Assert.AreEqual(3, decoded.records[11].serial);
        }

        [Test]
        public void BrokenHistoryCannotBlockPendingRunOrOtherDetails()
        {
            AddPassage(1);
            AddPassage(2);
            AddPassage(3);
            _journal.records[1].log.orders.Add(999);
            _journal.records[0].chips = 9999;
            _journal.records[0].rating = 8;
            _journal.Checkpoint(AtReveal());
            var decoded = RoundTrip();
            Assert.IsTrue(decoded.Recovered);
            Assert.AreEqual(2, decoded.records.Count);
            Assert.AreEqual(1, decoded.records[1].serial);
            Assert.AreEqual(3, decoded.records[0].serial);
            Assert.AreEqual(0, decoded.records[0].rating);
            foreach (var entry in decoded.records)
                Assert.AreEqual(Voyage.Restore(_rules, entry.log).Chips, entry.chips);
            Assert.AreEqual(12, Voyage.Restore(_rules, decoded.pending).Sum);
        }

        [Test]
        public void BrokenPendingDoesNotEraseHistory()
        {
            AddPassage(1);
            _journal.Checkpoint(AtReveal());
            _journal.pending.orders.Add(32);
            var decoded = RoundTrip();
            Assert.IsTrue(decoded.Recovered);
            Assert.IsNull(decoded.pending);
            Assert.AreEqual(1, decoded.records.Count);
        }

        [Test]
        public void BrowserCsvContainsOnlySettledJourneysAndOneHeader()
        {
            AddPassage(7);
            _journal.records[0].rating = 4;
            _journal.Checkpoint(AtReveal());
            var text = _journal.BuildCsv(_rules);
            var rows = text.TrimEnd().Split('\n');
            Assert.AreEqual(1 + _journal.records[0].rolls, rows.Length);
            StringAssert.StartsWith("revision,run,seed,daily,arrived,rating,", rows[0]);
            for (int i = 1; i < rows.Length; ++i)
            {
                var fields = rows[i].Split(',');
                Assert.AreEqual(18, fields.Length);
                Assert.AreEqual("7", fields[2]);
                Assert.AreEqual("4", fields[5]);
            }
            StringAssert.DoesNotContain(",287054,", text);
        }

        [Test]
        public void PendingForkKeepsClassicCsvUntilJourneyFinishes()
        {
            const string header = "revision,run,seed,daily,arrived,rating,port,outer,roll,red,left,right,band,stake,hitCases,adjust,delta,balance\n";
            Assert.AreEqual(header, _journal.BuildCsv(_rules));
            AddPassage(7);
            string classic = _journal.BuildCsv(_rules);
            StringAssert.StartsWith(header, classic);

            var run = new Voyage(_rules, 287054, false, true);
            run.Chart(false);
            run.Roll(Band.Ebb, 20);
            Assert.AreEqual(Phase.Fork, run.Phase);
            _journal.Checkpoint(run);
            var restored = RoundTrip();
            Assert.AreEqual(classic, restored.BuildCsv(_rules));
            var pending = Voyage.Restore(_rules, restored.pending);
            Assert.IsTrue(pending.Showdown);
            Assert.AreEqual(Phase.Fork, pending.Phase);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MixedCsvSeparatesStartingBandAndBaseStakeFromFinalDecision(bool doubleDown)
        {
            AddPassage(7);
            var run = new Voyage(_rules, 287054, false, true);
            run.Chart(false);
            run.Roll(doubleDown ? Band.Beacon : Band.Ebb, 20);
            run.Finish(doubleDown ? Band.Beacon : Band.Flood, doubleDown);
            run.Settle(false);
            for (int i = 0; i < 64 && !run.Finished; ++i)
            {
                switch (run.Phase)
                {
                    case Phase.Chart: run.Chart(false); break;
                    case Phase.Bet: run.Roll(Band.Ebb, 5); break;
                    case Phase.Fork: run.Finish(run.Guess, false); break;
                    case Phase.Reveal: run.Settle(false); break;
                    case Phase.Outfit: run.Install(run.Has(Gear.Net) ? Gear.Rudder : Gear.Net); break;
                }
            }
            Assert.IsTrue(run.Finished);
            _journal.Checkpoint(run);
            var restored = RoundTrip();
            Assert.IsFalse(restored.Recovered);
            var rows = restored.BuildCsv(_rules).TrimEnd().Split('\n');
            StringAssert.EndsWith(",mode,initialBand,doubled,switched", rows[0]);
            StringAssert.EndsWith(doubleDown
                ? ",Beacon,20,11,0,-40,20,Showdown,Beacon,True,False"
                : ",Flood,20,10,0,20,80,Showdown,Ebb,False,True", rows[1]);
            StringAssert.EndsWith(",Classic,Ebb,False,False", rows[rows.Length - 1]);
            foreach (string line in rows) Assert.AreEqual(22, line.Split(',').Length);
        }

        [Test]
        public void TemporaryPracticeDoesNotConsumeRegularCheckpoint()
        {
            _journal.Checkpoint(AtReveal());
            var snapshot = JsonUtility.ToJson(_journal);
            var practice = PlayerJournal.Load(_rules, true);
            var run = AtReveal();
            run.Settle(true);
            practice.Checkpoint(run);
            Assert.AreEqual(100, Voyage.Restore(_rules, practice.pending).Chips);
            Assert.AreEqual(60, Voyage.Restore(_rules, _journal.pending).Chips);
            Assert.AreEqual(snapshot, JsonUtility.ToJson(_journal));
            Assert.IsTrue(practice.Isolated);
        }

        [Test]
        public void InvalidJsonAndUnknownRevisionStartSafe()
        {
            _journal.version++;
            Assert.IsTrue(RoundTrip().Recovered);
            var result = PlayerJournal.Decode(_rules, "{bad");
            Assert.IsTrue(result.Recovered);
            Assert.AreEqual(_rules.revision, result.version);
            Assert.AreEqual(0, result.records.Count);
            Assert.IsNull(result.pending);
        }
    }
}

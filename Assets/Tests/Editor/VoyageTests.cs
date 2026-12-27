using System;
using NUnit.Framework;
using Tideway.Core;
using UnityEngine;

namespace Tideway.Tests
{
    public sealed class VoyageTests
    {
        private TableRules _rules;

        [SetUp]
        public void ReadProductionRules()
        {
            _rules = JsonUtility.FromJson<TableRules>(Resources.Load<TextAsset>("Rules/voyage").text);
            _rules.Validate();
        }

        [TestCase(1, 26, 7, 3)]
        [TestCase(2, 21, 9, 6)]
        [TestCase(3, 15, 11, 10)]
        [TestCase(4, 10, 11, 15)]
        [TestCase(5, 6, 9, 21)]
        [TestCase(6, 3, 7, 26)]
        public void ExactConditionalOdds(int red, int ebb, int beacon, int flood)
        {
            Assert.AreEqual(ebb, Odds.Hits(red, Band.Ebb));
            Assert.AreEqual(beacon, Odds.Hits(red, Band.Beacon));
            Assert.AreEqual(flood, Odds.Hits(red, Band.Flood));
        }

        [Test]
        public void SteerOnlyAtBoundary()
        {
            for (int s = 3; s <= 18; s++)
            {
                Assert.AreEqual(s == 10 ? -1 : 0, Odds.Correction(Band.Ebb, s));
                Assert.AreEqual(s == 9 ? 1 : s == 12 ? -1 : 0, Odds.Correction(Band.Beacon, s));
                Assert.AreEqual(s == 11 ? 1 : 0, Odds.Correction(Band.Flood, s));
            }
        }

        [Test]
        public void RejectRepeatedAndUnaffordableCommands()
        {
            var v = new Voyage(_rules, 42);
            Assert.Throws<InvalidOperationException>(() => v.Roll(Band.Ebb, 5));
            v.Chart(false);
            Assert.Throws<InvalidOperationException>(() => v.Chart(false));
            Assert.Throws<ArgumentException>(() => v.Roll(Band.Ebb, -5));
            Assert.Throws<ArgumentException>(() => v.Roll((Band)7, 5));
            Assert.AreEqual(1, v.OrderCount);
            v.Roll(Band.Flood, 10);
            Assert.Throws<InvalidOperationException>(() => v.Roll(Band.Beacon, 5));
            v.Settle(false);
            Assert.Throws<InvalidOperationException>(() => v.Settle(false));
            Assert.AreEqual(1, v.Turns.Count);
        }

        [Test]
        public void SaveDuringRevealPreservesFacesAndNextRoll()
        {
            var live = new Voyage(_rules, 20261227, true);
            live.Chart(true);
            live.Roll(Band.Beacon, 5);
            string data = JsonUtility.ToJson(live.Save());
            var restored = Voyage.Restore(_rules, JsonUtility.FromJson<Logbook>(data));
            Assert.AreEqual(live.Red, restored.Red);
            Assert.AreEqual(live.Left, restored.Left);
            Assert.AreEqual(live.Right, restored.Right);
            Assert.AreEqual(live.Settle(false).Change, restored.Settle(false).Change);
            live.Roll(Band.Ebb, 5);
            restored.Roll(Band.Ebb, 5);
            Assert.AreEqual(live.Sum, restored.Sum);
            Assert.AreEqual(live.Chips, restored.Chips);
        }

        [Test]
        public void InvalidRuleDataRejected()
        {
            _rules.stakes[1] = 0;
            Assert.Throws<ArgumentException>(() => _rules.Validate());
        }

        [Test]
        public void BadSaveCannotInjectMoneyOrSkipCharts()
        {
            var log = new Voyage(_rules, 91).Save();
            log.orders.Add(20);
            Assert.Throws<InvalidOperationException>(() => Voyage.Restore(_rules, log));
            log.orders[0] = 99;
            Assert.Throws<ArgumentException>(() => Voyage.Restore(_rules, log));
            log.version = -1;
            Assert.Throws<ArgumentException>(() => Voyage.Restore(_rules, log));
        }

        [Test]
        public void LastRollStillQualifiesAndGearCannotStack()
        {
            _rules.ports[0].turns = 1;
            _rules.ports[0].goal = 65;
            var v = new Voyage(_rules, 44);
            v.Chart(false);
            v.Roll(Predict(v), 5);
            v.Settle(false);
            Assert.AreEqual(Phase.Outfit, v.Phase);
            v.Install(Gear.Rudder);
            v.Chart(false);
            Assert.AreEqual(_rules.helm + 1, v.Helms);
            while (v.Phase == Phase.Bet)
            {
                v.Roll(Predict(v), 20);
                v.Settle(false);
            }
            Assert.AreEqual(Phase.Outfit, v.Phase);
            Assert.Throws<ArgumentException>(() => v.Install(Gear.Rudder));
        }

        [Test]
        public void ZeroChipsEndsVoyageWithoutDebt()
        {
            var v = new Voyage(_rules, 711);
            v.Chart(true);
            while (v.Phase == Phase.Bet)
            {
                v.Roll((Band)(((int)Predict(v) + 1) % 3), 20);
                v.Settle(false);
            }
            Assert.AreEqual(0, v.Chips);
            Assert.AreEqual(Phase.Stranded, v.Phase);
        }

        [Test]
        public void NetOnlyRefundsFirstLossAtPort()
        {
            _rules.ports[0].goal = 65;
            var v = new Voyage(_rules, 712);
            v.Chart(false);
            v.Roll(Predict(v), 5);
            v.Settle(false);
            v.Install(Gear.Net);
            v.Chart(true);
            for (int i = 0; i < 2; i++)
            {
                v.Roll((Band)(((int)Predict(v) + 1) % 3), 10);
                Assert.AreEqual(-10 + (i == 0 ? _rules.refund : 0), v.Settle(false).Change);
            }
        }

        [Test]
        public void InvalidSteeringDoesNotConsumeTokenOrChangeEconomy()
        {
            var v = new Voyage(_rules, 441);
            v.Chart(true);
            v.Roll(Predict(v), 20);
            Assert.Throws<InvalidOperationException>(() => v.Settle(true));
            Assert.AreEqual(_rules.start, v.Chips);
            Assert.AreEqual(_rules.helm, v.Helms);
            Assert.AreEqual(Phase.Reveal, v.Phase);
        }

        [Test]
        public void SeedWithCorrectionUsesOnlyOneHelm()
        {
            for (int seed = 1; seed <= 256; seed++)
            {
                var v = new Voyage(_rules, seed);
                v.Chart(false);
                v.Roll(Band.Beacon, 5);
                if (v.Correction == 0) continue;
                Turn turn = v.Settle(true);
                Assert.AreEqual(_rules.helm - 1, v.Helms);
                Assert.IsTrue(turn.Won);
                Assert.AreEqual(5 * _rules.profit[1], turn.Change);
                Assert.AreEqual(Band.Beacon, Odds.Of(turn.Sum + turn.Correction));
                return;
            }
            Assert.Fail("조타 경계 시드 없음");
        }

        private Band Predict(Voyage v)
        {
            // 경계 상황을 정확히 만들기 위한 테스트 전용 재생본
            var probe = Voyage.Restore(_rules, v.Save());
            probe.Roll(Band.Ebb, 5);
            return Odds.Of(probe.Sum);
        }
    }
}

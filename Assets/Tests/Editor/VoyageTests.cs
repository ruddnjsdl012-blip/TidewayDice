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

        [TestCase(false)]
        [TestCase(true)]
        public void ShowdownForkIsReplayableAndRejectsInvalidInputs(bool daily)
        {
            var live = new Voyage(_rules, 287054, daily, true);
            live.Chart(false);
            live.Roll(Band.Beacon, 20);
            Assert.AreEqual(Phase.Fork, live.Phase);
            Assert.AreEqual(3, live.Red);
            Assert.AreEqual(6, live.Left);
            Assert.AreEqual(0, live.Right);
            Assert.AreEqual(2, live.HitsFor(Band.Beacon));
            Assert.AreEqual(1, live.SavesFor(Band.Beacon));
            Assert.AreEqual(4, live.HitsFor(Band.Flood));
            Assert.IsTrue(live.CanSwitch(Band.Flood));
            Assert.IsFalse(live.CanSwitch(Band.Ebb));
            Assert.IsTrue(live.CanDouble);
            var data = JsonUtility.FromJson<Logbook>(JsonUtility.ToJson(live.Save()));
            var replay = Voyage.Restore(_rules, data);
            Assert.IsTrue(replay.Showdown);
            Assert.AreEqual(daily, replay.Daily);
            Assert.AreEqual(Phase.Fork, replay.Phase);
            Assert.AreEqual(0, replay.Right);
            Assert.Throws<InvalidOperationException>(() => live.Settle(false));
            Assert.Throws<InvalidOperationException>(() => live.Finish(Band.Ebb));
            Assert.Throws<InvalidOperationException>(() => live.Finish((Band)99));
            Assert.Throws<InvalidOperationException>(() => live.Finish(Band.Flood, true));
            Assert.AreEqual(2, live.OrderCount);
            Assert.AreEqual(1, live.Helms);
            Assert.IsTrue(live.DoubleReady);
            live.Finish(Band.Beacon);
            replay.Finish(Band.Beacon);
            Assert.AreEqual(3, live.Right);
            Assert.AreEqual(3, replay.Right);
            Assert.AreEqual(-1, replay.Correction);
            Assert.AreEqual(100, replay.Settle(true).Balance);
            Assert.AreEqual(Phase.Outfit, replay.Phase);
        }

        [Test]
        public void DoubleBlocksCorrectionAndSurvivesReplay()
        {
            var v = new Voyage(_rules, 287054, showdown: true);
            v.Chart(false);
            v.Roll(Band.Beacon, 20);
            v.Finish(Band.Beacon, true);
            Assert.Throws<InvalidOperationException>(() => v.Finish(Band.Beacon, true));
            v = Voyage.Restore(_rules, v.Save());
            Assert.AreEqual(Phase.Reveal, v.Phase);
            Assert.AreEqual(0, v.Correction);
            Assert.AreEqual(1, v.Helms);
            Assert.IsFalse(v.DoubleReady);
            Assert.AreEqual(20, v.Stake);
            Assert.AreEqual(80, v.WinAmount);
            Assert.AreEqual(40, v.LossAmount);
            Assert.Throws<InvalidOperationException>(() => v.Settle(true));
            Turn t = v.Settle(false);
            Assert.IsTrue(t.Doubled);
            Assert.IsFalse(t.Switched);
            Assert.AreEqual(20, t.Balance);
            Assert.IsFalse(v.DoubleReady);
            Assert.IsFalse(v.Doubled);
            v.Roll(Band.Flood, 10);
            Assert.AreEqual(Phase.Reveal, v.Phase);
            Assert.AreEqual(1, v.Correction);
        }

        [Test]
        public void SwitchConsumesOneHelmAndClosesOnlyThisTurnsCorrection()
        {
            _rules.helm = 2;
            var v = new Voyage(_rules, 11, showdown: true);
            v.Chart(false);
            v.Roll(Band.Ebb, 5);
            v.Finish(Band.Flood);
            v = Voyage.Restore(_rules, v.Save());
            Assert.AreEqual(1, v.Helms);
            Assert.AreEqual(11, v.Sum);
            Assert.AreEqual(0, v.Correction);
            Assert.IsTrue(v.DoubleReady);
            Assert.Throws<InvalidOperationException>(() => v.Settle(true));
            Turn t = v.Settle(false);
            Assert.AreEqual(Band.Ebb, t.OriginalGuess);
            Assert.AreEqual(Band.Flood, t.Guess);
            Assert.IsTrue(t.Switched);
            Assert.IsFalse(t.Doubled);
            v.Roll(Band.Flood, 5);
            v.Finish(Band.Ebb);
            Assert.AreEqual(0, v.Helms);
            Assert.AreEqual(5, v.Settle(false).Change);
        }

        [Test]
        public void NoDecisionBypassesForkAndSavedClassicNeverForks()
        {
            var classic = new Voyage(_rules, 287054);
            classic.Chart(false);
            classic.Roll(Band.Beacon, 20);
            Assert.AreEqual(Phase.Reveal, classic.Phase);
            Assert.IsFalse(classic.DoubleReady);
            var old = JsonUtility.FromJson<Logbook>("{\"version\":2,\"seed\":287054,\"daily\":false,\"orders\":[1,15]}");
            Assert.AreEqual(100, Voyage.Restore(_rules, old).Settle(true).Balance);
            old.orders.Add(43);
            Assert.Throws<ArgumentException>(() => Voyage.Restore(_rules, old));
            var v = new Voyage(_rules, 2, showdown: true);
            v.Chart(false);
            v.Roll(Band.Ebb, 20);
            Assert.AreEqual(Phase.Reveal, v.Phase);
            Assert.AreEqual(6, v.HitsFor(Band.Ebb));
            Assert.Throws<InvalidOperationException>(() => v.Finish(Band.Ebb, true));
            Assert.IsTrue(v.DoubleReady);
        }

        [Test]
        public void DoubleRequiresFullRiskAndNoHelmIsNeeded()
        {
            _rules.helm = 0;
            _rules.start = 39;
            var v = new Voyage(_rules, 287054, showdown: true);
            v.Chart(false);
            v.Roll(Band.Beacon, 20);
            Assert.AreEqual(Phase.Reveal, v.Phase);
            _rules.start = 40;
            v = new Voyage(_rules, 287054, showdown: true);
            v.Chart(false);
            v.Roll(Band.Beacon, 20);
            Assert.IsTrue(v.CanDouble);
            Assert.IsFalse(v.CanSwitch(Band.Flood));
            v.Finish(Band.Beacon, true);
            Assert.AreEqual(0, v.Settle(false).Balance);
            Assert.AreEqual(Phase.Stranded, v.Phase);
        }

        [Test]
        public void DoubleIncludesOuterAndGearBonusesAndRefreshesAtNextPort()
        {
            _rules.ports[0].goal = 65;
            var v = new Voyage(_rules, 4, showdown: true);
            v.Chart(false);
            v.Roll(Band.Ebb, 5);
            v.Settle(false);
            v.Install(Gear.Lantern);
            v.Chart(true);
            v.Roll(Band.Beacon, 20);
            v.Finish(Band.Beacon, true);
            Assert.AreEqual(116, v.Settle(false).Change);
            Assert.IsFalse(v.DoubleReady);
            v.Install(Gear.Rudder);
            v.Chart(false);
            Assert.IsTrue(v.DoubleReady);
        }

        [Test]
        public void DoubleAppliesNetBeforeMultiplication()
        {
            _rules.ports[0].goal = 65;
            var v = new Voyage(_rules, 5, showdown: true);
            v.Chart(false);
            v.Roll(Band.Flood, 5);
            v.Finish(Band.Flood);
            v.Settle(false);
            v.Install(Gear.Net);
            v.Chart(false);
            v.Roll(Band.Beacon, 20);
            v.Finish(Band.Beacon, true);
            Assert.AreEqual(-30, v.Settle(false).Change);
            Assert.IsFalse(v.NetReady);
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

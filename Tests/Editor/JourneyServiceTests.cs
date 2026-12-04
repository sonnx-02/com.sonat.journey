using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using R3;
using Sonat.User.Inventory;
using UnityEngine;
using UnityEngine.TestTools;
using static Sonat.Journey.EditorTests.JourneyTestFactory;

namespace Sonat.Journey.EditorTests
{
    public class JourneyServiceTests
    {
        private FakeLevelProvider m_Levels;
        private InMemoryStorageBackend m_Backend;
        private IInventoryService m_Inventory;
        private JourneyService m_Journey;
        private readonly List<JourneyEpisode> m_Completed = new List<JourneyEpisode>();

        private void Start(JourneyData data, int beaten = 0)
        {
            m_Levels = new FakeLevelProvider(beaten);
            m_Backend = new InMemoryStorageBackend();
            m_Journey = Create(data, m_Levels, m_Backend, out m_Inventory);
            m_Completed.Clear();
            m_Journey.OnEpisodeCompleted.Subscribe(m_Completed.Add);
        }

        /// <summary>A new service over the same storage, as on the next launch.</summary>
        private void Relaunch(JourneyData data)
        {
            m_Journey.Dispose();
            m_Journey = Create(data, m_Levels, m_Backend, out m_Inventory);
        }

        [TearDown]
        public void TearDown() => m_Journey?.Dispose();

        [Test]
        public void NewInstall_StartsOnTheFirstEpisode_WithNothingToAnnounce()
        {
            Start(TwoJourneys());

            Assert.IsTrue(m_Journey.IsAvailable);
            Assert.AreEqual("e1", m_Journey.CurrentEpisode.Id);
            Assert.AreEqual("a", m_Journey.CurrentJourney.Id);
            Assert.AreEqual(JourneyEpisodeState.Current, m_Journey.GetEpisodeState(0));
            Assert.AreEqual(JourneyEpisodeState.Locked, m_Journey.GetEpisodeState(1));
            Assert.IsNull(m_Journey.PendingUnlock);
            Assert.IsNull(m_Journey.PendingNewJourney);
            Assert.IsFalse(m_Journey.HasClaimable);
            Assert.IsTrue(m_Journey.State.initialized);
        }

        [Test]
        public void BeatingTheLastLevel_MakesTheEpisodeClaimable_AndTheNextOnePending()
        {
            Start(TwoJourneys(), 19);

            m_Levels.Level.Value = 20;

            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(0));
            Assert.IsTrue(m_Journey.Claimable.CurrentValue);
            Assert.AreEqual("e1", m_Journey.FirstClaimable.Id);
            Assert.AreEqual("e2", m_Journey.CurrentEpisode.Id);
            Assert.AreEqual("e2", m_Journey.PendingUnlock?.Id);
            Assert.AreEqual(1, m_Completed.Count);
            Assert.AreEqual("e1", m_Completed[0].Id);
        }

        [Test]
        public void TryClaim_GrantsPendingRewards_WithoutCreditingThem()
        {
            Start(TwoJourneys(), 19);
            m_Levels.Level.Value = 20;

            Assert.IsTrue(m_Journey.TryClaim(0, out var rewards));

            Assert.AreEqual(1, rewards.Count);
            Assert.AreEqual((CoinKey, 100L), (rewards[0].ResourceKey, rewards[0].Amount));
            Assert.AreEqual(100, m_Inventory.PendingAmount(CoinKey));
            Assert.IsTrue(m_Inventory.HasPendingFrom(JourneyService.GrantSource));
            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(0));
            Assert.IsFalse(m_Journey.HasClaimable);
            Assert.IsFalse(m_Journey.TryClaim(0, out _));
        }

        [Test]
        public void TryClaim_RefusesAnEpisodeNotFinished()
        {
            Start(TwoJourneys(), 25);

            Assert.IsFalse(m_Journey.TryClaim(1, out var rewards));
            Assert.IsFalse(m_Journey.TryClaim(2, out _));
            Assert.IsFalse(m_Journey.TryClaim(99, out _));
            Assert.AreEqual(0, rewards.Count);
            Assert.AreEqual(0, m_Inventory.PendingAmount(CoinKey));
        }

        [Test]
        public void ClaimAll_AddsUpEveryFinishedEpisode()
        {
            Start(TwoJourneys());
            m_Levels.Level.Value = 45;
            var claimed = new List<int>();
            m_Journey.OnEpisodeClaimed.Subscribe(claimed.Add);

            Assert.IsTrue(m_Journey.ClaimAll(out var rewards));

            Assert.AreEqual(1, rewards.Count);
            Assert.AreEqual(200, rewards[0].Amount);
            Assert.AreEqual(200, m_Inventory.PendingAmount(CoinKey));
            CollectionAssert.AreEqual(new[] { 0, 1 }, claimed);
            Assert.IsFalse(m_Journey.ClaimAll(out _));
        }

        [Test]
        public void AnnouncedEpisodes_AreNotPendingAgain_EvenAfterARelaunch()
        {
            var data = TwoJourneys();
            Start(data);
            m_Levels.Level.Value = 20;

            m_Journey.MarkUnlockSeen("e2");
            Assert.IsNull(m_Journey.PendingUnlock);

            Relaunch(data);
            Assert.IsNull(m_Journey.PendingUnlock);
            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(0));
        }

        [Test]
        public void Claims_SurviveARelaunch()
        {
            var data = TwoJourneys();
            Start(data, 19);
            m_Levels.Level.Value = 20;
            Assert.IsTrue(m_Journey.TryClaim(0, out _));

            Relaunch(data);

            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(0));
            Assert.IsFalse(m_Journey.HasClaimable);
        }

        [Test]
        public void FinishingAJourney_MakesTheNextJourneyPending()
        {
            Start(TwoJourneys(), 59);

            m_Levels.Level.Value = 60;

            Assert.AreEqual("b", m_Journey.PendingNewJourney?.Id);
            Assert.AreEqual("e4", m_Journey.PendingUnlock?.Id);

            m_Journey.MarkJourneySeen("b");
            Assert.IsNull(m_Journey.PendingNewJourney);
        }

        [Test]
        public void FirstRunAtAHighLevel_ClaimsWhatCameBefore_WithoutReward()
        {
            Start(TwoJourneys(), 45);

            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(0));
            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(1));
            Assert.AreEqual(JourneyEpisodeState.Current, m_Journey.GetEpisodeState(2));
            Assert.IsFalse(m_Journey.HasClaimable);
            Assert.IsNull(m_Journey.PendingUnlock);
            Assert.IsNull(m_Journey.PendingNewJourney);
            Assert.AreEqual(0, m_Inventory.PendingAmount(CoinKey));
            Assert.AreEqual(0, m_Completed.Count);
        }

        [Test]
        public void FirstRunInALaterJourney_DoesNotAnnounceIt()
        {
            Start(TwoJourneys(), 65);

            Assert.AreEqual("b", m_Journey.CurrentJourney.Id);
            Assert.IsNull(m_Journey.PendingNewJourney);
            Assert.IsNull(m_Journey.PendingUnlock);
        }

        [Test]
        public void TheBaseline_IsTakenOnce()
        {
            var data = TwoJourneys();
            Start(data, 0);
            m_Levels.Level.Value = 45;

            Relaunch(data);

            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(0));
            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(1));
        }

        [Test]
        public void ClaimsAreKeptById_WhenAPatchResizesEpisodes()
        {
            Start(TwoJourneys(), 19);
            m_Levels.Level.Value = 20;
            Assert.IsTrue(m_Journey.TryClaim(0, out _));

            m_Journey.ApplyDataPatch(Newtonsoft.Json.Linq.JToken.Parse(
                @"{ ""journeys"": [ { ""id"": ""a"", ""episodes"": [
                    { ""id"": ""e1"", ""levelCount"": 10 }, { ""id"": ""e2"", ""levelCount"": 10 }, { ""id"": ""e3"", ""levelCount"": 10 } ] } ] }"));

            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(0));
            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(1));
            Assert.AreEqual("e3", m_Journey.CurrentEpisode.Id);
        }

        [Test]
        public void ClaimsAreKeptById_WhenAPatchReordersEpisodes()
        {
            Start(TwoJourneys(), 19);
            m_Levels.Level.Value = 20;
            Assert.IsTrue(m_Journey.TryClaim(0, out _));
            m_Levels.Level.Value = 40;

            m_Journey.ApplyDataPatch(Newtonsoft.Json.Linq.JToken.Parse(
                @"{ ""journeys"": [ { ""id"": ""a"", ""episodes"": [
                    { ""id"": ""e2"", ""levelCount"": 20 }, { ""id"": ""e1"", ""levelCount"": 20 } ] } ] }"));

            Assert.AreEqual("e1", m_Journey.GetEpisode(1).Id);
            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(0));
            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(1));
        }

        [Test]
        public void PastTheLastLevel_StaysOnTheLastEpisode()
        {
            Start(TwoJourneys(), 99);

            m_Levels.Level.Value = 150;

            Assert.IsTrue(m_Journey.IsBeyondLastEpisode);
            Assert.AreEqual("e5", m_Journey.CurrentEpisode.Id);
            Assert.AreEqual(JourneyEpisodeState.Claimable, m_Journey.GetEpisodeState(4));
            Assert.IsNull(m_Journey.PendingUnlock);
        }

        [Test]
        public void EpisodeProgress_CountsLevelsBeatenInTheCurrentEpisode()
        {
            Start(TwoJourneys(), 27);

            Assert.AreEqual(7, m_Journey.EpisodeProgress.Beaten);
            Assert.AreEqual(20, m_Journey.EpisodeProgress.Total);
        }

        [Test]
        public void BelowTheUnlockLevel_NothingIsAvailable()
        {
            var data = TwoJourneys();
            data.unlockLevel = 30;
            Start(data, 15);
            m_Levels.Level.Value = 25;

            Assert.IsFalse(m_Journey.IsAvailable);
            Assert.IsFalse(m_Journey.HasClaimable);
            Assert.IsFalse(m_Journey.TryClaim(0, out _));
            Assert.IsNull(m_Journey.PendingUnlock);

            m_Levels.Level.Value = 30;

            Assert.IsTrue(m_Journey.IsAvailable);
            Assert.IsTrue(m_Journey.HasClaimable);
        }

        [Test]
        public void Disabled_IsNotAvailable()
        {
            var data = TwoJourneys();
            data.enabled = false;
            Start(data, 19);
            m_Levels.Level.Value = 20;

            Assert.IsFalse(m_Journey.IsAvailable);
            Assert.IsFalse(m_Journey.TryClaim(0, out _));
        }

        [Test]
        public void AnUnknownRewardResource_IsSkipped()
        {
            var episode = Episode("e1");
            episode.rewards.Add(new ResourceAmount("gem", 5));
            Start(Data(NewJourney("a", episode, Episode("e2"))), 19);
            m_Levels.Level.Value = 20;

            LogAssert.Expect(LogType.Warning, new Regex("'gem'.*not a registered resource"));
            Assert.IsTrue(m_Journey.TryClaim(0, out var rewards));

            Assert.AreEqual(1, rewards.Count);
            Assert.AreEqual(CoinKey, rewards[0].ResourceKey);
        }

        [Test]
        public void ResetState_TakesTheBaselineAgain()
        {
            Start(TwoJourneys());
            m_Levels.Level.Value = 45;
            Assert.IsTrue(m_Journey.HasClaimable);

            m_Journey.ResetState();

            Assert.IsFalse(m_Journey.HasClaimable);
            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(1));
        }

        [Test]
        public void NoEpisodes_NoBaseline_UntilDataArrives()
        {
            Start(Data(), 45);

            Assert.IsFalse(m_Journey.IsAvailable);
            Assert.IsFalse(m_Journey.State.initialized);

            m_Journey.ApplyDataPatch(Newtonsoft.Json.Linq.JToken.Parse(
                @"{ ""journeys"": [ { ""id"": ""a"", ""episodes"": [ { ""id"": ""e1"", ""levelCount"": 20 }, { ""id"": ""e2"", ""levelCount"": 20 } ] } ] }"));

            Assert.IsTrue(m_Journey.State.initialized);
            Assert.AreEqual(JourneyEpisodeState.Claimed, m_Journey.GetEpisodeState(0));
            Assert.IsFalse(m_Journey.HasClaimable);
        }
    }
}

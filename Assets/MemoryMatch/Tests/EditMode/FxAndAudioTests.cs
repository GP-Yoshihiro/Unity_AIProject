using System.Collections.Generic;
using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 002 F6, U5〜U9, FR-011, FR-012, S1〜S3, S6
    public class FxAndAudioTests
    {
        [Test]
        public void WaitQueueRunsInOrderAndFinishesEach()
        {
            var log = new List<string>();
            var q = new WaitQueue();
            q.Add("deal", 1.0f, () => log.Add("deal"));
            q.Add("ready", 0.5f, () => log.Add("ready"));
            Assert.IsTrue(q.Busy);
            Assert.AreEqual("deal", q.Current);
            q.Update(0.6f);
            Assert.AreEqual(0.6f, q.Progress * 1.0f, 1e-4);
            q.Update(0.5f);
            Assert.AreEqual("ready", q.Current);
            q.Update(0.6f);
            Assert.IsFalse(q.Busy);
            CollectionAssert.AreEqual(new[] { "deal", "ready" }, log);
        }

        [Test]
        public void F6_SpaceSkipsEverythingQueuedAndFinishesThem()
        {
            var log = new List<string>();
            var q = new WaitQueue();
            q.Add("deal", 2f, () => log.Add("deal"));
            q.Add("ready", 1f, () => log.Add("ready"));
            Assert.IsTrue(q.Skip());
            Assert.IsFalse(q.Busy);
            CollectionAssert.AreEqual(new[] { "deal", "ready" }, log, "飛ばしても終わりの処理は行う");
            Assert.IsFalse(q.Skip(), "何もないときの Space は飛ばしに使わない");
        }

        [Test]
        public void FR012_ClearDropsWithoutFinishing()
        {
            var log = new List<string>();
            var q = new WaitQueue();
            q.Add("deal", 2f, () => log.Add("deal"));
            q.Clear();
            Assert.IsFalse(q.Busy);
            CollectionAssert.IsEmpty(log);
        }

        static PlayResult Solo(RunMode mode, SessionEnd end) => new PlayResult
        {
            Config = new RunConfig(mode, Difficulty.Easy),
            End = end,
            Names = new[] { "P1" },
            Scores = new[] { 1230 },
            Ranks = new[] { 1 },
            Human = new[] { true },
            TimeTenths = 456,
            Misses = 3,
            TotalPairs = 6,
            Stage = 4,
        };

        [Test]
        public void U5_SoloResultLinesInOrder()
        {
            var s = ResultScript.For(Solo(RunMode.Classic, SessionEnd.Cleared));
            CollectionAssert.AreEqual(new[] { "CLEAR!", "ペア 6", "ミス 3", "スコア" }, s.Steps.Select(x => x.Text).ToArray());
            Assert.AreEqual(1230, s.Steps.Last().CountTo);
            Assert.IsTrue(s.Celebrate);
            var over = ResultScript.For(Solo(RunMode.Classic, SessionEnd.GameOver));
            Assert.AreEqual("GAME OVER", over.Steps[0].Text);
            Assert.IsFalse(over.Celebrate, "U8 控えめ");
        }

        [Test]
        public void A3_T4_N4_ModeResultLines()
        {
            CollectionAssert.AreEqual(new[] { "CLEAR!", "タイム 45.6 秒", "ミス 3", "スコア" },
                ResultScript.For(Solo(RunMode.TimeAttack, SessionEnd.Cleared)).Steps.Select(x => x.Text).ToArray());
            CollectionAssert.AreEqual(new[] { "TIME UP", "成立ペア 6", "スコア" },
                ResultScript.For(Solo(RunMode.TimeLimit, SessionEnd.TimeUp)).Steps.Select(x => x.Text).ToArray());
            CollectionAssert.AreEqual(new[] { "GAME OVER", "到達ステージ 4", "スコア" },
                ResultScript.For(Solo(RunMode.Endless, SessionEnd.GameOver)).Steps.Select(x => x.Text).ToArray());
            Assert.IsFalse(ResultScript.For(Solo(RunMode.TimeLimit, SessionEnd.TimeUp)).Celebrate);
        }

        static PlayResult Versus(RunMode mode, params int[] scores) => new PlayResult
        {
            Config = new RunConfig(mode, Difficulty.Easy, scores.Length),
            End = SessionEnd.Completed,
            Names = new[] { "P1", "CPU 1", "CPU 2", "CPU 3" }.Take(scores.Length).ToArray(),
            Scores = scores,
            Ranks = Standings.Rank(scores),
            Human = Enumerable.Range(0, scores.Length).Select(i => mode == RunMode.VsHuman || i == 0).ToArray(),
        };

        [Test]
        public void U6_VersusRevealsFromBottomWithTiesTogether()
        {
            var s = ResultScript.For(Versus(RunMode.VsCpu, 300, 500, 300, 100));
            var groups = s.Steps.Skip(1).Select(x => string.Join("+", x.Seats)).ToArray();
            CollectionAssert.AreEqual(new[] { "3", "0+2", "1" }, groups);
            Assert.IsTrue(s.Steps.Last().Big);
            Assert.IsFalse(s.Celebrate, "CPU だけが 1 位");
        }

        [Test]
        public void U7_HumanFirstCelebrates()
        {
            Assert.IsTrue(ResultScript.For(Versus(RunMode.VsCpu, 500, 500)).Celebrate, "同率 1 位を含む");
            Assert.IsTrue(ResultScript.For(Versus(RunMode.VsHuman, 0, 500)).Celebrate);
        }

        [Test]
        public void S1_EverySoundRendersDistinctAndInRange()
        {
            var seen = new HashSet<string>();
            foreach (Sfx id in System.Enum.GetValues(typeof(Sfx)))
            {
                var w = SfxBank.Render(id, 1, 22050);
                Assert.Greater(w.Length, 100, id.ToString());
                Assert.LessOrEqual(w.Max(x => System.Math.Abs(x)), 1f, id.ToString());
                Assert.IsTrue(seen.Add(string.Join(",", w.Take(400).Select(x => x.ToString("F3")))), id + " は他と異なる音");
            }
        }

        [Test]
        public void S2_MatchSoundRisesAndThickensWithTier()
        {
            for (int t = 1; t < 5; t++)
            {
                Assert.Less(SfxBank.MatchFrequency(t), SfxBank.MatchFrequency(t + 1));
                Assert.Less(SfxBank.MatchLayers(t), SfxBank.MatchLayers(t + 1));
            }
        }

        [Test]
        public void S3_BgmLoopsCleanly()
        {
            int rate = 11025;
            var w = BgmScore.Render(rate);
            Assert.AreEqual(BgmScore.LengthSamples(rate), w.Length);
            Assert.That(BgmScore.Bars, Is.InRange(16, 32));
            Assert.LessOrEqual(w.Max(x => System.Math.Abs(x)), 1f);
            Assert.Greater(w.Max(), 0.05f, "無音ではない");
            Assert.Less(System.Math.Abs(w[w.Length - 1] - w[0]), 0.1f, "つなぎ目で跳ねない");
        }
    }
}

using System.Linq;
using MemoryMatch.Rules;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // 003 R1〜R6, H1〜H3, L1〜L5, FR-019, FR-020
    public class RecordsTests
    {
        const string Day = "2026-12-15";

        static PlayResult Solo(RunMode mode, Difficulty d, SessionEnd end, int score, int time = 0, int misses = 0,
            int pairs = 0, int combo = 0, int stage = 1, bool perfect = false) => new PlayResult
        {
            Config = new RunConfig(mode, d),
            End = end,
            Names = new[] { "P1" },
            Scores = new[] { score },
            Ranks = new[] { 1 },
            Human = new[] { true },
            TimeTenths = time,
            Misses = misses,
            TotalPairs = pairs,
            MaxCombo = combo,
            Stage = stage,
            PerfectBoard = perfect,
        };

        static PlayResult Versus(RunMode mode, params int[] scores) => new PlayResult
        {
            Config = new RunConfig(mode, Difficulty.Easy, scores.Length),
            End = SessionEnd.Completed,
            Names = Enumerable.Range(0, scores.Length).Select(i => "P" + (i + 1)).ToArray(),
            Scores = scores,
            Ranks = Standings.Rank(scores),
            Human = Enumerable.Range(0, scores.Length).Select(i => mode == RunMode.VsHuman || i == 0).ToArray(),
        };

        [Test]
        public void R1_SixteenCategories()
        {
            Assert.AreEqual(16, Category.All.Count);
            Assert.AreEqual(16, Category.All.Select(c => c.Key).Distinct().Count());
            Assert.AreEqual("ta-normal", Category.For(new RunConfig(RunMode.TimeAttack, Difficulty.Normal)).Key);
            Assert.AreEqual("endless", Category.For(new RunConfig(RunMode.Endless, Difficulty.Hard)).Key);
            Assert.AreEqual("vscpu-3", Category.For(new RunConfig(RunMode.VsCpu, Difficulty.Easy, 3)).Key);
            Assert.IsTrue(Category.Get("ta-easy").IsTime);
            Assert.IsFalse(Category.Get("classic-easy").IsTime);
        }

        [Test]
        public void R1_TopTenAndEarlierWinsTies()
        {
            var t = new RankingTable(false);
            for (int i = 0; i < 10; i++) t.Insert(new RecordEntry("A" + (char)('A' + i) + "A", 100 * (i + 1), 0, 0, Day));
            Assert.AreEqual(10, t.Entries.Count);
            Assert.AreEqual(1000, t.Entries[0].Value);
            Assert.IsNull(t.WouldRank(100), "10 位と同じ値は入らない");
            Assert.AreEqual(10, t.WouldRank(101));
            Assert.AreEqual(3, t.Insert(new RecordEntry("NEW", 900, 0, 0, Day)), "同じ 900 の先の記録が 2 位");
            Assert.AreEqual("AJA", t.Entries[0].Initials);
            Assert.AreEqual("AIA", t.Entries[1].Initials, "同じ値は先の記録が上");
            Assert.AreEqual("NEW", t.Entries[2].Initials);
            Assert.AreEqual(10, t.Entries.Count);
        }

        [Test]
        public void R1_TimeLowerIsBetter()
        {
            var t = new RankingTable(true);
            t.Insert(new RecordEntry("AAA", 300, 0, 0, Day));
            Assert.AreEqual(1, t.WouldRank(250));
            Assert.AreEqual(2, t.WouldRank(300));
        }

        [Test]
        public void R2_R5_CandidatesAndNewRecord()
        {
            var p = new Progress();
            var c = RecordBook.Candidates(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 900));
            Assert.AreEqual(1, c.Count);
            Assert.IsTrue(c[0].NewRecord, "空の区分の 1 位");
            RecordBook.Commit(p, c[0], "ABC", Day);
            Assert.AreEqual(900, RecordBook.Best(p, "classic-easy"));
            Assert.IsFalse(RecordBook.Candidates(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 900))[0].NewRecord);
            Assert.IsTrue(RecordBook.Candidates(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 901))[0].NewRecord);
            Assert.AreEqual("ABC", p.LastInitials);

            var cpu = RecordBook.Candidates(p, Versus(RunMode.VsCpu, 100, 500, 300));
            Assert.AreEqual(1, cpu.Count, "対CPU は人間のスコアを順位にかかわらず");
            Assert.AreEqual(0, cpu[0].Seat);
            Assert.AreEqual("vscpu-3", cpu[0].Category);

            var human = RecordBook.Candidates(p, Versus(RunMode.VsHuman, 500, 200, 500));
            CollectionAssert.AreEqual(new[] { 0, 2 }, human.Select(x => x.Seat).ToArray(), "対人は 1 位（同率なら各人）");

            var ta = RecordBook.Candidates(p, Solo(RunMode.TimeAttack, Difficulty.Easy, SessionEnd.Cleared, 500, time: 284));
            Assert.AreEqual(284, ta[0].Value);
            var en = RecordBook.Candidates(p, Solo(RunMode.Endless, Difficulty.Easy, SessionEnd.GameOver, 4000, stage: 6));
            Assert.AreEqual(6, en[0].Stage);
        }

        [Test]
        public void R3_OnlyTopTenAsksForInitials()
        {
            var p = new Progress();
            for (int i = 0; i < 10; i++)
                RecordBook.Commit(p, RecordBook.Candidates(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 1000))[0], "AAA", Day);
            Assert.IsEmpty(RecordBook.Candidates(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 1000)));
        }

        [Test]
        public void H_AchievementsFromResults()
        {
            var p = new Progress();
            CollectionAssert.AreEquivalent(new[] { "H01", "H04" },
                Achievements.Evaluate(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 600, perfect: true), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Solo(RunMode.Classic, Difficulty.Easy, SessionEnd.Cleared, 600, perfect: true), Day), "一度きり");
            Assert.AreEqual(Day, p.Achieved["H01"]);
            CollectionAssert.AreEquivalent(new[] { "H02", "H05" },
                Achievements.Evaluate(p, Solo(RunMode.Classic, Difficulty.Normal, SessionEnd.Cleared, 600, combo: 5), Day));
            CollectionAssert.AreEquivalent(new[] { "H03", "H06" },
                Achievements.Evaluate(p, Solo(RunMode.Classic, Difficulty.Hard, SessionEnd.Cleared, 600, combo: 10), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Solo(RunMode.Classic, Difficulty.Hard, SessionEnd.GameOver, 0), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Solo(RunMode.TimeAttack, Difficulty.Easy, SessionEnd.Cleared, 0, time: 301), Day));
            CollectionAssert.AreEquivalent(new[] { "H07" }, Achievements.Evaluate(p, Solo(RunMode.TimeAttack, Difficulty.Easy, SessionEnd.Cleared, 0, time: 300), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Solo(RunMode.TimeLimit, Difficulty.Easy, SessionEnd.TimeUp, 0, pairs: 14), Day));
            CollectionAssert.AreEquivalent(new[] { "H08" }, Achievements.Evaluate(p, Solo(RunMode.TimeLimit, Difficulty.Easy, SessionEnd.TimeUp, 0, pairs: 15), Day));
            CollectionAssert.AreEquivalent(new[] { "H09" }, Achievements.Evaluate(p, Solo(RunMode.Endless, Difficulty.Easy, SessionEnd.GameOver, 0, stage: 5), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Versus(RunMode.VsCpu, 100, 200), Day));
            CollectionAssert.AreEquivalent(new[] { "H10" }, Achievements.Evaluate(p, Versus(RunMode.VsCpu, 200, 200), Day), "同率 1 位を含む");
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Versus(RunMode.VsCpu, 300, 300, 0, 0), Day), "単独ではない");
            CollectionAssert.AreEquivalent(new[] { "H11" }, Achievements.Evaluate(p, Versus(RunMode.VsCpu, 300, 200, 0, 0), Day));
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, Versus(RunMode.VsHuman, 300, 200, 0, 0), Day));
            Assert.AreEqual(12, Achievements.All.Count);
            Assert.IsTrue(Achievements.AchieveInitials(p, Day));
            Assert.IsFalse(Achievements.AchieveInitials(p, Day));
        }

        [Test]
        public void H_VersusComboCountsOnlyHumans()
        {
            var p = new Progress();
            var r = Versus(RunMode.VsCpu, 0, 900);
            r.MaxCombo = 0;
            CollectionAssert.IsEmpty(Achievements.Evaluate(p, r, Day));
        }

        [Test]
        public void L1_InitialUnlocks()
        {
            var p = new Progress();
            Assert.IsTrue(Unlocks.ModeOpen(p, RunMode.Classic));
            Assert.IsTrue(Unlocks.ModeOpen(p, RunMode.VsCpu));
            Assert.IsTrue(Unlocks.ModeOpen(p, RunMode.VsHuman));
            Assert.IsFalse(Unlocks.ModeOpen(p, RunMode.TimeAttack));
            Assert.IsFalse(Unlocks.ModeOpen(p, RunMode.TimeLimit));
            Assert.IsFalse(Unlocks.ModeOpen(p, RunMode.Endless));
            Assert.IsTrue(Unlocks.DifficultyOpen(p, Difficulty.Easy));
            Assert.IsFalse(Unlocks.DifficultyOpen(p, Difficulty.Normal));
            CollectionAssert.AreEqual(new[] { CardBack.Red }, Unlocks.OpenBacks(p));
            CollectionAssert.AreEqual(new[] { TableColor.Green }, Unlocks.OpenTables(p));
            Assert.AreEqual("クラシック NORMAL をクリアで解放", Unlocks.Condition(UnlockItem.Hard));
        }

        [Test]
        public void L3_UnlocksFollowAchievements()
        {
            var p = new Progress();
            foreach (var id in new[] { "H01", "H02", "H03", "H04", "H05", "H06", "H07", "H08", "H09" }) p.Achieved[id] = Day;
            foreach (RunMode m in System.Enum.GetValues(typeof(RunMode))) Assert.IsTrue(Unlocks.ModeOpen(p, m));
            Assert.IsTrue(Unlocks.DifficultyOpen(p, Difficulty.Hard));
            Assert.AreEqual(4, Unlocks.OpenBacks(p).Count);
            Assert.AreEqual(4, Unlocks.OpenTables(p).Count);
            CollectionAssert.AreEqual(new[] { UnlockItem.Normal, UnlockItem.TimeAttack }, Unlocks.ItemsFor("H01"));
            Assert.AreEqual("タイムアタック", Unlocks.Label(UnlockItem.TimeAttack));
        }

        [Test]
        public void R6_CodecRoundTrip()
        {
            var p = new Progress { LastInitials = "XYZ", Back = CardBack.Gold, Table = TableColor.Purple };
            p.Achieved["H06"] = Day;
            p.Achieved["H08"] = Day;
            p.Achieved["H09"] = "2026-12-16";
            p.Ranking(Category.Get("endless")).Insert(new RecordEntry("QQQ", 5400, 7, 3, Day));
            p.Ranking(Category.Get("ta-hard")).Insert(new RecordEntry("RRR", 654, 0, 2, Day));
            var back = ProgressCodec.Decode(ProgressCodec.Encode(p));
            Assert.IsNotNull(back);
            Assert.AreEqual("XYZ", back.LastInitials);
            Assert.AreEqual(CardBack.Gold, back.Back);
            Assert.AreEqual(TableColor.Purple, back.Table);
            Assert.AreEqual("2026-12-16", back.Achieved["H09"]);
            var e = back.Ranking(Category.Get("endless")).Entries.Single();
            Assert.AreEqual(("QQQ", 5400, 7, 3, Day), (e.Initials, e.Value, e.Stage, e.Misses, e.Date));
            Assert.AreEqual(654, back.Ranking(Category.Get("ta-hard")).Entries[0].Value);
        }

        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("MMSAVE 1\ninitials ABC\nsum 00000000\n")]
        public void FR020_BrokenDataIsRejected(string text) => Assert.IsNull(ProgressCodec.Decode(text));

        [Test]
        public void FR020_TamperedDataIsRejected()
        {
            var p = new Progress();
            p.Achieved["H01"] = Day;
            var text = ProgressCodec.Encode(p).Replace("H01", "H03");
            Assert.IsNull(ProgressCodec.Decode(text));
        }

        [Test]
        public void LockedAppearanceFallsBackToDefault()
        {
            var p = new Progress { Back = CardBack.Black, Table = TableColor.Blue };
            var back = ProgressCodec.Decode(ProgressCodec.Encode(p));
            Assert.AreEqual(CardBack.Red, back.Back);
            Assert.AreEqual(TableColor.Green, back.Table);
        }
    }
}

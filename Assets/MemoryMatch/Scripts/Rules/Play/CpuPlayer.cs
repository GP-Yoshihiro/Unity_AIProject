using System.Collections.Generic;

namespace MemoryMatch.Rules
{
    /// <summary>直近に公開された 4 枚だけを覚える CPU（001 B5, research R4）。裏の絵柄は見ない。</summary>
    public sealed class CpuPlayer
    {
        public const int Capacity = 4;

        public readonly struct Memo
        {
            public readonly int Index;
            public readonly Face Face;

            public Memo(int index, Face face)
            {
                Index = index;
                Face = face;
            }
        }

        readonly List<Memo> memory = new List<Memo>();

        public IReadOnlyList<Memo> Memory => memory;

        public void Observe(int index, Face face)
        {
            memory.RemoveAll(m => m.Index == index);
            memory.Add(new Memo(index, face));
            if (memory.Count > Capacity) memory.RemoveAt(0);
        }

        public void Forget(int index) => memory.RemoveAll(m => m.Index == index);

        public void Clear() => memory.Clear();

        public int ChooseFirst(MatchGame game, SeedSource rng)
        {
            for (int i = 0; i < memory.Count; i++)
            {
                if (!IsDown(game, memory[i].Index)) continue;
                for (int j = i + 1; j < memory.Count; j++)
                    if (IsDown(game, memory[j].Index) && memory[i].Face.Pairs(memory[j].Face))
                        return memory[i].Index;
            }
            return PickUnknown(game, rng, -1);
        }

        public int ChooseSecond(MatchGame game, SeedSource rng)
        {
            int first = game.First;
            var face = game.Cards[first].Face;
            foreach (var m in memory)
                if (m.Index != first && IsDown(game, m.Index) && m.Face.Pairs(face))
                    return m.Index;
            return PickUnknown(game, rng, first);
        }

        int PickUnknown(MatchGame game, SeedSource rng, int exclude)
        {
            var unknown = new List<int>();
            var any = new List<int>();
            for (int i = 0; i < game.Cards.Length; i++)
            {
                if (i == exclude || !IsDown(game, i)) continue;
                any.Add(i);
                if (!memory.Exists(m => m.Index == i)) unknown.Add(i);
            }
            var pool = unknown.Count > 0 ? unknown : any;
            return pool[rng.Next(pool.Count)];
        }

        static bool IsDown(MatchGame game, int index) => game.Cards[index].State == CardState.Down;
    }
}

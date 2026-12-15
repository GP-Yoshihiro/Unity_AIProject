using System;
using System.IO;
using MemoryMatch.Rules;
using UnityEngine;

namespace MemoryMatch.Game
{
    /// <summary>記録・実績・見た目・イニシャルの保存（contracts/save-format.md, research R9）。</summary>
    public static class Store
    {
        public const string FileName = "memorymatch-progress.txt";

        /// <summary>検証用に保存先を差し替える（実際の記録を汚さない）。</summary>
        public static string PathOverride;

        public static string Path => PathOverride ?? System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public static Progress Load()
        {
            try
            {
                if (!File.Exists(Path)) return new Progress();
                var p = ProgressCodec.Decode(File.ReadAllText(Path));
                if (p == null) Debug.LogWarning("[MemoryMatch] 保存データを読めないため、記録のない状態で始めます: " + Path);
                return p ?? new Progress();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MemoryMatch] 保存データの読み込みに失敗: " + e.Message);
                return new Progress();
            }
        }

        public static void Save(Progress progress)
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(Path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var temp = Path + ".tmp";
                File.WriteAllText(temp, ProgressCodec.Encode(progress));
                if (File.Exists(Path)) File.Delete(Path);
                File.Move(temp, Path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MemoryMatch] 保存に失敗: " + e.Message);
            }
        }

        public static string Today() => DateTime.Now.ToString("yyyy-MM-dd");
    }
}

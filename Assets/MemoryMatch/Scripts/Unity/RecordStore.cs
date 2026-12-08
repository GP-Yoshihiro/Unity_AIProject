using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using MemoryMatch.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MemoryMatch
{
    /// <summary>記録・実績・見た目を persistentDataPath のテキストファイルに読み書きする（contracts/save-format.md）。</summary>
    public sealed class RecordStore
    {
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        public RecordStore(string fileName)
        {
            FilePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public string FilePath { get; }
        public double LastSaveMilliseconds { get; private set; }

        /// <summary>読めなければ空の本。壊れたファイルは .bad に改名して残す。</summary>
        public ProgressBook Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new ProgressBook();
                if (SaveCodec.TryDecode(File.ReadAllText(FilePath, Utf8), out var book)) return book;
                string bad = FilePath + ".bad";
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(FilePath, bad);
                Debug.LogWarning($"[MemoryMatch] 保存データを読めないため、記録のない状態で始めます（{bad} に退避）");
                return book;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MemoryMatch] 保存データを読めません: {e.Message}");
                return new ProgressBook();
            }
        }

        /// <summary>一時ファイルに書いてから置き換える。失敗してもゲームは続ける。</summary>
        public bool Save(ProgressBook book)
        {
            var watch = Stopwatch.StartNew();
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, SaveCodec.Encode(book), Utf8);
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MemoryMatch] 保存に失敗しました: {e.Message}");
                return false;
            }
            finally
            {
                LastSaveMilliseconds = watch.Elapsed.TotalMilliseconds;
            }
        }
    }
}

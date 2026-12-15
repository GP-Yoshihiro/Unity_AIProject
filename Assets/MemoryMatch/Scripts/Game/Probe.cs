using UnityEngine;

namespace MemoryMatch.Game
{
    /// <summary>検証用に状態を文字列で公開する（contracts/game-interface.md）。ゲームの振る舞いには影響しない。</summary>
    public sealed class Probe : MonoBehaviour
    {
        public string screen;
        public string menu;
        public string game;
        public string fx;
        public string result;
        public string progress;
        public float fps;
        public string history;
        public string input;
        public string layout;

        static readonly System.Collections.Generic.Queue<string> events = new System.Collections.Generic.Queue<string>();

        /// <summary>一瞬で終わる出来事（待ち演出の開始・飛ばし・暗転など）を後から確かめられるように残す。</summary>
        public static void Log(string entry)
        {
            events.Enqueue(UnityEngine.Time.frameCount + ":" + entry);
            while (events.Count > 80) events.Dequeue();
        }

        public static string History() => string.Join(" ", events);
    }
}

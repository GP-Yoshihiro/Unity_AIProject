namespace MemoryMatch.Core
{
    public enum GateKey { Arrow, Space, Restart, Escape }

    public enum GateAction { Pass, Ignore, Skip }

    /// <summary>待ち演出中のキーの扱い。Space は演出を飛ばすだけに使い、R と Esc は常に通す。</summary>
    public static class InputGate
    {
        public static GateAction Route(bool blocking, GateKey key)
        {
            if (!blocking || key == GateKey.Restart || key == GateKey.Escape) return GateAction.Pass;
            return key == GateKey.Space ? GateAction.Skip : GateAction.Ignore;
        }
    }
}

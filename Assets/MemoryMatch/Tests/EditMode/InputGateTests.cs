using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class InputGateTests
    {
        [TestCase(GateKey.Arrow)]
        [TestCase(GateKey.Space)]
        [TestCase(GateKey.Restart)]
        [TestCase(GateKey.Escape)]
        public void UT18_EverythingPassesWhenNotBlocking(GateKey key)
        {
            Assert.That(InputGate.Route(false, key), Is.EqualTo(GateAction.Pass));
        }

        [TestCase(GateKey.Arrow, GateAction.Ignore)]
        [TestCase(GateKey.Space, GateAction.Skip)]
        [TestCase(GateKey.Restart, GateAction.Pass)]
        [TestCase(GateKey.Escape, GateAction.Pass)]
        public void UT18_WhileBlockingSpaceSkipsAndRestartOrEscapeStillWork(GateKey key, GateAction action)
        {
            Assert.That(InputGate.Route(true, key), Is.EqualTo(action));
        }
    }
}

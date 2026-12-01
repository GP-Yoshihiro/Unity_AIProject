using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class TimelineTests
    {
        private static Timeline StartDeal()
        {
            var t = new Timeline();
            t.Play(new TimelineStep("Deal", 1f), new TimelineStep("Ready", 0.5f));
            return t;
        }

        [Test]
        public void UT17_PlayStartsAtTheFirstStep()
        {
            var t = StartDeal();
            Assert.That(t.IsRunning, Is.True);
            Assert.That(t.Current, Is.EqualTo("Deal"));
            Assert.That(t.ProgressOf("Deal"), Is.EqualTo(0f));
            Assert.That(t.ProgressOf("Ready"), Is.EqualTo(0f));
        }

        [Test]
        public void UT17_AdvanceMovesTheCurrentStep()
        {
            var t = StartDeal();
            t.Advance(0.25f);
            Assert.That(t.ProgressOf("Deal"), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(t.Current, Is.EqualTo("Deal"));
        }

        [Test]
        public void UT17_LeftoverTimeCarriesIntoTheNextStep()
        {
            var t = StartDeal();
            t.Advance(1.25f);
            Assert.That(t.Current, Is.EqualTo("Ready"));
            Assert.That(t.ProgressOf("Deal"), Is.EqualTo(1f));
            Assert.That(t.ProgressOf("Ready"), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void UT17_FinishesWhenAllStepsAreDone()
        {
            var t = StartDeal();
            t.Advance(10f);
            Assert.That(t.IsRunning, Is.False);
            Assert.That(t.Current, Is.EqualTo(""));
            Assert.That(t.ProgressOf("Ready"), Is.EqualTo(1f));
        }

        [Test]
        public void UT17_SkipEndsEveryStepAtOnce()
        {
            var t = StartDeal();
            t.Advance(0.1f);
            t.Skip();
            Assert.That(t.IsRunning, Is.False);
            Assert.That(t.ProgressOf("Deal"), Is.EqualTo(1f));
            Assert.That(t.ProgressOf("Ready"), Is.EqualTo(1f));
        }

        [Test]
        public void UT17_ClearEmptiesWithoutRunning()
        {
            var t = StartDeal();
            t.Clear();
            Assert.That(t.IsRunning, Is.False);
            Assert.That(t.Current, Is.EqualTo(""));
        }

        [Test]
        public void UT17_StepsNotScheduledReadAsFinished()
        {
            var t = new Timeline();
            Assert.That(t.IsRunning, Is.False);
            Assert.That(t.ProgressOf("Deal"), Is.EqualTo(1f));
        }

        [Test]
        public void UT17_AppendQueuesAfterTheRunningSteps()
        {
            var t = new Timeline();
            t.Play(new TimelineStep("Flip", 0.2f));
            t.Append(new TimelineStep("Banner", 0.5f));
            t.Advance(0.3f);
            Assert.That(t.Current, Is.EqualTo("Banner"));
            Assert.That(t.ProgressOf("Banner"), Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void UT17_AppendWhenIdleStartsImmediately()
        {
            var t = new Timeline();
            t.Append(new TimelineStep("Flip", 0.2f));
            Assert.That(t.IsRunning, Is.True);
            Assert.That(t.Current, Is.EqualTo("Flip"));
        }

        [Test]
        public void UT17_CompletedCountsRepeatedSteps()
        {
            var t = new Timeline();
            t.Play(new TimelineStep("Reveal", 0.5f), new TimelineStep("Reveal", 0.5f), new TimelineStep("Reveal", 0.5f));
            Assert.That(t.Completed("Reveal"), Is.EqualTo(0));
            t.Advance(0.6f);
            Assert.That(t.Completed("Reveal"), Is.EqualTo(1));
            t.Skip();
            Assert.That(t.Completed("Reveal"), Is.EqualTo(3));
        }

        [Test]
        public void UT17_ZeroLengthStepsDoNotBlock()
        {
            var t = new Timeline();
            t.Play(new TimelineStep("Deal", 0f));
            t.Advance(0f);
            Assert.That(t.IsRunning, Is.False);
        }
    }
}

using MemoryMatch.Core;
using NUnit.Framework;

namespace MemoryMatch.Tests
{
    public class InitialsInputTests
    {
        [Test]
        public void UT30_StartsFromTheLastInitialsOrAAA()
        {
            Assert.That(new InitialsInput("KOY").Text, Is.EqualTo("KOY"));
            Assert.That(new InitialsInput("").Text, Is.EqualTo("AAA"));
            Assert.That(new InitialsInput(null).Text, Is.EqualTo("AAA"));
            Assert.That(new InitialsInput("ab1").Text, Is.EqualTo("AAA"));
        }

        [Test]
        public void UT30_LeftRightMovesThePositionAndStopsAtEnds()
        {
            var input = new InitialsInput();
            input.Move(-1, 0);
            Assert.That(input.Position, Is.EqualTo(0));
            input.Move(1, 0);
            input.Move(1, 0);
            input.Move(1, 0);
            Assert.That(input.Position, Is.EqualTo(2));
        }

        [Test]
        public void UT30_UpIsTheNextLetterAndWraps()
        {
            var input = new InitialsInput("AZA");
            input.Move(0, -1);
            Assert.That(input.Text, Is.EqualTo("BZA"));
            input.Move(1, 0);
            input.Move(0, -1);
            Assert.That(input.Text, Is.EqualTo("BAA"), "Z の次は A");
        }

        [Test]
        public void UT30_DownIsThePreviousLetterAndWraps()
        {
            var input = new InitialsInput();
            input.Move(0, 1);
            Assert.That(input.Text, Is.EqualTo("ZAA"), "A の前は Z");
            input.Move(0, 1);
            Assert.That(input.Text, Is.EqualTo("YAA"));
        }

        [Test]
        public void UT30_ValidatesInitials()
        {
            Assert.That(InitialsInput.IsValid("ABC"), Is.True);
            Assert.That(InitialsInput.IsValid("AB"), Is.False);
            Assert.That(InitialsInput.IsValid("abc"), Is.False);
            Assert.That(InitialsInput.IsValid("A C"), Is.False);
        }
    }
}

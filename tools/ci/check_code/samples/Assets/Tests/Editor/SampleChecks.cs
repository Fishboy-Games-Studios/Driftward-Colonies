/*
╔═ SampleChecks.cs ═════════════════════════════════════════════════════════════════════
║  samples · test rules
╠═ reached from ════════════════════════════════════════════════════════════════════════
║      check_code --self-test
╚═══════════════════════════════════════════════════════════════════════════════════════
*/
using NUnit.Framework;

namespace Driftward.Tests
{
    public class SampleChecks // expect: test-class-suffix
    {
        [Test]
        public void It_adds_up()
        {
            Assert.AreEqual(42, 40 + 2);
        }

        [Test]
        public void AddsUp() // expect: test-method-sentence
        {
            Assert.AreEqual(7, Count() + 3);
        }

        [SetUp]
        public void Prepare()
        {
        }

        private int Count() // expect: method-verb
        {
            return 4;
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Models;

namespace Rpg.Tests.EditMode.Models
{
    public sealed class HealthModelTests
    {
        [Test]
        public void TakeDamage_IgnoresNonPositiveValues()
        {
            HealthModel model = new HealthModel(100);

            Assert.That(model.TakeDamage(0), Is.False);
            Assert.That(model.TakeDamage(-5), Is.False);
            Assert.That(model.Current, Is.EqualTo(100));
        }

        [Test]
        public void TakeDamage_ClampsAtZero_AndRaisesChangedBeforeDied()
        {
            HealthModel model = new HealthModel(10);
            List<string> events = new List<string>();
            model.Changed += (current, maximum) => events.Add($"changed:{current}/{maximum}");
            model.Died += () => events.Add("died");

            Assert.That(model.TakeDamage(99), Is.True);

            Assert.That(model.Current, Is.Zero);
            Assert.That(events, Is.EqualTo(new[] { "changed:0/10", "died" }));
        }

        [Test]
        public void TakeDamage_WhenAlreadyDead_DoesNotRaiseDiedAgain()
        {
            HealthModel model = new HealthModel(1);
            int deaths = 0;
            model.Died += () => deaths++;

            model.TakeDamage(1);
            Assert.That(model.TakeDamage(1), Is.False);

            Assert.That(deaths, Is.EqualTo(1));
        }

        [TestCase(-10, 1)]
        [TestCase(0, 1)]
        [TestCase(42, 42)]
        [TestCase(999, 100)]
        public void Restore_ClampsToLivingRange(int requested, int expected)
        {
            HealthModel model = new HealthModel(100);

            model.Restore(requested);

            Assert.That(model.Current, Is.EqualTo(expected));
            Assert.That(model.IsDead, Is.False);
        }
    }
}

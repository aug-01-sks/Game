using NUnit.Framework;
using Rpg.Models;

namespace Rpg.Tests.EditMode.Models
{
    public sealed class BattleSnapshotTests
    {
        private static readonly ActorHealthLimits Limits = new ActorHealthLimits(100, 120);

        [Test]
        public void Validate_AcceptsCompleteFiniteSnapshot()
        {
            BattleSnapshot snapshot = CreateValid();

            Assert.That(BattleSnapshotValidator.TryValidate(snapshot, Limits, out string error), Is.True, error);
        }

        [Test]
        public void Validate_RejectsMissingActor()
        {
            BattleSnapshot snapshot = new BattleSnapshot("BattleScene", null, CreateActor(50));

            Assert.That(BattleSnapshotValidator.TryValidate(snapshot, Limits, out _), Is.False);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void Validate_RejectsNonFinitePosition(float x)
        {
            ActorSnapshot actor = new ActorSnapshot(
                new PoseSnapshot(new VectorValue(x, 0f, 0f), RotationValue.Identity),
                50);
            BattleSnapshot snapshot = new BattleSnapshot("BattleScene", actor, CreateActor(50));

            Assert.That(BattleSnapshotValidator.TryValidate(snapshot, Limits, out _), Is.False);
        }

        [Test]
        public void Validate_RejectsZeroRotation()
        {
            ActorSnapshot actor = new ActorSnapshot(
                new PoseSnapshot(new VectorValue(0f, 0f, 0f), new RotationValue(0f, 0f, 0f, 0f)),
                50);

            Assert.That(
                BattleSnapshotValidator.TryValidate(
                    new BattleSnapshot("BattleScene", actor, CreateActor(50)),
                    Limits,
                    out _),
                Is.False);
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(101)]
        public void Validate_RejectsPlayerHealthOutsideCallerLimit(int health)
        {
            BattleSnapshot snapshot = new BattleSnapshot("BattleScene", CreateActor(health), CreateActor(50));

            Assert.That(BattleSnapshotValidator.TryValidate(snapshot, Limits, out _), Is.False);
        }

        private static BattleSnapshot CreateValid()
        {
            return new BattleSnapshot("BattleScene", CreateActor(100), CreateActor(120));
        }

        private static ActorSnapshot CreateActor(int health)
        {
            return new ActorSnapshot(
                new PoseSnapshot(new VectorValue(1f, 2f, 3f), RotationValue.Identity),
                health);
        }
    }
}

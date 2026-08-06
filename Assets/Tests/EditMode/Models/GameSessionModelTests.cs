using NUnit.Framework;
using Rpg.Models;

namespace Rpg.Tests.EditMode.Models
{
    public sealed class GameSessionModelTests
    {
        [Test]
        public void NewSession_DefaultsToNewGame()
        {
            GameSessionModel session = new GameSessionModel();

            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void Continue_IsConsumedExactlyOnce()
        {
            GameSessionModel session = new GameSessionModel();
            session.RequestContinue();

            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.Continue));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void ResetRuntimeState_ClearsPendingContinue()
        {
            GameSessionModel session = new GameSessionModel();
            session.RequestContinue();

            session.ResetRuntimeState();

            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }
    }
}

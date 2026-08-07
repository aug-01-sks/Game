using System;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Controllers.Main;
using Rpg.Models;

namespace Rpg.Tests.EditMode.Controllers
{
    public sealed class MainMenuControllerTests
    {
        [Test]
        public void Start_RefreshesContinueAndRestoresMenuPlatformState()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var save = new SaveFake(log) { HasSaveResult = true };
            var controller = Create(view, save, log: log);

            controller.Start();

            Assert.That(view.ContinueAvailable, Is.True);
            Assert.That(log.Joined, Is.EqualTo("save.has|view.continue:True|time.resume|cursor.menu"));
        }

        [Test]
        public void StartRequested_RequestsNewGameAndLoadsBattleEvenWhenDeleteFails()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var save = new SaveFake(log) { DeleteResult = false };
            var session = new GameSessionModel();
            var controller = Create(view, save, session, log);
            controller.Start();
            log.Clear();

            view.RaiseStart();

            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
            Assert.That(log.Joined, Is.EqualTo("save.delete|time.resume|scene.battle"));
        }

        [Test]
        public void ContinueRequested_WithInvalidSaveDisablesContinueAndDoesNotNavigate()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var save = new SaveFake(log) { HasSaveResult = false };
            var session = new GameSessionModel();
            var controller = Create(view, save, session, log);
            controller.Start();
            log.Clear();

            view.RaiseContinue();

            Assert.That(view.ContinueAvailable, Is.False);
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
            Assert.That(log.Joined, Is.EqualTo("save.has|view.continue:False"));
        }

        [Test]
        public void ContinueRequested_WithValidSaveRequestsContinueAndLoadsBattle()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var save = new SaveFake(log) { HasSaveResult = true };
            var session = new GameSessionModel();
            var controller = Create(view, save, session, log);
            controller.Start();
            log.Clear();

            view.RaiseContinue();

            Assert.That(session.PendingLoadMode, Is.EqualTo(BattleLoadMode.Continue));
            Assert.That(log.Joined, Is.EqualTo("save.has|time.resume|scene.battle"));
        }

        [Test]
        public void ExitRequested_QuitsExactlyOnce()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var controller = Create(view, new SaveFake(log), log: log);
            controller.Start();
            log.Clear();

            view.RaiseExit();

            Assert.That(log.Joined, Is.EqualTo("app.quit"));
        }

        [Test]
        public void Dispose_IsIdempotentAndStopsViewEvents()
        {
            var log = new CallLog();
            var view = new MainViewFake(log);
            var controller = Create(view, new SaveFake(log), log: log);
            controller.Start();
            log.Clear();

            controller.Dispose();
            controller.Dispose();
            view.RaiseStart();
            view.RaiseContinue();
            view.RaiseExit();

            Assert.That(log.Joined, Is.Empty);
        }

        private static MainMenuController Create(
            MainViewFake view,
            SaveFake save,
            GameSessionModel session = null,
            CallLog log = null)
        {
            log = log ?? new CallLog();
            return new MainMenuController(
                view,
                save,
                new SceneFake(log),
                new TimeFake(log),
                new CursorFake(log),
                new ApplicationFake(log),
                session ?? new GameSessionModel());
        }

        private sealed class CallLog
        {
            private readonly System.Collections.Generic.List<string> calls =
                new System.Collections.Generic.List<string>();

            public string Joined => string.Join("|", calls);
            public void Add(string call) => calls.Add(call);
            public void Clear() => calls.Clear();
        }

        private sealed class MainViewFake : IMainMenuView
        {
            private readonly CallLog log;
            public MainViewFake(CallLog log) => this.log = log;
            public event Action StartRequested;
            public event Action ContinueRequested;
            public event Action ExitRequested;
            public bool ContinueAvailable { get; private set; }
            public void SetContinueAvailable(bool available)
            {
                ContinueAvailable = available;
                log.Add("view.continue:" + available);
            }
            public void RaiseStart() => StartRequested?.Invoke();
            public void RaiseContinue() => ContinueRequested?.Invoke();
            public void RaiseExit() => ExitRequested?.Invoke();
        }

        private sealed class SaveFake : ISaveAvailabilityPort
        {
            private readonly CallLog log;
            public SaveFake(CallLog log) => this.log = log;
            public bool HasSaveResult { get; set; }
            public bool DeleteResult { get; set; } = true;
            public bool HasSave() { log.Add("save.has"); return HasSaveResult; }
            public bool TryDeleteSave() { log.Add("save.delete"); return DeleteResult; }
        }

        private sealed class SceneFake : ISceneService
        {
            private readonly CallLog log;
            public SceneFake(CallLog log) => this.log = log;
            public void LoadMainMenu() => log.Add("scene.main");
            public void LoadBattle() => log.Add("scene.battle");
        }

        private sealed class TimeFake : ITimeService
        {
            private readonly CallLog log;
            public TimeFake(CallLog log) => this.log = log;
            public void Pause() => log.Add("time.pause");
            public void Resume() => log.Add("time.resume");
        }

        private sealed class CursorFake : ICursorService
        {
            private readonly CallLog log;
            public CursorFake(CallLog log) => this.log = log;
            public void SetGameplay() => log.Add("cursor.gameplay");
            public void SetMenu() => log.Add("cursor.menu");
        }

        private sealed class ApplicationFake : IApplicationService
        {
            private readonly CallLog log;
            public ApplicationFake(CallLog log) => this.log = log;
            public void Quit() => log.Add("app.quit");
        }
    }
}

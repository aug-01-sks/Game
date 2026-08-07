using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Controllers.Battle;
using Rpg.Models;

namespace Rpg.Tests.EditMode.Controllers
{
    public sealed class BattleGameFlowControllerTests
    {
        [Test]
        public void Start_DirectBattleUsesNewGameAndEnablesRuntimeLast()
        {
            var fixture = new Fixture();

            fixture.Controller.Start();

            Assert.That(fixture.Save.LoadCalls, Is.Zero);
            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "gate.close|pause.visible:False|result.visible:False|time.resume|cursor.gameplay|gate.open"));
        }

        [Test]
        public void Start_ConsumesContinueOnlyOnceAndRestoresBothActors()
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();

            fixture.Controller.Start();
            fixture.Controller.Dispose();
            var second = new Fixture(session);
            second.Controller.Start();

            Assert.That(fixture.Save.LoadCalls, Is.EqualTo(1));
            Assert.That(fixture.Player.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Enemy.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Finalizer.CompleteCalls, Is.EqualTo(1));
            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "gate.close|pause.visible:False|result.visible:False|time.resume|cursor.gameplay|save.load|" +
                "player.prepare|enemy.prepare|player.commit|enemy.commit|restore.complete|gate.open|gate.close"));
            Assert.That(second.Save.LoadCalls, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Start_WhenEitherPrepareFails_ReloadsCleanNewGameWithoutCommittingOrOpeningGate(
            bool playerFails)
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();
            fixture.Player.PrepareResult = !playerFails;
            fixture.Enemy.PrepareResult = playerFails;

            fixture.Controller.Start();

            Assert.That(fixture.Player.PrepareCalls, Is.EqualTo(1));
            Assert.That(fixture.Enemy.PrepareCalls, Is.EqualTo(1), "All Unity prerequisites are checked before commit.");
            Assert.That(fixture.Player.RestoreCalls, Is.Zero);
            Assert.That(fixture.Enemy.RestoreCalls, Is.Zero);
            Assert.That(fixture.Finalizer.CompleteCalls, Is.Zero);
            Assert.That(fixture.Gate.IsOpen, Is.False);
            Assert.That(fixture.Log.Joined, Does.EndWith("scene.battle"));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void Start_WhenRestoreStageThrows_ReloadsNewGameWithoutOpeningGate()
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();
            fixture.Enemy.ThrowOnPrepare = true;

            Assert.DoesNotThrow(fixture.Controller.Start);

            Assert.That(fixture.Player.RestoreCalls, Is.Zero);
            Assert.That(fixture.Enemy.RestoreCalls, Is.Zero);
            Assert.That(fixture.Finalizer.CompleteCalls, Is.Zero);
            Assert.That(fixture.Gate.IsOpen, Is.False);
            Assert.That(fixture.Log.Joined, Does.EndWith("scene.battle"));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void Start_WhenCommitFails_KeepsGateClosedAndReloadsSceneScopeAsNewGame()
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();
            fixture.Enemy.CommitResult = false;

            fixture.Controller.Start();

            Assert.That(fixture.Player.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Enemy.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Finalizer.CompleteCalls, Is.Zero);
            Assert.That(fixture.Gate.IsOpen, Is.False);
            Assert.That(fixture.Log.Joined, Does.EndWith("scene.battle"));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void Start_WhenPlayerCommitFails_DoesNotCommitEnemyAndReloadsNewGame()
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();
            fixture.Player.CommitResult = false;

            fixture.Controller.Start();

            Assert.That(fixture.Player.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Enemy.RestoreCalls, Is.Zero);
            Assert.That(fixture.Finalizer.CompleteCalls, Is.Zero);
            Assert.That(fixture.Gate.IsOpen, Is.False);
            Assert.That(fixture.Log.Joined, Does.EndWith("scene.battle"));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void Start_WhenPhysicsFinalizationFails_ReloadsCommittedSceneScopeBeforeOpeningGate()
        {
            var session = new GameSessionModel();
            session.RequestContinue();
            var fixture = new Fixture(session);
            fixture.Save.LoadResult = true;
            fixture.Save.LoadSnapshot = Snapshot();
            fixture.Finalizer.Result = false;

            fixture.Controller.Start();

            Assert.That(fixture.Player.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Enemy.RestoreCalls, Is.EqualTo(1));
            Assert.That(fixture.Finalizer.CompleteCalls, Is.EqualTo(1));
            Assert.That(fixture.Gate.IsOpen, Is.False);
            Assert.That(fixture.Log.Joined, Does.EndWith("scene.battle"));
            Assert.That(session.ConsumeLoadMode(), Is.EqualTo(BattleLoadMode.NewGame));
        }

        [Test]
        public void TogglePauseAndResume_OrdersGateViewTimeAndCursor()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Log.Clear();

            fixture.Input.RaiseTogglePause();
            fixture.Input.RaiseTogglePause();

            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "gate.close|pause.visible:True|time.pause|cursor.menu|pause.visible:False|time.resume|cursor.gameplay|gate.open"));
        }

        [Test]
        public void TogglePause_BeforeStartIsIgnoredAndFirstToggleAfterStartPauses()
        {
            var fixture = new Fixture();

            fixture.Input.RaiseTogglePause();

            Assert.That(fixture.Controller.IsPaused, Is.False);
            Assert.That(fixture.Log.Joined, Is.Empty);

            fixture.Controller.Start();
            fixture.Log.Clear();
            fixture.Input.RaiseTogglePause();

            Assert.That(fixture.Controller.IsPaused, Is.True);
            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "gate.close|pause.visible:True|time.pause|cursor.menu"));
        }

        [Test]
        public void Start_WhenCalledTwice_InitializesOnlyOnce()
        {
            var fixture = new Fixture();

            fixture.Controller.Start();
            fixture.Log.Clear();
            fixture.Controller.Start();

            Assert.That(fixture.Log.Joined, Is.Empty);
            Assert.That(fixture.Gate.IsOpen, Is.True);
        }

        [Test]
        public void SaveMain_WhenSaveFails_RemainsPausedAndDoesNotNavigate()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Input.RaiseTogglePause();
            fixture.Save.SaveResult = false;
            fixture.Log.Clear();

            fixture.Pause.RaiseSaveMain();

            Assert.That(fixture.Controller.IsPaused, Is.True);
            Assert.That(fixture.Log.Joined, Is.EqualTo("player.capture|enemy.capture|save.write"));
        }

        [Test]
        public void SaveMain_WhenSaveSucceeds_ResumesTimeAndLoadsMainOnce()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Input.RaiseTogglePause();
            fixture.Log.Clear();

            fixture.Pause.RaiseSaveMain();

            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "player.capture|enemy.capture|save.write|time.resume|cursor.menu|scene.main"));
        }

        [Test]
        public void SaveExit_WhenSaveSucceeds_ResumesTimeAndQuitsOnce()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Input.RaiseTogglePause();
            fixture.Log.Clear();

            fixture.Pause.RaiseSaveExit();

            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "player.capture|enemy.capture|save.write|time.resume|app.quit"));
        }

        [Test]
        public void FirstDeathWinsAndTerminalStateIgnoresEscapeAndSecondDeath()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Log.Clear();

            fixture.Enemy.RaiseDied();
            fixture.Player.RaiseDied();
            fixture.Input.RaiseTogglePause();

            Assert.That(fixture.Log.Joined, Is.EqualTo(
                "gate.close|save.delete|pause.visible:False|result.show:Victory|enemy.death-unscaled|time.pause|cursor.menu"));
        }

        [TestCase(true, "time.resume|scene.battle")]
        [TestCase(false, "time.resume|cursor.menu|scene.main")]
        public void ResultNavigation_ResumesTimeBeforeLeaving(bool retry, string expected)
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Enemy.RaiseDied();
            fixture.Log.Clear();

            if (retry) fixture.Result.RaiseRetry(); else fixture.Result.RaiseMain();

            Assert.That(fixture.Log.Joined, Is.EqualTo(expected));
        }

        [Test]
        public void Dispose_IsIdempotentAndStopsEverySubscribedEvent()
        {
            var fixture = new Fixture();
            fixture.Controller.Start();
            fixture.Log.Clear();

            fixture.Controller.Dispose();
            fixture.Controller.Dispose();
            fixture.Input.RaiseTogglePause();
            fixture.Player.RaiseDied();
            fixture.Enemy.RaiseDied();
            fixture.Pause.RaiseResume();
            fixture.Pause.RaiseSaveMain();
            fixture.Pause.RaiseSaveExit();
            fixture.Result.RaiseRetry();
            fixture.Result.RaiseMain();

            Assert.That(fixture.Log.Joined, Is.EqualTo("gate.close"));
        }

        private static BattleSnapshot Snapshot()
        {
            var pose = new PoseSnapshot(new VectorValue(1f, 2f, 3f), RotationValue.Identity);
            return new BattleSnapshot(GameSceneIds.Battle.Value, new ActorSnapshot(pose, 50), new ActorSnapshot(pose, 60));
        }

        private sealed class Fixture
        {
            public Fixture(GameSessionModel session = null)
            {
                Log = new CallLog();
                Player = new ActorFake("player", Log) { Snapshot = Snapshot().Player };
                Enemy = new ActorFake("enemy", Log) { Snapshot = Snapshot().Enemy };
                Pause = new PauseViewFake(Log);
                Result = new ResultViewFake(Log);
                Input = new PauseInputFake();
                Save = new SaveFake(Log);
                Gate = new GateFake(Log);
                Finalizer = new RestoreFinalizerFake(Log);
                Controller = new BattleGameFlowController(
                    Player, Enemy, Pause, Result, Input, Save,
                    new BattleFlowServices(
                        new SceneFake(Log),
                        new TimeFake(Log),
                        new CursorFake(Log),
                        new ApplicationFake(Log),
                        Gate,
                        Finalizer),
                    session ?? new GameSessionModel());
            }

            public CallLog Log { get; }
            public ActorFake Player { get; }
            public ActorFake Enemy { get; }
            public PauseViewFake Pause { get; }
            public ResultViewFake Result { get; }
            public PauseInputFake Input { get; }
            public SaveFake Save { get; }
            public GateFake Gate { get; }
            public RestoreFinalizerFake Finalizer { get; }
            public BattleGameFlowController Controller { get; }
        }

        private sealed class CallLog
        {
            private readonly List<string> calls = new List<string>();
            public string Joined => string.Join("|", calls);
            public void Add(string value) => calls.Add(value);
            public void Clear() => calls.Clear();
        }

        private sealed class ActorFake : IBattleActorPort<ActorSnapshot>
        {
            private readonly string name;
            private readonly CallLog log;
            public ActorFake(string name, CallLog log) { this.name = name; this.log = log; }
            public event Action Died;
            public bool IsDead { get; set; }
            public int MaximumHealth { get; set; } = 100;
            public ActorSnapshot Snapshot { get; set; }
            public bool PrepareResult { get; set; } = true;
            public bool CommitResult { get; set; } = true;
            public bool ThrowOnPrepare { get; set; }
            public int PrepareCalls { get; private set; }
            public int RestoreCalls { get; private set; }
            public ActorSnapshot CaptureSnapshot() { log.Add(name + ".capture"); return Snapshot; }
            public bool TryPrepareRestore(ActorSnapshot snapshot, out IPreparedBattleActorRestore preparedRestore)
            {
                PrepareCalls++;
                log.Add(name + ".prepare");
                if (ThrowOnPrepare)
                {
                    throw new InvalidOperationException(name + " prepare failed.");
                }

                preparedRestore = PrepareResult ? new PreparedRestore(this) : null;
                return PrepareResult;
            }
            public void PrepareDeathForFrozenTime() => log.Add(name + ".death-unscaled");
            public void RaiseDied() => Died?.Invoke();

            private sealed class PreparedRestore : IPreparedBattleActorRestore
            {
                private readonly ActorFake owner;
                public PreparedRestore(ActorFake owner) => this.owner = owner;
                public bool Commit()
                {
                    owner.RestoreCalls++;
                    owner.log.Add(owner.name + ".commit");
                    return owner.CommitResult;
                }
            }
        }

        private sealed class PauseViewFake : IBattlePauseView
        {
            private readonly CallLog log;
            public PauseViewFake(CallLog log) => this.log = log;
            public event Action ResumeRequested;
            public event Action SaveMainRequested;
            public event Action SaveExitRequested;
            public void SetVisible(bool visible) => log.Add("pause.visible:" + visible);
            public void RaiseResume() => ResumeRequested?.Invoke();
            public void RaiseSaveMain() => SaveMainRequested?.Invoke();
            public void RaiseSaveExit() => SaveExitRequested?.Invoke();
        }

        private sealed class ResultViewFake : IBattleResultView
        {
            private readonly CallLog log;
            public ResultViewFake(CallLog log) => this.log = log;
            public event Action RetryRequested;
            public event Action MainMenuRequested;
            public void Show(BattleResult result) => log.Add("result.show:" + result);
            public void SetVisible(bool visible) => log.Add("result.visible:" + visible);
            public void RaiseRetry() => RetryRequested?.Invoke();
            public void RaiseMain() => MainMenuRequested?.Invoke();
        }

        private sealed class PauseInputFake : IBattlePauseInput
        {
            public event Action TogglePauseRequested;
            public void RaiseTogglePause() => TogglePauseRequested?.Invoke();
        }

        private sealed class SaveFake : IBattleSavePort<BattleSnapshot, ActorHealthLimits>
        {
            private readonly CallLog log;
            public SaveFake(CallLog log) => this.log = log;
            public bool SaveResult { get; set; } = true;
            public bool LoadResult { get; set; }
            public BattleSnapshot LoadSnapshot { get; set; }
            public int LoadCalls { get; private set; }
            public bool HasSave() { log.Add("save.has"); return true; }
            public bool TryDeleteSave() { log.Add("save.delete"); return true; }
            public bool Save(BattleSnapshot snapshot) { log.Add("save.write"); return SaveResult; }
            public bool TryLoad(ActorHealthLimits limits, out BattleSnapshot snapshot)
            {
                LoadCalls++;
                log.Add("save.load");
                snapshot = LoadSnapshot;
                return LoadResult;
            }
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

        private sealed class GateFake : IRuntimeGateController
        {
            private readonly CallLog log;
            public GateFake(CallLog log) => this.log = log;
            public bool IsOpen { get; private set; }
            public void Open() { IsOpen = true; log.Add("gate.open"); }
            public void Close() { IsOpen = false; log.Add("gate.close"); }
        }

        private sealed class RestoreFinalizerFake : IBattleRestoreFinalizer
        {
            private readonly CallLog log;
            public RestoreFinalizerFake(CallLog log) => this.log = log;
            public int CompleteCalls { get; private set; }
            public bool Result { get; set; } = true;
            public bool Complete()
            {
                CompleteCalls++;
                log.Add("restore.complete");
                return Result;
            }
        }
    }
}

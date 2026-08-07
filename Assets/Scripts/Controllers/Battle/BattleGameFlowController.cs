using System;
using Rpg.Contracts;
using Rpg.Models;

namespace Rpg.Controllers.Battle
{
    public sealed class BattleFlowServices
    {
        public BattleFlowServices(
            ISceneService scenes,
            ITimeService time,
            ICursorService cursor,
            IApplicationService application,
            IRuntimeGateController runtimeGate,
            IBattleRestoreFinalizer restoreFinalizer)
        {
            Scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            Clock = time ?? throw new ArgumentNullException(nameof(time));
            Pointer = cursor ?? throw new ArgumentNullException(nameof(cursor));
            App = application ?? throw new ArgumentNullException(nameof(application));
            Gate = runtimeGate ?? throw new ArgumentNullException(nameof(runtimeGate));
            Restore = restoreFinalizer ?? throw new ArgumentNullException(nameof(restoreFinalizer));
        }

        public ISceneService Scenes { get; }
        public ITimeService Clock { get; }
        public ICursorService Pointer { get; }
        public IApplicationService App { get; }
        public IRuntimeGateController Gate { get; }
        public IBattleRestoreFinalizer Restore { get; }
    }

    /// <summary>Pure C# coordinator for battle flow, pause, save and result use cases.</summary>
    public sealed class BattleGameFlowController : IDisposable
    {
        private readonly IBattleActorPort<ActorSnapshot> player;
        private readonly IBattleActorPort<ActorSnapshot> enemy;
        private readonly IBattlePauseView pauseView;
        private readonly IBattleResultView resultView;
        private readonly IBattlePauseInput pauseIntentSource;
        private readonly IBattleSavePort<BattleSnapshot, ActorHealthLimits> save;
        private readonly BattleFlowServices services;
        private readonly GameSessionModel session;

        private bool started;
        private bool paused;
        private bool battleEnded;
        private bool disposed;

        public BattleGameFlowController(
            IBattleActorPort<ActorSnapshot> player,
            IBattleActorPort<ActorSnapshot> enemy,
            IBattlePauseView pauseView,
            IBattleResultView resultView,
            IBattlePauseInput pauseIntentSource,
            IBattleSavePort<BattleSnapshot, ActorHealthLimits> save,
            BattleFlowServices services,
            GameSessionModel session)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            this.pauseView = pauseView ?? throw new ArgumentNullException(nameof(pauseView));
            this.resultView = resultView ?? throw new ArgumentNullException(nameof(resultView));
            this.pauseIntentSource = pauseIntentSource ?? throw new ArgumentNullException(nameof(pauseIntentSource));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.services = services ?? throw new ArgumentNullException(nameof(services));
            this.session = session ?? throw new ArgumentNullException(nameof(session));

            player.Died += ShowDefeat;
            enemy.Died += ShowVictory;
            pauseIntentSource.TogglePauseRequested += TogglePause;
            pauseView.ResumeRequested += ResumeBattle;
            pauseView.SaveMainRequested += SaveAndReturnToMainMenu;
            pauseView.SaveExitRequested += SaveAndExitGame;
            resultView.RetryRequested += RetryBattle;
            resultView.MainMenuRequested += ReturnToMainMenu;
        }

        public bool IsPaused => paused;

        public void Start()
        {
            if (disposed || started)
            {
                return;
            }

            services.Gate.Close();
            pauseView.SetVisible(false);
            resultView.SetVisible(false);
            services.Clock.Resume();
            services.Pointer.SetGameplay();

            if (session.ConsumeLoadMode() == BattleLoadMode.Continue)
            {
                if (!TryRestoreBattle())
                {
                    session.RequestNewGame();
                    services.Scenes.LoadBattle();
                    return;
                }
            }

            services.Gate.Open();
            started = true;
        }

        private bool TryRestoreBattle()
        {
            try
            {
                if (!save.TryLoad(
                        new ActorHealthLimits(player.MaximumHealth, enemy.MaximumHealth),
                        out BattleSnapshot snapshot) ||
                    snapshot == null)
                {
                    return false;
                }

                bool playerPrepared = player.TryPrepareRestore(
                    snapshot.Player,
                    out IPreparedBattleActorRestore playerRestore);
                bool enemyPrepared = enemy.TryPrepareRestore(
                    snapshot.Enemy,
                    out IPreparedBattleActorRestore enemyRestore);
                if (!playerPrepared || !enemyPrepared || playerRestore == null || enemyRestore == null)
                {
                    return false;
                }

                return playerRestore.Commit() &&
                       enemyRestore.Commit() &&
                       services.Restore.Complete();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void TogglePause()
        {
            if (!started || disposed || battleEnded)
            {
                return;
            }

            SetPaused(!paused);
        }

        private void ResumeBattle()
        {
            if (!disposed && !battleEnded)
            {
                SetPaused(false);
            }
        }

        private void SaveAndReturnToMainMenu()
        {
            if (disposed || !TrySaveBattle())
            {
                return;
            }

            paused = false;
            services.Clock.Resume();
            services.Pointer.SetMenu();
            services.Scenes.LoadMainMenu();
        }

        private void SaveAndExitGame()
        {
            if (disposed || !TrySaveBattle())
            {
                return;
            }

            paused = false;
            services.Clock.Resume();
            services.App.Quit();
        }

        private void RetryBattle()
        {
            if (disposed)
            {
                return;
            }

            services.Clock.Resume();
            session.RequestNewGame();
            services.Scenes.LoadBattle();
        }

        private void ReturnToMainMenu()
        {
            if (disposed)
            {
                return;
            }

            services.Clock.Resume();
            services.Pointer.SetMenu();
            services.Scenes.LoadMainMenu();
        }

        private void ShowVictory()
        {
            ShowResult(BattleResult.Victory, enemy);
        }

        private void ShowDefeat()
        {
            ShowResult(BattleResult.Defeat, player);
        }

        private void ShowResult(BattleResult result, IBattleActorPort<ActorSnapshot> defeatedActor)
        {
            if (disposed || battleEnded)
            {
                return;
            }

            battleEnded = true;
            paused = false;
            services.Gate.Close();
            save.TryDeleteSave();
            pauseView.SetVisible(false);
            resultView.Show(result);
            defeatedActor.PrepareDeathForFrozenTime();
            services.Clock.Pause();
            services.Pointer.SetMenu();
        }

        private void SetPaused(bool shouldPause)
        {
            if (paused == shouldPause)
            {
                return;
            }

            paused = shouldPause;
            if (shouldPause)
            {
                services.Gate.Close();
                pauseView.SetVisible(true);
                services.Clock.Pause();
                services.Pointer.SetMenu();
                return;
            }

            pauseView.SetVisible(false);
            services.Clock.Resume();
            services.Pointer.SetGameplay();
            services.Gate.Open();
        }

        private bool TrySaveBattle()
        {
            if (battleEnded || player.IsDead || enemy.IsDead)
            {
                return false;
            }

            ActorSnapshot playerSnapshot = player.CaptureSnapshot();
            ActorSnapshot enemySnapshot = enemy.CaptureSnapshot();
            if (playerSnapshot == null || enemySnapshot == null)
            {
                return false;
            }

            return save.Save(new BattleSnapshot(GameSceneIds.Battle.Value, playerSnapshot, enemySnapshot));
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            player.Died -= ShowDefeat;
            enemy.Died -= ShowVictory;
            pauseIntentSource.TogglePauseRequested -= TogglePause;
            pauseView.ResumeRequested -= ResumeBattle;
            pauseView.SaveMainRequested -= SaveAndReturnToMainMenu;
            pauseView.SaveExitRequested -= SaveAndExitGame;
            resultView.RetryRequested -= RetryBattle;
            resultView.MainMenuRequested -= ReturnToMainMenu;
            services.Gate.Close();
        }
    }
}

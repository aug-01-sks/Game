using System;
using Rpg.Contracts;
using Rpg.Models;

namespace Rpg.Controllers.Battle
{
    /// <summary>Pure C# coordinator for battle flow, pause, save and result use cases.</summary>
    public sealed class BattleGameFlowController : IDisposable
    {
        private readonly IBattleActorPort<ActorSnapshot> player;
        private readonly IBattleActorPort<ActorSnapshot> enemy;
        private readonly IBattlePauseView pauseView;
        private readonly IBattleResultView resultView;
        private readonly IBattlePauseInput pauseIntentSource;
        private readonly IBattleSavePort<BattleSnapshot, ActorHealthLimits> save;
        private readonly ISceneService scenes;
        private readonly ITimeService time;
        private readonly ICursorService cursor;
        private readonly IApplicationService application;
        private readonly IRuntimeGateController runtimeGate;
        private readonly GameSessionModel session;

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
            ISceneService scenes,
            ITimeService time,
            ICursorService cursor,
            IApplicationService application,
            IRuntimeGateController runtimeGate,
            GameSessionModel session)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            this.pauseView = pauseView ?? throw new ArgumentNullException(nameof(pauseView));
            this.resultView = resultView ?? throw new ArgumentNullException(nameof(resultView));
            this.pauseIntentSource = pauseIntentSource ?? throw new ArgumentNullException(nameof(pauseIntentSource));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            this.time = time ?? throw new ArgumentNullException(nameof(time));
            this.cursor = cursor ?? throw new ArgumentNullException(nameof(cursor));
            this.application = application ?? throw new ArgumentNullException(nameof(application));
            this.runtimeGate = runtimeGate ?? throw new ArgumentNullException(nameof(runtimeGate));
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
            if (disposed)
            {
                return;
            }

            runtimeGate.Close();
            pauseView.SetVisible(false);
            resultView.SetVisible(false);
            time.Resume();
            cursor.SetGameplay();

            if (session.ConsumeLoadMode() == BattleLoadMode.Continue &&
                save.TryLoad(new ActorHealthLimits(player.MaximumHealth, enemy.MaximumHealth), out BattleSnapshot snapshot) &&
                snapshot != null)
            {
                player.TryRestore(snapshot.Player);
                enemy.TryRestore(snapshot.Enemy);
            }

            runtimeGate.Open();
        }

        private void TogglePause()
        {
            if (disposed || battleEnded)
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
            time.Resume();
            cursor.SetMenu();
            scenes.LoadMainMenu();
        }

        private void SaveAndExitGame()
        {
            if (disposed || !TrySaveBattle())
            {
                return;
            }

            paused = false;
            time.Resume();
            application.Quit();
        }

        private void RetryBattle()
        {
            if (disposed)
            {
                return;
            }

            time.Resume();
            session.RequestNewGame();
            scenes.LoadBattle();
        }

        private void ReturnToMainMenu()
        {
            if (disposed)
            {
                return;
            }

            time.Resume();
            cursor.SetMenu();
            scenes.LoadMainMenu();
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
            runtimeGate.Close();
            save.TryDeleteSave();
            pauseView.SetVisible(false);
            resultView.Show(result);
            defeatedActor.PrepareDeathForFrozenTime();
            time.Pause();
            cursor.SetMenu();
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
                runtimeGate.Close();
                pauseView.SetVisible(true);
                time.Pause();
                cursor.SetMenu();
                return;
            }

            pauseView.SetVisible(false);
            time.Resume();
            cursor.SetGameplay();
            runtimeGate.Open();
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
            runtimeGate.Close();
        }
    }
}

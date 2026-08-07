using System;
using Rpg.Contracts;
using Rpg.Models;

namespace Rpg.Controllers.Main
{
    /// <summary>Pure C# coordinator for Main menu use cases.</summary>
    public sealed class MainMenuController : IDisposable
    {
        private readonly IMainMenuView view;
        private readonly ISaveAvailabilityPort save;
        private readonly ISceneService scenes;
        private readonly ITimeService time;
        private readonly ICursorService cursor;
        private readonly IApplicationService application;
        private readonly GameSessionModel session;
        private bool disposed;

        public MainMenuController(
            IMainMenuView view,
            ISaveAvailabilityPort save,
            ISceneService scenes,
            ITimeService time,
            ICursorService cursor,
            IApplicationService application,
            GameSessionModel session)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            this.time = time ?? throw new ArgumentNullException(nameof(time));
            this.cursor = cursor ?? throw new ArgumentNullException(nameof(cursor));
            this.application = application ?? throw new ArgumentNullException(nameof(application));
            this.session = session ?? throw new ArgumentNullException(nameof(session));

            view.StartRequested += StartGame;
            view.ContinueRequested += ContinueGame;
            view.ExitRequested += ExitGame;
        }

        public void Start()
        {
            if (disposed)
            {
                return;
            }

            view.SetContinueAvailable(save.HasSave());
            time.Resume();
            cursor.SetMenu();
        }

        private void StartGame()
        {
            if (disposed)
            {
                return;
            }

            session.RequestNewGame();
            save.TryDeleteSave();
            time.Resume();
            scenes.LoadBattle();
        }

        private void ContinueGame()
        {
            if (disposed)
            {
                return;
            }

            if (!save.HasSave())
            {
                view.SetContinueAvailable(false);
                return;
            }

            session.RequestContinue();
            time.Resume();
            scenes.LoadBattle();
        }

        private void ExitGame()
        {
            if (!disposed)
            {
                application.Quit();
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            view.StartRequested -= StartGame;
            view.ContinueRequested -= ContinueGame;
            view.ExitRequested -= ExitGame;
        }
    }
}

using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Services
{
    public sealed class TimeService : ITimeService
    {
        public void Pause()
        {
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            Time.timeScale = 1f;
        }
    }
}

using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Services
{
    public sealed class ApplicationService : IApplicationService
    {
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

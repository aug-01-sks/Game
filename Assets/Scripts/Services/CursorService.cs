using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Services
{
    public sealed class CursorService : ICursorService
    {
        public void SetGameplay()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        public void SetMenu()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }
}

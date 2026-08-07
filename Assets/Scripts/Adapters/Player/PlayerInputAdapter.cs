using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Player
{
    public sealed class PlayerInputAdapter
    {
        public PlayerInputSnapshot Sample()
        {
            return new PlayerInputSnapshot(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"),
                Input.GetKeyDown(KeyCode.Space),
                Input.GetMouseButtonDown(0));
        }
    }
}

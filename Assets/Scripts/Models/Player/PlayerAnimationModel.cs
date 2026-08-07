using System;
using Rpg.Contracts;

namespace Rpg.Models.Player
{
    public sealed class PlayerAnimationModel
    {
        private float remaining;

        public CharacterPresentationState Current { get; private set; } = CharacterPresentationState.Locomotion;
        public bool IsDead => Current == CharacterPresentationState.Death;

        public bool TryPlay(CharacterPresentationState state, float duration)
        {
            if (IsDead || Priority(state) < Priority(Current))
            {
                return false;
            }

            Current = state;
            remaining = state == CharacterPresentationState.Death
                ? float.PositiveInfinity
                : Math.Max(0f, duration);
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (Current == CharacterPresentationState.Locomotion || IsDead)
            {
                return false;
            }

            remaining = Math.Max(0f, remaining - Math.Max(0f, deltaTime));
            if (remaining > 0f)
            {
                return false;
            }

            Current = CharacterPresentationState.Locomotion;
            return true;
        }

        public void Restore()
        {
            Current = CharacterPresentationState.Locomotion;
            remaining = 0f;
        }

        private static int Priority(CharacterPresentationState state)
        {
            switch (state)
            {
                case CharacterPresentationState.Jump: return 10;
                case CharacterPresentationState.Attack: return 20;
                case CharacterPresentationState.Hit: return 30;
                case CharacterPresentationState.Death: return 100;
                default: return 0;
            }
        }
    }
}

using System;

namespace Rpg.Contracts
{
    public enum CharacterPresentationState
    {
        Locomotion,
        Jump,
        Attack,
        Hit,
        Death
    }

    public struct PlayerInputSnapshot
    {
        public PlayerInputSnapshot(float moveX, float moveZ, bool jumpPressed, bool attackPressed)
        {
            MoveX = moveX;
            MoveZ = moveZ;
            JumpPressed = jumpPressed;
            AttackPressed = attackPressed;
        }

        public float MoveX { get; }
        public float MoveZ { get; }
        public bool JumpPressed { get; }
        public bool AttackPressed { get; }
    }

    public struct PlayerMotionCommand
    {
        public PlayerMotionCommand(
            float velocityX,
            float velocityZ,
            float facingX,
            float facingZ,
            float turnDegrees,
            float jumpImpulse,
            float deltaTime)
        {
            VelocityX = velocityX;
            VelocityZ = velocityZ;
            FacingX = facingX;
            FacingZ = facingZ;
            TurnDegrees = turnDegrees;
            JumpImpulse = jumpImpulse;
            DeltaTime = deltaTime;
        }

        public float VelocityX { get; }
        public float VelocityZ { get; }
        public float FacingX { get; }
        public float FacingZ { get; }
        public float TurnDegrees { get; }
        public float JumpImpulse { get; }
        public float DeltaTime { get; }
        public bool HasFacing => FacingX * FacingX + FacingZ * FacingZ > 0.000001f;
    }

    public interface IPlayerMotorPort
    {
        void Apply(PlayerMotionCommand command);
    }

    public interface ICharacterPresentation
    {
        void PresentLocomotion(bool moving);
        void PresentAction(CharacterPresentationState state);
    }

    public interface IHealthPresentation
    {
        void Render(int current, int maximum);
    }

    public interface IDamageReceiver
    {
        bool IsDead { get; }
        void TakeDamage(int damage);
    }

    public interface IWeaponHitPort
    {
        /// <summary>Publishes each semantic target at most once between BeginSwing calls.</summary>
        event Action<IDamageReceiver> TargetEntered;
        void BeginSwing();
        void SetDamageWindow(bool active);
    }
}

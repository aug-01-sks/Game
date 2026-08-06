using System;
using Rpg.Contracts;

namespace Rpg.Models.Player
{
    public sealed class PlayerMovementSettings
    {
        public PlayerMovementSettings(
            float moveSpeed,
            float jumpSpeed,
            float turnSpeed,
            float acceleration,
            float deceleration,
            float animationThreshold,
            float jumpDuration = 0.8f)
        {
            MoveSpeed = Math.Max(0f, moveSpeed);
            JumpSpeed = Math.Max(0f, jumpSpeed);
            TurnSpeed = Math.Max(0f, turnSpeed);
            Acceleration = Math.Max(0f, acceleration);
            Deceleration = Math.Max(0f, deceleration);
            AnimationThreshold = Math.Max(0f, animationThreshold);
            JumpDuration = Math.Max(0f, jumpDuration);
        }

        public float MoveSpeed { get; }
        public float JumpSpeed { get; }
        public float TurnSpeed { get; }
        public float Acceleration { get; }
        public float Deceleration { get; }
        public float AnimationThreshold { get; }
        public float JumpDuration { get; }
    }

    public sealed class PlayerMovementModel
    {
        private readonly PlayerMovementSettings settings;
        private float inputX;
        private float inputZ;
        private float velocityX;
        private float velocityZ;
        private bool jumpQueued;
        private bool grounded;

        public PlayerMovementModel(PlayerMovementSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsMoving =>
            inputX * inputX + inputZ * inputZ >
            settings.AnimationThreshold * settings.AnimationThreshold;

        public void SetInput(float x, float z)
        {
            float magnitude = (float)Math.Sqrt(x * x + z * z);
            if (magnitude > 1f)
            {
                x /= magnitude;
                z /= magnitude;
            }

            inputX = x;
            inputZ = z;
        }

        public void SetGrounded(bool value)
        {
            grounded = value;
        }

        public bool QueueJump()
        {
            if (!grounded || jumpQueued)
            {
                return false;
            }

            grounded = false;
            jumpQueued = true;
            return true;
        }

        public void ClearIntents(bool clearVelocity)
        {
            inputX = 0f;
            inputZ = 0f;
            jumpQueued = false;
            if (clearVelocity)
            {
                velocityX = 0f;
                velocityZ = 0f;
            }
        }

        public PlayerMotionCommand Step(float deltaTime)
        {
            deltaTime = Math.Max(0f, deltaTime);
            float targetX = inputX * settings.MoveSpeed;
            float targetZ = inputZ * settings.MoveSpeed;
            float change = inputX * inputX + inputZ * inputZ > 0.000001f
                ? settings.Acceleration
                : settings.Deceleration;
            MoveTowards(targetX, targetZ, change * deltaTime);

            float impulse = jumpQueued ? settings.JumpSpeed : 0f;
            jumpQueued = false;
            return new PlayerMotionCommand(
                velocityX,
                velocityZ,
                inputX,
                inputZ,
                settings.TurnSpeed * deltaTime,
                impulse,
                deltaTime);
        }

        private void MoveTowards(float targetX, float targetZ, float maximumDelta)
        {
            float deltaX = targetX - velocityX;
            float deltaZ = targetZ - velocityZ;
            float distance = (float)Math.Sqrt(deltaX * deltaX + deltaZ * deltaZ);
            if (distance <= maximumDelta || distance <= 0f)
            {
                velocityX = targetX;
                velocityZ = targetZ;
                return;
            }

            velocityX += deltaX / distance * maximumDelta;
            velocityZ += deltaZ / distance * maximumDelta;
        }
    }
}

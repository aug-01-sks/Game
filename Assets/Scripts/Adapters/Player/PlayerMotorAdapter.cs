using System;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Player
{
    public sealed class PlayerMotorAdapter : IPlayerMotorPort
    {
        private readonly Rigidbody body;

        public PlayerMotorAdapter(Rigidbody body)
        {
            this.body = body != null ? body : throw new ArgumentNullException(nameof(body));
        }

        public void Apply(PlayerMotionCommand command)
        {
            Vector3 velocity = new Vector3(command.VelocityX, 0f, command.VelocityZ);
            body.MovePosition(body.position + velocity * command.DeltaTime);

            if (command.HasFacing)
            {
                Quaternion target = Quaternion.LookRotation(
                    new Vector3(command.FacingX, 0f, command.FacingZ),
                    Vector3.up);
                body.MoveRotation(Quaternion.RotateTowards(body.rotation, target, command.TurnDegrees));
            }

            if (command.JumpImpulse > 0f)
            {
                body.AddForce(Vector3.up * command.JumpImpulse, ForceMode.Impulse);
            }
        }
    }
}

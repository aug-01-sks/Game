using System;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Adapters.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerLifecycleAdapter : MonoBehaviour
    {
        private readonly PlayerInputAdapter input = new PlayerInputAdapter();
        private string groundTag = "Ground";

        public event Action<PlayerInputSnapshot> InputSampled;
        public event Action<float> TickRequested;
        public event Action<float> FixedTickRequested;
        public event Action<bool> GroundedChanged;

        public void ConfigureGroundTag(string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                groundTag = value;
            }
        }

        private void Update()
        {
            InputSampled?.Invoke(input.Sample());
            TickRequested?.Invoke(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            FixedTickRequested?.Invoke(Time.fixedDeltaTime);
        }

        private void OnCollisionEnter(Collision collision)
        {
            PublishGrounded(collision, true);
        }

        private void OnCollisionStay(Collision collision)
        {
            PublishGrounded(collision, true);
        }

        private void OnCollisionExit(Collision collision)
        {
            PublishGrounded(collision, false);
        }

        private void PublishGrounded(Collision collision, bool grounded)
        {
            if (collision.gameObject.CompareTag(groundTag))
            {
                GroundedChanged?.Invoke(grounded);
            }
        }
    }
}

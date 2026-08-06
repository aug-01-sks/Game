using Rpg.Contracts;
using Rpg.Models.Enemy;
using UnityEngine;

namespace Rpg.Adapters.Enemy
{
    public sealed class EnemySensingAdapter
    {
        private readonly Transform owner;
        private readonly IEnemyNavigationQuery navigation;
        private Transform target;

        public EnemySensingAdapter(Transform owner, Transform target, IEnemyNavigationQuery navigation)
        {
            this.owner = owner;
            this.target = target;
            this.navigation = navigation;
        }

        public void SetTarget(Transform value)
        {
            target = value;
        }

        public EnemySensingSnapshot Capture(EnemyPosition home)
        {
            bool targetAvailable = owner != null && target != null;
            if (!targetAvailable)
            {
                return new EnemySensingSnapshot(
                    false,
                    false,
                    float.PositiveInfinity,
                    0f,
                    float.PositiveInfinity,
                    default,
                    false,
                    float.PositiveInfinity,
                    0f);
            }

            bool pathPending = false;
            float remaining = float.PositiveInfinity;
            float stopping = 0f;
            bool navigationReady = navigation != null &&
                navigation.TryReadPath(out pathPending, out remaining, out stopping);

            Vector3 homeVector = new Vector3(home.X, home.Y, home.Z);
            Vector3 targetPosition = target.position;
            Vector3 ownerPosition = owner.position;
            return new EnemySensingSnapshot(
                true,
                navigationReady,
                Vector3.Distance(ownerPosition, targetPosition),
                Vector3.Distance(ownerPosition, homeVector),
                Vector3.Distance(targetPosition, homeVector),
                new EnemyPosition(targetPosition.x, targetPosition.y, targetPosition.z),
                pathPending,
                remaining,
                stopping);
        }
    }
}

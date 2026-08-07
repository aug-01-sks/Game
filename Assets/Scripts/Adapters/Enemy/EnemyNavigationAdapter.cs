using System;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.AI;

namespace Rpg.Adapters.Enemy
{
    public sealed class EnemyNavigationAdapter : IEnemyNavigationPort, IEnemyNavigationQuery
    {
        private readonly NavMeshAgent agent;
        private readonly Transform owner;
        private bool safeStateEntered;

        public EnemyNavigationAdapter(NavMeshAgent agent, Transform owner)
        {
            this.agent = agent;
            this.owner = owner;
        }

        public bool IsReady =>
            agent != null && agent.enabled && agent.gameObject.activeInHierarchy && agent.isOnNavMesh;

        public bool TrySetPatrolDestination(EnemyPosition home, float radius)
        {
            if (!IsReady || !IsFinite(home) || !IsFinite(radius) || radius < 0f)
            {
                return false;
            }

            Vector2 randomCircle = UnityEngine.Random.insideUnitCircle * radius;
            Vector3 candidate = ToVector(home) + new Vector3(randomCircle.x, 0f, randomCircle.y);
            try
            {
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, radius, NavMesh.AllAreas))
                {
                    return false;
                }

                if (agent.isStopped)
                {
                    agent.isStopped = false;
                    safeStateEntered = false;
                }

                bool destinationSet = agent.SetDestination(hit.position);
                if (destinationSet)
                {
                    safeStateEntered = false;
                }

                return destinationSet;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public bool TrySetDestination(EnemyPosition destination)
        {
            if (!IsReady || !IsFinite(destination))
            {
                return false;
            }

            try
            {
                if (agent.isStopped)
                {
                    agent.isStopped = false;
                }

                bool destinationSet = agent.SetDestination(ToVector(destination));
                if (destinationSet)
                {
                    safeStateEntered = false;
                }

                return destinationSet;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public bool TrySetStopped(bool stopped)
        {
            if (!IsReady)
            {
                return false;
            }

            try
            {
                agent.isStopped = stopped;
                if (!stopped)
                {
                    safeStateEntered = false;
                }
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public bool TryPrepareWarp(
            EnemyPosition position,
            EnemyRotation rotation,
            out EnemyPosition preparedPosition)
        {
            preparedPosition = default;
            if (!IsReady || !IsFinite(position) || !IsFinite(rotation))
            {
                return false;
            }

            try
            {
                if (!NavMesh.SamplePosition(
                        ToVector(position),
                        out NavMeshHit hit,
                        0.1f,
                        agent.areaMask))
                {
                    return false;
                }

                if ((hit.position - ToVector(position)).sqrMagnitude > 0.01f)
                {
                    return false;
                }

                preparedPosition = position;
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public bool TryWarp(EnemyPosition position, EnemyRotation rotation)
        {
            if (!IsReady || !IsFinite(position) || !IsFinite(rotation))
            {
                return false;
            }

            try
            {
                agent.ResetPath();
                if (!agent.Warp(ToVector(position)))
                {
                    return false;
                }

                owner.rotation = new Quaternion(rotation.X, rotation.Y, rotation.Z, rotation.W);
                safeStateEntered = false;
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public void RotateTowards(EnemyPosition target, float deltaTime)
        {
            if (owner == null || !IsFinite(target) || !IsFinite(deltaTime))
            {
                return;
            }

            Vector3 direction = ToVector(target) - owner.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                owner.rotation = Quaternion.Slerp(
                    owner.rotation,
                    Quaternion.LookRotation(direction),
                    10f * Mathf.Max(0f, deltaTime));
            }
        }

        public void EnterSafeState()
        {
            if (safeStateEntered || !IsReady)
            {
                return;
            }

            try
            {
                agent.isStopped = true;
                agent.ResetPath();
                safeStateEntered = true;
            }
            catch (InvalidOperationException)
            {
                // The agent may leave its NavMesh between the readiness check and the operation.
            }
        }

        public bool TryReadPath(out bool pathPending, out float remainingDistance, out float stoppingDistance)
        {
            pathPending = false;
            remainingDistance = float.PositiveInfinity;
            stoppingDistance = 0f;
            if (!IsReady)
            {
                return false;
            }

            try
            {
                pathPending = agent.pathPending;
                remainingDistance = agent.remainingDistance;
                stoppingDistance = agent.stoppingDistance;
                return IsFinite(stoppingDistance) &&
                       (pathPending || IsFinite(remainingDistance));
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static Vector3 ToVector(EnemyPosition value) => new Vector3(value.X, value.Y, value.Z);
        private static bool IsFinite(EnemyPosition value) =>
            IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z);
        private static bool IsFinite(EnemyRotation value) =>
            IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z) && IsFinite(value.W) &&
            value.X * value.X + value.Y * value.Y + value.Z * value.Z + value.W * value.W > 0.000001f;
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

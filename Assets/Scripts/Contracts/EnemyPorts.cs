using System;

namespace Rpg.Contracts
{
    public struct EnemyPosition : IEquatable<EnemyPosition>
    {
        public EnemyPosition(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public bool Equals(EnemyPosition other) =>
            X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
        public override bool Equals(object obj) => obj is EnemyPosition other && Equals(other);
        public override int GetHashCode() => (X, Y, Z).GetHashCode();
    }

    public struct EnemyRotation : IEquatable<EnemyRotation>
    {
        public EnemyRotation(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }
        public float W { get; }

        public bool Equals(EnemyRotation other) =>
            X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z) && W.Equals(other.W);
        public override bool Equals(object obj) => obj is EnemyRotation other && Equals(other);
        public override int GetHashCode() => (X, Y, Z, W).GetHashCode();
    }

    public enum EnemyPresentationState
    {
        Attack,
        Hit,
        Death
    }

    public interface IEnemyNavigationPort
    {
        bool TrySetPatrolDestination(EnemyPosition home, float radius);
        bool TrySetDestination(EnemyPosition destination);
        bool TrySetStopped(bool stopped);
        bool TryPrepareWarp(EnemyPosition position, EnemyRotation rotation, out EnemyPosition preparedPosition);
        bool TryWarp(EnemyPosition position, EnemyRotation rotation);
        void RotateTowards(EnemyPosition target, float deltaTime);
        void EnterSafeState();
    }

    public interface IEnemyNavigationQuery
    {
        bool TryReadPath(out bool pathPending, out float remainingDistance, out float stoppingDistance);
    }

    public interface IEnemyPresentation
    {
        void PresentLocomotion(bool moving);
        bool TryPresentAction(EnemyPresentationState state);
    }

    public interface IEnemyAttackPort
    {
        void ApplyDamage(int damage);
    }

    public interface IEnemyLifecyclePort
    {
        void SetDead(bool dead);
    }
}

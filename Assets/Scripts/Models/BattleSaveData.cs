using System;
using Rpg.Contracts;

namespace Rpg.Models
{
    public struct VectorValue
    {
        public VectorValue(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public bool IsFinite => IsFiniteValue(X) && IsFiniteValue(Y) && IsFiniteValue(Z);

        private static bool IsFiniteValue(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public struct RotationValue
    {
        public static RotationValue Identity => new RotationValue(0f, 0f, 0f, 1f);

        public RotationValue(float x, float y, float z, float w)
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

        public bool IsFinite =>
            IsFiniteValue(X) && IsFiniteValue(Y) && IsFiniteValue(Z) && IsFiniteValue(W);

        public bool IsNormalizable => TryNormalize(out _);

        public bool TryNormalize(out RotationValue normalized)
        {
            normalized = default;
            if (!IsFinite)
            {
                return false;
            }

            float scale = Math.Max(Math.Max(Math.Abs(X), Math.Abs(Y)), Math.Max(Math.Abs(Z), Math.Abs(W)));
            if (scale <= 0f)
            {
                return false;
            }

            double x = X / scale;
            double y = Y / scale;
            double z = Z / scale;
            double w = W / scale;
            double magnitude = Math.Sqrt(x * x + y * y + z * z + w * w);
            if (magnitude <= 0d || double.IsNaN(magnitude) || double.IsInfinity(magnitude))
            {
                return false;
            }

            normalized = new RotationValue(
                (float)(x / magnitude),
                (float)(y / magnitude),
                (float)(z / magnitude),
                (float)(w / magnitude));
            return true;
        }

        private static bool IsFiniteValue(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    public sealed class PoseSnapshot
    {
        public PoseSnapshot(VectorValue position, RotationValue rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        public VectorValue Position { get; }
        public RotationValue Rotation { get; }
    }

    public sealed class ActorSnapshot
    {
        public ActorSnapshot(PoseSnapshot pose, int health)
        {
            Pose = pose;
            Health = health;
        }

        public PoseSnapshot Pose { get; }
        public int Health { get; }
    }

    public sealed class BattleSnapshot
    {
        public BattleSnapshot(string sceneName, ActorSnapshot player, ActorSnapshot enemy)
        {
            SceneName = sceneName;
            Player = player;
            Enemy = enemy;
        }

        public string SceneName { get; }
        public ActorSnapshot Player { get; }
        public ActorSnapshot Enemy { get; }
    }

    public struct ActorHealthLimits
    {
        public static ActorHealthLimits Conservative => new ActorHealthLimits(int.MaxValue, int.MaxValue);

        public ActorHealthLimits(int playerMaximum, int enemyMaximum)
        {
            if (playerMaximum <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerMaximum));
            }

            if (enemyMaximum <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(enemyMaximum));
            }

            PlayerMaximum = playerMaximum;
            EnemyMaximum = enemyMaximum;
        }

        public int PlayerMaximum { get; }
        public int EnemyMaximum { get; }
    }

    public static class BattleSnapshotValidator
    {
        public static bool TryValidate(
            BattleSnapshot snapshot,
            ActorHealthLimits healthLimits,
            out string error)
        {
            if (snapshot == null)
            {
                error = "Snapshot is missing.";
                return false;
            }

            if (!string.Equals(snapshot.SceneName, GameSceneIds.Battle.Value, StringComparison.Ordinal))
            {
                error = "Scene is not BattleScene.";
                return false;
            }

            if (!TryValidateActor(snapshot.Player, healthLimits.PlayerMaximum, "player", out error))
            {
                return false;
            }

            return TryValidateActor(snapshot.Enemy, healthLimits.EnemyMaximum, "enemy", out error);
        }

        private static bool TryValidateActor(
            ActorSnapshot actor,
            int maximumHealth,
            string actorName,
            out string error)
        {
            if (actor == null || actor.Pose == null)
            {
                error = actorName + " is incomplete.";
                return false;
            }

            if (!actor.Pose.Position.IsFinite)
            {
                error = actorName + " position is not finite.";
                return false;
            }

            if (!actor.Pose.Rotation.IsNormalizable)
            {
                error = actorName + " rotation is invalid.";
                return false;
            }

            if (actor.Health <= 0 || actor.Health > maximumHealth)
            {
                error = actorName + " health is outside its valid range.";
                return false;
            }

            error = null;
            return true;
        }
    }
}

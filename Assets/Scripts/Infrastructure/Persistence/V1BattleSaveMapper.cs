using Rpg.Models;

namespace Rpg.Infrastructure.Persistence
{
    public static class V1BattleSaveMapper
    {
        public const int CurrentVersion = 1;

        public static bool TryToSnapshot(
            V1BattleSaveRecord record,
            ActorHealthLimits healthLimits,
            out BattleSnapshot snapshot)
        {
            snapshot = null;
            if (record == null || record.version != CurrentVersion || record.player == null || record.enemy == null)
            {
                return false;
            }

            BattleSnapshot candidate = new BattleSnapshot(
                record.sceneName,
                ToActor(record.player),
                ToActor(record.enemy));

            if (!BattleSnapshotValidator.TryValidate(candidate, healthLimits, out _))
            {
                return false;
            }

            snapshot = candidate;
            return true;
        }

        public static bool TryToRecord(BattleSnapshot snapshot, out V1BattleSaveRecord record)
        {
            record = null;
            if (!BattleSnapshotValidator.TryValidate(snapshot, ActorHealthLimits.Conservative, out _))
            {
                return false;
            }

            record = new V1BattleSaveRecord
            {
                version = CurrentVersion,
                sceneName = snapshot.SceneName,
                player = ToRecord(snapshot.Player),
                enemy = ToRecord(snapshot.Enemy)
            };
            return true;
        }

        private static ActorSnapshot ToActor(V1ActorRecord record)
        {
            if (record.position == null || record.rotation == null)
            {
                return null;
            }

            RotationValue rotation = new RotationValue(
                record.rotation.x,
                record.rotation.y,
                record.rotation.z,
                record.rotation.w);
            if (!rotation.TryNormalize(out RotationValue normalizedRotation))
            {
                return null;
            }

            return new ActorSnapshot(
                new PoseSnapshot(
                    new VectorValue(record.position.x, record.position.y, record.position.z),
                    normalizedRotation),
                record.health);
        }

        private static V1ActorRecord ToRecord(ActorSnapshot snapshot)
        {
            snapshot.Pose.Rotation.TryNormalize(out RotationValue normalizedRotation);
            return new V1ActorRecord
            {
                position = new V1VectorRecord
                {
                    x = snapshot.Pose.Position.X,
                    y = snapshot.Pose.Position.Y,
                    z = snapshot.Pose.Position.Z
                },
                rotation = new V1RotationRecord
                {
                    x = normalizedRotation.X,
                    y = normalizedRotation.Y,
                    z = normalizedRotation.Z,
                    w = normalizedRotation.W
                },
                health = snapshot.Health
            };
        }
    }
}

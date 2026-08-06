using System;

namespace Rpg.Infrastructure.Persistence
{
    [Serializable]
    public sealed class V1VectorRecord
    {
        public float x;
        public float y;
        public float z;
    }

    [Serializable]
    public sealed class V1RotationRecord
    {
        public float x;
        public float y;
        public float z;
        public float w;
    }

    [Serializable]
    public sealed class V1ActorRecord
    {
        public V1VectorRecord position;
        public V1RotationRecord rotation;
        public int health;
    }

    [Serializable]
    public sealed class V1BattleSaveRecord
    {
        public int version;
        public string sceneName;
        public V1ActorRecord player;
        public V1ActorRecord enemy;
    }
}

using System;

namespace Rpg.Contracts
{
    public readonly struct SceneId : IEquatable<SceneId>
    {
        public SceneId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A scene ID must not be empty.", nameof(value));
            }

            Value = value;
        }

        public string Value { get; }

        public bool Equals(SceneId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is SceneId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value ?? string.Empty;
        }

        public static bool operator ==(SceneId left, SceneId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(SceneId left, SceneId right)
        {
            return !left.Equals(right);
        }
    }

    public static class GameSceneIds
    {
        public static readonly SceneId Main = new SceneId("Main");
        public static readonly SceneId Battle = new SceneId("BattleScene");
    }
}

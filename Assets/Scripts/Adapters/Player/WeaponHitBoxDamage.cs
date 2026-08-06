using Rpg.Adapters.Player;

/// <summary>
/// Serialized adapter type for the existing BattleScene weapon component.
/// Collision reporting and per-swing deduplication live in the semantic Player hit-box adapter.
/// </summary>
public sealed class WeaponHitBoxDamage : PlayerHitBoxAdapter
{
}

namespace Rpg.Contracts
{
    /// <summary>
    /// Read-only runtime permission observed by pure use cases.
    /// Boundary code owns the policy that opens or closes the gate.
    /// </summary>
    public interface IRuntimeGate
    {
        bool IsOpen { get; }
    }
}

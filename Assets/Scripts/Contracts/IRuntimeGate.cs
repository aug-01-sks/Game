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

    /// <summary>
    /// Controller-owned policy side of the runtime gate. Bootstrap owns the concrete gate lifetime;
    /// Controllers close it during Pause, Result and Dispose, and open it only after initialization/resume.
    /// </summary>
    public interface IRuntimeGateController : IRuntimeGate
    {
        void Open();
        void Close();
    }
}

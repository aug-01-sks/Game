using Rpg.Contracts;

namespace Rpg.Services
{
    public sealed class RuntimeGateService : IRuntimeGateController
    {
        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
        }
    }
}

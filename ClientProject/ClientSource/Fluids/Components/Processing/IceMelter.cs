using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class IceMelter
{
    public void ClientEventRead(IReadMessage msg, float sendingTime) => ReadState(msg);
}

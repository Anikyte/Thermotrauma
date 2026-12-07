using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class SabatierReactor
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);
}

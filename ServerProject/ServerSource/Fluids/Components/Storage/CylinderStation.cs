using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public abstract partial class CylinderStation
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);
}

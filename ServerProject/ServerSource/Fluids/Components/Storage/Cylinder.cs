using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class Cylinder
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        bool newOpen = msg.ReadBoolean();
        if (item.CanClientAccess(c)) { Open = newOpen; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

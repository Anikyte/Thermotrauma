using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidVent
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        WriteState(msg, includeReadouts: true);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newOpening = msg.ReadSingle();
        if (item.CanClientAccess(c)) { Opening = newOpening; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidValve
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(opening);
        WriteReadouts(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newOpening = msg.ReadSingle();
        if (item.CanClientAccess(c)) { Opening = newOpening; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

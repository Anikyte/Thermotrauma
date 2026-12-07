using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class GasLiquidSeparator
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newPressure = msg.ReadSingle();
        if (item.CanClientAccess(c)) { FlashPressure = newPressure; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

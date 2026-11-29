using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidHeater
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(targetTemperature);
        WriteReadouts(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newTarget = msg.ReadSingle();
        if (item.CanClientAccess(c)) { TargetTemperature = newTarget; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidFan
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(speed);
        WriteReadouts(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newSpeed = msg.ReadSingle();
        if (item.CanClientAccess(c)) { FanSpeed = newSpeed; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

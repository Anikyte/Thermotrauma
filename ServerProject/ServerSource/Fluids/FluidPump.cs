using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidPump
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        WriteSettings(msg);
        WriteReadouts(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newSpeed = msg.ReadSingle();
        float newHead = msg.ReadSingle();
        if (item.CanClientAccess(c))
        {
            Speed = newSpeed;
            HeadPressure = newHead;
        }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

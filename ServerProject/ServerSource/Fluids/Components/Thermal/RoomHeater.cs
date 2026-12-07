using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class RoomHeater
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        bool newOn = msg.ReadBoolean();
        float newTarget = msg.ReadSingle();
        if (item.CanClientAccess(c))
        {
            IsOn = newOn;
            TargetTemperature = newTarget;
        }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

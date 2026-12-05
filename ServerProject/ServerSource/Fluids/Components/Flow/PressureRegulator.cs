using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class PressureRegulator
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteSingle(setPressure);
        WriteReadouts(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newPressure = msg.ReadSingle();
        if (item.CanClientAccess(c)) { SetPressure = newPressure; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class TestBreather
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        msg.WriteVariableUInt32((uint)people);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        int newPeople = (int)msg.ReadVariableUInt32();
        if (item.CanClientAccess(c)) { People = newPeople; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

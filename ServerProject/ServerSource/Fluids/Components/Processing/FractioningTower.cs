using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FractioningTower
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null) => WriteState(msg);

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newLow = msg.ReadSingle(), newHigh = msg.ReadSingle();
        if (item.CanClientAccess(c))
        {
            LowCut = newLow;
            HighCut = newHigh;
        }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

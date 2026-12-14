using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class CylinderFiller
{
    public void ServerEventRead(IReadMessage msg, Client c)
    {
        float newPressure = msg.ReadSingle();
        if (item.CanClientAccess(c)) { FillPressure = newPressure; }
        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

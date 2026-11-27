using Barotrauma;
using Barotrauma.Networking;

namespace Thermotrauma.Fluids;

public partial class FluidContainer
{
    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        WriteState(msg);
    }

    public void ServerEventRead(IReadMessage msg, Client c)
    {
        var action = (DebugAction)msg.ReadByte();
        Identifier fluid = msg.ReadIdentifier();

        if (item.CanClientAccess(c))
        {
            ApplyDebugAction(action, FluidTypes.Get(fluid));
        }

        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

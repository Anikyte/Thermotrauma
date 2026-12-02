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
        var action = (ContainerAction)msg.ReadByte();
        Identifier fluid = msg.ReadIdentifier();
        float liters = msg.ReadSingle();
        float temperature = msg.ReadSingle();

        if (item.CanClientAccess(c))
        {
            ApplyAction(action, FluidTypes.Get(fluid), liters, temperature);
        }

        // Always resync so a rejected client is corrected.
        item.CreateServerEvent(this);
    }
}

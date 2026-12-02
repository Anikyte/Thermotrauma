using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// A powered fan blows the room's air through reagent held in the item's container, which binds one gas (CO₂ by
/// default) and nothing else. Each reagent item absorbs a set amount, shown by its condition, then turns into a
/// spent waste item that absorbs nothing. The reaction gives off heat into the room's gas.
/// </summary>
public class ChemicalScrubber : Powered
{
    private FluidType? absorbs;

    [Serialize("carbondioxide", IsPropertySaveable.No, description: "The gas the reagent absorbs.")]
    public string Absorbs
    {
        get => absorbs?.Identifier.Value ?? "";
        set => absorbs = FluidTypes.Get(value.ToIdentifier());
    }

    [Serialize("lithium", IsPropertySaveable.No, description: "Identifier of the reagent item.")]
    public Identifier Reagent { get; set; }

    [Serialize("waste", IsPropertySaveable.No, description: "Identifier of the item a used-up reagent turns into.")]
    public Identifier Waste { get; set; }

    [Serialize(50.0f, IsPropertySaveable.No, description: "Moles of gas one reagent item absorbs.")]
    public float MolesPerReagent { get; set; }

    [Serialize(2000.0f, IsPropertySaveable.No, description: "Room air blown through the reagent at full power, L/s.")]
    public float AirFlow { get; set; }

    [Serialize(0.95f, IsPropertySaveable.No, description: "Share of the gas in the air passing through that's absorbed, 0-1.")]
    public float Effectiveness { get; set; }

    [Serialize(90000.0f, IsPropertySaveable.No, description: "Heat given off per mole absorbed, J.")]
    public float ReactionHeat { get; set; }

    public bool IsRunning { get; private set; }

    /// <summary>Spent reagent waiting to be swapped for waste, so it isn't used again in the meantime.</summary>
    private readonly HashSet<Item> spent = new();

    public ChemicalScrubber(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        bool powered = PowerConsumption <= 0.0f || HasPower;
        IsRunning = powered && item.Condition > 0.0f;
        if (!HullSim.IsAuthority || !IsRunning || absorbs == null || item.CurrentHull is not Hull hull) { return; }
        if (item.GetComponent<ItemContainer>() is not ItemContainer container) { return; }
        spent.RemoveWhere(i => i.Removed);

        HullFluids room = HullFluids.Get(hull);
        double gasVolume = room.GasVolumeLiters;
        double present = room.Gases.GetMoles(absorbs);
        if (gasVolume <= 0.0 || present <= 0.0) { return; }

        float voltageFactor = PowerConsumption <= 0.0f ? 1.0f : Math.Min(Voltage, 1.0f);
        double sample = Math.Min(1.0, AirFlow * deltaTime * voltageFactor / gasVolume);
        double wanted = Effectiveness * sample * present;

        double absorbed = 0.0;
        foreach (Item reagent in container.Inventory.AllItems)
        {
            if (absorbed >= wanted) { break; }
            if (reagent.Prefab.Identifier != Reagent || spent.Contains(reagent) || reagent.MaxCondition <= 0.0f) { continue; }
            double left = reagent.Condition / reagent.MaxCondition * MolesPerReagent;
            double taken = Math.Min(wanted - absorbed, left);
            absorbed += taken;
            if (left - taken <= MolesPerReagent * 0.001)
            {
                Spend(reagent, container);
            }
            else
            {
                // Never down to zero: some reagents (lithium) react violently when broken.
                reagent.Condition = (float)((left - taken) / MolesPerReagent * reagent.MaxCondition);
            }
        }
        if (absorbed <= 0.0) { return; }
        room.RemoveGas(absorbs, absorbed);
        room.AddHeat(Phase.Gas, absorbed * ReactionHeat);
    }

    /// <summary>Swaps a used-up reagent for waste, in the same container.</summary>
    private void Spend(Item reagent, ItemContainer container)
    {
        if (Entity.Spawner == null) { return; }
        spent.Add(reagent);
        Entity.Spawner.AddItemToRemoveQueue(reagent);
        if (ItemPrefab.Find(null, Waste) is ItemPrefab waste)
        {
            Entity.Spawner.AddItemToSpawnQueue(waste, container.Inventory);
        }
    }
}

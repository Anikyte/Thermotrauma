using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Networking;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Fluids;

/// <summary>
/// Test item: breathes for a set number of people in its room. Each takes oxygen at the rate a character does and breathes out carbon dioxide at body temperature.
/// </summary>
public partial class TestBreather : ItemComponent, IServerSerializable, IClientSerializable
{
    public const int MaxPeople = 100;

    private int people;

    [Serialize(1, IsPropertySaveable.Yes, description: "How many people to breathe for."), Editable(0, MaxPeople)]
    public int People
    {
        get => people;
        set
        {
            int clamped = Math.Clamp(value, 0, MaxPeople);
            if (clamped == people) { return; }
            people = clamped;
            RefreshGUI();
        }
    }

    [Serialize(0.85f, IsPropertySaveable.No, description: "Moles of CO₂ breathed out per mole of O₂ taken in.")]
    public float RespiratoryQuotient { get; set; }

    [Serialize(310.0f, IsPropertySaveable.No, description: "Temperature of breathed-out gas, K.")]
    public float ExhaleTemperature { get; set; }

    /// <summary>O₂ one person takes in, mol/s: the same as a breathing character.</summary>
    public static double OxygenPerPerson => BreathingPatch.OxygenPerPerson;

    /// <summary>O₂ actually taken in, mol/s, averaged. Falls short when the room runs out.</summary>
    public float OxygenUse { get; private set; }

    public TestBreather(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
#if CLIENT
        CreateGUI();
#endif
    }

    public override void Update(float deltaTime, Camera cam)
    {
        IsActive = true;
        if (!HullSim.IsAuthority) { return; }

        double taken = 0.0;
        if (people > 0 && item.CurrentHull is Hull hull)
        {
            HullFluids room = HullFluids.Get(hull);
            room.ReconcileOxygen();
            taken = room.RemoveGas(FluidTypes.Oxygen, people * OxygenPerPerson * deltaTime);
            var breath = new FluidMixture { Temperature = ExhaleTemperature };
            breath.Add(FluidTypes.CarbonDioxide, taken * RespiratoryQuotient);
            FluidEnvironment.AddGas(hull, breath);
            room.WriteOxygen();
        }
        OxygenUse = MathHelper.Lerp(OxygenUse, (float)(taken / Math.Max(deltaTime, 1e-4f)), Math.Min(1.0f, deltaTime * 2.0f));
    }

    partial void RefreshGUI();
}

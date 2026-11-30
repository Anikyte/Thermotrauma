using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Signals;

/// <summary>
/// PID controller: drives signal_out to bring signal_in to Target. The integral is clamped to the output range so
/// it doesn't wind up, and the derivative acts on the measurement so changing the target doesn't kick the output.
/// Normally raising the output is expected to raise the measurement (like a heater's power). Turn on Reverse for a
/// process where raising the output lowers it (like a cooler's strength): the output then rises while the
/// measurement is above the target.
/// </summary>
public class PidController : ItemComponent
{
    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Value to hold signal_in at.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 2)]
    public float Target { get; set; }

    [Serialize(0.02f, IsPropertySaveable.Yes, description: "Proportional gain.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 3)]
    public float Kp { get; set; }

    [Serialize(0.2f, IsPropertySaveable.Yes, description: "Integral gain, per second.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 3)]
    public float Ki { get; set; }

    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Derivative gain, seconds.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 3)]
    public float Kd { get; set; }

    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Lowest output.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f)]
    public float MinOutput { get; set; }

    [Serialize(100.0f, IsPropertySaveable.Yes, description: "Highest output.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f)]
    public float MaxOutput { get; set; }

    [Serialize(false, IsPropertySaveable.Yes, description: "Raising the output lowers the measurement, e.g. driving a cooler.", alwaysUseInstanceValues: true),
        InGameEditable]
    public bool Reverse { get; set; }

    private float? measurement, lastMeasurement;
    private float integral;

    public PidController(Item item, ContentXElement element) : base(item, element)
    {
        IsActive = true;
    }

    public override void ReceiveSignal(Signal signal, Connection connection)
    {
        if (!float.TryParse(signal.value, NumberStyles.Any, CultureInfo.InvariantCulture, out float value)) { return; }
        switch (connection.Name)
        {
            case "signal_in":
                measurement = value;
                break;
            case "set_target":
                Target = value;
                break;
            case "reset":
                if (value != 0.0f) { integral = 0.0f; lastMeasurement = null; }
                break;
        }
    }

    public override void Update(float deltaTime, Camera cam)
    {
        if (measurement is not float pv || deltaTime <= 0.0f) { return; }
        float low = Math.Min(MinOutput, MaxOutput), high = Math.Max(MinOutput, MaxOutput);

        float sign = Reverse ? -1.0f : 1.0f;
        float error = sign * (Target - pv);
        integral = MathHelper.Clamp(integral + Ki * error * deltaTime, low, high);
        float derivative = lastMeasurement is float last ? -sign * Kd * (pv - last) / deltaTime : 0.0f;
        lastMeasurement = pv;

        float output = MathHelper.Clamp(Kp * error + integral + derivative, low, high);
        item.SendSignal(output.ToString("0.####", CultureInfo.InvariantCulture), "signal_out");
    }
}

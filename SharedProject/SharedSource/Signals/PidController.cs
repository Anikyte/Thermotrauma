using System.Globalization;
using Barotrauma;
using Barotrauma.Items.Components;
using Microsoft.Xna.Framework;

namespace Thermotrauma.Signals;

/// <summary>
/// PID controller: drives signal_out to bring signal_in to Target. The integral is clamped to the output range so
/// it doesn't wind up, and the derivative acts on the measurement so changing the target doesn't kick the output.
/// Use negative gains, or inverse_out, for a process where raising the output lowers the measurement.
/// inverse_out mirrors signal_out within the output range: MinOutput + MaxOutput - output.
/// </summary>
public class PidController : ItemComponent
{
    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Value to hold signal_in at.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 2)]
    public float Target { get; set; }

    [Serialize(1.0f, IsPropertySaveable.Yes, description: "Proportional gain.", alwaysUseInstanceValues: true),
        InGameEditable(MinValueFloat = -999999.0f, MaxValueFloat = 999999.0f, DecimalCount = 3)]
    public float Kp { get; set; }

    [Serialize(0.0f, IsPropertySaveable.Yes, description: "Integral gain, per second.", alwaysUseInstanceValues: true),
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

        float error = Target - pv;
        integral = MathHelper.Clamp(integral + Ki * error * deltaTime, low, high);
        float derivative = lastMeasurement is float last ? -Kd * (pv - last) / deltaTime : 0.0f;
        lastMeasurement = pv;

        float output = MathHelper.Clamp(Kp * error + integral + derivative, low, high);
        item.SendSignal(output.ToString("0.####", CultureInfo.InvariantCulture), "signal_out");
        item.SendSignal((low + high - output).ToString("0.####", CultureInfo.InvariantCulture), "inverse_out");
    }
}

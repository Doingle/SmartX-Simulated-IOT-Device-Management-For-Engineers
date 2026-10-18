namespace SmartX.Api.Streaming;

using SmartX.Api.Configuration;
using SmartX.Core.Analysis;
using SmartX.Core.Enums;
using SmartX.Core.Telemetry.Readings;

/// <summary>
/// classifies incoming packets so critical readings can bypass the standard lane
/// </summary>
public static class PacketTriage
{
    #region Methods

    //------------------------------
    // this method scores a packet before it is queued using threshold checks
    // returns 0 for the standard lane or a severity from 1 to 3 for the critical lane
    public static int Classify(
        SensorCategory category,
        string unit,
        double? lastValue,
        double[][]? batches,
        PacketPriority deviceHint,
        IngestionOptions options,
        AnomalyThresholdOptions thresholds,
        bool relayHeldOff = false)
    {

        // this if statement honours a device that flags its own packet as critical
        int severity = deviceHint == PacketPriority.Critical ? 1 : 0;
        if (batches == null)
        {
            return severity;
        }

        double? previous = lastValue;
        // this loop walks every reading in the jagged batch in arrival order
        for (int i = 0; i < batches.Length; i++)
        {
            double[]? inner = batches[i];
            if (inner == null)
            {
                continue;
            }

            for (int j = 0; j < inner.Length; j++)
            {
                double value = inner[j];

                // this if statement flags power spikes and power loss using the PowerReading operators
                if (category == SensorCategory.PowerConsumption && previous.HasValue)
                {
                    PowerReading current = new PowerReading((int)value);
                    PowerReading prior = new PowerReading((int)previous.Value);
                    PowerReading delta = current - prior;

                    // this if statement ignores zero watts while an operator holds the relay off
                    bool expectedCut = relayHeldOff && value == 0;
                    if (!expectedCut && (Math.Abs(delta.Watts) > thresholds.MaxPowerDeltaWatts || (value == 0 && previous.Value > 0)))
                    {
                        severity = Math.Max(severity, 3);
                    }
                }

                // this if statement flags critical heat using the EnvironmentalReading operators
                if (category == SensorCategory.Environmental && AnomalyDetector.IsTemperatureUnit(unit))
                {
                    EnvironmentalReading current = new EnvironmentalReading((float)value);
                    EnvironmentalReading limit = new EnvironmentalReading(options.CriticalTemperatureCelsius);
                    if (current > limit)
                    {
                        severity = Math.Max(severity, 2);
                    }
                }

                previous = value;
            }
        }

        return severity;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

namespace SmartX.Core.Analysis;

using SmartX.Core.Collections;
using SmartX.Core.Enums;
using SmartX.Core.Telemetry.Readings;

/// <summary>
/// options holding anomaly threshold configuration values
/// </summary>
public class AnomalyThresholdOptions
{
    #region Properties

    public float MaxAmbientTemperature { get; set; } = 26.0f;
    public int MaxPowerDeltaWatts { get; set; } = 400;
    public double ThroughputMinPercentage { get; set; } = 0.85;
    public int ExpectedIntervalSeconds { get; set; } = 60;

    #endregion

    #region Constructors

    // initialises default threshold options
    public AnomalyThresholdOptions()
    {
    }

    #endregion
}

/// <summary>
/// evaluates telemetry readings against configured anomaly rules
/// </summary>
public static class AnomalyDetector
{
    #region Methods

    //------------------------------
    // this method evaluates a single telemetry reading in the context of recent historical values and timestamp gaps
    // returns an anomaly flag and reason message
    public static (bool IsAnomaly, string? Reason) Evaluate(
        SensorCategory category,
        TelemetryValueKind kind,
        double currentValue,
        RingBuffer<double>? history,
        AnomalyThresholdOptions options,
        DateTime? currentTimestamp = null,
        DateTime? previousTimestamp = null)
    {

        bool isAnomaly = false;
        string? primaryReason = null;

        // this if statement checks environmental anomolies from ambient temp readings, setting the anam flag reason for progressive reveal hover reading by user
        if (kind == TelemetryValueKind.Float && category == SensorCategory.Environmental)
        {
            EnvironmentalReading currentReading = new EnvironmentalReading((float)currentValue);
            EnvironmentalReading maxReading = new EnvironmentalReading(options.MaxAmbientTemperature);
            if (currentReading > maxReading)
            {
                isAnomaly = true;
                primaryReason = "ambient temperature above safe packing threshold";
            }
        }

        // this if statement checks power consumption anomolies from motor power readings
        if (!isAnomaly && kind == TelemetryValueKind.Int && category == SensorCategory.PowerConsumption)
        {
            if (history != null && history.Count > 0)
            {
                double previousValue = 0;
                foreach (double item in history)
                {
                    previousValue = item;
                }

                PowerReading currentPower = new PowerReading((int)currentValue);
                PowerReading previousPower = new PowerReading((int)previousValue);

                PowerReading diffPower = currentPower - previousPower;
                int absDelta = Math.Abs(diffPower.Watts);
                if (absDelta > options.MaxPowerDeltaWatts)
                {
                    isAnomaly = true;
                    primaryReason = "abnormal power draw delta";
                }
                else if (currentValue == 0 && previousValue > 0)
                {
                    isAnomaly = true;
                    primaryReason = "motor power lost";
                }
            }
        }

        // this if statement checks anomalies from throughput readings
        if (!isAnomaly && kind == TelemetryValueKind.Int && category == SensorCategory.PerformanceMetric)
        {
            if (history != null && history.Count >= 10)
            {
                double sum = 0;
                int count = 0;
                foreach (double item in history)
                {
                    sum += item;
                    count++;
                }

                double rollingMean = sum / count;
                if (currentValue < (rollingMean * options.ThroughputMinPercentage))
                {
                    isAnomaly = true;
                    primaryReason = "packing throughput degraded";
                }
            }
        }

        // this if statement checks anomalies from order fulfillment readings
        if (!isAnomaly && kind == TelemetryValueKind.Bool && category == SensorCategory.PerformanceMetric)
        {
            if (currentValue == 0.0)
            {
                isAnomaly = true;
                primaryReason = "order fulfillment failure";
            }
        }

        // this if statement checks for sensor disconnection based on timestamp gaps
        bool isDisconnected = false;
        if (currentTimestamp.HasValue && previousTimestamp.HasValue)
        {
            double gapSeconds = (currentTimestamp.Value - previousTimestamp.Value).TotalSeconds;
            if (gapSeconds > (3 * options.ExpectedIntervalSeconds))
            {
                isDisconnected = true;
            }
        }

        // if the sensor is disconnected, prioritize that reason over any other anomaly reason, progressive reveal shows sensor disconnect as main issue
        if (isDisconnected)
        {
            if (isAnomaly && !string.IsNullOrEmpty(primaryReason))
            {
                return (true, $"{primaryReason}; sensor disconnected");
            }
            return (true, "sensor disconnected");
        }

        // if an anomaly was detected, return the reason
        if (isAnomaly)
        {
            return (true, primaryReason);
        }

        return (false, null);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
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
    public float MinHumidityPercent { get; set; } = 35.0f;
    public float MaxHumidityPercent { get; set; } = 60.0f;
    public float RelayLowBatteryPercent { get; set; } = 25.0f;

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
    // unit separates temperature sensors from humidity sensors so each gets its own rule
    // returns an anomaly flag and reason message
    public static (bool IsAnomaly, string? Reason) Evaluate(
        SensorCategory category,
        TelemetryValueKind kind,
        double currentValue,
        RingBuffer<double>? history,
        AnomalyThresholdOptions options,
        DateTime? currentTimestamp = null,
        DateTime? previousTimestamp = null,
        string? unit = null)
    {

        bool isAnomaly = false;
        string? primaryReason = null;

        // this if statement checks environmental anomolies from ambient temp readings, setting the anam flag reason for progressive reveal hover reading by user
        if (kind == TelemetryValueKind.Float && category == SensorCategory.Environmental && IsTemperatureUnit(unit))
        {
            EnvironmentalReading currentReading = new EnvironmentalReading((float)currentValue);
            EnvironmentalReading maxReading = new EnvironmentalReading(options.MaxAmbientTemperature);
            if (currentReading > maxReading)
            {
                isAnomaly = true;
                primaryReason = "ambient temperature above safe packing threshold";
            }
        }

        // this if statement checks humidity readings against the safe storage band, too damp or too dry both damage stock
        if (!isAnomaly && kind == TelemetryValueKind.Float && category == SensorCategory.Environmental && IsHumidityUnit(unit))
        {
            if (currentValue > options.MaxHumidityPercent)
            {
                isAnomaly = true;
                primaryReason = "humidity above safe storage range";
            }
            else if (currentValue < options.MinHumidityPercent)
            {
                isAnomaly = true;
                primaryReason = "humidity below safe storage range";
            }
        }

        // this if statement flags a relay whose battery is about to run flat so operators swap it before the mesh loses a path
        if (!isAnomaly && kind == TelemetryValueKind.Float && category == SensorCategory.NetworkRelay && currentValue < options.RelayLowBatteryPercent)
        {
            isAnomaly = true;
            primaryReason = "relay battery low";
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

    #region Helpers

    //------------------------------
    // this helper method decides whether a sensor unit describes a temperature
    // returns true for celsius style units and for callers that pass no unit
    public static bool IsTemperatureUnit(string? unit)
    {

        // this if statement keeps the part 1 behaviour for callers that do not pass a unit
        if (unit == null)
        {
            return true;
        }

        return unit.Contains("deg", StringComparison.OrdinalIgnoreCase)
            || unit.Contains("celsius", StringComparison.OrdinalIgnoreCase)
            || unit.Contains("°C", StringComparison.Ordinal);

    }

    //------------------------------
    // this helper method decides whether a sensor unit describes relative humidity
    // returns true for percent style units and false when no unit is passed
    public static bool IsHumidityUnit(string? unit)
    {

        // this if statement keeps callers without a unit on the part 1 temperature path only
        if (unit == null)
        {
            return false;
        }

        return unit.Contains("percent", StringComparison.OrdinalIgnoreCase)
            || unit.Contains("%", StringComparison.Ordinal)
            || unit.Contains("RH", StringComparison.Ordinal);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
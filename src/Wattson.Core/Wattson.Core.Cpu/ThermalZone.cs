namespace Wattson.Core.Cpu;

public sealed class ThermalZone
{
	public string Name { get; set; } = "";

	public double? TemperatureC { get; set; }

	public double? PassiveLimitPercent { get; set; }

	public uint? ThrottleReasons { get; set; }

	public bool IsLimiting
	{
		get
		{
			double? passiveLimitPercent = PassiveLimitPercent;
			if (!passiveLimitPercent.HasValue || !(passiveLimitPercent.GetValueOrDefault() < 99.5))
			{
				uint? throttleReasons = ThrottleReasons;
				if (throttleReasons.HasValue)
				{
					return throttleReasons.GetValueOrDefault() != 0;
				}
				return false;
			}
			return true;
		}
	}
}

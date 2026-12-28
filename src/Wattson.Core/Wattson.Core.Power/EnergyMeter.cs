using System;
using System.Collections.Generic;
using System.Linq;
using Wattson.Core.Native;

namespace Wattson.Core.Power;

public sealed class EnergyMeter : IDisposable
{
	public sealed class Reading
	{
		public Dictionary<string, double> Meters { get; set; } = new Dictionary<string, double>();

		public double? PackageWatts { get; set; }

		public double? CoresWatts { get; set; }

		public double? GraphicsWatts { get; set; }

		public double? MemoryWatts { get; set; }

		public bool HasAnything => Meters.Count > 0;
	}

	private const string PowerPath = "\\Energy Meter(*)\\Power";

	private readonly PdhQuery _query = new PdhQuery();

	public bool IsAvailable { get; }

	public EnergyMeter()
	{
		IsAvailable = _query.Add("\\Energy Meter(*)\\Power");
		_query.Collect();
	}

	public Reading Read()
	{
		if (!IsAvailable)
		{
			return new Reading();
		}
		_query.Collect();
		Dictionary<string, double> meters = _query.Instances("\\Energy Meter(*)\\Power").Where(delegate(KeyValuePair<string, double> pair)
		{
			KeyValuePair<string, double> keyValuePair = pair;
			return !keyValuePair.Key.Equals("_total", StringComparison.OrdinalIgnoreCase);
		}).ToDictionary<KeyValuePair<string, double>, string, double>((KeyValuePair<string, double> pair) => pair.Key, (KeyValuePair<string, double> pair) => pair.Value / 1000.0, StringComparer.OrdinalIgnoreCase);
		return new Reading
		{
			Meters = meters,
			PackageWatts = Sum("_pkg"),
			CoresWatts = Sum("_pp0"),
			GraphicsWatts = Sum("_pp1"),
			MemoryWatts = Sum("_dram")
		};
		double? Sum(string suffix)
		{
			List<KeyValuePair<string, double>> list = meters.Where((KeyValuePair<string, double> m) => m.Key.StartsWith("rapl_package", StringComparison.OrdinalIgnoreCase) && m.Key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).ToList();
			if (list.Count != 0)
			{
				return list.Sum((KeyValuePair<string, double> m) => m.Value);
			}
			return null;
		}
	}

	public void Dispose()
	{
		_query.Dispose();
	}
}

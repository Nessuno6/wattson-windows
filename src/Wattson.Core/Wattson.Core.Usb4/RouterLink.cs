using System.Collections.Generic;

namespace Wattson.Core.Usb4;

public sealed class RouterLink
{
	public string? VendorName { get; set; }

	public string? ModelName { get; set; }

	public string? Firmware { get; set; }

	public string? Speed { get; set; }

	public string? Width { get; set; }

	public double? TotalGbps { get; set; }

	public string? State { get; set; }

	public bool? Bonded { get; set; }

	public bool? Tbt3Mode { get; set; }

	public string? Supported { get; set; }

	public List<string> Tunnels { get; set; } = new List<string>();

	public List<string> NotRunning { get; set; } = new List<string>();

	public string? Summary
	{
		get
		{
			List<string> list = new List<string>();
			double? totalGbps = TotalGbps;
			if (totalGbps.HasValue)
			{
				double valueOrDefault = totalGbps.GetValueOrDefault();
				list.Add($"{valueOrDefault:0} Gbps");
			}
			if (Speed != null)
			{
				list.Add((Width != null) ? (Speed + " × " + Width) : Speed);
			}
			if (Tbt3Mode == true)
			{
				list.Add("Thunderbolt 3 mode");
			}
			if (list.Count != 0)
			{
				return string.Join(" · ", list);
			}
			return null;
		}
	}

	public string? TunnelSummary
	{
		get
		{
			if (Tunnels.Count == 0 && NotRunning.Count == 0)
			{
				return null;
			}
			string text = ((Tunnels.Count > 0) ? string.Join(", ", Tunnels) : "nothing running");
			if (NotRunning.Count > 0)
			{
				text = text + " (" + string.Join(", ", NotRunning) + " offered, not running)";
			}
			return text;
		}
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Wattson.Core.Native;

namespace Wattson.Core.Usb4;

public sealed class Usb4Router
{
	public string InstanceId { get; set; } = "";

	public string Name { get; set; } = "";

	public string? ModelName { get; set; }

	public string? Manufacturer { get; set; }

	public RouterKind Kind { get; set; }

	public string? Service { get; set; }

	public uint? ProblemCode { get; set; }

	public List<string> HardwareIds { get; set; } = new List<string>();

	public List<Usb4Router> Children { get; } = new List<Usb4Router>();

	public List<string> Controllers { get; } = new List<string>();

	public List<string> PcieEndpoints { get; } = new List<string>();

	public RouterLink? Link { get; set; }

	public string? RootRouterInstanceId { get; set; }

	public uint? RootRouterProblem { get; set; }

	[JsonIgnore]
	public PnpNode? Node { get; set; }

	public string KindLabel => Kind switch
	{
		RouterKind.HostRouter => "USB4 host router", 
		RouterKind.DeviceRouter => "USB4 device router", 
		RouterKind.ThunderboltController => "Thunderbolt controller", 
		_ => "USB4 device", 
	};

	public string DisplayName
	{
		get
		{
			string text = Link?.ModelName;
			string text2;
			if (text == null || text.Length <= 0)
			{
				text2 = ModelName;
				if (text2 == null)
				{
					return Name;
				}
			}
			else
			{
				string vendorName = Link.VendorName;
				if (vendorName == null || vendorName.Length <= 0 || text.StartsWith(vendorName, StringComparison.OrdinalIgnoreCase))
				{
					return text;
				}
				text2 = vendorName + " " + text;
			}
			return text2;
		}
	}

	public IEnumerable<(Usb4Router Router, int Depth)> Flatten(int depth = 0)
	{
		yield return (this, depth);
		foreach (Usb4Router child in Children)
		{
			foreach ((Usb4Router Router, int Depth) item in child.Flatten(depth + 1))
			{
				yield return item;
			}
		}
	}
}

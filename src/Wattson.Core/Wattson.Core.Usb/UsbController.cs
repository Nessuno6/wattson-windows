using System.Text.Json.Serialization;
using Wattson.Core.Native;

namespace Wattson.Core.Usb;

public sealed class UsbController
{
	public string InstanceId { get; set; } = "";

	public string Name { get; set; } = "USB controller";

	public string? RootHubName { get; set; }

	public int RootPortCount { get; set; }

	public bool HasSuperSpeedPorts { get; set; }

	public bool HasTypeCPorts { get; set; }

	public string? Usb4HostRouter { get; set; }

	[JsonIgnore]
	public PnpNode? Node { get; set; }
}

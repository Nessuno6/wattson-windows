using System.Collections.Generic;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.Core;

public sealed class Card
{
	public string Id { get; set; } = "";

	public string Title { get; set; } = "";

	public string Subtitle { get; set; } = "";

	public string? Detail { get; set; }

	public CardIcon Icon { get; set; }

	public CardRole Role { get; set; }

	public string? Trailing { get; set; }

	public List<(string Label, string Value)> Rows { get; } = new List<(string, string)>();

	public List<string> Warnings { get; } = new List<string>();

	public List<(UsbDevice Device, int Depth)> Devices { get; set; } = new List<(UsbDevice, int)>();

	public List<(Usb4Router Router, int Depth)> Routers { get; } = new List<(Usb4Router, int)>();

	public UsbConnector? Connector { get; set; }

	public UsbDevice? NamingDevice { get; set; }

	public Usb4Router? HostRouter { get; set; }

	public bool OffersUsb4Read { get; set; }
}

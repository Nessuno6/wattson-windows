using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Wattson.Core.Usb;

public sealed class UsbConnector
{
	[JsonIgnore]
	public UsbController Controller { get; set; }

	public string ControllerName => Controller.Name;

	public string HubName { get; set; } = "";

	public bool IsRoot { get; set; }

	public int Port { get; set; }

	public int? CompanionPort { get; set; }

	public bool TypeC { get; set; }

	public bool UserConnectable { get; set; }

	public bool DebugCapable { get; set; }

	public bool SuperSpeedCapable { get; set; }

	public bool OnUsb4Controller
	{
		get
		{
			if (IsRoot)
			{
				return Controller.Usb4HostRouter != null;
			}
			return false;
		}
	}

	public List<UsbDevice> Devices { get; } = new List<UsbDevice>();

	public List<string> Faults { get; } = new List<string>();

	public string Label
	{
		get
		{
			string obj = ((OnUsb4Controller && TypeC) ? "USB4 / Thunderbolt port" : (TypeC ? "USB-C port" : "USB port"));
			int? companionPort = CompanionPort;
			object obj2;
			if (companionPort.HasValue)
			{
				int valueOrDefault = companionPort.GetValueOrDefault();
				if (valueOrDefault != Port)
				{
					obj2 = $"{Math.Min(Port, valueOrDefault)}/{Math.Max(Port, valueOrDefault)}";
					goto IL_00a1;
				}
			}
			obj2 = Port.ToString();
			goto IL_00a1;
			IL_00a1:
			string text = (string)obj2;
			return obj + " " + text;
		}
	}
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Wattson.Core.Usb;

public sealed class UsbDevice
{
	public string Id { get; set; } = "";

	public string? PersistentId { get; set; }

	public string PersistentKey => PersistentId ?? Id;

	public bool HasStableIdentity => PersistentId != null;

	public string Name { get; set; } = "USB device";

	public string? Vendor { get; set; }

	public bool VendorFromTable { get; set; }

	public string? TypeLabel { get; set; }

	public int VendorId { get; set; }

	public int ProductId { get; set; }

	public int BcdUsb { get; set; }

	public int BcdDevice { get; set; }

	public string? Serial { get; set; }

	public int DeviceClass { get; set; }

	public double? SpeedMbps { get; set; }

	public int? Lanes { get; set; }

	public bool OperatingSuperSpeed { get; set; }

	public bool OperatingSuperSpeedPlus { get; set; }

	public bool SuperSpeedCapable { get; set; }

	public bool SuperSpeedPlusCapable { get; set; }

	public double? DeclaredMbps { get; set; }

	public int? MaxPowerMilliamps { get; set; }

	public bool? SelfPowered { get; set; }

	public bool IsHub { get; set; }

	public int? HubPorts { get; set; }

	public bool? HubBusPowered { get; set; }

	public bool MergedHalves { get; set; }

	public List<AltModeInfo> AltModes { get; set; } = new List<AltModeInfo>();

	public string? AltModeRunning { get; set; }

	public string? AltModeFailure { get; set; }

	public List<UsbInterfaceInfo> Interfaces { get; set; } = new List<UsbInterfaceInfo>();

	public ConnectionStatus Status { get; set; }

	public uint? ProblemCode { get; set; }

	public string? Verdict { get; set; }

	public string InstanceId { get; set; } = "";

	public string? PnpClass { get; set; }

	public string? Service { get; set; }

	public Guid? ContainerId { get; set; }

	public string PortLabel { get; set; } = "";

	public List<UsbDevice> Children { get; } = new List<UsbDevice>();

	[JsonIgnore]
	public UsbConnector? Connector { get; set; }

	[JsonIgnore]
	public UsbDevice? Parent { get; set; }

	public int FlattenedCount => 1 + Children.Sum((UsbDevice c) => c.FlattenedCount);

	public string? UsbIds
	{
		get
		{
			if (VendorId != 0 || ProductId != 0)
			{
				return $"{VendorId:X4}:{ProductId:X4}";
			}
			return null;
		}
	}

	public string? LinkSummary
	{
		get
		{
			double? speedMbps = SpeedMbps;
			if (speedMbps.HasValue)
			{
				return Format.Rate(speedMbps.GetValueOrDefault());
			}
			return null;
		}
	}

	public string? Version
	{
		get
		{
			if (BcdUsb <= 0)
			{
				return null;
			}
			return Format.UsbVersion(BcdUsb);
		}
	}

	public string? SpeedDescription
	{
		get
		{
			double? speedMbps = SpeedMbps;
			if (speedMbps.HasValue)
			{
				string text = Format.UsbRate(speedMbps.GetValueOrDefault());
				int? lanes = Lanes;
				if (lanes.HasValue && lanes.GetValueOrDefault() > 1)
				{
					text += $" over {Lanes} lanes";
				}
				return text;
			}
			return null;
		}
	}

	public bool IsStorage
	{
		get
		{
			string typeLabel = TypeLabel;
			if (typeLabel == "Storage" || typeLabel == "Card reader")
			{
				return true;
			}
			return false;
		}
	}

	public int? DownstreamMilliamps
	{
		get
		{
			if (!IsHub)
			{
				return null;
			}
			List<int> list = (from c in Children
				where c.MaxPowerMilliamps.HasValue
				select c.MaxPowerMilliamps.Value).ToList();
			if (list.Count != 0)
			{
				return list.Sum();
			}
			return null;
		}
	}

	public string? ProblemText
	{
		get
		{
			uint? problemCode = ProblemCode;
			if (problemCode.HasValue)
			{
				return ProblemCodes.Describe(problemCode.GetValueOrDefault());
			}
			return null;
		}
	}

	public IEnumerable<(UsbDevice Device, int Depth)> Flatten(int depth = 0)
	{
		yield return (this, depth);
		foreach (UsbDevice child in Children)
		{
			foreach ((UsbDevice Device, int Depth) item in child.Flatten(depth + 1))
			{
				yield return item;
			}
		}
	}
}

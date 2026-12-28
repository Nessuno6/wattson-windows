using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Wattson.Core.Usb4;

public sealed class Usb4Rundown
{
	public sealed class RundownRouter
	{
		public uint DomainId { get; set; }

		public string TopologyId { get; set; } = "";

		public string? InstancePath { get; set; }

		public int VendorId { get; set; }

		public int ProductId { get; set; }

		public string? VendorName { get; set; }

		public string? ModelName { get; set; }

		public int DeviceId { get; set; }

		public int ModelId { get; set; }

		public ulong Uuid { get; set; }

		public uint Firmware { get; set; }
	}

	public sealed class RundownPort
	{
		public uint DomainId { get; set; }

		public string TopologyId { get; set; } = "";

		public bool IsDfp { get; set; }

		public int Lane0Adapter { get; set; }

		public int Lane1Adapter { get; set; }

		public string DownstreamTopologyId { get; set; } = "";

		public int SupportedLinkSpeeds { get; set; }

		public int SupportedLinkWidths { get; set; }

		public int CurrentLinkSpeed { get; set; }

		public int NegotiatedLinkWidth { get; set; }

		public int TargetLinkSpeed { get; set; }

		public int TargetLinkWidth { get; set; }

		public int AdapterState { get; set; }

		public bool LaneBonded { get; set; }

		public int CableUsbVersion { get; set; }

		public bool ClxSupport { get; set; }

		public bool Tbt3Mode { get; set; }
	}

	public sealed class RundownAdapter
	{
		public string Kind { get; set; } = "";

		public uint DomainId { get; set; }

		public string TopologyId { get; set; } = "";

		public int AdapterNumber { get; set; }

		public uint AdapterType { get; set; }

		public bool IsDownstream { get; set; }

		public bool IsDpOut { get; set; }

		public bool IsTunneled { get; set; }

		public int MaxLinkRate { get; set; }

		public int MaxLinkCount { get; set; }

		public int ActualLinkRate { get; set; }
	}

	private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	public DateTime CapturedAt { get; set; } = DateTime.Now;

	public List<RundownRouter> Routers { get; set; } = new List<RundownRouter>();

	public List<RundownPort> Ports { get; set; } = new List<RundownPort>();

	public List<RundownAdapter> Adapters { get; set; } = new List<RundownAdapter>();

	public List<string> Notes { get; set; } = new List<string>();

	public int EventCount { get; set; }

	public static string FilePath => Path.Combine(AppPaths.Directory, "usb4-rundown.json");

	private static bool IsZero(string topology)
	{
		return topology.Replace("0", "").Replace("-", "").Length == 0;
	}

	public static (string Label, double PerLaneGbps)? Speed(int field)
	{
		return field switch
		{
			8 => ("Gen 2", 10.0), 
			4 => ("Gen 3", 20.0), 
			2 => ("Gen 4", 40.0), 
			_ => null, 
		};
	}

	public static string SupportedSpeeds(int field)
	{
		List<string> list = new List<string>();
		if ((field & 8) != 0)
		{
			list.Add("Gen 2");
		}
		if ((field & 4) != 0)
		{
			list.Add("Gen 3");
		}
		if ((field & 2) != 0)
		{
			list.Add("Gen 4");
		}
		if (list.Count != 0)
		{
			return string.Join(", ", list);
		}
		return $"0x{field:X}";
	}

	public static (string Label, int Lanes)? Width(int field)
	{
		return field switch
		{
			1 => ("1 lane", 1), 
			2 => ("2 lanes", 2), 
			4 => ("asymmetric, 3 lanes out", 3), 
			8 => ("asymmetric, 3 lanes in", 3), 
			_ => null, 
		};
	}

	public static string AdapterStateLabel(int state)
	{
		return state switch
		{
			0 => "disabled", 
			1 => "training", 
			2 => "active (CL0)", 
			3 => "low power (CL0s, transmit)", 
			4 => "low power (CL0s, receive)", 
			5 => "low power (CL1)", 
			6 => "low power (CL2)", 
			7 => "off (CLd)", 
			_ => $"state {state}", 
		};
	}

	public static (string Label, double Gbps) DpRate(int field)
	{
		return field switch
		{
			0 => (Label: "RBR", Gbps: 1.62), 
			1 => (Label: "HBR", Gbps: 2.7), 
			2 => (Label: "HBR2", Gbps: 5.4), 
			3 => (Label: "HBR3", Gbps: 8.1), 
			_ => (Label: $"rate {field}", Gbps: 0.0), 
		};
	}

	public static int DpLanes(int field)
	{
		return field switch
		{
			0 => 1, 
			1 => 2, 
			2 => 4, 
			_ => 0, 
		};
	}

	public RouterLink Describe(RundownRouter router)
	{
		RundownPort rundownPort = Ports.FirstOrDefault((RundownPort p) => p.DomainId == router.DomainId && p.IsDfp && p.DownstreamTopologyId == router.TopologyId && !IsZero(router.TopologyId)) ?? Ports.FirstOrDefault((RundownPort p) => p.DomainId == router.DomainId && !p.IsDfp && p.TopologyId == router.TopologyId);
		string speed = null;
		string width = null;
		string state = null;
		string supported = null;
		double? totalGbps = null;
		if (rundownPort != null)
		{
			(string, double)? tuple = Speed(rundownPort.CurrentLinkSpeed);
			(string, int)? tuple2 = Width(rundownPort.NegotiatedLinkWidth);
			speed = tuple?.Item1;
			width = tuple2?.Item1;
			if (tuple.HasValue)
			{
				totalGbps = tuple.Value.Item2 * (double)(tuple2?.Item2 ?? 1);
			}
			state = AdapterStateLabel(rundownPort.AdapterState);
			supported = SupportedSpeeds(rundownPort.SupportedLinkSpeeds);
		}
		else if (IsZero(router.TopologyId))
		{
			List<RundownPort> list = Ports.Where((RundownPort p) => p.DomainId == router.DomainId && p.TopologyId == router.TopologyId && p.IsDfp).ToList();
			if (list.Count > 0)
			{
				supported = SupportedSpeeds(list.Max((RundownPort p) => p.SupportedLinkSpeeds));
			}
		}
		List<RundownAdapter> source = Adapters.Where((RundownAdapter a) => a.DomainId == router.DomainId && a.TopologyId == router.TopologyId).ToList();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		bool isHost = IsZero(router.TopologyId);
		foreach (IGrouping<string, RundownAdapter> item2 in from a in source
			group a by a.Kind)
		{
			switch (item2.Key)
			{
			case "PCIe":
			{
				List<RundownAdapter> list6 = item2.Where((RundownAdapter a) => a.IsDownstream == isHost).ToList();
				if (list6.Any((RundownAdapter a) => a.IsTunneled))
				{
					list2.Add("PCIe");
				}
				else if (list6.Count > 0)
				{
					list3.Add("PCIe");
				}
				break;
			}
			case "USB3":
			{
				List<RundownAdapter> list5 = item2.Where((RundownAdapter a) => a.IsDownstream == isHost).ToList();
				RundownAdapter rundownAdapter = list5.FirstOrDefault((RundownAdapter a) => a.IsTunneled);
				if (rundownAdapter != null)
				{
					list2.Add((rundownAdapter.ActualLinkRate == 1) ? "USB 3 (20 Gbps)" : "USB 3 (10 Gbps)");
				}
				else if (list5.Count > 0)
				{
					list3.Add("USB 3");
				}
				break;
			}
			case "DP":
			{
				List<RundownAdapter> list4 = (from a in item2
					where a.IsDpOut != isHost
					orderby a.AdapterNumber
					select a).ToList();
				int num = 0;
				foreach (RundownAdapter item3 in list4)
				{
					string item = DpRate(item3.MaxLinkRate).Label;
					string text = $"DisplayPort {num++}";
					if (item3.IsTunneled)
					{
						list2.Add($"{text} (up to {item} × {DpLanes(item3.MaxLinkCount)})");
					}
					else
					{
						list3.Add(text);
					}
				}
				break;
			}
			}
		}
		return new RouterLink
		{
			VendorName = router.VendorName,
			ModelName = router.ModelName,
			Firmware = ((router.Firmware != 0) ? $"0x{router.Firmware:X}" : null),
			Speed = speed,
			Width = width,
			TotalGbps = totalGbps,
			State = state,
			Bonded = rundownPort?.LaneBonded,
			Tbt3Mode = rundownPort?.Tbt3Mode,
			Supported = supported,
			Tunnels = list2,
			NotRunning = list3
		};
	}

	public void Save(string path)
	{
		File.WriteAllText(path, JsonSerializer.Serialize(this, Options));
	}

	public static Usb4Rundown? Load(string path)
	{
		try
		{
			return File.Exists(path) ? JsonSerializer.Deserialize<Usb4Rundown>(File.ReadAllText(path)) : null;
		}
		catch
		{
			return null;
		}
	}
}

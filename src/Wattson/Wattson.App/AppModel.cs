using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Wattson.Core;
using Wattson.Core.Cpu;
using Wattson.Core.Display;
using Wattson.Core.Power;
using Wattson.Core.PowerModes;
using Wattson.Core.Storage;
using Wattson.Core.Usb;
using Wattson.Core.Usb4;

namespace Wattson.App;

internal sealed class AppModel : IDisposable
{
	private const int HistoryLimit = 150;

	private const double DrainWatts = 1.0;

	private static readonly TimeSpan DrainHold = TimeSpan.FromSeconds(45L);

	private readonly SynchronizationContext _ui;

	private readonly PowerReader _powerReader = new PowerReader();

	private readonly System.Windows.Forms.Timer _powerTimer = new System.Windows.Forms.Timer();

	private readonly System.Windows.Forms.Timer _slowTimer = new System.Windows.Forms.Timer
	{
		Interval = 30000
	};

	private readonly EffectivePowerModeWatcher _effective = new EffectivePowerModeWatcher();

	private ThrottleReader? _throttle;

	private bool _readingPower;

	private bool _scanning;

	private bool _rescanQueued;

	private CancellationTokenSource? _pendingRescan;

	private Reading _reading = new Reading();

	private bool _presented;

	private bool _hasScanned;

	private DateTime? _drainingSince;

	private bool _drainAnnounced;

	private HashSet<string> _faultsAnnounced = new HashSet<string>();

	private Notice? _openNotice;

	private UsbDevice? _awaitingVolume;

	private DateTime _awaitingSince;

	private bool _frozen;

	public Settings Settings { get; } = Settings.Load();

	public ConnectionLog Log { get; } = ConnectionLog.Load();

	public Reading Reading
	{
		get
		{
			return _reading;
		}
		private set
		{
			if (!_frozen)
			{
				_reading = value;
			}
		}
	}

	public List<PowerSample> History { get; } = new List<PowerSample>();

	public bool IsScanning => _scanning;

	public string? PowerModeError { get; private set; }

	public string? EjectError { get; private set; }

	public string? Usb4Error { get; private set; }

	public bool Usb4Busy { get; private set; }

	public HashSet<string> Ejecting { get; } = new HashSet<string>();

	public bool IsPresented
	{
		get
		{
			return _presented;
		}
		set
		{
			if (_presented == value)
			{
				return;
			}
			_presented = value;
			_powerTimer.Interval = (value ? 1000 : 2000);
			if (value)
			{
				if (_throttle == null)
				{
					_throttle = new ThrottleReader();
				}
				RefreshMode();
				Rescan();
			}
			else
			{
				_throttle?.Dispose();
				_throttle = null;
				Reading = With();
			}
		}
	}

	internal bool Frozen => _frozen;

	public double? LiveWatts => Reading.Power.HeadlineWatts;

	public string Tooltip
	{
		get
		{
			PowerSnapshot power = Reading.Power;
			List<string> list = new List<string>();
			double? batteryWatts;
			if (power.HasBattery)
			{
				string text = $"{power.BatteryPercent}%";
				string batteryState = power.BatteryState;
				if (batteryState != null)
				{
					text = text + " · " + batteryState;
				}
				batteryWatts = power.BatteryWatts;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault = batteryWatts.GetValueOrDefault();
					if (Math.Abs(valueOrDefault) > 0.05)
					{
						text = text + " · " + Format.SignedWatts(valueOrDefault, 1);
					}
				}
				list.Add(text);
				string runtimeSummary = power.RuntimeSummary;
				if (runtimeSummary != null)
				{
					list.Add(runtimeSummary);
				}
			}
			if (power.AcOnline == true && power.TotalLoadWatts.HasValue)
			{
				list.Add($"USB-C load: {Format.Watts(power.TotalLoadWatts.Value, 1)} (system {Format.Watts(power.FullSystemLoadWatts.GetValueOrDefault(), 1)})");
			}
			batteryWatts = power.ComponentWatts;
			if (batteryWatts.HasValue)
			{
				double valueOrDefault2 = batteryWatts.GetValueOrDefault();
				list.Add(power.ComponentLabel.Replace(", measured", "") + ": " + Format.Watts(valueOrDefault2, 1));
			}
			if (power.EnergySaverOn)
			{
				list.Add("Energy saver on");
			}
			if (power.DrainingOnCharger)
			{
				list.Add("Battery draining on the charger");
			}
			string text2 = "Wattson" + ((list.Count > 0) ? ("\n" + string.Join("\n", list)) : "");
			if (text2.Length <= 127)
			{
				return text2;
			}
			return text2.Substring(0, 127);
		}
	}

	public event Action? Changed;

	public event Action<Notice>? NoticePosted;

	public AppModel()
	{
		_ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
		_powerTimer.Interval = 2000;
		_powerTimer.Tick += delegate
		{
			ReadPower();
		};
		_powerTimer.Start();
		_slowTimer.Tick += delegate
		{
			RefreshMode();
		};
		_slowTimer.Start();
		_effective.Changed += delegate
		{
			_ui.Post(delegate
			{
				RefreshMode();
			}, null);
		};
		RefreshMode();
		ReadPower();
		Rescan();
	}

	private Reading With(PowerSnapshot? power = null, ThrottleSnapshot? cpu = null, bool keepCpu = false, PowerModeState? mode = null, UsbScan? usb = null, Usb4Scan? usb4 = null, List<DisplayInfo>? displays = null, List<VolumeInfo>? volumes = null)
	{
		return new Reading
		{
			Power = SetUsbPower(power ?? Reading.Power, usb ?? Reading.Usb),
			Cpu = (keepCpu ? Reading.Cpu : cpu),
			Mode = (mode ?? Reading.Mode),
			Usb = (usb ?? Reading.Usb),
			Usb4 = (usb4 ?? Reading.Usb4),
			Displays = (displays ?? Reading.Displays),
			Volumes = (volumes ?? Reading.Volumes)
		};
	}

	private static PowerSnapshot SetUsbPower(PowerSnapshot p, UsbScan u)
	{
		p.UsbBusWatts = Reading.ComputeUsbBusWatts(u);
		return p;
	}

	public void ReadPower()
	{
		if (_readingPower)
		{
			return;
		}
		_readingPower = true;
		ThrottleReader throttle = _throttle;
		Task.Run(delegate
		{
			PowerSnapshot power = null;
			ThrottleSnapshot cpu = null;
			try
			{
				power = _powerReader.Read();
				cpu = throttle?.Read();
			}
			catch
			{
			}
			_ui.Post(delegate
			{
				_readingPower = false;
				if (power != null)
				{
					PowerSnapshot power2 = Reading.Power;
					Reading = With(power, (_throttle != null) ? cpu : null);
					double? headlineWatts = power.HeadlineWatts;
					if (headlineWatts.HasValue)
					{
						double valueOrDefault = headlineWatts.GetValueOrDefault();
						History.Add(new PowerSample(DateTime.Now, valueOrDefault, power.SystemWatts.HasValue));
						if (History.Count > 150)
						{
							History.RemoveRange(0, History.Count - 150);
						}
					}
					NotePowerChanges(power2, power);
					this.Changed?.Invoke();
				}
			}, null);
		});
	}

	public void RefreshMode()
	{
		int? effective = _effective.Current;
		Task.Run(delegate
		{
			PowerModeState mode = PowerModeControl.Read(effective);
			_ui.Post(delegate
			{
				Reading = With(null, null, keepCpu: true, mode);
				this.Changed?.Invoke();
			}, null);
		});
	}

	public void ScheduleRescan()
	{
		_pendingRescan?.Cancel();
		CancellationTokenSource cancel = (_pendingRescan = new CancellationTokenSource());
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				await Task.Delay(700, cancel.Token);
				_ui.Post(delegate
				{
					Rescan();
				}, null);
				await Task.Delay(2500, cancel.Token);
				_ui.Post(delegate
				{
					Rescan();
				}, null);
			}
			catch (TaskCanceledException)
			{
			}
		});
	}

	public void Rescan()
	{
		if (_scanning)
		{
			_rescanQueued = true;
			return;
		}
		_scanning = true;
		this.Changed?.Invoke();
		bool descriptors = Settings.ReadDeviceDescriptors;
		Task.Run(delegate
		{
			UsbScan usb = null;
			Usb4Scan usb4 = null;
			List<DisplayInfo> displays = null;
			List<VolumeInfo> volumes = null;
			try
			{
				usb = UsbScanner.Scan(descriptors);
				displays = DisplayReader.Read();
				usb4 = Usb4Scanner.Scan(usb.Controllers, Usb4Rundown.Load(Usb4Rundown.FilePath));
				usb4.DisplayTunnels = displays.Count((DisplayInfo d) => d.IsUsb4Tunnel);
				volumes = VolumeReader.Read();
			}
			catch
			{
			}
			_ui.Post(delegate
			{
				_scanning = false;
				if (usb != null)
				{
					UsbScan usb5 = Reading.Usb;
					bool hasScanned = _hasScanned;
					Reading = With(null, null, keepCpu: true, null, usb, usb4, displays, volumes);
					NoteDeviceChanges(usb5, usb, hasScanned);
					_hasScanned = true;
					FillInVolume();
				}
				this.Changed?.Invoke();
				if (_rescanQueued)
				{
					_rescanQueued = false;
					Rescan();
				}
			}, null);
		});
	}

	public void RefreshVolumes()
	{
		Task.Run(delegate
		{
			List<VolumeInfo> volumes = VolumeReader.Read();
			_ui.Post(delegate
			{
				Reading = With(null, null, keepCpu: true, null, null, null, null, volumes);
				FillInVolume();
				this.Changed?.Invoke();
			}, null);
		});
	}

	private void NotePowerChanges(PowerSnapshot previous, PowerSnapshot now)
	{
		if (previous.At == default(DateTime) || (!previous.HasBattery && !previous.AcOnline.HasValue) || IsPresented)
		{
			return;
		}
		List<string> list;
		object obj;
		if (Settings.AnnouncePower && now.AcOnline != previous.AcOnline && now.AcOnline.HasValue && previous.AcOnline.HasValue)
		{
			_drainingSince = null;
			_drainAnnounced = false;
			int? batteryPercent;
			if (now.AcOnline == true)
			{
				list = new List<string>();
				batteryPercent = now.BatteryPercent;
				if (batteryPercent.HasValue)
				{
					int valueOrDefault = batteryPercent.GetValueOrDefault();
					list.Add($"{valueOrDefault}%");
				}
				double? batteryWatts = now.BatteryWatts;
				if (batteryWatts.HasValue)
				{
					double valueOrDefault2 = batteryWatts.GetValueOrDefault();
					if (valueOrDefault2 > 0.05)
					{
						obj = $"charging at {valueOrDefault2:0.0} W";
						goto IL_03d0;
					}
				}
				obj = "settling";
				goto IL_03d0;
			}
			List<string> list2 = new List<string> { "on battery" };
			batteryPercent = now.BatteryPercent;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault3 = batteryPercent.GetValueOrDefault();
				list2.Add($"{valueOrDefault3}%");
			}
			string runtimeSummary = now.RuntimeSummary;
			if (runtimeSummary != null)
			{
				list2.Add(runtimeSummary);
			}
			Post(new Notice("power", "Charger removed", string.Join(" · ", list2), "\uebaa"));
			return;
		}
		if (!Settings.WarnBatteryDrain)
		{
			return;
		}
		if (now.DrainingOnCharger)
		{
			double? batteryWatts2 = now.BatteryWatts;
			if (batteryWatts2.HasValue && batteryWatts2.GetValueOrDefault() < -1.0)
			{
				DateTime valueOrDefault4 = _drainingSince.GetValueOrDefault();
				if (!_drainingSince.HasValue)
				{
					valueOrDefault4 = DateTime.Now;
					_drainingSince = valueOrDefault4;
				}
				if (_drainAnnounced)
				{
					return;
				}
				valueOrDefault4 = DateTime.Now;
				DateTime? drainingSince = _drainingSince;
				if (!(valueOrDefault4 - drainingSince < DrainHold))
				{
					_drainAnnounced = true;
					List<string> list3 = new List<string> { $"{now.BatteryWatts:0.0} W from the battery" };
					int? batteryPercent2 = now.BatteryPercent;
					if (batteryPercent2.HasValue)
					{
						int valueOrDefault5 = batteryPercent2.GetValueOrDefault();
						list3.Add($"{valueOrDefault5}%");
					}
					string runtimeSummary2 = now.RuntimeSummary;
					if (runtimeSummary2 != null)
					{
						list3.Add(runtimeSummary2);
					}
					Post(new Notice("drain", "Battery draining on the charger", string.Join(" · ", list3), "\ue7ba", Pending: false, Urgent: true));
				}
				return;
			}
		}
		_drainingSince = null;
		_drainAnnounced = false;
		return;
		IL_03d0:
		list.Add((string)obj);
		Post(new Notice("power", "Charger attached", string.Join(" · ", list), "\ue83e"));
	}

	private void NoteDeviceChanges(UsbScan before, UsbScan after, bool hadScan)
	{
		Dictionary<string, UsbDevice> old = Flatten(before);
		Dictionary<string, UsbDevice> now = Flatten(after);
		HashSet<string> hashSet = new HashSet<string>();
		foreach (UsbConnector connector in after.Connectors)
		{
			foreach (string fault in connector.Faults)
			{
				hashSet.Add(connector.Label + "|" + fault);
			}
			foreach (UsbDevice item in from r in connector.Devices.SelectMany((UsbDevice d) => d.Flatten())
				select r.Device)
			{
				string problemText = item.ProblemText;
				if (problemText != null)
				{
					hashSet.Add(item.Name + "|" + problemText);
				}
			}
		}
		if (Settings.WarnUsbFaults && !IsPresented)
		{
			foreach (string item2 in hashSet.Except(_faultsAnnounced))
			{
				string[] array = item2.Split('|', 2);
				Post(new Notice("fault:" + item2, array[0], array[1], "\ue7ba", Pending: false, Urgent: true));
			}
		}
		_faultsAnnounced = hashSet;
		if (!hadScan)
		{
			return;
		}
		List<UsbDevice> list = now.Where(delegate(KeyValuePair<string, UsbDevice> pair)
		{
			Dictionary<string, UsbDevice> dictionary = old;
			KeyValuePair<string, UsbDevice> keyValuePair = pair;
			return !dictionary.ContainsKey(keyValuePair.Key);
		}).Select(delegate(KeyValuePair<string, UsbDevice> pair)
		{
			KeyValuePair<string, UsbDevice> keyValuePair = pair;
			return keyValuePair.Value;
		}).ToList();
		List<UsbDevice> list2 = old.Where(delegate(KeyValuePair<string, UsbDevice> pair)
		{
			Dictionary<string, UsbDevice> dictionary = now;
			KeyValuePair<string, UsbDevice> keyValuePair = pair;
			return !dictionary.ContainsKey(keyValuePair.Key);
		}).Select(delegate(KeyValuePair<string, UsbDevice> pair)
		{
			KeyValuePair<string, UsbDevice> keyValuePair = pair;
			return keyValuePair.Value;
		}).ToList();
		if (list.Count == 0 && list2.Count == 0)
		{
			return;
		}
		DateTime stamp = DateTime.Now;
		Log.Append(list.Select((UsbDevice d) => new ConnectionEvent
		{
			Device = d.PersistentKey,
			Name = d.Name,
			Connected = true,
			At = stamp
		}).Concat(list2.Select((UsbDevice d) => new ConnectionEvent
		{
			Device = d.PersistentKey,
			Name = d.Name,
			Connected = false,
			At = stamp
		})));
		if (IsPresented)
		{
			return;
		}
		List<UsbDevice> list3 = list.Where(Announces).ToList();
		List<UsbDevice> list4 = list2.Where(Announces).ToList();
		if (list3.Count == 0 && list4.Count == 0)
		{
			return;
		}
		if (list3.Count + list4.Count == 1)
		{
			UsbDevice usbDevice = list3.FirstOrDefault() ?? list4[0];
			bool flag = list3.Count == 1;
			List<string> list5 = new List<string> { usbDevice.TypeLabel, usbDevice.LinkSummary };
			bool pending = false;
			if (flag && usbDevice.IsStorage)
			{
				List<VolumeInfo> list6 = Reading.VolumesOn(usbDevice);
				if (list6.Count > 0)
				{
					list5.Add(list6[0].Summary);
				}
				else
				{
					pending = true;
					_awaitingVolume = usbDevice;
					_awaitingSince = DateTime.Now;
					list5.Add("reading volume…");
				}
			}
			Post(new Notice("devices", usbDevice.Name + " " + (flag ? "attached" : "removed"), string.Join(" · ", list5.Where((string p) => p != null)), flag ? Glyph.For(CardBuilder.IconFor(usbDevice)) : "\ue88e", pending));
		}
		else
		{
			string value = ((list3.Count > 0 && list4.Count == 0) ? "attached" : ((list4.Count > 0 && list3.Count == 0) ? "removed" : "changed"));
			IEnumerable<string> values = (from d in list3.Concat(list4)
				select d.Name).Take(3);
			Post(new Notice("devices", $"{list3.Count + list4.Count} devices {value}", string.Join(", ", values), "\ue88e"));
		}
		bool Announces(UsbDevice d)
		{
			if (!d.IsStorage)
			{
				return Settings.AnnounceDevices;
			}
			return Settings.AnnounceStorage;
		}
	}

	private void FillInVolume()
	{
		UsbDevice awaitingVolume = _awaitingVolume;
		if (awaitingVolume == null)
		{
			return;
		}
		Notice openNotice = _openNotice;
		if ((object)openNotice == null || !openNotice.Pending)
		{
			return;
		}
		List<VolumeInfo> list = Reading.VolumesOn(awaitingVolume);
		if (list.Count == 0)
		{
			if (!(DateTime.Now - _awaitingSince < TimeSpan.FromSeconds(10L)))
			{
				_awaitingVolume = null;
				Post(openNotice with
				{
					Detail = openNotice.Detail?.Replace(" · reading volume…", ""),
					Pending = false
				});
			}
		}
		else
		{
			_awaitingVolume = null;
			Post(openNotice with
			{
				Detail = openNotice.Detail?.Replace("reading volume…", list[0].Summary),
				Pending = false
			});
		}
	}

	private static Dictionary<string, UsbDevice> Flatten(UsbScan scan)
	{
		Dictionary<string, UsbDevice> dictionary = new Dictionary<string, UsbDevice>();
		foreach (UsbDevice allDevice in scan.AllDevices)
		{
			dictionary.TryAdd(allDevice.PersistentKey, allDevice);
		}
		return dictionary;
	}

	private void Post(Notice notice)
	{
		_openNotice = notice;
		this.NoticePosted?.Invoke(notice);
	}

	public void PostTest()
	{
		Post(new Notice("test", "Notices are on", "This is what Wattson's notices will look like.", "\ue945"));
	}

	internal void Freeze(Reading reading, IEnumerable<PowerSample>? history = null)
	{
		_powerTimer.Stop();
		_slowTimer.Stop();
		_frozen = true;
		reading.Power.UsbBusWatts = Reading.ComputeUsbBusWatts(reading.Usb);
		_reading = reading;
		if (history != null)
		{
			History.Clear();
			History.AddRange(history);
		}
		this.Changed?.Invoke();
	}

	public void SetPowerMode(Overlay overlay)
	{
		PowerModeError = PowerModeControl.SetOverlay(overlay, Reading.Power.ExternalPower);
		RefreshMode();
	}

	public void SetEnergySaverAlways(bool on)
	{
		PowerModeState mode = Reading.Mode;
		uint? num;
		if (on)
		{
			num = mode?.EnergySaverThresholdDc;
			if (num.HasValue)
			{
				uint valueOrDefault = num.GetValueOrDefault();
				if (valueOrDefault < 100)
				{
					Settings.SavedEnergySaverDc = valueOrDefault;
				}
			}
			Settings.Save();
			PowerModeError = PowerModeControl.SetEnergySaverThreshold(null, 100u);
			goto IL_00b2;
		}
		num = Settings.SavedEnergySaverDc;
		int dcPercent;
		if (num.HasValue)
		{
			uint valueOrDefault2 = num.GetValueOrDefault();
			if (valueOrDefault2 < 100)
			{
				dcPercent = (int)valueOrDefault2;
				goto IL_009d;
			}
		}
		dcPercent = 20;
		goto IL_009d;
		IL_00b2:
		RefreshMode();
		ReadPower();
		return;
		IL_009d:
		PowerModeError = PowerModeControl.SetEnergySaverThreshold(null, (uint)dcPercent);
		goto IL_00b2;
	}

	public void Eject(UsbDevice device, VolumeInfo volume)
	{
		EjectError = null;
		Ejecting.Add(volume.Id);
		this.Changed?.Invoke();
		string instance = device.InstanceId;
		Task.Run(delegate
		{
			string error = VolumeReader.EjectDevice(instance);
			_ui.Post(delegate
			{
				Ejecting.Remove(volume.Id);
				EjectError = error;
				RefreshVolumes();
				if (error == null)
				{
					ScheduleRescan();
				}
				this.Changed?.Invoke();
			}, null);
		});
	}

	public static void Reveal(VolumeInfo volume)
	{
		string root = volume.Root;
		if (root != null)
		{
			Process.Start(new ProcessStartInfo("explorer.exe", "\"" + root + "\"")
			{
				UseShellExecute = true
			});
		}
	}

	public async Task ReadUsb4Details()
	{
		if (Usb4Busy)
		{
			return;
		}
		string text = Path.Combine(AppContext.BaseDirectory, "WattsonCli.exe");
		if (!File.Exists(text))
		{
			Usb4Error = "WattsonCli.exe is not next to Wattson.exe.";
			this.Changed?.Invoke();
			return;
		}
		Usb4Busy = true;
		Usb4Error = null;
		this.Changed?.Invoke();
		try
		{
			string output = Usb4Rundown.FilePath;
			ProcessStartInfo startInfo = new ProcessStartInfo(text, "--usb4 --quiet --out \"" + output + "\"")
			{
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = ProcessWindowStyle.Hidden
			};
			using Process process = Process.Start(startInfo);
			if (process != null)
			{
				await process.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(30L)).Token);
				if (process.ExitCode != 0)
				{
					Usb4Error = $"WattsonCli --usb4 exited with code {process.ExitCode}.";
				}
			}
			Usb4Rundown usb4Rundown = Usb4Rundown.Load(output);
			if (usb4Rundown != null && usb4Rundown.EventCount == 0)
			{
				Usb4Error = usb4Rundown.Notes.FirstOrDefault() ?? "The USB4 drivers reported nothing.";
			}
		}
		catch (Win32Exception)
		{
		}
		catch (Exception ex2)
		{
			Usb4Error = ex2.Message;
		}
		Usb4Busy = false;
		Rescan();
	}

	public void ClearHistory()
	{
		Log.Clear();
		this.Changed?.Invoke();
	}

	public void Dispose()
	{
		_powerTimer.Dispose();
		_slowTimer.Dispose();
		_throttle?.Dispose();
		_effective.Dispose();
		_powerReader.Dispose();
	}

	public string Preview(TrayMode mode)
	{
		PowerSnapshot power = Reading.Power;
		switch (mode)
		{
		case TrayMode.LiveWattage:
		{
			double? liveWatts2 = LiveWatts;
			object obj6 = ((!liveWatts2.HasValue) ? "—" : Format.Watts(liveWatts2.GetValueOrDefault()));
			return (string)obj6;
		}
		case TrayMode.BatteryFlow:
		{
			double? batteryWatts = power.BatteryWatts;
			object obj3 = ((!batteryWatts.HasValue) ? "no battery" : Format.SignedWatts(batteryWatts.GetValueOrDefault()));
			return (string)obj3;
		}
		case TrayMode.BatteryLevel:
		{
			int? batteryPercent2 = power.BatteryPercent;
			object obj2;
			if (batteryPercent2.HasValue)
			{
				int valueOrDefault2 = batteryPercent2.GetValueOrDefault();
				obj2 = $"{valueOrDefault2}%";
			}
			else
			{
				obj2 = "no battery";
			}
			return (string)obj2;
		}
		case TrayMode.LevelAndWattage:
		{
			int? batteryPercent3 = power.BatteryPercent;
			object obj5;
			if (batteryPercent3.HasValue)
			{
				int valueOrDefault3 = batteryPercent3.GetValueOrDefault();
				obj5 = $"{valueOrDefault3}% ";
			}
			else
			{
				obj5 = "";
			}
			double? liveWatts = LiveWatts;
			return string.Concat(str1: (!liveWatts.HasValue) ? "—" : Format.Watts(liveWatts.GetValueOrDefault(), 1), str0: (string)obj5);
		}
		case TrayMode.DeviceCount:
			if (Reading.Usb.DeviceCount != 1)
			{
				return $"{Reading.Usb.DeviceCount} devices";
			}
			return "1 device";
		case TrayMode.FastestLink:
		{
			double? fastestMbps = Reading.Usb.FastestMbps;
			object obj4 = ((!fastestMbps.HasValue) ? "—" : Format.Rate(fastestMbps.GetValueOrDefault()));
			return (string)obj4;
		}
		default:
		{
			int? batteryPercent = power.BatteryPercent;
			object obj;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault = batteryPercent.GetValueOrDefault();
				obj = $"battery at {valueOrDefault}%";
			}
			else
			{
				obj = "plug icon";
			}
			return (string)obj;
		}
		}
	}
}

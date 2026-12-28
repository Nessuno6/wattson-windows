using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Wattson.Core;
using Wattson.Core.Power;
using Wattson.Core.Report;
using Wattson.Core.Usb4;

namespace Wattson.App;

internal sealed class TrayApp : ApplicationContext
{
	private static Icon? _appIcon;

	private readonly AppModel _model;

	private readonly MessageWindow _messages;

	private readonly NotifyIcon _primary;

	private NotifyIcon? _secondary;

	private readonly PanelForm _panel;

	private readonly ToastForm _toast = new ToastForm();

	private SettingsForm? _settings;

	private readonly UpdateChecker _updates;

	private string? _lastNoticeId;

	private string? _shownKey;

	private string? _secondaryKey;

	private readonly EventWaitHandle _openSignal;

	private readonly RegisteredWaitHandle _openWait;

	private readonly SynchronizationContext _ui;

	public static Icon AppIcon => _appIcon ?? (_appIcon = LoadAppIcon());

	public TrayApp(EventWaitHandle openSignal)
	{
		_ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
		_model = new AppModel();
		_panel = new PanelForm(_model);
		_panel.SettingsRequested += OpenSettings;
		_panel.CaptureRequested += Capture;
		_panel.QuitRequested += Quit;
		_toast.Clicked += delegate
		{
			if (_lastNoticeId == "update")
			{
				_updates.ShowAvailableUpdateDialog();
			}
			else
			{
				OpenPanel(Cursor.Position);
			}
		};
		_updates = new UpdateChecker(_model, _ui, delegate
		{
		}, ShowNotice, Quit);
		_primary = new NotifyIcon
		{
			Text = "Wattson",
			Icon = AppIcon,
			Visible = true,
			ContextMenuStrip = BuildMenu()
		};
		_primary.MouseUp += OnTrayMouseUp;
		_primary.BalloonTipClicked += delegate
		{
			if (_lastNoticeId == "update")
			{
				_updates.ShowAvailableUpdateDialog();
			}
		};
		_messages = new MessageWindow();
		_messages.DevicesChanged += delegate
		{
			_model.ScheduleRescan();
		};
		_messages.PowerChanged += delegate
		{
			_model.ReadPower();
			_model.RefreshMode();
		};
		_messages.DisplaysChanged += delegate
		{
			_model.ScheduleRescan();
		};
		_messages.ThemeChanged += delegate
		{
			_shownKey = null;
			_secondaryKey = null;
			UpdateIcons();
		};
		_model.Changed += UpdateIcons;
		_model.NoticePosted += ShowNotice;
		UpdateIcons();
		_openSignal = openSignal;
		_openWait = ThreadPool.RegisterWaitForSingleObject(_openSignal, delegate
		{
			_ui.Post(delegate
			{
				OpenPanel(Cursor.Position);
			}, null);
		}, null, -1, executeOnlyOnce: false);
	}

	private static Icon LoadAppIcon()
	{
		using Stream stream = typeof(TrayApp).Assembly.GetManifestResourceStream("wattson.ico");
		return (stream != null) ? new Icon(stream) : SystemIcons.Application;
	}

	private ContextMenuStrip BuildMenu()
	{
		ContextMenuStrip obj = new ContextMenuStrip
		{
			Items = 
			{
				{
					"Open Wattson",
					(Image?)null,
					(EventHandler?)delegate
					{
						OpenPanel(Cursor.Position);
					}
				},
				{
					"Rescan",
					(Image?)null,
					(EventHandler?)delegate
					{
						_model.Rescan();
					}
				},
				(ToolStripItem)new ToolStripSeparator()
			}
		};
		ToolStripMenuItem usb4 = new ToolStripMenuItem("Read Thunderbolt / USB4 link details…", null, delegate
		{
			_model.ReadUsb4Details();
		});
		ToolStripMenuItem capture = new ToolStripMenuItem("Capture raw hardware data…", null, delegate
		{
			Capture();
		});
		ToolStripMenuItem checkUpdates = new ToolStripMenuItem("Check for updates…", null, delegate
		{
			if (_updates.AvailableUpdate != null)
			{
				_updates.ShowAvailableUpdateDialog();
			}
			else
			{
				_ = _updates.CheckForUpdatesAsync(interactive: true);
			}
		});
		obj.Items.Add(usb4);
		obj.Items.Add(capture);
		obj.Items.Add(checkUpdates);
		obj.Items.Add("Settings…", null, delegate
		{
			OpenSettings();
		});
		obj.Items.Add(new ToolStripSeparator());
		obj.Items.Add("Quit Wattson", null, delegate
		{
			Quit();
		});
		obj.Opening += delegate
		{
			float num = (float)NativeUi.GetTaskbarDpi() / 96f;
			float num2 = 9.5f * num;
			if (Math.Abs(obj.Font.SizeInPoints - num2) > 0.25f)
			{
				obj.Font = new Font(Theme.TextFamily, num2, FontStyle.Regular, GraphicsUnit.Point);
			}
			usb4.Visible = _model.Reading.Usb4.Roots.Any((Usb4Router r) => r.Kind == RouterKind.HostRouter);
			capture.Visible = _model.Settings.ShowDebugOptions;
			UpdateRelease? avail = _updates.AvailableUpdate;
			checkUpdates.Text = (avail != null) ? $"Update available ({avail.TagName})…" : "Check for updates…";
		};
		return obj;
	}

	private void OnTrayMouseUp(object? sender, MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left)
		{
			if (_panel.Visible)
			{
				_panel.HidePanel();
			}
			else if (!(DateTime.Now - _panel.HiddenAt < TimeSpan.FromMilliseconds(350L, 0L)))
			{
				OpenPanel(Cursor.Position);
			}
		}
	}

	private void OpenPanel(Point anchor)
	{
		_toast.Hide();
		_panel.ShowAt(anchor);
	}

	private void OpenSettings()
	{
		SettingsForm settings = _settings;
		if (settings != null && !settings.IsDisposed)
		{
			_settings.Activate();
			return;
		}
		_settings = new SettingsForm(_model, delegate
		{
			_ = _updates.CheckForUpdatesAsync(interactive: true);
		});
		_settings.SettingsChanged += delegate
		{
			_shownKey = null;
			_secondaryKey = null;
			UpdateIcons();
		};
		_settings.Show();
		_settings.Activate();
	}

	private void Capture()
	{
		if (MessageBox.Show("A capture records the raw hardware sources — every USB descriptor, device property, battery and power reading — so a reading can be worked out later without the hardware.\n\nIt contains serial numbers: this PC's battery and every attached device's. Read it before sending it to anyone.", "Capture raw hardware data", MessageBoxButtons.OKCancel, MessageBoxIcon.Asterisk) != DialogResult.OK)
		{
			return;
		}
		using SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			FileName = Wattson.Core.Report.Capture.FileName("panel"),
			Filter = "Text files|*.txt",
			InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
		};
		if (saveFileDialog.ShowDialog() != DialogResult.OK)
		{
			return;
		}
		string path = saveFileDialog.FileName;
		Task.Run(delegate
		{
			try
			{
				File.WriteAllText(path, Wattson.Core.Report.Capture.Take("panel"));
				_ui.Post(delegate
				{
					ShowNotice(new Notice("capture", "Capture saved", Path.GetFileName(path), "\ue838"));
				}, null);
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				Exception error = ex2;
				_ui.Post(delegate
				{
					MessageBox.Show(error.Message, "Capture failed", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				}, null);
			}
		});
	}

	private void ShowNotice(Notice notice)
	{
		_lastNoticeId = notice.Id;
		Settings settings = _model.Settings;
		string id = notice.Id;
		bool flag = ((id == "test" || id == "capture" || id == "update") ? true : false);
		if (settings.NoticesNearTray || flag)
		{
			_toast.Present(notice);
		}
		if ((settings.NoticesInWindows || id == "update") && !notice.Pending)
		{
			_primary.ShowBalloonTip(5000, notice.Title, notice.Detail ?? " ", notice.Urgent ? ToolTipIcon.Warning : ToolTipIcon.None);
		}
	}

	private void UpdateIcons()
	{
		Reading reading = _model.Reading;
		PowerSnapshot power = reading.Power;
		TrayMode trayMode = _model.Settings.TrayMode;
		Color? tint = (power.DrainingOnCharger ? new Color?(Color.FromArgb(234, 120, 0)) : (power.EnergySaverOn ? new Color?(Color.FromArgb(226, 170, 0)) : ((Color?)null)));
		TrayIcons.BatteryLook? batteryLook;
		if (power.HasBattery)
		{
			int? batteryPercent = power.BatteryPercent;
			if (batteryPercent.HasValue)
			{
				int valueOrDefault = batteryPercent.GetValueOrDefault();
				batteryLook = new TrayIcons.BatteryLook(valueOrDefault, power.IsCharging, power.EnergySaverOn, valueOrDefault <= 10);
				goto IL_00cb;
			}
		}
		batteryLook = null;
		goto IL_00cb;
		IL_00cb:
		TrayIcons.BatteryLook? look = batteryLook;
		string k;
		Func<Icon> d;
		switch (trayMode)
		{
		case TrayMode.BatteryIcon:
			BatteryOrPlug(out k, out d);
			break;
		case TrayMode.BatteryLevel:
		{
			string level = power.BatteryPercent?.ToString() ?? "–";
			string obj3 = $"n{level}{tint}";
			d = () => TrayIcons.Number(level, tint);
			k = obj3;
			break;
		}
		case TrayMode.BatteryFlow:
		{
			double? batteryWatts = power.BatteryWatts;
			object obj4 = ((!batteryWatts.HasValue) ? "–" : TrayIcons.Compact(batteryWatts.GetValueOrDefault(), signed: true));
			string flow = (string)obj4;
			string obj5 = $"n{flow}{tint}";
			d = () => TrayIcons.Number(flow, tint);
			k = obj5;
			break;
		}
		case TrayMode.DeviceCount:
		{
			string count = reading.Usb.DeviceCount.ToString();
			string text2 = "n" + count;
			d = () => TrayIcons.Number(count);
			k = text2;
			break;
		}
		case TrayMode.FastestLink:
		{
			double? fastestMbps = reading.Usb.FastestMbps;
			object obj2 = ((!fastestMbps.HasValue) ? "–" : TrayIcons.CompactRate(fastestMbps.GetValueOrDefault()));
			string rate = (string)obj2;
			string text = "n" + rate;
			d = () => TrayIcons.Number(rate);
			k = text;
			break;
		}
		case TrayMode.LevelAndWattage:
			BatteryOrPlug(out k, out d);
			break;
		default:
		{
			string watts = Watts();
			string obj = $"n{watts}{tint}";
			d = () => TrayIcons.Number(watts, tint);
			k = obj;
			break;
		}
		}
		if (k != _shownKey)
		{
			_shownKey = k;
			Icon icon = _primary.Icon;
			_primary.Icon = d();
			if (icon != null && icon != AppIcon)
			{
				icon.Dispose();
			}
		}
		_primary.Text = _model.Tooltip;
		if (trayMode == TrayMode.LevelAndWattage)
		{
			if (_secondary == null)
			{
				_secondary = new NotifyIcon
				{
					Visible = true,
					ContextMenuStrip = _primary.ContextMenuStrip
				};
			}
			if (_secondary.ContextMenuStrip == null)
			{
				_secondary.ContextMenuStrip = _primary.ContextMenuStrip;
			}
			_secondary.MouseUp -= OnTrayMouseUp;
			_secondary.MouseUp += OnTrayMouseUp;
			string text3 = Watts();
			string text4 = $"n{text3}{tint}";
			if (text4 != _secondaryKey)
			{
				_secondaryKey = text4;
				Icon? icon2 = _secondary.Icon;
				_secondary.Icon = TrayIcons.Number(text3, tint);
				icon2?.Dispose();
			}
			_secondary.Text = _model.Tooltip;
		}
		else if (_secondary != null)
		{
			_secondary.Visible = false;
			_secondary.Dispose();
			_secondary = null;
			_secondaryKey = null;
		}
		void BatteryOrPlug(out string reference, out Func<Icon> reference2)
		{
			if (look.HasValue)
			{
				TrayIcons.BatteryLook l = look.GetValueOrDefault();
				reference = $"b{l}";
				reference2 = () => TrayIcons.Battery(l);
			}
			else
			{
				reference = "bolt";
				reference2 = () => TrayIcons.Glyph("\ue945");
			}
		}
		string Watts()
		{
			double? liveWatts = _model.LiveWatts;
			if (!liveWatts.HasValue)
			{
				return "–";
			}
			return TrayIcons.Compact(liveWatts.GetValueOrDefault());
		}
	}

	private void Quit()
	{
		_panel.HidePanel();
		ExitThread();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_openWait.Unregister(null);
			_primary.Visible = false;
			_primary.Dispose();
			_secondary?.Dispose();
			_messages.Dispose();
			_toast.Dispose();
			_panel.Dispose();
			_settings?.Dispose();
			_updates.Dispose();
			_model.Dispose();
		}
		base.Dispose(disposing);
	}
}

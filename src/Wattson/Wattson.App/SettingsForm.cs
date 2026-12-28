using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Wattson.Core;

namespace Wattson.App;

internal sealed class SettingsForm : Form
{
	private readonly AppModel _model;

	private readonly Dictionary<TrayMode, Label> _previews = new Dictionary<TrayMode, Label>();

	private readonly Timer _timer = new Timer
	{
		Interval = 1000
	};

	public event Action? SettingsChanged;

	public SettingsForm(AppModel model, Action? onCheckUpdates = null)
	{
		_model = model;
		Text = "Wattson Settings";
		base.Icon = TrayApp.AppIcon;
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.AutoScaleMode = AutoScaleMode.Dpi;
		AutoSize = true;
		base.AutoSizeMode = AutoSizeMode.GrowAndShrink;
		Font = new Font(Theme.TextFamily, 9f);
		base.Padding = new Padding(12);
		FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.LeftToRight,
			AutoSize = true,
			WrapContents = false
		};
		FlowLayoutPanel flowLayoutPanel2 = Column();
		FlowLayoutPanel flowLayoutPanel3 = Column();
		flowLayoutPanel.Controls.Add(flowLayoutPanel2);
		flowLayoutPanel.Controls.Add(flowLayoutPanel3);
		base.Controls.Add(flowLayoutPanel);
		Settings s = model.Settings;
		FlowLayoutPanel flowLayoutPanel4 = Group("Notification area", base.DeviceDpi);
		TrayMode[] values = Enum.GetValues<TrayMode>();
		foreach (TrayMode mode in values)
		{
			FlowLayoutPanel flowLayoutPanel5 = new FlowLayoutPanel
			{
				AutoSize = true,
				FlowDirection = FlowDirection.LeftToRight,
				WrapContents = false,
				Margin = new Padding(0)
			};
			RadioButton radio = new RadioButton
			{
				Text = TrayModeLabels.Label(mode),
				Checked = (s.TrayMode == mode),
				AutoSize = true,
				MinimumSize = new Size((int)(220f * (float)base.DeviceDpi / 96f), 0)
			};
			radio.CheckedChanged += delegate
			{
				if (radio.Checked)
				{
					s.TrayMode = mode;
					Commit();
				}
			};
			Label value = new Label
			{
				AutoSize = true,
				ForeColor = SystemColors.GrayText,
				Padding = new Padding(0, 4, 0, 0)
			};
			_previews[mode] = value;
			flowLayoutPanel5.Controls.Add(radio);
			flowLayoutPanel5.Controls.Add(value);
			flowLayoutPanel4.Controls.Add(flowLayoutPanel5);
		}
		flowLayoutPanel4.Controls.Add(Note(base.DeviceDpi, "Windows tray icons are small squares, so a number is drawn as the icon itself. \"Level and wattage\" uses two icons; drag them next to each other once."));
		flowLayoutPanel2.Controls.Add(flowLayoutPanel4);
		FlowLayoutPanel flowLayoutPanel6 = Group("Panel", base.DeviceDpi);
		flowLayoutPanel6.Controls.Add(Check("Wattage graph", s.ShowSparkline, delegate(bool v)
		{
			s.ShowSparkline = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("Where the power goes (CPU, memory, GPU, battery)", s.ShowBreakdown, delegate(bool v)
		{
			s.ShowBreakdown = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("Throttling", s.ShowThrottle, delegate(bool v)
		{
			s.ShowThrottle = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("Power mode and energy saver", s.ShowPowerMode, delegate(bool v)
		{
			s.ShowPowerMode = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("Devices and ports", s.ShowDevices, delegate(bool v)
		{
			s.ShowDevices = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("Vendor names on devices", s.ShowVendors, delegate(bool v)
		{
			s.ShowVendors = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("External displays", s.ShowDisplays, delegate(bool v)
		{
			s.ShowDisplays = v;
		}));
		flowLayoutPanel6.Controls.Add(Check("What this PC's ports support", s.ShowPortSummary, delegate(bool v)
		{
			s.ShowPortSummary = v;
		}));
		flowLayoutPanel2.Controls.Add(flowLayoutPanel6);
		FlowLayoutPanel flowLayoutPanel7 = Group("Notices", base.DeviceDpi);
		flowLayoutPanel7.Controls.Add(Check("Chargers plugged in and out", s.AnnouncePower, delegate(bool v)
		{
			s.AnnouncePower = v;
		}));
		flowLayoutPanel7.Controls.Add(Check("Drives and cards", s.AnnounceStorage, delegate(bool v)
		{
			s.AnnounceStorage = v;
		}));
		flowLayoutPanel7.Controls.Add(Check("Everything else that plugs in", s.AnnounceDevices, delegate(bool v)
		{
			s.AnnounceDevices = v;
		}));
		flowLayoutPanel7.Controls.Add(Check("Battery going down on a charger", s.WarnBatteryDrain, delegate(bool v)
		{
			s.WarnBatteryDrain = v;
		}));
		flowLayoutPanel7.Controls.Add(Check("USB faults: overcurrent, not enough power, a device Windows stopped", s.WarnUsbFaults, delegate(bool v)
		{
			s.WarnUsbFaults = v;
		}));
		flowLayoutPanel7.Controls.Add(new Label
		{
			Text = "Show them:",
			AutoSize = true,
			Padding = new Padding(0, 8, 0, 0)
		});
		flowLayoutPanel7.Controls.Add(Check("Beside the notification area", s.NoticesNearTray, delegate(bool v)
		{
			s.NoticesNearTray = v;
		}));
		flowLayoutPanel7.Controls.Add(Check("As Windows notifications", s.NoticesInWindows, delegate(bool v)
		{
			s.NoticesInWindows = v;
		}));
		Button button = new Button
		{
			Text = "Send a test notice",
			AutoSize = true
		};
		button.Click += delegate
		{
			_model.PostTest();
		};
		flowLayoutPanel7.Controls.Add(button);
		flowLayoutPanel3.Controls.Add(flowLayoutPanel7);
		FlowLayoutPanel flowLayoutPanel8 = Group("General", base.DeviceDpi);
		flowLayoutPanel8.Controls.Add(Check("Start Wattson when I sign in", NativeUi.LaunchAtLogin, delegate(bool v)
		{
			NativeUi.LaunchAtLogin = v;
		}, save: false));
		flowLayoutPanel8.Controls.Add(Check("Automatically check for GitHub updates every 24 hours", s.AutoCheckUpdates, delegate(bool v)
		{
			s.AutoCheckUpdates = v;
		}));
		flowLayoutPanel8.Controls.Add(Check("Read descriptors from devices (vendor names, power requests, Billboard)", s.ReadDeviceDescriptors, delegate(bool v)
		{
			s.ReadDeviceDescriptors = v;
		}));
		flowLayoutPanel8.Controls.Add(Note(base.DeviceDpi, "Reading a descriptor is a request to the device itself; it is done once per connection and cached."));
		flowLayoutPanel8.Controls.Add(Check("Show \"Capture raw hardware data\" in the panel", s.ShowDebugOptions, delegate(bool v)
		{
			s.ShowDebugOptions = v;
		}));
		FlowLayoutPanel flowLayoutPanel9 = new FlowLayoutPanel
		{
			AutoSize = true,
			WrapContents = false
		};
		Button button2 = new Button
		{
			Text = "Clear connection history",
			AutoSize = true
		};
		button2.Click += delegate
		{
			if (MessageBox.Show(this, "Forget every connection Wattson has recorded? It is kept only on this PC, keyed on each device's serial number.", "Clear history", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) == DialogResult.OK)
			{
				_model.ClearHistory();
			}
		};
		Button button3 = new Button
		{
			Text = "Open data folder",
			AutoSize = true
		};
		button3.Click += delegate
		{
			Process.Start(new ProcessStartInfo("explorer.exe", "\"" + AppPaths.Directory + "\"")
			{
				UseShellExecute = true
			});
		};
		flowLayoutPanel9.Controls.Add(button2);
		flowLayoutPanel9.Controls.Add(button3);
		if (onCheckUpdates != null)
		{
			Button button4 = new Button
			{
				Text = "Check for updates",
				AutoSize = true
			};
			button4.Click += delegate
			{
				onCheckUpdates();
			};
			flowLayoutPanel9.Controls.Add(button4);
		}
		flowLayoutPanel8.Controls.Add(flowLayoutPanel9);
		flowLayoutPanel3.Controls.Add(flowLayoutPanel8);
		FlowLayoutPanel flowLayoutPanel10 = Group("About", base.DeviceDpi);
		flowLayoutPanel10.Controls.Add(Note(base.DeviceDpi, "Wattson for Windows " + typeof(SettingsForm).Assembly.GetName().Version?.ToString(3) + ". A Windows port of Wattson for macOS by TheFilip (MIT). Everything shown is read locally from Windows; network is only used for optional GitHub release update checks."));
		LinkLabel repoLink = new LinkLabel
		{
			Text = "github.com/Nessuno6/wattson-windows",
			AutoSize = true
		};
		repoLink.LinkClicked += delegate
		{
			Process.Start(new ProcessStartInfo(UpdateChecker.RepoUrl)
			{
				UseShellExecute = true
			});
		};
		flowLayoutPanel10.Controls.Add(repoLink);
		LinkLabel linkLabel = new LinkLabel
		{
			Text = "Original macOS app: github.com/TheFilipcom4607/wattson",
			AutoSize = true
		};
		linkLabel.LinkClicked += delegate
		{
			Process.Start(new ProcessStartInfo("https://github.com/TheFilipcom4607/wattson")
			{
				UseShellExecute = true
			});
		};
		flowLayoutPanel10.Controls.Add(linkLabel);
		flowLayoutPanel3.Controls.Add(flowLayoutPanel10);
		_timer.Tick += delegate
		{
			RefreshPreviews();
		};
		RefreshPreviews();
		_timer.Start();
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		NativeUi.DarkTitleBar(base.Handle, !NativeUi.AppsUseLightTheme);
	}

	private void RefreshPreviews()
	{
		foreach (KeyValuePair<TrayMode, Label> preview in _previews)
		{
			preview.Deconstruct(out var key, out var value);
			TrayMode mode = key;
			value.Text = _model.Preview(mode);
		}
	}

	private void Commit()
	{
		_model.Settings.Save();
		this.SettingsChanged?.Invoke();
	}

	private static FlowLayoutPanel Column()
	{
		return new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.TopDown,
			AutoSize = true,
			WrapContents = false,
			Margin = new Padding(0, 0, 12, 0)
		};
	}

	private static FlowLayoutPanel Group(string title, int dpi)
	{
		return new FlowLayoutPanel
		{
			FlowDirection = FlowDirection.TopDown,
			AutoSize = true,
			WrapContents = false,
			Margin = new Padding(0, 0, 0, 14),
			MaximumSize = new Size(0, 0),
			Controls = { (Control?)new Label
			{
				Text = title,
				AutoSize = true,
				Font = new Font(Theme.TextFamily, 10.5f, FontStyle.Bold),
				Padding = new Padding(0, 0, 0, 4)
			} }
		};
	}

	private static Label Note(int dpi, string text)
	{
		return new Label
		{
			Text = text,
			AutoSize = true,
			MaximumSize = new Size((int)(420f * (float)dpi / 96f), 0),
			ForeColor = SystemColors.GrayText,
			Padding = new Padding(0, 2, 0, 4)
		};
	}

	private CheckBox Check(string text, bool value, Action<bool> set, bool save = true)
	{
		CheckBox box = new CheckBox
		{
			Text = text,
			Checked = value,
			AutoSize = true,
			MaximumSize = new Size((int)(440f * (float)base.DeviceDpi / 96f), 0)
		};
		box.CheckedChanged += delegate
		{
			try
			{
				set(box.Checked);
			}
			catch (Exception ex)
			{
				MessageBox.Show(this, ex.Message, "Wattson", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
			if (save)
			{
				Commit();
			}
			else
			{
				this.SettingsChanged?.Invoke();
			}
		};
		return box;
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			_timer.Dispose();
		}
		base.Dispose(disposing);
	}
}

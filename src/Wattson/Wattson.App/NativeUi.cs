using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Wattson.App;

internal static class NativeUi
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	public struct DEV_BROADCAST_DEVICEINTERFACE
	{
		public int dbcc_size;

		public int dbcc_devicetype;

		public int dbcc_reserved;

		public Guid dbcc_classguid;

		public short dbcc_name;
	}

	public const int WM_DEVICECHANGE = 537;

	public const int WM_POWERBROADCAST = 536;

	public const int WM_SETTINGCHANGE = 26;

	public const int WM_DISPLAYCHANGE = 126;

	public const int WM_DPICHANGED = 736;

	public const int PBT_APMPOWERSTATUSCHANGE = 10;

	public const int PBT_POWERSETTINGCHANGE = 32787;

	public const int DBT_DEVNODES_CHANGED = 7;

	public const int DBT_DEVICEARRIVAL = 32768;

	public const int DBT_DEVICEREMOVECOMPLETE = 32772;

	public static readonly Guid AcDcPowerSource = new Guid("5d3e9a59-e9d5-4b00-a6bd-ff34ff516548");

	public static readonly Guid BatteryPercentage = new Guid("a7ad8041-b45a-4cae-87a3-eecbb468a9e1");

	public static readonly Guid PowerSavingStatus = new Guid("e00958c0-c213-4ace-ac77-fecced2eeea5");

	public static readonly Guid EnergySaverStatus = new Guid("550e8400-e29b-41d4-a716-446655440000");

	public static readonly Guid PowerSchemePersonality = new Guid("245d8541-3943-4422-b025-13a784f679b7");

	public static bool AppsUseLightTheme => ReadThemeFlag("AppsUseLightTheme");

	public static bool SystemUsesLightTheme => ReadThemeFlag("SystemUsesLightTheme");

	public static Color AccentColor
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\DWM");
				if (registryKey?.GetValue("AccentColor") is int num)
				{
					return Color.FromArgb(255, num & 0xFF, (num >> 8) & 0xFF, (num >> 16) & 0xFF);
				}
			}
			catch
			{
			}
			return Color.FromArgb(0, 103, 192);
		}
	}

	public static Size SmallIconSize
	{
		get
		{
			try
			{
				uint taskbarDpi = GetTaskbarDpi();
				return new Size(GetSystemMetricsForDpi(49, taskbarDpi), GetSystemMetricsForDpi(50, taskbarDpi));
			}
			catch
			{
				return SystemInformation.SmallIconSize;
			}
		}
	}

	public static bool LaunchAtLogin
	{
		get
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey?.GetValue("Wattson") is string;
		}
		set
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			if (value)
			{
				registryKey.SetValue("Wattson", "\"" + Environment.ProcessPath + "\"");
			}
			else
			{
				registryKey.DeleteValue("Wattson", throwOnMissingValue: false);
			}
		}
	}

	[DllImport("user32.dll")]
	public static extern IntPtr MonitorFromPoint(Point pt, uint dwFlags);

	[DllImport("shcore.dll")]
	public static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

	public static uint GetTaskbarDpi()
	{
		try
		{
			Rectangle rectangle = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);
			IntPtr intPtr = MonitorFromPoint(new Point(rectangle.Left + rectangle.Width / 2, rectangle.Bottom - 2), 2u);
			if (intPtr != IntPtr.Zero && GetDpiForMonitor(intPtr, 0, out var dpiX, out var _) == 0 && dpiX >= 96)
			{
				return dpiX;
			}
		}
		catch
		{
		}
		try
		{
			return GetDpiForSystem();
		}
		catch
		{
			return 96u;
		}
	}

	[DllImport("user32.dll", SetLastError = true)]
	public static extern IntPtr RegisterDeviceNotificationW(IntPtr recipient, ref DEV_BROADCAST_DEVICEINTERFACE filter, int flags);

	[DllImport("user32.dll")]
	public static extern bool UnregisterDeviceNotification(IntPtr handle);

	[DllImport("user32.dll")]
	public static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, int flags);

	[DllImport("user32.dll")]
	public static extern bool UnregisterPowerSettingNotification(IntPtr handle);

	[DllImport("user32.dll")]
	public static extern bool SetForegroundWindow(IntPtr hwnd);

	[DllImport("user32.dll")]
	public static extern uint GetDpiForSystem();

	[DllImport("user32.dll")]
	public static extern int GetSystemMetricsForDpi(int index, uint dpi);

	[DllImport("user32.dll")]
	public static extern bool DestroyIcon(IntPtr icon);

	[DllImport("dwmapi.dll")]
	public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetColorizationColor(out uint color, out bool opaque);

	public static IntPtr RegisterAllDeviceInterfaces(IntPtr hwnd)
	{
		DEV_BROADCAST_DEVICEINTERFACE filter = new DEV_BROADCAST_DEVICEINTERFACE
		{
			dbcc_size = Marshal.SizeOf<DEV_BROADCAST_DEVICEINTERFACE>(),
			dbcc_devicetype = 5
		};
		return RegisterDeviceNotificationW(hwnd, ref filter, 4);
	}

	public static void RoundCorners(IntPtr hwnd)
	{
		int value = 2;
		DwmSetWindowAttribute(hwnd, 33, ref value, 4);
	}

	public static void DarkTitleBar(IntPtr hwnd, bool dark)
	{
		int value = (dark ? 1 : 0);
		DwmSetWindowAttribute(hwnd, 20, ref value, 4);
	}

	private static bool ReadThemeFlag(string name)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
			return !(registryKey?.GetValue(name) is int num) || num != 0;
		}
		catch
		{
			return true;
		}
	}
}
